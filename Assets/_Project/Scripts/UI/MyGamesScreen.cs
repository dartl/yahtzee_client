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
    /// <summary>
    /// Continues active async (by-turns) custom matches via GET /api/matches/mine.
    /// </summary>
    public sealed class MyGamesScreen : UIScreen
    {
        public override ScreenType Type => ScreenType.MyGames;

        private Text _status;
        private RectTransform _listContent;
        private bool _busy;
        private bool _built;

        public override void Show()
        {
            base.Show();
            var rect = (RectTransform)transform;
            UiFactory.EnsureScreenFillsCanvas(rect);
            UiFactory.ApplyOpaqueMenuBackground(rect);
            UiFactory.FitCanvas(GetComponentInParent<Canvas>());

            if (NeedsLocaleRefresh)
                _built = false;

            if (!_built)
            {
                Rebuild();
                _built = true;
            }

            UiMotion.PopIn(transform);
            _ = RefreshList();
        }

        public void Prewarm()
        {
            if (_built)
                return;

            UiFactory.ApplyOpaqueMenuBackground((RectTransform)transform);
            Rebuild();
            _built = true;
        }

        private void Rebuild()
        {
            UiFactory.ClearContent(transform);
            UiFactory.ApplyOpaqueMenuBackground((RectTransform)transform);
            Build();
        }

        private void Build()
        {
            var content = UiFactory.BeginScrollForm(transform, out var scroll);
            var scrollRect = scroll.transform as RectTransform;
            if (scrollRect != null)
                UiFactory.Stretch(scrollRect);
            var formLayout = content.GetComponent<VerticalLayoutGroup>();
            formLayout.padding = new RectOffset(
                Mathf.RoundToInt(UiFactory.FigmaPx(ModeHubFactory.PagePadX)),
                Mathf.RoundToInt(UiFactory.FigmaPx(ModeHubFactory.PagePadX)),
                Mathf.RoundToInt(UiFactory.FigmaPx(ModeHubFactory.PagePadTop)),
                Mathf.RoundToInt(UiFactory.FigmaPx(ModeHubFactory.PagePadBottom)));
            formLayout.childAlignment = TextAnchor.UpperCenter;
            ModeHubFactory.CreateCenteredMenuHeader(
                content,
                GameText.Get("ui.lobby.my_games"),
                GameText.Get("ui.lobby.create_subtitle"));

            _status = UiFactory.CreateLabel(content, "Status", string.Empty, 22, TextAnchor.MiddleCenter);
            _status.horizontalOverflow = HorizontalWrapMode.Wrap;
            _status.color = UIThemeConfig.TextMuted;
            UiFactory.SizeMenuRow(_status.rectTransform, 48f);

            var listHost = new GameObject("ListHost", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            listHost.layer = gameObject.layer;
            listHost.transform.SetParent(content, false);
            var hostLayout = listHost.GetComponent<VerticalLayoutGroup>();
            hostLayout.spacing = 10f;
            hostLayout.childControlWidth = true;
            hostLayout.childControlHeight = true;
            hostLayout.childForceExpandWidth = true;
            hostLayout.childForceExpandHeight = false;
            var hostElement = listHost.GetComponent<LayoutElement>();
            hostElement.minHeight = 280f;
            hostElement.flexibleHeight = 1f;
            _listContent = listHost.GetComponent<RectTransform>();

            var refresh = UiFactory.AddMenuAction(content, GameText.Get("ui.common.refresh"), false);
            refresh.onClick.AddListener(() => _ = RefreshList());

            var back = UiFactory.AddMenuAction(content, GameText.Get("ui.common.back"), false);
            back.onClick.AddListener(ReturnToOnline);

            UiFactory.FinalizeMenuForm(scroll);
            formLayout.childAlignment = TextAnchor.UpperCenter;
            var fitter = scroll.GetComponent<MenuFormFitter>();
            if (fitter != null)
                fitter.enabled = false;
            MarkBuiltLocale();
        }

        private async System.Threading.Tasks.Task RefreshList()
        {
            if (_busy)
                return;

            _busy = true;
            ScreenFeedback.SetInfo(_status, "ui.common.loading");
            ClearRows();

            try
            {
                if (NetworkManager.Instance == null || !NetworkManager.Instance.IsAuthenticated)
                {
                    ScreenFeedback.SetErrorKey(_status, "ui.lobby.no_auth");
                    return;
                }

                var response = await NetworkManager.Instance.GetMyMatches();
                if (this == null)
                    return;

                var matches = response != null ? response.Matches : null;
                if (matches == null || matches.Length == 0)
                {
                    ScreenFeedback.SetInfo(_status, "ui.lobby.my_games_empty");
                    return;
                }

                ScreenFeedback.SetInfo(_status, string.Empty);
                for (var index = 0; index < matches.Length; index++)
                    AddRow(matches[index]);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Yahtzee my games: " + exception.Message);
                ScreenFeedback.SetError(_status, exception);
            }
            finally
            {
                _busy = false;
            }
        }

        private void ClearRows()
        {
            if (_listContent == null)
                return;

            for (var index = _listContent.childCount - 1; index >= 0; index--)
                Destroy(_listContent.GetChild(index).gameObject);
        }

        private void AddRow(MyMatchItemDto item)
        {
            if (item == null || item.Match == null || _listContent == null)
                return;

            var match = item.Match;
            var row = new GameObject("Match" + match.Id, typeof(RectTransform), typeof(Image), typeof(LayoutElement), typeof(Button));
            row.layer = gameObject.layer;
            row.transform.SetParent(_listContent, false);
            row.GetComponent<Image>().color = UIThemeConfig.CardBg;
            var element = row.GetComponent<LayoutElement>();
            element.minHeight = 96f;
            element.preferredHeight = 96f;

            var title = OpponentLabel(match);
            var turn = item.IsMyTurn
                ? GameText.Get("ui.lobby.my_games_your_turn")
                : GameText.Get("ui.lobby.my_games_waiting");
            var deadline = FormatDeadline(item.TurnDeadlineAt);
            var body = string.IsNullOrEmpty(deadline) ? turn : turn + " · " + deadline;

            var nameLabel = UiFactory.CreateLabel(row.transform, "Title", title, 26, TextAnchor.MiddleLeft);
            UiFactory.Place(nameLabel.rectTransform, 0.05f, 0.48f, 0.72f, 0.9f);
            var meta = UiFactory.CreateLabel(row.transform, "Meta", body, 20, TextAnchor.MiddleLeft);
            meta.color = UIThemeConfig.TextMuted;
            UiFactory.Place(meta.rectTransform, 0.05f, 0.12f, 0.72f, 0.48f);

            var open = UiFactory.CreatePrimaryButton(row.transform, GameText.Get("ui.lobby.open_match"));
            UiFactory.Place(open.GetComponent<RectTransform>(), 0.74f, 0.2f, 0.96f, 0.8f);
            var matchId = match.Id;
            open.onClick.AddListener(() => _ = OpenMatch(matchId));
            row.GetComponent<Button>().onClick.AddListener(() => _ = OpenMatch(matchId));
        }

        private static string OpponentLabel(MatchState match)
        {
            if (match.Players == null || match.Players.Length == 0)
                return GameText.Get("ui.lobby.room_default");

            var me = NetworkManager.Instance != null && NetworkManager.Instance.CurrentUser != null
                ? NetworkManager.Instance.CurrentUser.Id
                : 0;
            for (var index = 0; index < match.Players.Length; index++)
            {
                var seat = match.Players[index];
                if (seat == null || !seat.UserId.HasValue || seat.UserId.Value == me)
                    continue;
                if (!string.IsNullOrWhiteSpace(seat.Nickname))
                    return seat.Nickname.Trim();
            }

            return GameText.Format("ui.lobby.host_lobby_named", match.Id.ToString(CultureInfo.InvariantCulture));
        }

        private static string FormatDeadline(string iso)
        {
            if (string.IsNullOrWhiteSpace(iso))
                return string.Empty;

            if (!DateTimeOffset.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var when))
                return string.Empty;

            return GameText.Format("ui.lobby.deadline_days", when.LocalDateTime.ToString("dd.MM HH:mm", CultureInfo.InvariantCulture));
        }

        private async System.Threading.Tasks.Task OpenMatch(int matchId)
        {
            if (_busy || matchId <= 0 || NetworkManager.Instance == null || UIManager.Instance == null)
                return;

            _busy = true;
            ScreenFeedback.SetInfo(_status, "ui.common.loading");
            try
            {
                var state = await NetworkManager.Instance.GetMatchState(matchId);
                if (this == null || state == null || state.Match == null)
                    return;

                NetworkManager.Instance.PinActiveMatch(state.Match, state);
                var gameplay = UIManager.Instance.GetScreen<GameplayScreen>();
                if (gameplay != null)
                    await gameplay.RestoreReconnectedMatch(MatchReconnectResponseDto.From(state), openSocket: false);

                UIManager.Instance.SwitchToScreen(ScreenType.Gameplay);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Yahtzee open my game: " + exception.Message);
                ScreenFeedback.SetError(_status, exception);
            }
            finally
            {
                _busy = false;
            }
        }

        private static void ReturnToOnline()
        {
            if (UIManager.Instance != null)
                UIManager.Instance.SwitchToScreen(ScreenType.OnlineMenu);
        }
    }
}
