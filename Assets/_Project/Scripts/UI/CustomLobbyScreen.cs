using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using Yahtzee.Core;
using Yahtzee.Feedback;
using Yahtzee.Localization;
using Yahtzee.Network;

namespace Yahtzee.UI
{
    public sealed class CustomLobbyScreen : UIScreen
    {
        public override ScreenType Type => ScreenType.CustomLobby;

        private static Color SelectedColor => UIThemeConfig.ButtonAccent;
        private static readonly int[] TurnChoices = { 30, 60, 90, 120 };
        private static readonly int[] GraceDayChoices = { 1, 2, 3 };

        private int _players = 2;
        private int _turnSeconds = 60;
        private int _graceDays = 2;
        private bool _asyncMode;
        private Text _status;
        private Button _createButton;
        private InputField _roomNameInput;
        private InputField _passwordInput;
        private Button[] _playerButtons;
        private Button[] _modeButtons;
        private Button[] _timeButtons;
        private Button[] _graceButtons;
        private GameObject _timeRow;
        private GameObject _graceRow;
        private Text _timeCaption;
        private Text _graceCaption;
        private bool _busy;
        private bool _built;
        private bool _layoutLandscape = true;

        public override void Show()
        {
            base.Show();
            var rect = (RectTransform)transform;
            UiFactory.EnsureScreenFillsCanvas(rect);
            ApplyOpaqueMenuBackground(rect);
            UiFactory.FitCanvas(GetComponentInParent<Canvas>());

            if (!_built || rect.rect.width < 80f)
            {
                Rebuild();
                _built = true;
                _layoutLandscape = Screen.width > Screen.height;
            }

            RefreshStatus();
            UiMotion.PopIn(transform);
        }

        /// <summary>Build create-lobby form while in Online hub — no network create.</summary>
        public void Prewarm()
        {
            if (_built)
                return;

            ApplyOpaqueMenuBackground((RectTransform)transform);
            Rebuild();
            _built = true;
            _layoutLandscape = Screen.width > Screen.height;
        }

        private static void ApplyOpaqueMenuBackground(RectTransform screen)
        {
            UiFactory.ApplyOpaqueMenuBackground(screen);
        }

        private void Rebuild()
        {
            UiFactory.ClearContent(transform);
            ApplyOpaqueMenuBackground((RectTransform)transform);
            Build();
        }

        private async void CreateLobby()
        {
            if (_busy)
            {
                ScreenFeedback.SetInfo(_status, "ui.lobby.busy_create");
                return;
            }

            if (NetworkManager.Instance == null || !NetworkManager.Instance.IsAuthenticated)
            {
                ScreenFeedback.SetErrorKey(_status, "ui.lobby.no_auth");
                return;
            }

            _busy = true;
            if (_createButton != null)
                _createButton.interactable = false;
            ScreenFeedback.SetInfo(_status, "ui.lobby.creating");

            try
            {
                var password = _passwordInput != null ? _passwordInput.text : null;
                var roomName = _roomNameInput != null ? _roomNameInput.text : null;
                MatchState match;
                try
                {
                    match = await CreateLobbyRequest(password, roomName);
                }
                catch (NetworkException first) when (first.ErrorCode == ApiErrorCode.AlreadyInLobby)
                {
                    // Stale lobby seat from a previous room — leave and retry once.
                    await TryLeaveStaleLobby();
                    match = await CreateLobbyRequest(password, roomName);
                }

                if (this == null || UIManager.Instance == null)
                    return;

                if (match == null || match.Id <= 0)
                {
                    ScreenFeedback.SetErrorKey(_status, "ui.lobby.server_empty");
                    return;
                }

                var list = UIManager.Instance.GetScreen<LobbyListScreen>();
                if (list != null)
                    list.OpenWaitingRoom(match);

                UIManager.Instance.SwitchToScreen(ScreenType.LobbyList);
                list = UIManager.Instance.GetScreen<LobbyListScreen>();
                if (list != null)
                {
                    list.EnterWaitingRoom(match);
                    return;
                }

                ScreenFeedback.SetErrorKey(_status, "ui.lobby.waiting_missing");
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Yahtzee create lobby: " + exception.Message);
                ScreenFeedback.SetError(_status, exception);
            }
            finally
            {
                _busy = false;
                if (_createButton != null)
                    _createButton.interactable = true;
            }
        }

        private static async System.Threading.Tasks.Task TryLeaveStaleLobby()
        {
            var network = NetworkManager.Instance;
            if (network == null)
                return;

            var id = 0;
            if (network.LastLobby != null && network.LastLobby.Id > 0)
                id = network.LastLobby.Id;
            else if (network.ActiveMatchId.HasValue)
                id = network.ActiveMatchId.Value;

            if (id <= 0)
                return;

            try
            {
                await network.LeaveLobby(id.ToString(CultureInfo.InvariantCulture));
            }
            catch (Exception)
            {
                // Best-effort cleanup before create retry.
            }
        }

        private void ReturnToList()
        {
            if (UIManager.Instance != null)
                UIManager.Instance.SwitchToScreen(ScreenType.LobbyList);
        }

        private System.Threading.Tasks.Task<MatchState> CreateLobbyRequest(string password, string roomName)
        {
            return NetworkManager.Instance.CreateLobby(
                _players,
                _turnSeconds,
                password,
                roomName,
                _asyncMode ? "async" : "realtime",
                _asyncMode ? _graceDays : null);
        }

        private void SelectPlayers(int count)
        {
            _players = count;
            Paint(_playerButtons, count.ToString(CultureInfo.InvariantCulture));
            RefreshStatus();
        }

        private void SelectMode(bool asyncMode)
        {
            _asyncMode = asyncMode;
            Paint(_modeButtons, asyncMode ? "async" : "realtime");
            if (_timeRow != null)
                _timeRow.SetActive(!asyncMode);
            if (_timeCaption != null)
                _timeCaption.gameObject.SetActive(!asyncMode);
            if (_graceRow != null)
                _graceRow.SetActive(asyncMode);
            if (_graceCaption != null)
                _graceCaption.gameObject.SetActive(asyncMode);
            RefreshStatus();
        }

        private void SelectTurn(int seconds)
        {
            _turnSeconds = seconds;
            Paint(_timeButtons, seconds.ToString(CultureInfo.InvariantCulture));
            RefreshStatus();
        }

        private void SelectGraceDays(int days)
        {
            _graceDays = days;
            Paint(_graceButtons, days.ToString(CultureInfo.InvariantCulture));
            RefreshStatus();
        }

        private void RefreshStatus()
        {
            if (_asyncMode)
            {
                ScreenFeedback.SetInfo(
                    _status,
                    "ui.lobby.hint_async",
                    _players.ToString(CultureInfo.InvariantCulture),
                    _graceDays.ToString(CultureInfo.InvariantCulture));
                return;
            }

            ScreenFeedback.SetInfo(
                _status,
                "ui.lobby.hint_players",
                _players.ToString(CultureInfo.InvariantCulture),
                _turnSeconds.ToString(CultureInfo.InvariantCulture));
        }

        private static void Paint(Button[] buttons, string selected)
        {
            if (buttons == null)
                return;

            for (var index = 0; index < buttons.Length; index++)
            {
                var button = buttons[index];
                if (button == null)
                    continue;

                if (button.name == selected)
                    UiFactory.StyleAccent(button);
                else
                    UiFactory.StyleGlass(button);
            }
        }

        private void Build()
        {
            var content = UiFactory.BeginScrollForm(transform, out var scroll);
            var row = UiFactory.MenuActionHeight;

            UiFactory.AddMenuTitle(content, GameText.Get("ui.lobby.create_title"), GameText.Get("ui.lobby.create_subtitle"));
            AddCaption(content, GameText.Get("ui.lobby.room_name"));
            _roomNameInput = AddLineField(content, "RoomName", GameText.Get("ui.common.optional"), InputField.ContentType.Standard);
            _roomNameInput.characterLimit = 32;
            UiFactory.SizeMenuAction(_roomNameInput.GetComponent<RectTransform>(), row);

            AddCaption(content, GameText.Get("ui.lobby.player_count"));
            _playerButtons = PlaceChoiceRow(content, new[] { "2", "3", "4" }, row,
                value => SelectPlayers(int.Parse(value, CultureInfo.InvariantCulture)));
            Paint(_playerButtons, "2");

            AddCaption(content, GameText.Get("ui.lobby.play_mode"));
            _modeButtons = PlaceNamedChoiceRow(
                content,
                new[]
                {
                    ("realtime", GameText.Get("ui.lobby.mode_realtime")),
                    ("async", GameText.Get("ui.lobby.mode_async")),
                },
                row,
                value => SelectMode(value == "async"));
            Paint(_modeButtons, "realtime");

            _timeCaption = AddCaption(content, GameText.Get("ui.lobby.turn_seconds"));
            var captions = new string[TurnChoices.Length];
            for (var index = 0; index < TurnChoices.Length; index++)
                captions[index] = TurnChoices[index].ToString(CultureInfo.InvariantCulture);
            _timeButtons = PlaceChoiceRow(content, captions, row,
                value => SelectTurn(int.Parse(value, CultureInfo.InvariantCulture)),
                out _timeRow);
            Paint(_timeButtons, "60");

            _graceCaption = AddCaption(content, GameText.Get("ui.lobby.turn_days"));
            var dayCaptions = new string[GraceDayChoices.Length];
            for (var index = 0; index < GraceDayChoices.Length; index++)
                dayCaptions[index] = GraceDayChoices[index].ToString(CultureInfo.InvariantCulture);
            _graceButtons = PlaceChoiceRow(content, dayCaptions, row,
                value => SelectGraceDays(int.Parse(value, CultureInfo.InvariantCulture)),
                out _graceRow);
            Paint(_graceButtons, "2");
            SelectMode(false);

            AddCaption(content, GameText.Get("ui.lobby.password_caption"));
            _passwordInput = AddLineField(content, "RoomPassword", GameText.Get("ui.common.optional"), InputField.ContentType.Password);
            UiFactory.SizeMenuAction(_passwordInput.GetComponent<RectTransform>(), row);

            _status = UiFactory.CreateLabel(content, "Status", string.Empty, 22, TextAnchor.MiddleCenter);
            _status.horizontalOverflow = HorizontalWrapMode.Wrap;
            _status.verticalOverflow = VerticalWrapMode.Overflow;
            _status.color = UIThemeConfig.TextMuted;
            UiFactory.SizeMenuRow(_status.rectTransform, 56f);

            _createButton = UiFactory.AddMenuAction(content, GameText.Get("ui.lobby.create_room"), true);
            _createButton.onClick.AddListener(CreateLobby);

            var back = UiFactory.AddMenuAction(content, GameText.Get("ui.lobby.back_to_list"), false);
            back.onClick.AddListener(ReturnToList);

            UiFactory.FinalizeMenuForm(scroll);
        }

        private static Text AddCaption(Transform parent, string text)
        {
            return UiFactory.AddMenuCaption(parent, text);
        }

        private static Button[] PlaceChoiceRow(
            Transform parent,
            string[] captions,
            float height,
            Action<string> select)
        {
            return PlaceChoiceRow(parent, captions, height, select, out _);
        }

        private static Button[] PlaceChoiceRow(
            Transform parent,
            string[] captions,
            float height,
            Action<string> select,
            out GameObject rowRoot)
        {
            var named = new (string key, string label)[captions.Length];
            for (var index = 0; index < captions.Length; index++)
                named[index] = (captions[index], captions[index]);
            return PlaceNamedChoiceRow(parent, named, height, select, out rowRoot);
        }

        private static Button[] PlaceNamedChoiceRow(
            Transform parent,
            (string key, string label)[] choices,
            float height,
            Action<string> select)
        {
            return PlaceNamedChoiceRow(parent, choices, height, select, out _);
        }

        private static Button[] PlaceNamedChoiceRow(
            Transform parent,
            (string key, string label)[] choices,
            float height,
            Action<string> select,
            out GameObject rowRoot)
        {
            var row = new GameObject("Choices", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            row.layer = parent.gameObject.layer;
            row.transform.SetParent(parent, false);
            UiFactory.SizeMenuAction(row.GetComponent<RectTransform>(), height);
            rowRoot = row;

            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 10f;
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;

            var buttons = new Button[choices.Length];
            for (var index = 0; index < choices.Length; index++)
            {
                var choice = choices[index];
                var button = UiFactory.CreateButton(row.transform, choice.label);
                button.name = choice.key;
                UiFactory.StyleGlass(button);
                var chosen = choice.key;
                button.onClick.AddListener(() => select(chosen));
                buttons[index] = button;
            }

            return buttons;
        }

        private static InputField AddLineField(Transform parent, string name, string placeholder, InputField.ContentType contentType)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(InputField), typeof(LayoutElement));
            root.layer = parent.gameObject.layer;
            root.transform.SetParent(parent, false);
            var image = root.GetComponent<Image>();
            image.sprite = UiFactory.RoundSprite;
            image.type = Image.Type.Sliced;
            image.color = UIThemeConfig.CardBg;

            var text = UiFactory.CreateLabel(root.transform, "Text", string.Empty, 24, TextAnchor.MiddleLeft);
            text.color = UIThemeConfig.TextPrimary;
            text.supportRichText = false;
            Pad(text.rectTransform);

            var hint = UiFactory.CreateLabel(root.transform, "Placeholder", placeholder, 22, TextAnchor.MiddleLeft);
            hint.color = UIThemeConfig.TextMuted;
            hint.fontStyle = FontStyle.Italic;
            Pad(hint.rectTransform);

            var field = root.GetComponent<InputField>();
            field.textComponent = text;
            field.placeholder = hint;
            field.contentType = contentType;
            field.lineType = InputField.LineType.SingleLine;
            return field;
        }

        private static void Pad(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(16f, 8f);
            rect.offsetMax = new Vector2(-16f, -8f);
            rect.localScale = Vector3.one;
        }
    }
}
