using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Yahtzee.Localization;
using Yahtzee.Network;

namespace Yahtzee.UI
{
    public sealed class LeaderboardScreen : UIScreen
    {
        public override ScreenType Type => ScreenType.Leaderboard;

        private const int MaxRows = 100;

        [SerializeField] private Button tabMmrButton;
        [SerializeField] private Button tabTournamentButton;
        [SerializeField] private Transform entriesContainer;
        [SerializeField] private GameObject entryRowPrefab;
        [SerializeField] private TextMeshProUGUI dailyMatchesLimitText;
        [SerializeField] private Button backToMenuButton;
        [SerializeField] private GameObject myStatsPanel;
        [SerializeField] private TextMeshProUGUI myRankText;
        [SerializeField] private TextMeshProUGUI myNicknameText;
        [SerializeField] private TextMeshProUGUI myValueText;
        [SerializeField] private TextMeshProUGUI myPlaceCaption;

        private readonly List<GameObject> _rowPool = new List<GameObject>();
        private TextMeshProUGUI _statusLabel;
        private TextMeshProUGUI _tabMmrLabel;
        private TextMeshProUGUI _tabTournamentLabel;
        private int _usedRows;
        private int _requestId;
        private bool _showingMmr = true;
        private bool _built;

        public override void Show()
        {
            base.Show();
            if (NeedsLocaleRefresh)
                _built = false;
            EnsureInterface();
            _showingMmr = true;
            ApplyTabColors();
            _ = FetchAndRenderLeaderboard(true);
        }

        /// <summary>Build leaderboard chrome while in Online hub — no API fetch.</summary>
        public void Prewarm()
        {
            if (_built && entriesContainer != null && myStatsPanel != null)
                return;

            EnsureInterface();
        }

        public override void Hide(bool sanitizeRegistry = true)
        {
            _requestId++;
            base.Hide(sanitizeRegistry);
        }

        private void OnEnable()
        {
            Wire();
        }

        private void OnDisable()
        {
            Unwire();
        }

        private void EnsureInterface()
        {
            var rect = (RectTransform)transform;
            LeaderboardChrome.PaintPage(transform);
            if (_built && entriesContainer != null && myStatsPanel != null && rect.rect.width >= 200f)
            {
                // Prewarm can keep an old SelfCard whose atlas clamped TL≈TR — heal on show.
                LeaderboardChrome.RefreshSelfCardCorners(myStatsPanel);
                return;
            }

            BuildInterface();
            LeaderboardChrome.PaintPage(transform);
        }

        private void BuildInterface()
        {
            for (var i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i);
                if (child == null || child.name != "LeaderboardRoot")
                    continue;
                if (Application.isPlaying)
                    Destroy(child.gameObject);
                else
                    DestroyImmediate(child.gameObject);
            }

            _rowPool.Clear();
            _usedRows = 0;

            var root = new GameObject(
                "LeaderboardRoot",
                typeof(RectTransform),
                typeof(VerticalLayoutGroup));
            root.layer = gameObject.layer;
            root.transform.SetParent(transform, false);
            UiFactory.Stretch(root.GetComponent<RectTransform>());
            var rootLayout = root.GetComponent<VerticalLayoutGroup>();
            rootLayout.padding = new RectOffset(
                Mathf.RoundToInt(UiFactory.FigmaPx(ModeHubFactory.PagePadX)),
                Mathf.RoundToInt(UiFactory.FigmaPx(ModeHubFactory.PagePadX)),
                Mathf.RoundToInt(UiFactory.FigmaPx(ModeHubFactory.PagePadTop)),
                Mathf.RoundToInt(UiFactory.FigmaPx(24f)));
            rootLayout.spacing = UiFactory.FigmaPx(24f);
            rootLayout.childAlignment = TextAnchor.UpperCenter;
            rootLayout.childControlWidth = true;
            rootLayout.childControlHeight = true;
            rootLayout.childForceExpandWidth = true;
            rootLayout.childForceExpandHeight = false;

            var title = UiFactory.CreateFigmaLabel(
                root.transform,
                "Title",
                GameText.Get("ui.mode_hub.leaders"),
                ModeHubFactory.TitleSize,
                LobbyChrome.ExtraBold,
                LeaderboardChrome.Title,
                TextAlignmentOptions.Center);
            ModeHubFactory.StyleMenuTitle(title, centered: true);
            var titleLe = title.gameObject.AddComponent<LayoutElement>();
            titleLe.preferredHeight = UiFactory.FigmaPx(ModeHubFactory.TitleLine);
            titleLe.minHeight = titleLe.preferredHeight;
            titleLe.flexibleWidth = 1f;

            var tabs = new GameObject("Tabs", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            tabs.layer = gameObject.layer;
            tabs.transform.SetParent(root.transform, false);
            var tabsLe = tabs.GetComponent<LayoutElement>();
            // Reserve SoftDepth under the face; do not stretch faces taller than TabHeight.
            tabsLe.preferredHeight = UiFactory.FigmaPx(LeaderboardChrome.TabHeight + LobbyChrome.DepthPx);
            tabsLe.minHeight = tabsLe.preferredHeight;
            tabsLe.flexibleWidth = 1f;
            var tabsLayout = tabs.GetComponent<HorizontalLayoutGroup>();
            tabsLayout.padding = new RectOffset(0, 0, 0, Mathf.RoundToInt(UiFactory.FigmaPx(LobbyChrome.DepthPx)));
            tabsLayout.spacing = UiFactory.FigmaPx(16f);
            tabsLayout.childAlignment = TextAnchor.UpperCenter;
            tabsLayout.childControlWidth = true;
            tabsLayout.childControlHeight = true;
            tabsLayout.childForceExpandWidth = true;
            tabsLayout.childForceExpandHeight = false;

            tabMmrButton = LobbyChrome.CreateShadowButton(
                tabs.transform,
                "TabMmr",
                LobbyChrome.ShadowKind.Primary,
                LeaderboardChrome.TabHeight,
                LeaderboardChrome.TabRadius,
                ShowMmrTab);
            LockTabHeight(tabMmrButton);
            LobbyChrome.SetButtonCaption(
                tabMmrButton,
                GameText.Get("ui.menu.rating"),
                18f,
                FontWeight.Bold,
                Color.white);
            _tabMmrLabel = EnsureTabLabel(tabMmrButton);

            tabTournamentButton = LobbyChrome.CreateShadowButton(
                tabs.transform,
                "TabTournament",
                LobbyChrome.ShadowKind.Neutral,
                LeaderboardChrome.TabHeight,
                LeaderboardChrome.TabRadius,
                ShowTournamentTab);
            LockTabHeight(tabTournamentButton);
            LobbyChrome.SetButtonCaption(
                tabTournamentButton,
                GameText.Get("ui.mode_hub.tournament_title"),
                18f,
                FontWeight.Bold,
                LobbyChrome.TextDark);
            _tabTournamentLabel = EnsureTabLabel(tabTournamentButton);

            dailyMatchesLimitText = UiFactory.CreateFigmaLabel(
                root.transform,
                "DailyLimit",
                string.Empty,
                12f,
                FontWeight.Medium,
                LobbyChrome.TextHint,
                TextAlignmentOptions.Center);
            var dailyLe = dailyMatchesLimitText.gameObject.AddComponent<LayoutElement>();
            dailyLe.preferredHeight = UiFactory.FigmaPx(18f);
            dailyMatchesLimitText.gameObject.SetActive(false);

            var listCard = new GameObject(
                "ListCard",
                typeof(RectTransform),
                typeof(Image),
                typeof(LayoutElement),
                typeof(Shadow));
            listCard.layer = gameObject.layer;
            listCard.transform.SetParent(root.transform, false);
            var listLe = listCard.GetComponent<LayoutElement>();
            listLe.flexibleHeight = 1f;
            listLe.minHeight = UiFactory.FigmaPx(220f);
            listLe.flexibleWidth = 1f;
            var listImg = listCard.GetComponent<Image>();
            listImg.sprite = UiFactory.SolidSprite;
            listImg.color = Color.white;
            listImg.raycastTarget = true;
            LobbyChrome.ApplyRounded(listCard, LeaderboardChrome.ListRadius, 335, 420);
            var listShadow = listCard.GetComponent<Shadow>();
            listShadow.effectColor = LeaderboardChrome.ListCardShadow;
            listShadow.effectDistance = new Vector2(0f, -UiFactory.FigmaPx(8f));
            listShadow.useGraphicAlpha = true;

            var scroll = CreateScroll(listCard.transform, out var content);
            UiFactory.Stretch(scroll);
            entriesContainer = content;
            var contentLayout = content.gameObject.GetComponent<VerticalLayoutGroup>()
                ?? content.gameObject.AddComponent<VerticalLayoutGroup>();
            contentLayout.spacing = 0f;
            contentLayout.padding = new RectOffset(0, 0, 0, 0);
            contentLayout.childAlignment = TextAnchor.UpperCenter;
            contentLayout.childControlWidth = true;
            contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = true;
            contentLayout.childForceExpandHeight = false;
            var fitter = content.gameObject.GetComponent<ContentSizeFitter>()
                ?? content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            entryRowPrefab = LeaderboardChrome.CreateEntryRow(transform);
            entryRowPrefab.name = "EntryRowTemplate";
            entryRowPrefab.SetActive(false);

            _statusLabel = UiFactory.CreateFigmaLabel(
                listCard.transform,
                "Status",
                GameText.Get("ui.common.loading"),
                16f,
                FontWeight.Bold,
                LobbyChrome.TextMuted,
                TextAlignmentOptions.Center);
            var statusRt = _statusLabel.rectTransform;
            statusRt.anchorMin = new Vector2(0.1f, 0.4f);
            statusRt.anchorMax = new Vector2(0.9f, 0.6f);
            statusRt.offsetMin = Vector2.zero;
            statusRt.offsetMax = Vector2.zero;
            _statusLabel.raycastTarget = false;

            myStatsPanel = LeaderboardChrome.CreateSelfCard(root.transform);
            myPlaceCaption = LeaderboardChrome.FindLabel(myStatsPanel.transform, "myPlaceCaption");
            if (myPlaceCaption != null)
                myPlaceCaption.text = GameText.Get("ui.leaderboard.your_place");
            myRankText = LeaderboardChrome.FindLabel(myStatsPanel.transform, "myRankText");
            myNicknameText = LeaderboardChrome.FindLabel(myStatsPanel.transform, "myNicknameText");
            myValueText = LeaderboardChrome.FindLabel(myStatsPanel.transform, "myValueText");

            backToMenuButton = LobbyChrome.CreateOutlineButton(
                root.transform,
                "Back",
                GameText.Get("ui.common.back"),
                64f,
                12f,
                BackToMenu);
            ModeCardChrome.ApplyBackOutline(backToMenuButton, LeaderboardChrome.PageBg);

            _built = true;
            MarkBuiltLocale();
            Wire();
            ApplyTabColors();
        }

        private async Task FetchAndRenderLeaderboard(bool isMmr)
        {
            var request = ++_requestId;
            _showingMmr = isMmr;
            ApplyTabColors();
            ReleaseRows();
            SetStatus(GameText.Get("ui.common.loading"));
            if (dailyMatchesLimitText != null)
                dailyMatchesLimitText.gameObject.SetActive(!isMmr);

            if (NetworkManager.Instance == null)
            {
                if (request == _requestId)
                    SetStatus(GameText.Get("ui.leaderboard.no_server"));
                return;
            }

            try
            {
                LeaderboardResponseDto board = isMmr
                    ? LeaderboardResponseDto.FromMmr(await NetworkManager.Instance.GetMmrLeaderboard())
                    : LeaderboardResponseDto.FromTournament(await NetworkManager.Instance.GetTournamentLeaderboard());

                if (request != _requestId || this == null)
                    return;

                Render(board, isMmr);
            }
            catch (Exception exception)
            {
                if (request != _requestId || this == null)
                    return;

                Debug.LogWarning("Yahtzee leaderboard: " + exception.Message);
                SetStatus(GameText.FromException(exception));
                PaintSelf(null, isMmr);
            }
        }

        private void Render(LeaderboardResponseDto board, bool isMmr)
        {
            var entries = board != null ? board.Entries : null;
            var count = entries != null ? entries.Length : 0;
            if (count > MaxRows)
                count = MaxRows;

            for (var index = 0; index < count; index++)
                FillRow(RentRow(), entries[index], isMmr, index == count - 1);

            if (entriesContainer is RectTransform content)
                LayoutRebuilder.ForceRebuildLayoutImmediate(content);

            SetStatus(count == 0 ? GameText.Get("ui.leaderboard.no_players") : null);
            PaintSelf(board != null ? board.Meta : null, isMmr);
            PaintDailyLimit(board != null ? board.Meta : null, isMmr);
        }

        private void PaintSelf(LeaderboardSelfMetaDto meta, bool isMmr)
        {
            if (myStatsPanel != null)
                myStatsPanel.SetActive(true);

            if (myPlaceCaption != null)
                myPlaceCaption.text = GameText.Get("ui.leaderboard.your_place");
            if (myRankText != null)
                myRankText.text = meta == null || meta.MyRank <= 0
                    ? "—"
                    : meta.MyRank.ToString(CultureInfo.InvariantCulture);
            if (myNicknameText != null)
                myNicknameText.text = SelfNickname(meta != null ? meta.Nickname : null);
            if (myValueText != null)
                myValueText.text = meta == null
                    ? "—"
                    : (isMmr ? FormatRating(meta.MyRating) : FormatScore(meta.MyScore));
        }

        private void PaintDailyLimit(LeaderboardSelfMetaDto meta, bool isMmr)
        {
            if (dailyMatchesLimitText == null)
                return;

            dailyMatchesLimitText.gameObject.SetActive(!isMmr);
            if (isMmr || meta == null)
                return;

            var left = Mathf.Max(0, meta.DailyMatchesLeft);
            var total = Mathf.Max(left, left + Mathf.Max(0, meta.DailyMatchesPlayed));
            dailyMatchesLimitText.text = GameText.Format(
                "ui.leaderboard.daily_limit",
                left.ToString(CultureInfo.InvariantCulture),
                total.ToString(CultureInfo.InvariantCulture));
        }

        private void FillRow(GameObject row, LeaderboardEntryDto entry, bool isMmr, bool isLast)
        {
            if (row == null)
                return;

            var rankValue = entry != null ? entry.Rank : 0;
            var rank = LeaderboardChrome.FindLabel(row.transform, "rankText");
            var nickname = LeaderboardChrome.FindLabel(row.transform, "nicknameText");
            var value = LeaderboardChrome.FindLabel(row.transform, "valueText");
            var country = LeaderboardChrome.FindLabel(row.transform, "countryText");
            if (rank != null)
                rank.text = entry != null ? entry.Rank.ToString(CultureInfo.InvariantCulture) : "—";
            if (nickname != null)
                nickname.text = FormatNickname(entry != null ? entry.Nickname : null);
            if (value != null)
                value.text = entry == null
                    ? "—"
                    : (isMmr ? FormatRating(entry.Rating) : FormatScore(entry.Score));
            if (country != null)
                country.text = FormatCountry(entry != null ? entry.CountryCode : null);

            LeaderboardChrome.PaintEntryRow(row, rankValue, rankValue > 0 && rankValue <= 3);
            var divider = row.transform.Find("Divider");
            if (divider != null)
                divider.gameObject.SetActive(!isLast);
        }

        private GameObject RentRow()
        {
            GameObject row;
            if (_usedRows < _rowPool.Count)
            {
                row = _rowPool[_usedRows];
            }
            else
            {
                row = Instantiate(entryRowPrefab, entriesContainer);
                row.name = "EntryRow";
                _rowPool.Add(row);
            }

            _usedRows++;
            row.transform.SetParent(entriesContainer, false);
            row.transform.SetAsLastSibling();
            row.SetActive(true);
            return row;
        }

        private void ReleaseRows()
        {
            for (var index = 0; index < _rowPool.Count; index++)
            {
                if (_rowPool[index] != null)
                    _rowPool[index].SetActive(false);
            }

            _usedRows = 0;
        }

        private void ShowMmrTab()
        {
            _ = FetchAndRenderLeaderboard(true);
        }

        private void ShowTournamentTab()
        {
            _ = FetchAndRenderLeaderboard(false);
        }

        private void BackToMenu()
        {
            _requestId++;
            if (UIManager.Instance != null)
                UIManager.Instance.SwitchToScreen(ScreenType.OnlineMenu);
        }

        private void ApplyTabColors()
        {
            PaintTab(tabMmrButton, _tabMmrLabel, _showingMmr, GameText.Get("ui.menu.rating"));
            PaintTab(tabTournamentButton, _tabTournamentLabel, !_showingMmr, GameText.Get("ui.mode_hub.tournament_title"));
        }

        private static void PaintTab(Button button, TextMeshProUGUI label, bool active, string caption)
        {
            if (button == null)
                return;

            LobbyChrome.PaintChip(button, active, false);
            if (label != null)
            {
                label.text = caption ?? string.Empty;
                label.fontSize = UiFactory.FigmaPx(18f);
                label.fontWeight = FontWeight.Bold;
                label.color = active ? Color.white : LobbyChrome.TextDark;
            }
            else
            {
                LobbyChrome.SetButtonCaption(
                    button,
                    caption,
                    18f,
                    FontWeight.Bold,
                    active ? Color.white : LobbyChrome.TextDark);
            }
        }

        private void SetStatus(string message)
        {
            if (_statusLabel == null)
                return;

            var visible = !string.IsNullOrEmpty(message);
            _statusLabel.gameObject.SetActive(visible);
            if (visible)
                _statusLabel.text = message;
        }

        private void Wire()
        {
            Bind(tabMmrButton, ShowMmrTab);
            Bind(tabTournamentButton, ShowTournamentTab);
            Bind(backToMenuButton, BackToMenu);
        }

        private void Unwire()
        {
            if (tabMmrButton != null)
                tabMmrButton.onClick.RemoveListener(ShowMmrTab);
            if (tabTournamentButton != null)
                tabTournamentButton.onClick.RemoveListener(ShowTournamentTab);
            if (backToMenuButton != null)
                backToMenuButton.onClick.RemoveListener(BackToMenu);
        }

        private static void Bind(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button == null || action == null)
                return;

            button.onClick.RemoveListener(action);
            button.onClick.AddListener(action);
        }

        private static void LockTabHeight(Button button)
        {
            if (button == null)
                return;
            var h = UiFactory.FigmaPx(LeaderboardChrome.TabHeight);
            var le = button.GetComponent<LayoutElement>() ?? button.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = h;
            le.minHeight = h;
            le.flexibleHeight = 0f;
            le.flexibleWidth = 1f;
        }

        private static TextMeshProUGUI EnsureTabLabel(Button button)
        {
            if (button == null)
                return null;
            var label = button.transform.Find("Face/Label")?.GetComponent<TextMeshProUGUI>();
            if (label == null)
                return null;
            UiFactory.Stretch(label.rectTransform);
            label.enableWordWrapping = false;
            label.overflowMode = TextOverflowModes.Overflow;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            return label;
        }

        private static RectTransform CreateScroll(Transform parent, out RectTransform content)
        {
            var scrollObject = new GameObject("Scroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(RectMask2D));
            scrollObject.layer = parent.gameObject.layer;
            scrollObject.transform.SetParent(parent, false);
            var scrollImg = scrollObject.GetComponent<Image>();
            scrollImg.sprite = UiFactory.SolidSprite;
            scrollImg.color = new Color(1f, 1f, 1f, 0.01f);
            scrollImg.raycastTarget = true;
            var scroll = scrollObject.GetComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;

            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
            viewport.layer = parent.gameObject.layer;
            viewport.transform.SetParent(scrollObject.transform, false);
            UiFactory.Stretch(viewport.GetComponent<RectTransform>());
            viewport.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.02f);
            viewport.GetComponent<Mask>().showMaskGraphic = false;

            var contentObject = new GameObject("Content", typeof(RectTransform));
            contentObject.layer = parent.gameObject.layer;
            contentObject.transform.SetParent(viewport.transform, false);
            content = contentObject.GetComponent<RectTransform>();
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;
            content.sizeDelta = Vector2.zero;

            scroll.viewport = viewport.GetComponent<RectTransform>();
            scroll.content = content;
            return scrollObject.GetComponent<RectTransform>();
        }

        private static string FormatNickname(string nickname)
        {
            return string.IsNullOrWhiteSpace(nickname) ? GameText.Get("ui.gameplay.player_default") : nickname.Trim();
        }

        private static string SelfNickname(string nickname)
        {
            if (!string.IsNullOrWhiteSpace(nickname))
                return nickname.Trim();

            if (NetworkManager.Instance != null && NetworkManager.Instance.CurrentUser != null
                && !string.IsNullOrWhiteSpace(NetworkManager.Instance.CurrentUser.Nickname))
                return NetworkManager.Instance.CurrentUser.Nickname;

            return GameText.Get("ui.common.you");
        }

        private static string FormatCountry(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return "—";

            return "[" + code.Trim().ToUpperInvariant() + "]";
        }

        private static string FormatRating(int rating)
        {
            return rating.ToString(CultureInfo.InvariantCulture);
        }

        private static string FormatScore(float score)
        {
            var whole = Mathf.Round(score);
            if (Mathf.Abs(score - whole) < 0.05f)
                return whole.ToString("0", CultureInfo.InvariantCulture);

            return score.ToString("0.0", CultureInfo.InvariantCulture);
        }
    }
}
