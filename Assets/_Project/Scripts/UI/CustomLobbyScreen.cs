using System;
using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Yahtzee.Core;
using Yahtzee.Localization;
using Yahtzee.Network;

namespace Yahtzee.UI
{
    public sealed class CustomLobbyScreen : UIScreen
    {
        public override ScreenType Type => ScreenType.CustomLobby;

        private static readonly int[] TurnChoices = { 30, 60, 90, 120 };
        private static readonly int[] GraceDayChoices = { 1, 2, 3 };
        private const int RoomNameLimit = 40;

        private int _players = 2;
        private int _turnSeconds = 60;
        private int _graceDays = 2;
        private bool _asyncMode;
        private TextMeshProUGUI _status;
        private TextMeshProUGUI _summaryLine;
        private TextMeshProUGUI _paceHint;
        private TextMeshProUGUI _timeHint;
        private TextMeshProUGUI _nameCounter;
        private Button _createButton;
        private TMP_InputField _roomNameInput;
        private TMP_InputField _passwordInput;
        private Image _passwordEyeIcon;
        private bool _passwordVisible;
        private Button[] _playerButtons;
        private Button[] _modeButtons;
        private Button[] _timeButtons;
        private Button[] _graceButtons;
        private GameObject _timeBlock;
        private GameObject _graceBlock;
        private bool _busy;
        private bool _built;
        private bool _layoutLandscape = true;
        private Coroutine _rebuildRoutine;
        private ScrollRect _formScroll;

        public override void Show()
        {
            base.Show();
            LobbyChrome.PaintPage(transform);
            UiFactory.FitCanvas(GetComponentInParent<Canvas>());
            // Always rebuild on show — Prewarm runs with an inactive/zero rect and collapses the settings scroll.
            if (_rebuildRoutine != null)
                StopCoroutine(_rebuildRoutine);
            _rebuildRoutine = StartCoroutine(RebuildAfterLayout());
            UiMotion.PopIn(transform);
        }

        /// <summary>No-op: create form must build with a live rect in <see cref="Show"/>.</summary>
        public void Prewarm()
        {
            LobbyChrome.PaintPage(transform);
        }

        private IEnumerator RebuildAfterLayout()
        {
            // Wait until the screen has a real rect (same frame as SwitchToScreen is often 0×0).
            for (var i = 0; i < 4; i++)
            {
                var rect = (RectTransform)transform;
                if (rect.rect.width >= 80f && rect.rect.height >= 200f)
                    break;
                yield return null;
            }

            Rebuild();
            _built = true;
            _layoutLandscape = Screen.width > Screen.height;
            yield return null;
            Canvas.ForceUpdateCanvases();
            if (_formScroll != null && _formScroll.content != null)
            {
                var contentRt = _formScroll.content;
                LayoutRebuilder.ForceRebuildLayoutImmediate(contentRt);
                var contentH = Mathf.Max(
                    UiFactory.FigmaPx(400f),
                    LayoutUtility.GetPreferredHeight(contentRt));
                contentRt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, contentH);
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)_formScroll.transform);
                _formScroll.verticalNormalizedPosition = 1f;
            }

            RefreshSummary();
            _rebuildRoutine = null;
        }

        private void Rebuild()
        {
            _formScroll = null;
            _timeBlock = null;
            _graceBlock = null;
            _playerButtons = null;
            _modeButtons = null;
            _timeButtons = null;
            _graceButtons = null;
            _roomNameInput = null;
            _passwordInput = null;
            _createButton = null;
            _summaryLine = null;
            _status = null;
            _paceHint = null;
            _timeHint = null;
            _nameCounter = null;
            UiFactory.ClearContent(transform);
            LobbyChrome.PaintPage(transform);
            Build();
        }

        private async void CreateLobby()
        {
            if (_busy)
            {
                SetStatus(GameText.Get("ui.lobby.busy_create"), LobbyChrome.TextMuted);
                return;
            }

            if (NetworkManager.Instance == null || !NetworkManager.Instance.IsAuthenticated)
            {
                SetStatus(GameText.Get("ui.lobby.no_auth"), LobbyChrome.Error);
                return;
            }

            var roomName = _roomNameInput != null ? _roomNameInput.text?.Trim() : null;
            if (string.IsNullOrWhiteSpace(roomName))
            {
                SetStatus(GameText.Get("ui.lobby.room_name_required"), LobbyChrome.Error);
                return;
            }

            _busy = true;
            if (_createButton != null)
                _createButton.interactable = false;
            SetStatus(GameText.Get("ui.lobby.creating"), LobbyChrome.TextMuted);

            try
            {
                var password = _passwordInput != null ? _passwordInput.text : null;
                MatchState match;
                try
                {
                    match = await CreateLobbyRequest(password, roomName);
                }
                catch (NetworkException first) when (first.ErrorCode == ApiErrorCode.AlreadyInLobby)
                {
                    await TryLeaveStaleLobby();
                    match = await CreateLobbyRequest(password, roomName);
                }

                if (this == null || UIManager.Instance == null)
                    return;

                if (match == null || match.Id <= 0)
                {
                    SetStatus(GameText.Get("ui.lobby.server_empty"), LobbyChrome.Error);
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

                SetStatus(GameText.Get("ui.lobby.waiting_missing"), LobbyChrome.Error);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Yahtzee create lobby: " + exception.Message);
                SetStatus(GameText.FromException(exception), LobbyChrome.Error);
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
            PaintPlayers();
            RefreshSummary();
        }

        private void SelectMode(bool asyncMode)
        {
            _asyncMode = asyncMode;
            PaintModes();
            if (_timeBlock != null)
                _timeBlock.SetActive(!asyncMode);
            if (_graceBlock != null)
                _graceBlock.SetActive(asyncMode);
            if (_paceHint != null)
            {
                _paceHint.text = GameText.Get(asyncMode
                    ? "ui.lobby.hint_pace_async"
                    : "ui.lobby.hint_pace_live");
            }

            RefreshSummary();
        }

        private void SelectTurn(int seconds)
        {
            _turnSeconds = seconds;
            PaintTurns();
            RefreshSummary();
        }

        private void SelectGraceDays(int days)
        {
            _graceDays = days;
            PaintGrace();
            RefreshSummary();
        }

        private static string GraceDayLabel(int days)
        {
            return GameText.Get("ui.lobby.grace_day_" + days.ToString(CultureInfo.InvariantCulture));
        }

        private void RefreshSummary()
        {
            if (_summaryLine != null)
            {
                var pace = GameText.Get(_asyncMode ? "ui.lobby.mode_async" : "ui.lobby.mode_realtime");
                var time = _asyncMode
                    ? GameText.Format("ui.lobby.summary_days", _graceDays.ToString(CultureInfo.InvariantCulture))
                    : GameText.Format("ui.lobby.summary_seconds", _turnSeconds.ToString(CultureInfo.InvariantCulture));
                var access = string.IsNullOrWhiteSpace(_passwordInput != null ? _passwordInput.text : null)
                    ? GameText.Get("ui.lobby.summary_open")
                    : GameText.Get("ui.lobby.summary_locked");
                _summaryLine.text = GameText.Format(
                    "ui.lobby.summary_line",
                _players.ToString(CultureInfo.InvariantCulture),
                    pace,
                    time,
                    access);
            }

            if (_status != null && string.IsNullOrEmpty(_status.text))
                SetStatus(string.Empty, LobbyChrome.TextMuted);

            UpdateNameCounter();
        }

        private void SetStatus(string text, Color color)
        {
            if (_status == null)
                return;
            _status.color = color;
            _status.text = text ?? string.Empty;
        }

        private void UpdateNameCounter()
        {
            if (_nameCounter == null)
                return;
            var len = _roomNameInput != null ? _roomNameInput.text.Length : 0;
            _nameCounter.text = GameText.Format(
                "ui.lobby.room_name_counter",
                len.ToString(CultureInfo.InvariantCulture),
                RoomNameLimit.ToString(CultureInfo.InvariantCulture));
        }

        private void PaintPlayers()
        {
            if (_playerButtons == null)
                return;
            for (var i = 0; i < _playerButtons.Length; i++)
            {
                var count = i + 2;
                LobbyChrome.PaintChip(_playerButtons[i], count == _players, false);
            }
        }

        private void PaintModes()
        {
            if (_modeButtons == null || _modeButtons.Length < 2)
                return;
            LobbyChrome.PaintChip(_modeButtons[0], !_asyncMode, false);
            LobbyChrome.PaintChip(_modeButtons[1], _asyncMode, false);
            var liveLabel = _modeButtons[0].transform.Find("Face/Copy/Title")?.GetComponent<TextMeshProUGUI>();
            var asyncLabel = _modeButtons[1].transform.Find("Face/Copy/Title")?.GetComponent<TextMeshProUGUI>();
            if (liveLabel != null)
                liveLabel.color = !_asyncMode ? Color.white : LobbyChrome.TextDark;
            if (asyncLabel != null)
                asyncLabel.color = _asyncMode ? Color.white : LobbyChrome.TextDark;
        }

        private void PaintTurns()
        {
            if (_timeButtons == null)
                return;
            for (var i = 0; i < _timeButtons.Length; i++)
            {
                var value = TurnChoices[i];
                LobbyChrome.PaintChip(_timeButtons[i], value == _turnSeconds, false);
                var label = _timeButtons[i].transform.Find("Face/Copy/Title")?.GetComponent<TextMeshProUGUI>();
                if (label != null)
                    label.color = value == _turnSeconds ? Color.white : LobbyChrome.TextDark;
            }
        }

        private void PaintGrace()
        {
            if (_graceButtons == null)
                return;
            for (var i = 0; i < _graceButtons.Length; i++)
            {
                var value = GraceDayChoices[i];
                LobbyChrome.PaintChip(_graceButtons[i], value == _graceDays, false);
                var label = _graceButtons[i].transform.Find("Face/Copy/Title")?.GetComponent<TextMeshProUGUI>();
                if (label != null)
                    label.color = value == _graceDays ? Color.white : LobbyChrome.TextDark;
            }
        }

        private void Build()
        {
            var shell = new GameObject("CreateForm", typeof(RectTransform), typeof(VerticalLayoutGroup));
            shell.layer = gameObject.layer;
            shell.transform.SetParent(transform, false);
            UiFactory.Stretch(shell.GetComponent<RectTransform>());
            var shellLayout = shell.GetComponent<VerticalLayoutGroup>();
            shellLayout.padding = new RectOffset(
                Mathf.RoundToInt(UiFactory.FigmaPx(ModeHubFactory.PagePadX)),
                Mathf.RoundToInt(UiFactory.FigmaPx(ModeHubFactory.PagePadX)),
                Mathf.RoundToInt(UiFactory.FigmaPx(ModeHubFactory.PagePadTop)),
                Mathf.RoundToInt(UiFactory.FigmaPx(24f)));
            shellLayout.spacing = UiFactory.FigmaPx(16f);
            shellLayout.childAlignment = TextAnchor.UpperCenter;
            shellLayout.childControlWidth = true;
            shellLayout.childControlHeight = true;
            shellLayout.childForceExpandWidth = true;
            shellLayout.childForceExpandHeight = false;

            var title = UiFactory.CreateFigmaLabel(
                shell.transform, "Title", GameText.Get("ui.lobby.create_title"),
                ModeHubFactory.TitleSize, LobbyChrome.ExtraBold, LobbyChrome.Accent, TextAlignmentOptions.Center);
            ModeHubFactory.StyleMenuTitle(title, centered: true);
            var titleLe = title.gameObject.AddComponent<LayoutElement>();
            titleLe.preferredHeight = UiFactory.FigmaPx(ModeHubFactory.TitleLine);
            titleLe.minHeight = titleLe.preferredHeight;

            // Settings live in a normal VLG body — ScrollRect+Mask was eating the form (empty middle).
            // Scroll only the body; content height is forced after build so sections stay visible.
            var scrollGo = new GameObject("Scroll", typeof(RectTransform), typeof(ScrollRect), typeof(LayoutElement));
            scrollGo.layer = gameObject.layer;
            scrollGo.transform.SetParent(shell.transform, false);
            var scrollLe = scrollGo.GetComponent<LayoutElement>();
            scrollLe.flexibleHeight = 1f;
            scrollLe.preferredHeight = 0f;
            scrollLe.minHeight = UiFactory.FigmaPx(200f);
            scrollLe.layoutPriority = 1;
            var scroll = scrollGo.GetComponent<ScrollRect>();
            _formScroll = scroll;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;

            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            viewport.layer = gameObject.layer;
            viewport.transform.SetParent(scrollGo.transform, false);
            UiFactory.Stretch(viewport.GetComponent<RectTransform>());
            var viewportImg = viewport.GetComponent<Image>();
            viewportImg.sprite = UiFactory.SolidSprite;
            viewportImg.color = new Color(1f, 1f, 1f, 0.001f);
            viewportImg.raycastTarget = true;

            var content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup));
            content.layer = gameObject.layer;
            content.transform.SetParent(viewport.transform, false);
            var contentRt = content.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = new Vector2(0f, 0f);
            var contentLayout = content.GetComponent<VerticalLayoutGroup>();
            contentLayout.spacing = UiFactory.FigmaPx(24f);
            contentLayout.padding = new RectOffset(0, 0, 0, Mathf.RoundToInt(UiFactory.FigmaPx(8f)));
            contentLayout.childAlignment = TextAnchor.UpperCenter;
            contentLayout.childControlWidth = true;
            contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = true;
            contentLayout.childForceExpandHeight = false;
            scroll.viewport = viewport.GetComponent<RectTransform>();
            scroll.content = contentRt;

            BuildNameSection(content.transform);
            BuildPlayersSection(content.transform);
            BuildPaceSection(content.transform);
            BuildTimeSection(content.transform);
            BuildGraceSection(content.transform);
            BuildPasswordSection(content.transform);

            _status = UiFactory.CreateFigmaLabel(
                content.transform, "Status", string.Empty,
                12f, FontWeight.Bold, LobbyChrome.TextMuted, TextAlignmentOptions.Center);
            _status.enableWordWrapping = true;
            _status.gameObject.AddComponent<LayoutElement>().preferredHeight = UiFactory.FigmaPx(20f);

            BuildFooter(shell.transform);
            SelectMode(false);
            PaintPlayers();
            PaintTurns();
            PaintGrace();
            RefreshSummary();

            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(contentRt);
            var contentH = Mathf.Max(
                UiFactory.FigmaPx(400f),
                LayoutUtility.GetPreferredHeight(contentRt));
            contentRt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, contentH);
            scroll.verticalNormalizedPosition = 1f;
        }

        private void BuildNameSection(Transform parent)
        {
            var block = Section(parent, "Name");
            var header = new GameObject("Header", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            header.layer = gameObject.layer;
            header.transform.SetParent(block, false);
            header.GetComponent<LayoutElement>().preferredHeight = UiFactory.FigmaPx(20f);
            var h = header.GetComponent<HorizontalLayoutGroup>();
            h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = false;
            h.childForceExpandWidth = false;
            UiFactory.CreateFigmaLabel(
                header.transform, "Label", GameText.Get("ui.lobby.room_name"),
                14f, LobbyChrome.ExtraBold, LobbyChrome.TextMuted, TextAlignmentOptions.MidlineLeft);
            var spacer = new GameObject("Spacer", typeof(RectTransform), typeof(LayoutElement));
            spacer.transform.SetParent(header.transform, false);
            spacer.GetComponent<LayoutElement>().flexibleWidth = 1f;
            _nameCounter = UiFactory.CreateFigmaLabel(
                header.transform, "Counter", "0 / 40",
                11f, FontWeight.Bold, LobbyChrome.TextHint, TextAlignmentOptions.MidlineRight);

            _roomNameInput = LobbyChrome.CreateField(
                block, "RoomName", GameText.Get("ui.lobby.room_name_placeholder"), 56f, LobbyChrome.White);
            var nameFieldLe = _roomNameInput.GetComponent<LayoutElement>() ?? _roomNameInput.gameObject.AddComponent<LayoutElement>();
            nameFieldLe.preferredHeight = UiFactory.FigmaPx(56f);
            nameFieldLe.minHeight = nameFieldLe.preferredHeight;
            nameFieldLe.flexibleHeight = 0f;
            LobbyChrome.AddHardDepth(_roomNameInput.gameObject.transform, LobbyChrome.SoftDepth, 16f, 335, 56);
            _roomNameInput.characterLimit = RoomNameLimit;
            _roomNameInput.onValueChanged.AddListener(_ =>
            {
                UpdateNameCounter();
                RefreshSummary();
            });
            UpdateNameCounter();
        }

        private void BuildPlayersSection(Transform parent)
        {
            var block = Section(parent, "Players");
            Caption(block, GameText.Get("ui.lobby.player_count"));
            // Number only — drop Дуэль/Трио/Стол subtitles.
            var row = ChipRow(block, "PlayerRow", 48f);
            _playerButtons = new Button[3];
            for (var i = 0; i < 3; i++)
            {
                var count = i + 2;
                _playerButtons[i] = LobbyChrome.CreateLabeledChip(
                    row,
                    count.ToString(CultureInfo.InvariantCulture),
                    count.ToString(CultureInfo.InvariantCulture),
                    null,
                    48f,
                    count == _players,
                    () => SelectPlayers(count),
                    20f);
            }
        }

        private void BuildPaceSection(Transform parent)
        {
            var block = Section(parent, "Pace");
            Caption(block, GameText.Get("ui.lobby.play_mode"));
            var row = ChipRow(block, "PaceRow", 56f);
            _modeButtons = new Button[2];
            _modeButtons[0] = LobbyChrome.CreateLabeledChip(
                row, "realtime", GameText.Get("ui.lobby.mode_realtime"), null, 56f, true, () => SelectMode(false), 14f);
            _modeButtons[1] = LobbyChrome.CreateLabeledChip(
                row, "async", GameText.Get("ui.lobby.mode_async"), null, 56f, false, () => SelectMode(true), 14f);
            _paceHint = UiFactory.CreateFigmaLabel(
                block, "PaceHint", GameText.Get("ui.lobby.hint_pace_live"),
                11f, FontWeight.Medium, LobbyChrome.TextHint, TextAlignmentOptions.TopLeft);
            _paceHint.enableWordWrapping = true;
            _paceHint.overflowMode = TextOverflowModes.Overflow;
            _paceHint.gameObject.AddComponent<LayoutElement>().preferredHeight = UiFactory.FigmaPx(18f);
        }

        private void BuildTimeSection(Transform parent)
        {
            _timeBlock = Section(parent, "TurnSeconds").gameObject;
            Caption(_timeBlock.transform, GameText.Get("ui.lobby.turn_seconds"));
            var row = ChipRow(_timeBlock.transform, "TimeRow", 48f);
            row.GetComponent<HorizontalLayoutGroup>().spacing = UiFactory.FigmaPx(8f);
            _timeButtons = new Button[TurnChoices.Length];
            for (var i = 0; i < TurnChoices.Length; i++)
            {
                var seconds = TurnChoices[i];
                _timeButtons[i] = LobbyChrome.CreateLabeledChip(
                    row,
                    seconds.ToString(CultureInfo.InvariantCulture),
                    seconds.ToString(CultureInfo.InvariantCulture),
                    null,
                    48f,
                    seconds == _turnSeconds,
                    () => SelectTurn(seconds),
                    14f,
                    12f);
            }

            _timeHint = UiFactory.CreateFigmaLabel(
                _timeBlock.transform, "TimeHint", GameText.Get("ui.lobby.hint_turn_seconds"),
                11f, FontWeight.Medium, LobbyChrome.TextHint, TextAlignmentOptions.TopLeft);
            _timeHint.enableWordWrapping = true;
            _timeHint.overflowMode = TextOverflowModes.Overflow;
            _timeHint.gameObject.AddComponent<LayoutElement>().preferredHeight = UiFactory.FigmaPx(18f);
        }

        private void BuildGraceSection(Transform parent)
        {
            _graceBlock = Section(parent, "GraceDays").gameObject;
            Caption(_graceBlock.transform, GameText.Get("ui.lobby.turn_days"));
            var row = ChipRow(_graceBlock.transform, "GraceRow", 48f);
            _graceButtons = new Button[GraceDayChoices.Length];
            for (var i = 0; i < GraceDayChoices.Length; i++)
            {
                var days = GraceDayChoices[i];
                _graceButtons[i] = LobbyChrome.CreateLabeledChip(
                    row,
                    days.ToString(CultureInfo.InvariantCulture),
                    GraceDayLabel(days),
                    null,
                    48f,
                    days == _graceDays,
                    () => SelectGraceDays(days),
                    13f,
                    12f);
            }

            var hint = UiFactory.CreateFigmaLabel(
                _graceBlock.transform, "GraceHint", GameText.Get("ui.lobby.hint_turn_days"),
                11f, FontWeight.Medium, LobbyChrome.TextHint, TextAlignmentOptions.TopLeft);
            hint.enableWordWrapping = true;
            hint.overflowMode = TextOverflowModes.Overflow;
            var hintLe = hint.gameObject.AddComponent<LayoutElement>();
            hintLe.preferredHeight = UiFactory.FigmaPx(36f);
            hintLe.minHeight = UiFactory.FigmaPx(36f);
            hintLe.flexibleHeight = 0f;
            _graceBlock.SetActive(false);
        }

        private void BuildPasswordSection(Transform parent)
        {
            var block = Section(parent, "Password");
            Caption(block, GameText.Get("ui.lobby.password_caption"));
            var wrap = new GameObject("FieldWrap", typeof(RectTransform), typeof(LayoutElement));
            wrap.layer = gameObject.layer;
            wrap.transform.SetParent(block, false);
            wrap.GetComponent<LayoutElement>().preferredHeight = UiFactory.FigmaPx(56f);
            _passwordInput = LobbyChrome.CreateField(
                wrap.transform, "RoomPassword", GameText.Get("ui.common.optional"), 56f, LobbyChrome.White, 20f, 48f);
            LobbyChrome.AddHardDepth(_passwordInput.gameObject.transform, LobbyChrome.SoftDepth, 16f, 335, 56);
            UiFactory.Stretch(_passwordInput.GetComponent<RectTransform>());
            _passwordInput.contentType = TMP_InputField.ContentType.Password;
            _passwordInput.ForceLabelUpdate();
            _passwordInput.onValueChanged.AddListener(_ => RefreshSummary());

            var eyeBtn = new GameObject("Eye", typeof(RectTransform), typeof(Image), typeof(Button));
            eyeBtn.layer = gameObject.layer;
            eyeBtn.transform.SetParent(wrap.transform, false);
            var eyeRt = eyeBtn.GetComponent<RectTransform>();
            eyeRt.anchorMin = new Vector2(1f, 0.5f);
            eyeRt.anchorMax = new Vector2(1f, 0.5f);
            eyeRt.pivot = new Vector2(1f, 0.5f);
            eyeRt.sizeDelta = new Vector2(UiFactory.FigmaPx(44f), UiFactory.FigmaPx(44f));
            eyeRt.anchoredPosition = new Vector2(-UiFactory.FigmaPx(6f), 0f);
            eyeBtn.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.001f);
            _passwordEyeIcon = LobbyChrome.AddIcon(eyeBtn.transform, LobbyChrome.IconEyeSlash, 28f, 28f, LobbyChrome.TextHint);
            var eyeLe = _passwordEyeIcon.GetComponent<LayoutElement>();
            if (eyeLe != null)
                eyeLe.ignoreLayout = true;
            _passwordEyeIcon.rectTransform.anchoredPosition = Vector2.zero;
            eyeBtn.GetComponent<Button>().onClick.AddListener(TogglePasswordVisible);

            var hint = UiFactory.CreateFigmaLabel(
                block, "PasswordHint", GameText.Get("ui.lobby.hint_password_open"),
                11f, FontWeight.Medium, LobbyChrome.TextHint, TextAlignmentOptions.TopLeft);
            hint.enableWordWrapping = true;
            hint.overflowMode = TextOverflowModes.Overflow;
            var hintLe = hint.gameObject.AddComponent<LayoutElement>();
            hintLe.preferredHeight = UiFactory.FigmaPx(32f);
            hintLe.minHeight = UiFactory.FigmaPx(32f);
            hintLe.flexibleHeight = 0f;
        }

        private void BuildFooter(Transform parent)
        {
            var footer = new GameObject("Footer", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            footer.layer = gameObject.layer;
            footer.transform.SetParent(parent, false);
            var footerLe = footer.GetComponent<LayoutElement>();
            // Size from children only — a fixed preferredHeight was crushing the settings ScrollRect.
            footerLe.flexibleHeight = 0f;
            footerLe.preferredHeight = -1f;
            footerLe.minHeight = -1f;
            footerLe.layoutPriority = 10;
            var footerLayout = footer.GetComponent<VerticalLayoutGroup>();
            footerLayout.spacing = UiFactory.FigmaPx(16f);
            footerLayout.childControlWidth = true;
            footerLayout.childControlHeight = true;
            footerLayout.childForceExpandWidth = true;
            footerLayout.childForceExpandHeight = false;
            footerLayout.childAlignment = TextAnchor.UpperCenter;

            var summary = new GameObject("Summary", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            summary.layer = gameObject.layer;
            summary.transform.SetParent(footer.transform, false);
            var summaryLe = summary.GetComponent<LayoutElement>();
            // Figma 103:183 — compact cream strip (~68 with p-16), never a tall panel.
            var summaryHpx = UiFactory.FigmaPx(68f);
            summaryLe.preferredHeight = summaryHpx;
            summaryLe.minHeight = summaryHpx;
            summaryLe.flexibleHeight = 0f;
            var summaryImg = summary.GetComponent<Image>();
            summaryImg.sprite = UiFactory.SolidSprite;
            summaryImg.color = LobbyChrome.FieldBg;
            LobbyChrome.ApplyRounded(summary, 16f, 335, 68);
            var summaryH = summary.GetComponent<HorizontalLayoutGroup>();
            summaryH.padding = new RectOffset(
                Mathf.RoundToInt(UiFactory.FigmaPx(16f)),
                Mathf.RoundToInt(UiFactory.FigmaPx(16f)),
                Mathf.RoundToInt(UiFactory.FigmaPx(16f)),
                Mathf.RoundToInt(UiFactory.FigmaPx(16f)));
            summaryH.spacing = UiFactory.FigmaPx(12f);
            summaryH.childAlignment = TextAnchor.MiddleLeft;
            // childControlWidth must be true so Copy.flexibleWidth actually receives space
            // (otherwise TMP width≈0 → preferredHeight explodes → “half screen” + ellipsis).
            summaryH.childControlWidth = true;
            summaryH.childControlHeight = true;
            summaryH.childForceExpandWidth = false;
            summaryH.childForceExpandHeight = false;

            var badgeSize = UiFactory.FigmaPx(40f);
            var badge = new GameObject("InfoBadge", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            badge.layer = gameObject.layer;
            badge.transform.SetParent(summary.transform, false);
            var badgeLe = badge.GetComponent<LayoutElement>();
            badgeLe.preferredWidth = badgeSize;
            badgeLe.preferredHeight = badgeSize;
            badgeLe.minWidth = badgeSize;
            badgeLe.minHeight = badgeSize;
            badgeLe.flexibleWidth = 0f;
            badgeLe.flexibleHeight = 0f;
            badge.GetComponent<Image>().sprite = UiFactory.SolidSprite;
            badge.GetComponent<Image>().color = LobbyChrome.White;
            LobbyChrome.ApplyRounded(badge, 12f, 40, 40);
            var infoGlyph = LobbyChrome.AddIcon(badge.transform, LobbyChrome.IconInfo, 16f, 16f, LobbyChrome.AccentAlt);
            var infoLe = infoGlyph.GetComponent<LayoutElement>();
            if (infoLe != null)
                infoLe.ignoreLayout = true;
            infoGlyph.rectTransform.anchoredPosition = Vector2.zero;

            var copy = new GameObject("Copy", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            copy.layer = gameObject.layer;
            copy.transform.SetParent(summary.transform, false);
            var copyLe = copy.GetComponent<LayoutElement>();
            copyLe.flexibleWidth = 1f;
            copyLe.minWidth = UiFactory.FigmaPx(120f);
            copyLe.preferredHeight = UiFactory.FigmaPx(36f);
            copyLe.flexibleHeight = 0f;
            var copyLayout = copy.GetComponent<VerticalLayoutGroup>();
            copyLayout.spacing = 0f;
            copyLayout.childAlignment = TextAnchor.MiddleLeft;
            copyLayout.childControlWidth = true;
            copyLayout.childControlHeight = true;
            copyLayout.childForceExpandWidth = true;
            copyLayout.childForceExpandHeight = false;

            var title = UiFactory.CreateFigmaLabel(
                copy.transform, "Title", GameText.Get("ui.lobby.summary_title"),
                13f, FontWeight.Heavy, LobbyChrome.TextDark, TextAlignmentOptions.MidlineLeft, 0.0254f);
            title.enableWordWrapping = false;
            title.overflowMode = TextOverflowModes.Ellipsis;
            var titleLe = title.gameObject.AddComponent<LayoutElement>();
            titleLe.preferredHeight = UiFactory.FigmaPx(19.5f);
            titleLe.flexibleWidth = 1f;

            _summaryLine = UiFactory.CreateFigmaLabel(
                copy.transform, "Line", string.Empty,
                11f, FontWeight.Bold, LobbyChrome.TextMuted, TextAlignmentOptions.MidlineLeft, 0.0322f);
            _summaryLine.enableWordWrapping = false;
            _summaryLine.overflowMode = TextOverflowModes.Ellipsis;
            var lineLe = _summaryLine.gameObject.AddComponent<LayoutElement>();
            lineLe.preferredHeight = UiFactory.FigmaPx(16.5f);
            lineLe.flexibleWidth = 1f;

            var actions = new GameObject("Actions", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            actions.layer = gameObject.layer;
            actions.transform.SetParent(footer.transform, false);
            var actionsLe = actions.GetComponent<LayoutElement>();
            var actionsH = UiFactory.FigmaPx(140f); // 64 + 12 + 64
            actionsLe.preferredHeight = actionsH;
            actionsLe.minHeight = actionsH;
            actionsLe.flexibleHeight = 0f;
            var actionsLayout = actions.GetComponent<VerticalLayoutGroup>();
            actionsLayout.spacing = UiFactory.FigmaPx(12f);
            actionsLayout.childControlWidth = true;
            actionsLayout.childControlHeight = true;
            actionsLayout.childForceExpandWidth = true;
            actionsLayout.childForceExpandHeight = false;

            // Figma 103:196 — full-width Primary; icon+caption centered as a group (px≈74).
            _createButton = LobbyChrome.CreateShadowButton(
                actions.transform, "Create", LobbyChrome.ShadowKind.Primary, 64f, 16f, CreateLobby);
            LobbyChrome.EqualizeActionButton(_createButton);
            LobbyChrome.BuildIconCaption(
                _createButton,
                LobbyChrome.IconPlusWhite,
                18f,
                18f,
                Color.white,
                GameText.Get("ui.lobby.create_room_full"),
                18f,
                FontWeight.Heavy,
                Color.white,
                12f);

            LobbyChrome.CreateOutlineButton(
                actions.transform, "Back", GameText.Get("ui.lobby.back_to_list"), 64f, ModeHubFactory.BackRadius, ReturnToList);
        }

        private void TogglePasswordVisible()
        {
            _passwordVisible = !_passwordVisible;
            if (_passwordInput != null)
            {
                _passwordInput.contentType = _passwordVisible
                    ? TMP_InputField.ContentType.Standard
                    : TMP_InputField.ContentType.Password;
                _passwordInput.ForceLabelUpdate();
            }

            if (_passwordEyeIcon != null)
                _passwordEyeIcon.sprite = LobbyChrome.LoadIcon(
                    _passwordVisible ? LobbyChrome.IconEye : LobbyChrome.IconEyeSlash);
        }

        private static Transform Section(Transform parent, string name)
        {
            var block = new GameObject(
                name,
                typeof(RectTransform),
                typeof(VerticalLayoutGroup),
                typeof(ContentSizeFitter),
                typeof(LayoutElement));
            block.layer = parent.gameObject.layer;
            block.transform.SetParent(parent, false);
            var layout = block.GetComponent<VerticalLayoutGroup>();
            layout.spacing = UiFactory.FigmaPx(8f);
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = block.GetComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var le = block.GetComponent<LayoutElement>();
            le.flexibleWidth = 1f;
            le.flexibleHeight = 0f;
            le.minHeight = UiFactory.FigmaPx(48f);
            return block.transform;
        }

        private static void Caption(Transform parent, string text)
        {
            var label = UiFactory.CreateFigmaLabel(
                parent, "Caption", text, 14f, LobbyChrome.ExtraBold, LobbyChrome.TextMuted, TextAlignmentOptions.MidlineLeft);
            var le = label.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = UiFactory.FigmaPx(20f);
            le.minHeight = UiFactory.FigmaPx(20f);
            le.flexibleHeight = 0f;
        }

        private static Transform ChipRow(Transform parent, string name, float heightFigma)
        {
            var row = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            row.layer = parent.gameObject.layer;
            row.transform.SetParent(parent, false);
            var h = UiFactory.FigmaPx(heightFigma);
            var le = row.GetComponent<LayoutElement>();
            le.preferredHeight = h;
            le.minHeight = h;
            le.flexibleHeight = 0f;
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = UiFactory.FigmaPx(12f);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            return row.transform;
        }
    }
}
