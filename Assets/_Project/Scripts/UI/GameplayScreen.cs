using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Yahtzee.Audio;
using Yahtzee.Core;
using Yahtzee.Feedback;
using Yahtzee.Localization;
using Yahtzee.Models;
using Yahtzee.Network;

namespace Yahtzee.UI
{
    [Serializable]
    public class ScoreRowUI
    {
        public YahtzeeCategory category;
        public Button rowButton;
        public Image rowBackground;
        public Image valuePlate;
        public Image categoryIcon;
        public TextMeshProUGUI scoreValueText;
        public TextMeshProUGUI nameLabel;
        public int stripe;
        public bool settledVisual;
    }

    public sealed class GameplayScreen : UIScreen
    {
        public static GameplayScreen Instance { get; private set; }

        private static int RollsPerTurn => YahtzeeConfig.Current.RollsPerTurn;

        private static Color CommittedScoreColor => UIThemeConfig.ScoreCommitted;
        private static Color HintScoreColor => UIThemeConfig.ScoreHint;
        private static Color SheetBodyColor => UIThemeConfig.PanelBgSolid; // #F4F2EE
        private static Color StripTrayColor => UIThemeConfig.PanelBg;
        private static Color RowStripeA => UIThemeConfig.RowA;             // #FBF9F7
        private static Color RowStripeB => UIThemeConfig.RowB;
        private static Color RowCommittedColor => UIThemeConfig.RowCommitted; // #C9CCF6
        private static Color RowSelectedColor => UIThemeConfig.RowSelected;   // #FDEBD9
        private static Color RowTutorialColor => UIThemeConfig.RowHint;
        private static Color StatChipColor => UIThemeConfig.CardBg;
        private static Color ScoreIdleColor => new Color(0.612f, 0.639f, 0.686f, 1f); // #9CA3AF
        private static readonly Color RollDisabledFace = new Color(0.612f, 0.639f, 0.686f, 1f); // #9CA3AF
        private static readonly Color RollDisabledDepth = new Color(0.420f, 0.447f, 0.502f, 1f); // #6B7280
        private static readonly Color RollDisabledLabel = new Color(1f, 1f, 1f, 0.88f);
        private static readonly Color RollDisabledIcon = new Color(1f, 1f, 1f, 0.65f);

        public override ScreenType Type => ScreenType.Gameplay;

        [SerializeField] private Button rollDiceButton;
        [SerializeField] private TextMeshProUGUI rollsLeftText;
        [SerializeField] private TextMeshProUGUI upperScoreText;
        [SerializeField] private TextMeshProUGUI upperBonusText;
        [SerializeField] private TextMeshProUGUI totalScoreText;
        [SerializeField] private List<ScoreRowUI> scoreRows = new List<ScoreRowUI>();
        [SerializeField] private DicePhysicsController dicePhysics;

        private readonly Scorecard _scorecard = new Scorecard();
        private readonly Scorecard _botScorecard = new Scorecard();
        private readonly AIOpponent _opponent = new AIOpponent();
        private Scorecard _shownSheet;
        private int[] _dice = Array.Empty<int>();
        private int[] _settledValues = Array.Empty<int>();
        private bool _animateNextDice;
        private Task _settling = Task.CompletedTask;
        private int _settleId;
        private int _holdTicket;
        private bool _diceFlying;
        private bool _applyingRemoteHold;
        private bool[] _remoteHold;
        private int _rollsLeft;
        private bool _rowsBound;
        private bool _online;
        private bool _ourTurn = true;
        private bool _botTurn;
        private bool _busy;
        private bool _hasSelection;
        private YahtzeeCategory _selectedCategory;
        private Button _commitButton;
        private RectTransform _commitRect;
        private TextMeshProUGUI _commitLabel;
        private int _seenMatchId;
        private RectTransform _sheetRect;
        private Image _sheetImage;
        private RectTransform _rollRect;
        private TextMeshProUGUI _opponentTurnLabel;
        private static bool _pendingBotChoice;
        private bool _tutorial;
        private int _tutorialStep;
        private int _tutorialRollIndex;
        private GameObject _tutorialBanner;
        private TextMeshProUGUI _tutorialTitle;
        private TextMeshProUGUI _tutorialSection;
        private TextMeshProUGUI _tutorialBody;
        private GameObject _difficultyRoot;
        private Button _closeToMenuButton;
        private Image _homeIcon;
        private TextMeshProUGUI _rollCaptionTmp;
        private TextMeshProUGUI _rollsBadgeTmp;
        private GameObject _resignRoot;
        private bool _resigning;
        private RectTransform _scoreStripRect;
        private Image _scoreStripTray;
        private PlayerScoreStrip _scoreStrip;
        private RectTransform _appRect;
        private RectTransform _footerRect;
        private RectTransform _boardSpacerRect;
        private RectTransform _pageFillTop;
        private RectTransform _pageFillBottom;
        private RectTransform _pageFillLeft;
        private RectTransform _pageFillRight;
        private RectTransform _pageFillFade;
        private static Sprite _pageFadeSprite;
        private TextMeshProUGUI _upperBonusLabel;
        private TextMeshProUGUI _upperBonusReward;
        private RectTransform _upperBonusFill;
        private static Sprite _pageFadeLeftSprite;
        private static Sprite _pageFadeRightSprite;
        private static Sprite _pageFadeUpSprite;
        private float _playLeft = 0.035f;
        private float _playRight = 0.965f;
        private TrayUIBinder _trayBinder;
        private readonly TrackedSeat[] _tracked = new TrackedSeat[PlayerScoreStrip.Capacity];
        private int _trackedCount;
        private int? _currentTurnUserId;
        private bool _layoutLandscape;
        private bool _pilotVisualV2;
        private bool _pilotVisualV3;
        private bool _figmaGameV1;
        private bool _layoutGuard;
        private bool _layoutQueued;
        private bool _zonesQueued;
        private readonly Scorecard _blankSheet = new Scorecard();
        private TableMode _tableMode = TableMode.Bot;
        private int _playEpoch;
        private int _seenPassSession = -1;
        private int _seenLanSession = -1;
        private int _seenBluetoothSession = -1;
        private bool _handoffReturnsToMenu;
        private GameObject _handoffRoot;
        private TurnHandoffModal _handoffModal;
        private GameObject _decisionRoot;
        private TextMeshProUGUI _decisionLabel;
        private GameObject _absenceRoot;
        private TextMeshProUGUI _absenceLabel;
        private int _clockGeneration;
        private int _clockShown = -1;
        private bool _localClockFallbackArmed;
        private bool _expireSent;
        private bool _turnWarningSent;
#if UNITY_EDITOR
        /// <summary>Offline-vs-bot header demo: independent of server turn clock / expire.</summary>
#endif
        private int _graceGeneration;
        private bool _waitingDisconnect;
        private string _matchType;
        private bool _isAsync;
        private string _asyncDeadlineText;
        private static AudioClip _turnChime;

        private enum TableMode
        {
            Bot,
            PassAndPlay,
            LocalNetwork,
            Bluetooth
        }

        private void Awake()
        {
            Instance = this;
            _rollsLeft = RollsPerTurn;
            AllowCrossPlatformOrientation();

            var rect = (RectTransform)transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;

            // Keep Screen_Gameplay Image disabled so the world-space tray shows through BoardSpacer.
            // Page fill bands (not this root Image) paint Figma #FFFFFF behind chips/scorecard.
            var rootImage = GetComponent<Image>();
            if (rootImage != null)
            {
                rootImage.enabled = false;
                rootImage.raycastTarget = false;
            }

            ApplyGameplayClearColor();
            NeonVisualBootstrap.Ensure();

            // Set Pilot canvas reference before building so caption sizes resolve correctly.
            FitGameplayCanvas(GetComponentInParent<Canvas>());
            EnsureDicePhysics();
            BuildOrBindPilotApp();
            EnsureOpponentTurnLabel();
            EnsureHandoffOverlay();
            EnsureSessionButtons();
            ApplyPlatformLayout();
            MarkBuiltLocale();
        }

        /// <summary>
        /// Prefab rebuilds of Screen_Gameplay can clear the Inspector reference.
        /// Rebind from the scene so rolls keep working.
        /// </summary>
        private void EnsureDicePhysics()
        {
            if (dicePhysics != null)
                return;

            dicePhysics = FindFirstObjectByType<DicePhysicsController>();
            if (dicePhysics == null)
                Debug.LogError("GameplayScreen: DicePhysicsController not found in the scene.");
        }

        /// <summary>
        /// UX Pilot App tree: Header → Scorecard → BoardSpacer → Footer.
        /// All labels TMP, interactive nodes are Buttons with clear names.
        /// </summary>
        private void BuildOrBindPilotApp()
        {
            var app = transform.Find("App") as RectTransform;
            // Rebuild if missing tree OR leftover oversized layout from old PilotPx×(1080/375) bake.
            var existingFooterLe = app != null
                ? app.Find("Footer")?.GetComponent<LayoutElement>()
                : null;
            // Force rebuild when Figma Desktop «Yadzy - Game» tokens change.
            var needsRebuild = app == null
                               || rollDiceButton == null
                               || scoreRows == null
                               || scoreRows.Count < 13
                               || transform.Find("App/Header") == null
                               || transform.Find("App/Scorecard") == null
                               || transform.Find("App/Footer") == null
                               || (existingFooterLe != null &&
                                   (existingFooterLe.preferredHeight > 80f
                                    || existingFooterLe.preferredHeight < 58f))
                               || transform.Find("App/Footer/BtnHome/IconHome") == null
                               || !_pilotVisualV2
                               || !_pilotVisualV3
                               || !_figmaGameV1;

            if (!needsRebuild)
            {
                BindPilotAppRefs(app);
                StyleOpaqueHudPanels();
                StripScoreSheetExtras();
                RestyleScoreValueCells();
                EnsurePilotScoreRows();
                StyleRollButtonChrome();
                StripLegacyUiText(transform);
                WireGameplayButtons();
                _figmaGameV1 = true;
                return;
            }

            DestroyHudChild("App");
            DestroyHudChild("ScoreSheet");
            DestroyHudChild("ScoreStrip");
            DestroyHudChild("Перебросить");
            DestroyHudChild("Button");
            DestroyHudChild("OpponentTurn");
            if (rollDiceButton != null && rollDiceButton.transform.parent == transform)
            {
                UiFactory.DestroyUiObject(rollDiceButton.gameObject);
                rollDiceButton = null;
            }

            if (_closeToMenuButton != null && _closeToMenuButton.transform.parent == transform)
            {
                UiFactory.DestroyUiObject(_closeToMenuButton.gameObject);
                _closeToMenuButton = null;
                _homeIcon = null;
            }

            scoreRows = new List<ScoreRowUI>(13);
            _rowsBound = false;
            CategoryIcons.Clear();
            _categoryIconsWarmed = false;

            var appGo = new GameObject("App", typeof(RectTransform), typeof(VerticalLayoutGroup));
            appGo.layer = gameObject.layer;
            appGo.transform.SetParent(transform, false);
            _appRect = appGo.GetComponent<RectTransform>();
            StretchFull(_appRect);
            var appLayout = appGo.GetComponent<VerticalLayoutGroup>();
            // Gameplay side gutters stay tighter than main-menu (5% + 20): Figma page pad 12 only.
            // Figma Header→Scorecard gap is 8px on one #FFFFFF page. Keep that; do not
            // insert a taller spacer that reads as a bright white stripe above the sheet.
            appLayout.padding = new RectOffset(12, 12, 12, 12);
            appLayout.spacing = UiFactory.PilotPx(8f);
            appLayout.childAlignment = TextAnchor.UpperCenter;
            appLayout.childControlWidth = true;
            appLayout.childControlHeight = true;
            appLayout.childForceExpandWidth = true;
            appLayout.childForceExpandHeight = false;

            // Header chips (prefab when catalog is wired)
            var headerGo = UiFactory.CreateGameplayHeader(appGo.transform);
            if (headerGo == null)
            {
                headerGo = new GameObject("Header", typeof(RectTransform), typeof(Image), typeof(PlayerScoreStrip), typeof(LayoutElement));
                headerGo.layer = gameObject.layer;
                headerGo.transform.SetParent(appGo.transform, false);
            }

            _scoreStripRect = headerGo.GetComponent<RectTransform>();
            _scoreStripTray = headerGo.GetComponent<Image>() ?? headerGo.AddComponent<Image>();
            _scoreStripTray.sprite = UiFactory.SolidSprite;
            _scoreStripTray.color = new Color(1f, 1f, 1f, 0f);
            _scoreStripTray.raycastTarget = false;
            _scoreStrip = headerGo.GetComponent<PlayerScoreStrip>() ?? headerGo.AddComponent<PlayerScoreStrip>();
            var headerLe = headerGo.GetComponent<LayoutElement>() ?? headerGo.AddComponent<LayoutElement>();
            headerLe.minHeight = UiFactory.PilotPx(36f);
            headerLe.preferredHeight = UiFactory.PilotPx(36f);
            headerLe.flexibleHeight = 0f;

            // Scorecard shell (prefab when catalog is wired)
            var sheetGo = UiFactory.CreateScorecard(appGo.transform);
            if (sheetGo == null)
            {
                sheetGo = new GameObject("Scorecard", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(LayoutElement));
                sheetGo.layer = gameObject.layer;
                sheetGo.transform.SetParent(appGo.transform, false);
            }

            _sheetRect = sheetGo.GetComponent<RectTransform>();
            _sheetImage = sheetGo.GetComponent<Image>() ?? sheetGo.AddComponent<Image>();
            _sheetImage.sprite = UiFactory.PilotPanelSprite;
            _sheetImage.type = Image.Type.Sliced;
            _sheetImage.color = SheetBodyColor;
            _sheetImage.raycastTarget = true;
            ApplyScorecardBottomEdge(sheetGo);
            var sheetLayout = sheetGo.GetComponent<VerticalLayoutGroup>() ?? sheetGo.AddComponent<VerticalLayoutGroup>();
            sheetLayout.padding = new RectOffset(8, 8, 8, 8);
            sheetLayout.spacing = 6f;
            sheetLayout.childAlignment = TextAnchor.UpperCenter;
            sheetLayout.childControlWidth = true;
            sheetLayout.childControlHeight = true;
            sheetLayout.childForceExpandWidth = true;
            sheetLayout.childForceExpandHeight = false;
            var sheetLe = sheetGo.GetComponent<LayoutElement>() ?? sheetGo.AddComponent<LayoutElement>();
            sheetLe.flexibleWidth = 1f;
            sheetLe.flexibleHeight = 1f;
            // Flex within Figma 375×840 — keep mins low so Footer never leaves the screen.
            sheetLe.minHeight = UiFactory.PilotPx(200f);

            var existingGrid = sheetGo.transform.Find("ScoreGrid");
            var gridGo = existingGrid != null
                ? existingGrid.gameObject
                : new GameObject("ScoreGrid", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            gridGo.layer = gameObject.layer;
            if (existingGrid == null)
                gridGo.transform.SetParent(sheetGo.transform, false);
            var gridLayout = gridGo.GetComponent<HorizontalLayoutGroup>() ?? gridGo.AddComponent<HorizontalLayoutGroup>();
            gridLayout.spacing = 6f;
            gridLayout.childAlignment = TextAnchor.UpperCenter;
            gridLayout.childControlWidth = true;
            gridLayout.childControlHeight = true;
            gridLayout.childForceExpandWidth = true;
            gridLayout.childForceExpandHeight = true;
            var gridLe = gridGo.GetComponent<LayoutElement>() ?? gridGo.AddComponent<LayoutElement>();
            gridLe.flexibleWidth = 1f;
            gridLe.flexibleHeight = 6f;
            gridLe.minHeight = UiFactory.PilotPx(180f);

            var left = CreateColumn(gridGo.transform);
            left.name = "ColumnUpper";
            var right = CreateColumn(gridGo.transform);
            right.name = "ColumnLower";
            AddColumnRows(left, new[]
            {
                YahtzeeCategory.Ones,
                YahtzeeCategory.Twos,
                YahtzeeCategory.Threes,
                YahtzeeCategory.Fours,
                YahtzeeCategory.Fives,
                YahtzeeCategory.Sixes
            });
            AddColumnRows(right, new[]
            {
                YahtzeeCategory.ThreeOfAKind,
                YahtzeeCategory.FourOfAKind,
                YahtzeeCategory.FullHouse,
                YahtzeeCategory.SmallStraight,
                YahtzeeCategory.LargeStraight,
                YahtzeeCategory.Chance,
                YahtzeeCategory.Yahtzee
            });
            LockYahtzeeFooterRow();
            CreateUpperBonusBar(left);

            upperScoreText = null;
            upperBonusText = null;
            totalScoreText = null;

            _commitButton = UiFactory.CreateCommitButton(sheetGo.transform, GameText.Get("ui.gameplay.commit"));
            _commitButton.gameObject.name = "BtnCommit";
            var commitElement = _commitButton.gameObject.GetComponent<LayoutElement>()
                                ?? _commitButton.gameObject.AddComponent<LayoutElement>();
            commitElement.ignoreLayout = true;
            _commitRect = _commitButton.GetComponent<RectTransform>();
            CommitButtonChrome.ApplySheetWidthLayout(_commitRect);
            _commitLabel = _commitButton.GetComponentInChildren<TextMeshProUGUI>(true);
            _commitButton.gameObject.SetActive(false);

            // Flexible gap reserved for world-space tray + pedestal.
            var spacerGo = new GameObject("BoardSpacer", typeof(RectTransform), typeof(LayoutElement));
            spacerGo.layer = gameObject.layer;
            spacerGo.transform.SetParent(appGo.transform, false);
            _boardSpacerRect = spacerGo.GetComponent<RectTransform>();
            var spacerLe = spacerGo.GetComponent<LayoutElement>();
            spacerLe.flexibleHeight = 1f;
            // Figma Main gap for tray is ~302 tall; keep flexible — do not draw tray UI here.
            spacerLe.minHeight = UiFactory.PilotPx(160f);
            spacerLe.preferredHeight = UiFactory.PilotPx(240f);

            // Footer: Home 60 + Roll 60 (Figma node 4:274) — prefer composite GameplayFooter prefab.
            var footerGo = UiFactory.CreateGameplayFooter(appGo.transform);
            if (footerGo == null)
            {
                footerGo = new GameObject("Footer", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
                footerGo.layer = gameObject.layer;
                footerGo.transform.SetParent(appGo.transform, false);
            }

            _footerRect = footerGo.GetComponent<RectTransform>();
            var footerLayout = footerGo.GetComponent<HorizontalLayoutGroup>() ?? footerGo.AddComponent<HorizontalLayoutGroup>();
            footerLayout.spacing = UiFactory.PilotPx(12f);
            footerLayout.padding = new RectOffset(0, 0, 0, 0);
            footerLayout.childAlignment = TextAnchor.MiddleCenter;
            footerLayout.childControlWidth = true;
            footerLayout.childControlHeight = true;
            footerLayout.childForceExpandWidth = false;
            footerLayout.childForceExpandHeight = true;
            var footerLe = footerGo.GetComponent<LayoutElement>() ?? footerGo.AddComponent<LayoutElement>();
            footerLe.minHeight = UiFactory.PilotPx(60f);
            footerLe.preferredHeight = UiFactory.PilotPx(60f);
            footerLe.flexibleHeight = 0f;

            var homeTf = footerGo.transform.Find("BtnHome");
            if (homeTf != null)
            {
                _closeToMenuButton = homeTf.GetComponent<Button>() ?? homeTf.gameObject.AddComponent<Button>();
                SoftenFooterButtonDepth(_closeToMenuButton);
                _homeIcon = homeTf.Find("IconHome")?.GetComponent<Image>();
                if (_homeIcon != null)
                {
                    _homeIcon.sprite = HomeIconSprite();
                    _homeIcon.color = Color.white;
                }
            }
            else
            {
                _closeToMenuButton = UiFactory.CreateHomeButton(footerGo.transform);
                SoftenFooterButtonDepth(_closeToMenuButton);
                _homeIcon = _closeToMenuButton.transform.Find("IconHome")?.GetComponent<Image>();
                if (_homeIcon == null)
                {
                    StripLegacyUiText(_closeToMenuButton.transform);
                    var homeCap = _closeToMenuButton.GetComponentInChildren<TextMeshProUGUI>(true);
                    if (homeCap != null)
                        homeCap.gameObject.SetActive(false);
                    var iconGo = new GameObject("IconHome", typeof(RectTransform), typeof(Image));
                    iconGo.layer = gameObject.layer;
                    iconGo.transform.SetParent(_closeToMenuButton.transform, false);
                    _homeIcon = iconGo.GetComponent<Image>();
                    _homeIcon.sprite = HomeIconSprite();
                    _homeIcon.preserveAspect = true;
                    _homeIcon.raycastTarget = false;
                    _homeIcon.color = Color.white;
                    var iconRect = _homeIcon.rectTransform;
                    iconRect.anchorMin = new Vector2(0.5f, 0.5f);
                    iconRect.anchorMax = new Vector2(0.5f, 0.5f);
                    iconRect.pivot = new Vector2(0.5f, 0.5f);
                    iconRect.sizeDelta = new Vector2(UiFactory.PilotPx(22.5f), UiFactory.PilotPx(20f));
                }

                var homeLe = _closeToMenuButton.gameObject.GetComponent<LayoutElement>()
                             ?? _closeToMenuButton.gameObject.AddComponent<LayoutElement>();
                homeLe.minWidth = UiFactory.PilotPx(60f);
                homeLe.preferredWidth = UiFactory.PilotPx(60f);
                homeLe.minHeight = UiFactory.PilotPx(60f);
                homeLe.preferredHeight = UiFactory.PilotPx(60f);
                homeLe.flexibleWidth = 0f;
            }

            _closeToMenuButton.onClick.RemoveAllListeners();
            _closeToMenuButton.onClick.AddListener(OnCloseToMenuClicked);

            var rollTf = footerGo.transform.Find("BtnRoll");
            if (rollTf != null)
                rollDiceButton = rollTf.GetComponent<Button>() ?? rollTf.gameObject.AddComponent<Button>();
            else
            {
                rollDiceButton = UiFactory.CreateRollButton(footerGo.transform, GameText.Get("ui.gameplay.reroll"));
                var rollLe = rollDiceButton.gameObject.GetComponent<LayoutElement>()
                             ?? rollDiceButton.gameObject.AddComponent<LayoutElement>();
                rollLe.minWidth = 0f;
                rollLe.preferredWidth = -1f;
                rollLe.flexibleWidth = 1f;
                rollLe.minHeight = UiFactory.PilotPx(60f);
                rollLe.preferredHeight = UiFactory.PilotPx(60f);
            }

            _rollRect = rollDiceButton.GetComponent<RectTransform>();
            rollsLeftText = null;
            StyleRollButtonChrome();

            for (var i = 0; i < scoreRows.Count; i++)
            {
                if (scoreRows[i]?.rowButton == null)
                    continue;
                if (scoreRows[i].category != YahtzeeCategory.Yahtzee)
                    scoreRows[i].rowButton.gameObject.name = "BtnCategory_" + scoreRows[i].category;
            }

            StripLegacyUiText(transform);
            StyleOpaqueHudPanels();
            EnsurePilotScoreRows();
            WireGameplayButtons();
            _pilotVisualV2 = true;
            _pilotVisualV3 = true;
            _figmaGameV1 = true;
        }

        private void BindPilotAppRefs(RectTransform app)
        {
            _appRect = app;
            _scoreStripRect = app.Find("Header") as RectTransform;
            _scoreStrip = _scoreStripRect != null ? _scoreStripRect.GetComponent<PlayerScoreStrip>() : null;
            _scoreStripTray = _scoreStripRect != null ? _scoreStripRect.GetComponent<Image>() : null;
            _sheetRect = app.Find("Scorecard") as RectTransform;
            _sheetImage = _sheetRect != null ? _sheetRect.GetComponent<Image>() : null;
            _boardSpacerRect = app.Find("BoardSpacer") as RectTransform;
            _footerRect = app.Find("Footer") as RectTransform;
            if (_footerRect != null)
            {
                var home = _footerRect.Find("BtnHome");
                if (home != null)
                    _closeToMenuButton = home.GetComponent<Button>();
                var roll = _footerRect.Find("BtnRoll");
                if (roll != null)
                {
                    rollDiceButton = roll.GetComponent<Button>();
                    _rollRect = roll as RectTransform;
                }
            }

            if (_sheetRect != null)
            {
                var commit = _sheetRect.Find("BtnCommit");
                if (commit != null)
                {
                    _commitButton = commit.GetComponent<Button>();
                    _commitRect = commit as RectTransform;
                    _commitLabel = commit.GetComponentInChildren<TextMeshProUGUI>(true);
                    // Restyle in place — keep RectTransform anchors/size/position.
                    if (_commitButton != null)
                    {
                        CommitButtonChrome.Apply(_commitButton, _commitLabel != null ? _commitLabel.text : GameText.Get("ui.gameplay.commit"));
                        CommitButtonChrome.ApplySheetWidthLayout(_commitRect);
                    }
                }
            }
        }

        private void DestroyHudChild(string childName)
        {
            var child = transform.Find(childName);
            if (child != null)
                UiFactory.DestroyUiObject(child.gameObject);
        }

        private static void StretchFull(RectTransform rect)
        {
            if (rect == null)
                return;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
        }

        private static void StripLegacyUiText(Transform root)
        {
            if (root == null)
                return;
            var texts = root.GetComponentsInChildren<Text>(true);
            for (var i = 0; i < texts.Length; i++)
            {
                if (texts[i] == null)
                    continue;
                texts[i].enabled = false;
                texts[i].raycastTarget = false;
            }
        }

        private void EnsureOpponentTurnLabel()
        {
            if (_opponentTurnLabel != null || rollDiceButton == null)
                return;

            // Parent under Footer next to BtnRoll so HorizontalLayoutGroup keeps Home fixed
            // when the roll button is swapped for this label.
            var parent = _footerRect != null ? _footerRect : transform;
            _opponentTurnLabel = UiFactory.CreateFigmaLabel(
                parent,
                "OpponentTurn",
                GameText.Get("ui.gameplay.opponent_turn"),
                15f,
                FontWeight.Bold,
                UIThemeConfig.TextAccent,
                TextAlignmentOptions.Center);
            _opponentTurnLabel.fontSize = UiFactory.PilotPx(15f);
            var labelRect = _opponentTurnLabel.rectTransform;
            labelRect.anchorMin = new Vector2(0.5f, 0.5f);
            labelRect.anchorMax = new Vector2(0.5f, 0.5f);
            labelRect.pivot = new Vector2(0.5f, 0.5f);
            labelRect.sizeDelta = Vector2.zero;
            labelRect.anchoredPosition = Vector2.zero;

            var labelLe = _opponentTurnLabel.gameObject.GetComponent<LayoutElement>()
                          ?? _opponentTurnLabel.gameObject.AddComponent<LayoutElement>();
            // Match BtnRoll slot: flex the remaining footer width, fixed Pilot height.
            labelLe.minWidth = 0f;
            labelLe.preferredWidth = -1f;
            labelLe.flexibleWidth = 1f;
            labelLe.minHeight = UiFactory.PilotPx(60f);
            labelLe.preferredHeight = UiFactory.PilotPx(60f);
            labelLe.flexibleHeight = 0f;
            labelLe.ignoreLayout = false;

            // Keep sibling order: Home → Roll/OpponentTurn.
            if (rollDiceButton != null)
                _opponentTurnLabel.transform.SetSiblingIndex(rollDiceButton.transform.GetSiblingIndex());

            _opponentTurnLabel.gameObject.SetActive(false);
        }

        private static void AllowCrossPlatformOrientation()
        {
            // Phones and tablets: portrait only. Landscape layout is for PC / editor / Web desktop.
#if UNITY_ANDROID || UNITY_IOS
            Screen.autorotateToPortrait = true;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = false;
            Screen.autorotateToLandscapeRight = false;
            Screen.orientation = ScreenOrientation.Portrait;
#endif
        }

        private void OnRectTransformDimensionsChange()
        {
            // Menu / other screens: this component is inactive — never queue gameplay work.
            if (!isActiveAndEnabled || _layoutGuard || _sheetRect == null)
                return;

            var landscape = Screen.width > Screen.height;
            if (landscape != _layoutLandscape)
                _layoutQueued = true;
            else
                _zonesQueued = true;
        }

        private void LateUpdate()
        {
            // Hard gate: no dice-zone / page-fill work while GameplayScreen is hidden.
            if (!isActiveAndEnabled)
            {
                _layoutQueued = false;
                _zonesQueued = false;
                return;
            }

            if (_layoutQueued)
            {
                _layoutQueued = false;
                _zonesQueued = false;
                ApplyPlatformLayout();
                    FrameDiceZone(reapplyCamera: true);
                return;
            }

            if (!_zonesQueued)
                return;

            _zonesQueued = false;
            SyncBoardPlayZones();
            // Keep page-paper bands in sync with the tray hole. Skipping this on Game-view /
            // editor window drags left a stale PageFillTop and looked like a thick gray bar.
            SyncGameplayPageFills();
        }

        private void ApplyPlatformLayout()
        {
            if (_layoutGuard)
                return;

            _layoutGuard = true;
            try
            {
                var canvas = GetComponentInParent<Canvas>();
                ExpandGameplayCanvas(canvas);
                // Gameplay uses Pilot reference (375×840); CanvasScaler scales to any screen.
                FitGameplayCanvas(canvas);
                // Scaler must rebuild before we measure design width — otherwise App locks to 448px
                // against a stale ~1080 root and clips past the phone frame.
                Canvas.ForceUpdateCanvases();
                // Screen root must fill the canvas — otherwise App/footer lay out in a zero/wrong box.
                StretchFull(transform as RectTransform);
                _layoutLandscape = Screen.width > Screen.height;

                StripScoreSheetExtras();
                StyleOpaqueHudPanels();
                RestyleScoreValueCells();
                EnsurePilotScoreRows();
                StyleRollButtonChrome();

                if (_appRect != null)
                {
                    FitAppColumnToScreen(canvas);
                    SyncResponsiveAppHeights(canvas);
                    SyncFooterLayoutElements();
                    Canvas.ForceUpdateCanvases();
                    LayoutRebuilder.ForceRebuildLayoutImmediate(_appRect);
                    Canvas.ForceUpdateCanvases();
                    SyncBoardPlayZones();
                    SyncGameplayPageFills();
                    if (_sheetImage != null)
                        ApplyScorecardBottomEdge(_sheetImage.gameObject);
                }
                else if (_sheetRect != null)
                {
                    _sheetRect.anchorMin = _layoutLandscape ? new Vector2(0.64f, 0f) : new Vector2(0f, 0.50f);
                    _sheetRect.anchorMax = _layoutLandscape ? new Vector2(1f, 0.92f) : new Vector2(1f, 0.948f);
                    _sheetRect.offsetMin = _layoutLandscape ? Vector2.zero : new Vector2(12f, 0f);
                    _sheetRect.offsetMax = _layoutLandscape ? Vector2.zero : new Vector2(-12f, 0f);
                }

                AlignBottomChrome();
                PlaceTutorialBanner();
                FitCategoryFonts();
                FitRollButtonFont();
                if (_scoreStrip != null)
                    _scoreStrip.FitText();
                if (scoreRows != null && scoreRows.Count > 0)
                    UpdateUI(ShownSheet, _dice, _rollsLeft);
                SyncBoardPlayZones();
                AlignBottomChrome();
            }
            finally
            {
                _layoutGuard = false;
            }
        }

        private static void FitGameplayCanvas(Canvas canvas)
        {
            if (canvas == null)
                return;

            var scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null)
                return;

            var landscape = Screen.width > Screen.height;
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            // Design space = Pilot frame. All PilotPx() values scale with the screen via the scaler.
            scaler.referenceResolution = landscape
                ? new Vector2(UiFactory.PilotFrameHeight, UiFactory.PilotFrameWidth)
                : new Vector2(UiFactory.PilotFrameWidth, UiFactory.PilotFrameHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            // Match width so badges / score cells / roll always fit the phone; height is handled
            // by SyncResponsiveAppHeights. Match-0.5 let tall phones get a sub-375 canvas and clip.
            scaler.matchWidthOrHeight = landscape ? 0.5f : 0f;
        }

        private static float SafeBottomCanvas(Canvas canvas)
        {
            if (canvas == null || Screen.height < 1)
                return 0f;

            var scale = canvas.scaleFactor;
            if (scale < 0.01f)
                scale = 1f;
            return Mathf.Max(0f, Screen.safeArea.yMin / scale);
        }

        private static float SafeLeftCanvas(Canvas canvas)
        {
            if (canvas == null || Screen.width < 1)
                return 0f;

            var scale = canvas.scaleFactor;
            if (scale < 0.01f)
                scale = 1f;
            return Mathf.Max(0f, Screen.safeArea.xMin / scale);
        }

        private static float SafeRightCanvas(Canvas canvas)
        {
            if (canvas == null || Screen.width < 1)
                return 0f;

            var scale = canvas.scaleFactor;
            if (scale < 0.01f)
                scale = 1f;
            var rightInset = Screen.width - Screen.safeArea.xMax;
            return Mathf.Max(0f, rightInset / scale);
        }

        /// <summary>
        /// Keep App inside the live canvas design width. Phone portrait fills width (pad via
        /// VLG). Wide desktop keeps a centered 448 column.
        /// </summary>
        private void FitAppColumnToScreen(Canvas canvas)
        {
            if (_appRect == null)
                return;

            const float maxColumn = 448f;

            // Screen root must match the canvas; otherwise App inherits a stale oversized box.
            StretchFull(transform as RectTransform);

            var canvasRoot = canvas != null ? canvas.transform as RectTransform : null;
            var parent = transform as RectTransform;
            var scale = canvas != null && canvas.scaleFactor > 0.01f ? canvas.scaleFactor : 1f;
            var fromScreen = Screen.width > 0 ? Screen.width / scale : 0f;
            var fromRoot = canvasRoot != null && canvasRoot.rect.width > 8f ? canvasRoot.rect.width : 0f;
            var fromParent = parent != null && parent.rect.width > 8f ? parent.rect.width : 0f;

            // Prefer the smallest positive measure. A pre-scaler overlay root can briefly report
            // raw pixel width (~1080) which used to lock App to a 448 column and clip the phone UI.
            var canvasW = float.MaxValue;
            if (fromScreen > 8f)
                canvasW = Mathf.Min(canvasW, fromScreen);
            if (fromRoot > 8f)
                canvasW = Mathf.Min(canvasW, fromRoot);
            if (fromParent > 8f)
                canvasW = Mathf.Min(canvasW, fromParent);
            if (canvasW > 100000f)
                canvasW = UiFactory.PilotFrameWidth;

            var safeLeft = SafeLeftCanvas(canvas);
            var safeRight = SafeRightCanvas(canvas);

            // Phone Game views (e.g. 1080×1920) must never take the desktop 448 column — even when a
            // pre-scaler root briefly reports ~1080 design units and would overflow the real 375 frame.
            var aspect = Screen.height > 1 ? Screen.width / (float)Screen.height : 1f;
            var phonePortrait = !_layoutLandscape && aspect <= 0.75f;
            var wideDesktop = !_layoutLandscape && !phonePortrait && canvasW > maxColumn + 8f;

            if (wideDesktop)
            {
                var column = Mathf.Min(maxColumn, Mathf.Max(8f, canvasW - safeLeft - safeRight));
                _appRect.anchorMin = new Vector2(0.5f, 0f);
                _appRect.anchorMax = new Vector2(0.5f, 1f);
                _appRect.pivot = new Vector2(0.5f, 0.5f);
                _appRect.anchoredPosition = Vector2.zero;
                _appRect.sizeDelta = new Vector2(column, 0f);
                _appRect.offsetMin = new Vector2(_appRect.offsetMin.x, 0f);
                _appRect.offsetMax = new Vector2(_appRect.offsetMax.x, 0f);
                return;
            }

            // Phone / Game portrait: full width + safe area. Horizontal inset is App VLG pad only
            // (12px) — main-menu also uses 5% scroll margins, which felt too wide here.
            _appRect.anchorMin = new Vector2(0f, 0f);
            _appRect.anchorMax = new Vector2(1f, 1f);
            _appRect.pivot = new Vector2(0.5f, 0.5f);
            _appRect.anchoredPosition = Vector2.zero;
            _appRect.sizeDelta = Vector2.zero;
            _appRect.offsetMin = new Vector2(safeLeft, 0f);
            _appRect.offsetMax = new Vector2(-safeRight, 0f);
        }

        /// <summary>
        /// Distributes Header / Scorecard / Board / Footer inside the live canvas height
        /// so the footer never leaves the screen on short or wide aspect ratios.
        /// </summary>
        private void SyncResponsiveAppHeights(Canvas canvas)
        {
            if (_appRect == null)
                return;

            Canvas.ForceUpdateCanvases();
            // Prefer the rendered pixel rect so Game view / device aspect stay in sync.
            var canvasH = _appRect.rect.height;
            if (canvas != null && canvas.scaleFactor > 0.01f && canvas.pixelRect.height > 8f)
            {
                var fromPixels = canvas.pixelRect.height / canvas.scaleFactor;
                if (fromPixels > 8f)
                    canvasH = fromPixels;
            }
            else if (canvasH < 8f && canvas != null)
            {
                var root = canvas.transform as RectTransform;
                if (root != null)
                    canvasH = root.rect.height;
            }

            // Vertical + horizontal: Pilot/Figma page pad 12 (tighter than main-menu 5%+20).
            var pad = UiFactory.PilotPx(12f);
            var sidePad = 12;
            var depthPad = UiFactory.PilotPx(8f);
            var safeBottom = SafeBottomCanvas(canvas);
            // Same 8px between Header / Scorecard / Board / Footer (Figma 48→56).
            var spacing = UiFactory.PilotPx(8f);
            var headerH = UiFactory.PilotPx(36f);
            var footerH = UiFactory.PilotPx(60f);
            var gaps = spacing * 3f;

            var appLayout = _appRect.GetComponent<VerticalLayoutGroup>();
            if (appLayout != null)
            {
                // Safe-area X is on App offsets; do not double-add it into VLG padding.
                var left = sidePad;
                var right = sidePad;
                var bottom = Mathf.RoundToInt(pad + safeBottom + depthPad);
                appLayout.padding = new RectOffset(left, right, Mathf.RoundToInt(pad), bottom);
                appLayout.spacing = Mathf.RoundToInt(spacing);
                appLayout.childForceExpandWidth = true;
                appLayout.childControlWidth = true;
                appLayout.childControlHeight = true;
            }

            // Use the live App height (not a mismatched canvas estimate) so the footer stays on-screen.
            var appH = Mathf.Max(8f, _appRect.rect.height);
            if (appH > 8f)
                canvasH = appH;

            var verticalChrome = pad * 2f + safeBottom + depthPad + gaps + headerH + footerH;
            var usable = canvasH - verticalChrome;
            if (usable < 120f)
                usable = 120f;

            // Give the tray enough vertical band that the full crate sits below the sheet.
            var boardShare = _layoutLandscape ? 0.44f : 0.38f;
            var boardH = Mathf.Clamp(usable * boardShare, UiFactory.PilotPx(140f), UiFactory.PilotPx(280f));
            var sheetH = Mathf.Max(UiFactory.PilotPx(280f), usable - boardH);

            if (_scoreStripRect != null)
            {
                var headerLe = _scoreStripRect.GetComponent<LayoutElement>();
                if (headerLe != null)
                {
                    headerLe.minHeight = headerH;
                    headerLe.preferredHeight = headerH;
                    headerLe.flexibleHeight = 0f;
                }
            }

            if (_sheetRect != null)
            {
                var sheetLe = _sheetRect.GetComponent<LayoutElement>();
                if (sheetLe != null)
                {
                    // Never force a min taller than usable space — that shoved the footer off-screen
                    // on short 16:9 Game views.
                    var sheetMin = Mathf.Min(UiFactory.PilotPx(300f), usable * 0.55f);
                    sheetLe.minHeight = Mathf.Max(120f, sheetMin);
                    sheetLe.preferredHeight = sheetH;
                    sheetLe.flexibleHeight = 1.4f;
                }

                var grid = _sheetRect.Find("ScoreGrid");
                if (grid != null)
                {
                    var gridLe = grid.GetComponent<LayoutElement>();
                    if (gridLe != null)
                    {
                        // YADZY and the upper-bonus bar sit inside the columns, not under the grid.
                        var gridH = Mathf.Max(UiFactory.PilotPx(240f), sheetH - UiFactory.PilotPx(16f));
                        gridLe.minHeight = UiFactory.PilotPx(240f);
                        gridLe.preferredHeight = gridH;
                        gridLe.flexibleHeight = 6f;
                    }
                }
            }

            if (_boardSpacerRect != null)
            {
                var spacerLe = _boardSpacerRect.GetComponent<LayoutElement>();
                if (spacerLe != null)
                {
                    spacerLe.minHeight = Mathf.Min(boardH, UiFactory.PilotPx(140f));
                    spacerLe.preferredHeight = boardH;
                    spacerLe.flexibleHeight = 0.8f;
                }
            }
        }

        private void SyncFooterLayoutElements()
        {
            if (_footerRect == null)
                return;

            // Footer must stay transparent — playfield paper shows under Home / Roll.
            var footerImage = _footerRect.GetComponent<Image>();
            if (footerImage != null)
            {
                footerImage.color = Color.clear;
                footerImage.raycastTarget = false;
            }

            var footerLayout = _footerRect.GetComponent<HorizontalLayoutGroup>();
            if (footerLayout != null)
            {
                // Side gutter is App VLG pad (Figma 12). Extra footer pad would double-inset vs scorecard.
                footerLayout.padding = new RectOffset(0, 0, 0, 0);
                footerLayout.spacing = UiFactory.PilotPx(12f);
                footerLayout.childAlignment = TextAnchor.MiddleCenter;
                footerLayout.childControlWidth = true;
                footerLayout.childControlHeight = true;
                footerLayout.childForceExpandWidth = false;
                footerLayout.childForceExpandHeight = true;
                footerLayout.childScaleWidth = false;
                footerLayout.childScaleHeight = false;
            }

            var footerLe = _footerRect.GetComponent<LayoutElement>();
            if (footerLe != null)
            {
                footerLe.ignoreLayout = false;
                footerLe.minHeight = UiFactory.PilotPx(60f);
                footerLe.preferredHeight = UiFactory.PilotPx(60f);
                footerLe.flexibleHeight = 0f;
                footerLe.flexibleWidth = 1f;
                footerLe.preferredWidth = -1f;
                footerLe.minWidth = -1f;
            }

            if (_closeToMenuButton != null)
            {
                var homeLe = _closeToMenuButton.GetComponent<LayoutElement>();
                if (homeLe != null)
                {
                    homeLe.minWidth = UiFactory.PilotPx(60f);
                    homeLe.preferredWidth = UiFactory.PilotPx(60f);
                    homeLe.minHeight = UiFactory.PilotPx(60f);
                    homeLe.preferredHeight = UiFactory.PilotPx(60f);
                }

                if (_homeIcon != null)
                {
                    _homeIcon.sprite = HomeIconSprite();
                    _homeIcon.color = Color.white;
                    _homeIcon.rectTransform.sizeDelta = new Vector2(UiFactory.PilotPx(22.5f), UiFactory.PilotPx(20f));
                }
            }

            if (rollDiceButton != null)
            {
                var rollLe = rollDiceButton.GetComponent<LayoutElement>();
                if (rollLe != null)
                {
                    // Width flexes with the footer; height stays the Pilot control size.
                    rollLe.minWidth = 0f;
                    rollLe.preferredWidth = -1f;
                    rollLe.flexibleWidth = 1f;
                    rollLe.minHeight = UiFactory.PilotPx(60f);
                    rollLe.preferredHeight = UiFactory.PilotPx(60f);
                }
            }

            // Soften depth so the ledge does not paint past the screen bottom.
            SoftenFooterButtonDepth(_closeToMenuButton);
            SoftenFooterButtonDepth(rollDiceButton);
        }

        private static void SoftenFooterButtonDepth(Button button)
        {
            if (button == null)
                return;

            // Pilot footer: rounded-[20px], not a full capsule. Prefer editable UiRoundedImage.
            UiFactory.ApplyFooterButtonRounding(button, 20f);

            var ledge = button.transform.Find("DepthLedge");
            if (ledge != null)
            {
                var rect = ledge as RectTransform;
                if (rect != null)
                {
                    // Keep depth inside App bottom padding (12). Figma is 5px; 3px avoids
                    // the ledge painting past the visible screen edge on phones.
                    var depth = UiFactory.PilotPx(3f);
                    rect.offsetMin = new Vector2(0f, -depth);
                    rect.offsetMax = new Vector2(0f, -1f);
                }
            }
        }

        private void AlignBottomChrome()
        {
            if (_footerRect != null && _opponentTurnLabel != null)
            {
                // Same layout slot as BtnRoll — Home (exit) must not jump when turns swap.
                var labelRect = _opponentTurnLabel.rectTransform;
                if (labelRect.parent != _footerRect)
                    labelRect.SetParent(_footerRect, false);

                labelRect.anchorMin = new Vector2(0.5f, 0.5f);
                labelRect.anchorMax = new Vector2(0.5f, 0.5f);
                labelRect.pivot = new Vector2(0.5f, 0.5f);
                labelRect.sizeDelta = Vector2.zero;
                labelRect.anchoredPosition = Vector2.zero;

                var labelLe = _opponentTurnLabel.GetComponent<LayoutElement>()
                              ?? _opponentTurnLabel.gameObject.AddComponent<LayoutElement>();
                labelLe.minWidth = 0f;
                labelLe.preferredWidth = -1f;
                labelLe.flexibleWidth = 1f;
                labelLe.minHeight = UiFactory.PilotPx(60f);
                labelLe.preferredHeight = UiFactory.PilotPx(60f);
                labelLe.flexibleHeight = 0f;
                labelLe.ignoreLayout = false;

                if (rollDiceButton != null)
                    _opponentTurnLabel.transform.SetSiblingIndex(rollDiceButton.transform.GetSiblingIndex());
            }

            PlaceSessionButtons();
        }

        public static void ApplyGameplayClearColor()
        {
            var camera = Camera.main;
            if (camera == null)
                return;

            // Must be SolidColor: Skybox leaked a dark blue behind chips / scorecard gutters.
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = UIThemeConfig.GameplayBackdrop;
            if (BoardSkinConfig.Active != null)
            {
                BoardSkinConfig.Active.cameraBackground = UIThemeConfig.GameplayBackdrop;
                // Mild lift only — heavy white blend washed out the tray hole and wood.
                BoardSkinConfig.Active.tableFelt = Color.Lerp(UIThemeConfig.GameplayBackdrop, Color.white, 0.25f);
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = BoardSkinConfig.Active.ambientLight;
                RenderSettings.skybox = null;
            }

            // CoverTable fills the frustum with the table mesh; keep it flat white like Figma Page 2.
            // Edit mode: skip skin rebuild (Destroy/CreatePrimitive) — camera clear is enough.
            if (Application.isPlaying)
            {
                TableBoxSkinApplier.ApplySaved(null);
                NeonVisualBootstrap.Ensure();
            }
        }

        /// <summary>
        /// Page paper around the 3D tray. Above the scorecard — behind the player chips
        /// and through the 8px Header→Scorecard gap — the page is one #F5F3EF surface
        /// (Figma 25:3). A gap-only fill of that color sat on the darker tray and read as
        /// a white stripe; the idle chip (#EFEDE8) then disappeared into that tray.
        /// The scorecard stays #F4F2EE. Tray hole stays below the sheet.
        /// </summary>
        private void SyncGameplayPageFills()
        {
            EnsureGameplayPageFills();
            if (_pageFillTop == null)
                return;

            var root = transform as RectTransform;
            if (root == null)
                return;

            // Belt-and-suspenders: header Image must stay fully clear every layout pass.
            EnsureHeaderTrayTransparent();

            var rect = root.rect;
            ConfigurePageFillImage(_pageFillTop, solid: true, PageFadeSprite());
            ConfigurePageFillImage(_pageFillBottom, solid: false, PageFadeUpSprite());
            ConfigurePageFillImage(_pageFillLeft, solid: false, PageFadeLeftSprite());
            ConfigurePageFillImage(_pageFillRight, solid: false, PageFadeRightSprite());
            ConfigurePageFillImage(_pageFillFade, solid: false, PageFadeSprite());

            if (!TryGetTrayPageHoleLocal(root, out var holeMinX, out var holeMinY, out var holeMaxX, out var holeMaxY))
            {
                // Mid-resize / camera flicker can briefly lose the tray. Never paint a
                // full-screen paper slab — that flashed as a thick gray bar at the top.
                HideGameplayPageFills();
                return;
            }

            holeMinX = Mathf.Max(holeMinX, rect.xMin);
            holeMaxX = Mathf.Min(holeMaxX, rect.xMax);
            holeMinY = Mathf.Max(holeMinY, rect.yMin);
            holeMaxY = Mathf.Min(holeMaxY, rect.yMax);

            // Let the tray hole reach the footer — no solid paper behind Home / Reroll.
            if (_footerRect != null)
            {
                var fc = new Vector3[4];
                _footerRect.GetWorldCorners(fc);
                var footerTop = float.NegativeInfinity;
                for (var i = 0; i < 4; i++)
                {
                    var local = root.InverseTransformPoint(fc[i]);
                    if (local.y > footerTop)
                        footerTop = local.y;
                }

                holeMinY = Mathf.Min(holeMinY, footerTop);
            }

            var hasSheet = TryGetSheetLocalY(root, out var sheetBottom, out var sheetTop);
            // #F5F3EF through the chips and the 8px gap (Figma 25:4), so the gap is not
            // a lighter stripe. Overlap the sheet corner radius so the rounded top does
            // not reveal the tray in the transparent pixels.
            var topImage = _pageFillTop.GetComponent<Image>();
            if (topImage != null)
                topImage.color = UIThemeConfig.GameplayBackdrop;
            if (hasSheet && sheetTop < rect.yMax - 0.5f)
            {
                var corner = UiFactory.PilotPx(22f);
                PlacePageFillBand(_pageFillTop, rect.xMin, sheetTop - corner, rect.xMax, rect.yMax);
            }
            else
            {
                PlacePageFillBand(_pageFillTop, 0f, 0f, 0f, 0f);
            }

            // Short fade under the scorecard — only a tip into the tray, not a tall wash.
            var fadeTop = Mathf.Max(sheetBottom, holeMaxY);
            var fadeHeight = UiFactory.PilotPx(18f);
            var fadeBottom = fadeTop - fadeHeight;
            if (fadeTop - fadeBottom > UiFactory.PilotPx(6f))
                PlacePageFillBand(_pageFillFade, holeMinX, fadeBottom, holeMaxX, fadeTop);
            else
                PlacePageFillBand(_pageFillFade, 0f, 0f, 0f, 0f);

            // No opaque slab under the footer buttons — only a short upward fade into the tray.
            var bottomFadeTop = holeMinY + UiFactory.PilotPx(28f);
            if (bottomFadeTop > rect.yMin + 1f)
                PlacePageFillBand(_pageFillBottom, rect.xMin, rect.yMin, rect.xMax, bottomFadeTop);
            else
                PlacePageFillBand(_pageFillBottom, 0f, 0f, 0f, 0f);

            // Side gutters: opaque at the screen edge, transparent toward the tray/scorecard.
            var sideTop = Mathf.Max(holeMaxY, sheetTop);
            PlacePageFillBand(_pageFillLeft, rect.xMin, holeMinY, holeMinX, sideTop);
            PlacePageFillBand(_pageFillRight, holeMaxX, holeMinY, rect.xMax, sideTop);
        }

        private bool TryGetSheetLocalY(RectTransform root, out float sheetBottom, out float sheetTop)
        {
            sheetBottom = 0f;
            sheetTop = 0f;
            if (root == null || _sheetRect == null)
                return false;

            var corners = new Vector3[4];
            _sheetRect.GetWorldCorners(corners);
            sheetBottom = float.PositiveInfinity;
            sheetTop = float.NegativeInfinity;
            for (var i = 0; i < 4; i++)
            {
                var local = root.InverseTransformPoint(corners[i]);
                if (local.y < sheetBottom)
                    sheetBottom = local.y;
                if (local.y > sheetTop)
                    sheetTop = local.y;
            }

            return sheetTop > sheetBottom;
        }

        private bool TryGetChromePaperBottomLocal(RectTransform root, out float paperBottom)
        {
            paperBottom = 0f;
            if (_sheetRect == null)
                return false;

            var corners = new Vector3[4];
            _sheetRect.GetWorldCorners(corners);
            var sheetBottom = float.PositiveInfinity;
            for (var i = 0; i < 4; i++)
            {
                var local = root.InverseTransformPoint(corners[i]);
                if (local.y < sheetBottom)
                    sheetBottom = local.y;
            }

            // Tuck 2px into the opaque card so the solid/fade join is not visible.
            paperBottom = sheetBottom + UiFactory.PilotPx(2f);
            return true;
        }

        private bool TryGetTrayPageHoleLocal(
            RectTransform root,
            out float minX,
            out float minY,
            out float maxX,
            out float maxY)
        {
            minX = float.PositiveInfinity;
            minY = float.PositiveInfinity;
            maxX = float.NegativeInfinity;
            maxY = float.NegativeInfinity;

            var expanded = false;
            var tray = UnityEngine.Object.FindAnyObjectByType<ProceduralDiceTray>();
            if (tray != null)
            {
                var renderers = tray.GetComponentsInChildren<MeshRenderer>(true);
                for (var i = 0; i < renderers.Length; i++)
                {
                    var renderer = renderers[i];
                    if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy)
                        continue;

                    var name = renderer.gameObject.name;
                    if (name.StartsWith("Keep", System.StringComparison.Ordinal))
                        continue;

                    ExpandHoleByBounds(root, renderer.bounds, ref minX, ref minY, ref maxX, ref maxY);
                    expanded = true;
                }
            }

            var keep = GameObject.Find("KeepPlatform");
            if (keep != null)
            {
                var keepRenderer = keep.GetComponent<MeshRenderer>();
                if (keepRenderer != null && keepRenderer.enabled)
                {
                    ExpandHoleByBounds(root, keepRenderer.bounds, ref minX, ref minY, ref maxX, ref maxY);
                    expanded = true;
                }
            }

            if (!expanded && _boardSpacerRect != null)
            {
                var corners = new Vector3[4];
                _boardSpacerRect.GetWorldCorners(corners);
                for (var i = 0; i < 4; i++)
                {
                    var local = root.InverseTransformPoint(corners[i]);
                    if (local.x < minX) minX = local.x;
                    if (local.x > maxX) maxX = local.x;
                    if (local.y < minY) minY = local.y;
                    if (local.y > maxY) maxY = local.y;
                }

                expanded = maxX > minX && maxY > minY;
            }

            if (!expanded)
                return false;

            // Perspective lifts the far tray rim under the opaque scorecard. Allow the hole
            // up through the sheet body so the crate is fully visible — but never into the
            // Header→Scorecard gap (that flashed as a bright paper stripe).
            ClampHoleBelowHeaderGap(root, ref maxY);

            const float pad = 8f;
            minX -= pad;
            minY -= pad;
            maxX += pad;
            maxY += pad;
            return maxX - minX > 8f && maxY - minY > 8f;
        }

        private void EnsureHeaderTrayTransparent()
        {
            if (_scoreStripTray == null && _scoreStripRect != null)
                _scoreStripTray = _scoreStripRect.GetComponent<Image>();
            if (_scoreStripTray == null)
                return;

            _scoreStripTray.color = new Color(1f, 1f, 1f, 0f);
            _scoreStripTray.raycastTarget = false;
            UiFactory.ClearChromeEffects(_scoreStripTray.gameObject);
        }

        private bool TryGetHeaderBottomLocal(RectTransform root, out float headerBottom)
        {
            headerBottom = 0f;
            if (root == null || _scoreStripRect == null)
                return false;

            var corners = new Vector3[4];
            _scoreStripRect.GetWorldCorners(corners);
            headerBottom = float.PositiveInfinity;
            for (var i = 0; i < 4; i++)
            {
                var local = root.InverseTransformPoint(corners[i]);
                if (local.y < headerBottom)
                    headerBottom = local.y;
            }

            return !float.IsInfinity(headerBottom);
        }

        private void ClampHoleBelowHeaderGap(RectTransform root, ref float maxY)
        {
            if (!TryGetHeaderBottomLocal(root, out var headerBottom))
                return;

            // Keep the 8px Figma gap on solid paper; hole may run under the scorecard itself.
            var ceiling = headerBottom - UiFactory.PilotPx(4f);
            if (maxY > ceiling)
                maxY = ceiling;
        }

        private static void ExpandHoleByBounds(
            RectTransform root,
            Bounds bounds,
            ref float minX,
            ref float minY,
            ref float maxX,
            ref float maxY)
        {
            var cam = Camera.main;
            if (cam == null || root == null)
                return;

            var points = new[]
            {
                new Vector3(bounds.min.x, bounds.max.y, bounds.min.z),
                new Vector3(bounds.max.x, bounds.max.y, bounds.min.z),
                new Vector3(bounds.min.x, bounds.max.y, bounds.max.z),
                new Vector3(bounds.max.x, bounds.max.y, bounds.max.z),
                new Vector3(bounds.min.x, bounds.min.y, bounds.min.z),
                new Vector3(bounds.max.x, bounds.min.y, bounds.max.z)
            };

            for (var i = 0; i < points.Length; i++)
            {
                var screen = cam.WorldToScreenPoint(points[i]);
                if (screen.z < 0f)
                    continue;

                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                        root, new Vector2(screen.x, screen.y), null, out var local))
                    continue;

                if (local.x < minX) minX = local.x;
                if (local.x > maxX) maxX = local.x;
                if (local.y < minY) minY = local.y;
                if (local.y > maxY) maxY = local.y;
            }
        }

        private void EnsureGameplayPageFills()
        {
            _pageFillTop = EnsurePageFillBand("PageFillTop", 0);
            _pageFillFade = EnsurePageFillBand("PageFillFade", 1);
            _pageFillBottom = EnsurePageFillBand("PageFillBottom", 2);
            _pageFillLeft = EnsurePageFillBand("PageFillLeft", 3);
            _pageFillRight = EnsurePageFillBand("PageFillRight", 4);
        }

        private void HideGameplayPageFills()
        {
            if (_pageFillTop != null)
                _pageFillTop.gameObject.SetActive(false);
            if (_pageFillFade != null)
                _pageFillFade.gameObject.SetActive(false);
            if (_pageFillBottom != null)
                _pageFillBottom.gameObject.SetActive(false);
            if (_pageFillLeft != null)
                _pageFillLeft.gameObject.SetActive(false);
            if (_pageFillRight != null)
                _pageFillRight.gameObject.SetActive(false);
        }

        private RectTransform EnsurePageFillBand(string name, int siblingIndex)
        {
            var existing = transform.Find(name) as RectTransform;
            GameObject go;
            if (existing == null)
            {
                go = new GameObject(name, typeof(RectTransform), typeof(Image));
                go.layer = gameObject.layer;
                go.transform.SetParent(transform, false);
            }
            else
            {
                go = existing.gameObject;
            }

            go.transform.SetSiblingIndex(Mathf.Min(siblingIndex, transform.childCount - 1));
            var image = go.GetComponent<Image>() ?? go.AddComponent<Image>();
            image.raycastTarget = false;
            return go.GetComponent<RectTransform>();
        }

        private static void ConfigurePageFillImage(RectTransform band, bool solid, Sprite fadeSprite)
        {
            if (band == null)
                return;

            var image = band.GetComponent<Image>() ?? band.gameObject.AddComponent<Image>();
            image.sprite = solid ? UiFactory.SolidSprite : fadeSprite;
            image.type = Image.Type.Simple;
            image.color = UIThemeConfig.GameplayBackdrop;
            image.raycastTarget = false;
        }

        private static Sprite PageFadeSprite()
        {
            if (_pageFadeSprite != null)
                return _pageFadeSprite;

            // Bottom transparent → top opaque (fade down toward the tray).
            _pageFadeSprite = BuildAlphaGradientSprite(
                "GameplayPageFade",
                8,
                64,
                horizontal: false,
                opaqueAtEnd: true);
            return _pageFadeSprite;
        }

        private static Sprite PageFadeUpSprite()
        {
            if (_pageFadeUpSprite != null)
                return _pageFadeUpSprite;

            // Bottom soft paper → top transparent (footer fades up into the tray).
            _pageFadeUpSprite = BuildAlphaGradientSprite(
                "GameplayPageFadeUp",
                8,
                64,
                horizontal: false,
                opaqueAtEnd: false);
            return _pageFadeUpSprite;
        }

        private static Sprite PageFadeLeftSprite()
        {
            if (_pageFadeLeftSprite != null)
                return _pageFadeLeftSprite;

            // Left opaque → right transparent (gutter fades toward the tray).
            _pageFadeLeftSprite = BuildAlphaGradientSprite(
                "GameplayPageFadeLeft",
                64,
                8,
                horizontal: true,
                opaqueAtEnd: false);
            return _pageFadeLeftSprite;
        }

        private static Sprite PageFadeRightSprite()
        {
            if (_pageFadeRightSprite != null)
                return _pageFadeRightSprite;

            // Left transparent → right opaque.
            _pageFadeRightSprite = BuildAlphaGradientSprite(
                "GameplayPageFadeRight",
                64,
                8,
                horizontal: true,
                opaqueAtEnd: true);
            return _pageFadeRightSprite;
        }

        private static Sprite BuildAlphaGradientSprite(
            string name,
            int width,
            int height,
            bool horizontal,
            bool opaqueAtEnd)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = name
            };

            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var t = horizontal
                        ? x / (float)(width - 1)
                        : y / (float)(height - 1);
                    if (!opaqueAtEnd)
                        t = 1f - t;
                    var a = (byte)Mathf.RoundToInt(Mathf.SmoothStep(0f, 1f, t) * 255f);
                    tex.SetPixel(x, y, new Color32(255, 255, 255, a));
                }
            }

            tex.Apply(false, true);
            var sprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, width, height),
                new Vector2(0.5f, 0.5f),
                100f,
                0u,
                SpriteMeshType.FullRect,
                Vector4.zero);
            sprite.name = name;
            return sprite;
        }

        private static void PlacePageFillBand(RectTransform band, float xMin, float yMin, float xMax, float yMax)
        {
            if (band == null)
                return;

            var width = xMax - xMin;
            var height = yMax - yMin;
            if (width < 0.5f || height < 0.5f)
            {
                band.gameObject.SetActive(false);
                return;
            }

            // Coordinates are Screen_Gameplay local space (pivot-centered). Anchor the
            // band to the parent center — bottom-left anchors were shifting fills off
            // by rect.xMin/yMin and covering the left half of the dice tray.
            band.gameObject.SetActive(true);
            band.anchorMin = new Vector2(0.5f, 0.5f);
            band.anchorMax = new Vector2(0.5f, 0.5f);
            band.pivot = new Vector2(0.5f, 0.5f);
            band.anchoredPosition = new Vector2((xMin + xMax) * 0.5f, (yMin + yMax) * 0.5f);
            band.sizeDelta = new Vector2(width, height);
            band.localRotation = Quaternion.identity;
            band.localScale = Vector3.one;
        }

        /// <summary>
        /// Figma Scorecard <c>Background+Shadow</c> (25:23): hard drop #E2E0D9 at y+4, radius 0.
        /// Replaces the soft muddy halo that read as a gray strip under the sheet.
        /// </summary>
        private static void ApplyScorecardBottomEdge(GameObject sheetGo)
        {
            if (sheetGo == null)
                return;

            UiFactory.ClearChromeEffects(sheetGo);
            var staleEdge = sheetGo.transform.Find("ScorecardBottomEdge");
            if (staleEdge != null)
                UiFactory.DestroyUiObject(staleEdge.gameObject);

            var shadow = sheetGo.GetComponent<Shadow>() ?? sheetGo.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.886f, 0.878f, 0.851f, 1f);
            shadow.effectDistance = new Vector2(0f, -UiFactory.PilotPx(4f));
            shadow.useGraphicAlpha = true;
            shadow.enabled = true;
        }

        /// <summary>
        /// One-shot menu backdrop: clear color + table cover only.
        /// Does not touch dice trays / play zones (those are gameplay-only).
        /// </summary>
        public static void ApplyMenuSceneCamera(Transform table = null)
        {
            var camera = Camera.main;
            if (camera == null)
                return;

            ApplyGameplayClearColor();
            ApplyGameplayCameraPose(camera);
            CoverTable(camera, table);

            // Idle menu: keep the tray in a cheap default, never rebuild play margins.
            // Skip in edit mode — ClearCustomMargins uses Destroy (play-mode only).
            if (!Application.isPlaying)
                return;

            var tray = UnityEngine.Object.FindAnyObjectByType<ProceduralDiceTray>();
            if (tray != null)
                tray.ClearCustomMargins();
        }

        /// <summary>
        /// Active match framing. Syncs dice play zones only while GameplayScreen is shown.
        /// </summary>
        public static void ApplyGameplayCamera()
        {
            var camera = Camera.main;
            if (camera == null)
                return;

            ApplyGameplayClearColor();
            ApplyGameplayCameraPose(camera);
            CoverTable(camera);

            var gameplay = Instance != null && Instance.isActiveAndEnabled ? Instance : null;
            if (gameplay == null)
                return;

            gameplay.SyncBoardPlayZones();
        }

        private static void ApplyGameplayCameraPose(Camera camera)
        {
            var landscape = Screen.width > Screen.height;
            if (landscape)
            {
                // Frame the left play column (screen left → score sheet). No yaw.
                camera.fieldOfView = 40f;
                camera.transform.SetPositionAndRotation(
                    new Vector3(0f, 5.2f, -3.4f),
                    Quaternion.Euler(55f, 0f, 0f));
            }
            else
            {
                // Slightly shallower than top-down so the wood rim reads closer to Pilot's rotateX≈46° plane.
                camera.fieldOfView = 40f;
                camera.transform.SetPositionAndRotation(
                    new Vector3(0f, 5.55f, -2.85f),
                    Quaternion.Euler(58f, 0f, 0f));
            }
        }

        private static void CoverTable(Camera camera, Transform table = null)
        {
            var tableObject = table != null ? table.gameObject : GameObject.Find("Table");
            if (tableObject == null)
                return;

            var planeY = tableObject.transform.position.y;
            var plane = new Plane(Vector3.up, new Vector3(0f, planeY, 0f));
            var minX = float.PositiveInfinity;
            var maxX = float.NegativeInfinity;
            var minZ = float.PositiveInfinity;
            var maxZ = float.NegativeInfinity;
            var hit = false;
            // Dense viewport grid — corner-only rays miss the bottom of tall phone frustums
            // and left a camera-clear strip under Home / Roll.
            for (var y = 0; y <= 8; y++)
            {
                for (var x = 0; x <= 8; x++)
                {
                    var ray = camera.ViewportPointToRay(new Vector3(x / 8f, y / 8f, 0f));
                    if (!plane.Raycast(ray, out var distance))
                        continue;

                    var point = ray.GetPoint(distance);
                    hit = true;
                    if (point.x < minX)
                        minX = point.x;
                    if (point.x > maxX)
                        maxX = point.x;
                    if (point.z < minZ)
                        minZ = point.z;
                    if (point.z > maxZ)
                        maxZ = point.z;
                }
            }

            if (!hit)
                return;

            const float margin = 3.5f;
            var center = tableObject.transform.position;
            var halfX = Mathf.Max(Mathf.Abs(minX - center.x), Mathf.Abs(maxX - center.x)) + margin;
            var halfZ = Mathf.Max(Mathf.Abs(minZ - center.z), Mathf.Abs(maxZ - center.z)) + margin;
            var scale = tableObject.transform.localScale;
            tableObject.transform.localScale = new Vector3(
                Mathf.Max(1f, halfX / 5f),
                scale.y > 0f ? scale.y : 1f,
                Mathf.Max(1f, halfZ / 5f));
        }

        private void FrameDiceZone(bool reapplyCamera = true)
        {
            // Re-applying camera/CoverTable every throw rescales the table and shifts tray walls.
            if (reapplyCamera)
                ApplyGameplayCamera();

            EnsureDicePhysics();
            if (dicePhysics == null)
                return;

            var tray = UnityEngine.Object.FindAnyObjectByType<ProceduralDiceTray>();
            if (tray != null && tray.TryGetCenter(out var trayCenter))
            {
                dicePhysics.PlaceThrowAbove(trayCenter);
                return;
            }

            var board = UnityEngine.Object.FindAnyObjectByType<GameBoardController>();
            if (board != null && board.TryPitCenter(out var pitCenter))
            {
                dicePhysics.PlaceThrowAbove(pitCenter);
                return;
            }

            var camera = Camera.main;
            if (camera == null)
                return;

            var landscape = Screen.width > Screen.height;
            var viewport = landscape ? new Vector3(0.3f, 0.42f, 0f) : new Vector3(0.5f, 0.28f, 0f);
            var ray = camera.ViewportPointToRay(viewport);
            var table = new Plane(Vector3.up, Vector3.zero);
            if (!table.Raycast(ray, out var distance))
                return;

            dicePhysics.PlaceThrowAbove(ray.GetPoint(distance));
        }

        public void SyncBoardPlayZones()
        {
            if (!isActiveAndEnabled || !GameplayPresentation.Active)
                return;

            var board = UnityEngine.Object.FindAnyObjectByType<GameBoardController>();
            if (board == null)
                return;

            // Same selected tray style in bot / online / pass&play / bluetooth.
            board.ApplyPlayerTrayStyle();

            if (!TryComputePlayZones(out var pit, out var shelf))
            {
                board.AdjustBordersToViewport();
                return;
            }

            EnsureTrayBinder();
            if (_trayBinder != null)
            {
                // Gameplay owns the pit rect — binder must not overwrite it in LateUpdate.
                _trayBinder.SetGameplayDriven(true);
                _trayBinder.SetShelfTop(shelf.yMax);
            }

            // Full crate (keep bay + pit) fills spacer; keep is the south board inside that rect.
            var tray = UnityEngine.Object.FindAnyObjectByType<ProceduralDiceTray>();
            if (tray != null)
            {
                var crate = Rect.MinMaxRect(pit.xMin, shelf.yMin, pit.xMax, pit.yMax);
                var keepBand = shelf.height / Mathf.Max(0.001f, crate.height);
                tray.SetKeepBandFraction(keepBand);
                tray.ApplyNormalizedVisibleRect(crate);
            }

            board.ApplyPlayZones(pit, shelf);
            board.AlignKeepBayToTray(shelf.height);

            // Tray mesh moved — refresh white page hole so felt is not covered.
            if (isActiveAndEnabled)
                SyncGameplayPageFills();
        }

        private void EnsureTrayBinder()
        {
            if (_trayBinder == null)
                _trayBinder = GetComponent<TrayUIBinder>();
            if (_trayBinder == null)
                _trayBinder = gameObject.AddComponent<TrayUIBinder>();

            var tray = UnityEngine.Object.FindAnyObjectByType<ProceduralDiceTray>();
            if (_sheetRect != null && tray != null)
                _trayBinder.Bind(_sheetRect, tray, syncNow: false);
        }

        private bool TryComputePlayZones(out Rect pitNorm, out Rect shelfNorm)
        {
            pitNorm = default;
            shelfNorm = default;
            if (Screen.width < 8 || Screen.height < 8)
                return false;

            Canvas.ForceUpdateCanvases();
            var landscape = Screen.width > Screen.height;

            // Crate fills the gap: just under the scorecard → just above Home / Roll.
            float footerTop = landscape ? 0.11f : 0.10f;
            if (_footerRect != null && TryRectToScreenNorm(_footerRect, out var footer))
                footerTop = Mathf.Clamp(footer.yMax, 0.05f, 0.38f);
            else if (_rollRect != null && TryRectToScreenNorm(_rollRect, out var roll))
                footerTop = Mathf.Clamp(roll.yMax, 0.05f, 0.38f);

            float sheetBottom;
            float sheetLeft;
            if (_sheetRect != null && TryRectToScreenNorm(_sheetRect, out var sheet))
            {
                sheetBottom = sheet.yMin;
                sheetLeft = sheet.xMin;
            }
            else
            {
                sheetBottom = landscape ? 0.2f : 0.5f;
                sheetLeft = landscape ? 0.64f : 0f;
            }

            // Free band under scorecard → above Home/Roll. Authored tray then refines
            // in screen space (with north clearance) against this rect.
            const float gapBelowSheet = 0.010f;
            const float gapAboveFooter = 0.008f;
            const float shelfFrac = 0.22f;

            float left;
            float right;
            float crateBottom;
            float crateTop;

            // Vertical always from sheet/footer — BoardSpacer must not shrink the band.
            crateBottom = footerTop + gapAboveFooter;
            crateTop = Mathf.Clamp(sheetBottom - gapBelowSheet, crateBottom + 0.20f, 0.92f);

            if (landscape)
            {
                // Tray sits left of the scorecard column.
                left = 0.02f;
                right = Mathf.Clamp(sheetLeft - 0.02f, left + 0.32f, 0.72f);
            }
            else if (_sheetRect != null && TryRectToScreenNorm(_sheetRect, out var sheetNorm))
            {
                // Portrait: match scorecard width so rails don't stick past the sheet.
                var insetX = Mathf.Max(0.010f, sheetNorm.width * 0.02f);
                left = Mathf.Clamp01(sheetNorm.xMin + insetX);
                right = Mathf.Clamp01(sheetNorm.xMax - insetX);
            }
            else if (_boardSpacerRect != null && TryRectToScreenNorm(_boardSpacerRect, out var spacer)
                && spacer.width > 0.2f && spacer.height > 0.12f)
            {
                var insetX = spacer.width * 0.02f;
                left = Mathf.Clamp01(spacer.xMin + insetX);
                right = Mathf.Clamp01(spacer.xMax - insetX);
            }
            else
            {
                left = 0.06f;
                right = 0.94f;
            }

            if (right - left < 0.18f || crateTop - crateBottom < 0.20f)
                return false;

            var crateHeight = crateTop - crateBottom;
            var shelfHeight = Mathf.Clamp(crateHeight * shelfFrac, 0.055f, 0.11f);
            var shelfBottom = crateBottom;
            var shelfTop = shelfBottom + shelfHeight;
            // Pit starts at the keep bay's north face (shelf IS the south board).
            var pitBottom = shelfTop;
            var pitTop = crateTop;
            if (pitTop - pitBottom < 0.14f)
            {
                shelfHeight = Mathf.Max(0.05f, crateHeight - 0.14f);
                shelfTop = shelfBottom + shelfHeight;
                pitBottom = shelfTop;
            }

            if (shelfTop <= shelfBottom || pitTop <= pitBottom)
                return false;

            _playLeft = left;
            _playRight = right;
            shelfNorm = Rect.MinMaxRect(left, shelfBottom, right, shelfTop);
            pitNorm = Rect.MinMaxRect(left, pitBottom, right, pitTop);
            return pitNorm.height >= 0.14f && shelfNorm.height >= 0.05f;
        }

        private void StyleOpaqueHudPanels()
        {
            if (_sheetImage == null && _sheetRect != null)
                _sheetImage = _sheetRect.GetComponent<Image>();
            if (_sheetImage != null)
            {
                _sheetImage.sprite = UiFactory.PilotPanelSprite;
                _sheetImage.type = Image.Type.Sliced;
                _sheetImage.color = SheetBodyColor;
                ApplyScorecardBottomEdge(_sheetImage.gameObject);
            }

            if (_scoreStripTray == null && _scoreStripRect != null)
                _scoreStripTray = _scoreStripRect.GetComponent<Image>();
            if (_scoreStripTray != null)
            {
                // Chips float over the table — never a cream/white tray behind badges.
                _scoreStripTray.sprite = UiFactory.SolidSprite;
                _scoreStripTray.type = Image.Type.Simple;
                EnsureHeaderTrayTransparent();
            }
        }

        private void StripScoreSheetExtras()
        {
            if (_sheetRect == null)
                return;

            DestroyChild(_sheetRect, "BonusTrack");
            DestroyChild(_sheetRect, "Totals");
            DestroyChild(_sheetRect, "Section_Яцзы");

            var columns = _sheetRect.Find("ScoreGrid") ?? _sheetRect.Find("Columns");
            if (columns != null)
            {
                for (var i = 0; i < columns.childCount; i++)
                {
                    var column = columns.GetChild(i);
                    DestroyChild(column, "Section_Верхняя секция");
                    DestroyChild(column, "Section_Нижняя секция");
                }
            }

            upperScoreText = null;
            upperBonusText = null;
            totalScoreText = null;
        }

        private void RestyleScoreValueCells()
        {
            if (scoreRows == null)
                return;

            for (var index = 0; index < scoreRows.Count; index++)
            {
                var row = scoreRows[index];
                if (row?.rowButton == null || row.scoreValueText == null)
                    continue;

                row.valuePlate = null;
                var outline = row.rowButton.GetComponent<Outline>();
                if (outline != null)
                    outline.enabled = false;

                var plate = row.rowButton.transform.Find("ValuePlate");
                if (plate != null)
                {
                    // Migrate legacy value labels out of the dark plate onto the row.
                    if (row.scoreValueText.transform.parent == plate)
                        row.scoreValueText.transform.SetParent(row.rowButton.transform, false);
                    var image = plate.GetComponent<Image>();
                    if (image != null)
                    {
                        image.enabled = false;
                        image.color = Color.clear;
                    }

                    plate.gameObject.SetActive(false);
                }

                var layout = row.rowButton.GetComponent<HorizontalLayoutGroup>();
                if (layout != null)
                {
                    layout.padding = new RectOffset(10, 10, 4, 4);
                    layout.childAlignment = TextAnchor.MiddleLeft;
                    layout.childForceExpandWidth = false;
                }

                var name = row.rowButton.transform.Find("Name");
                if (name != null)
                {
                    var nameElement = name.GetComponent<LayoutElement>();
                    if (nameElement != null)
                        nameElement.flexibleWidth = 1f;
                }

                var valueElement = row.scoreValueText.GetComponent<LayoutElement>();
                if (valueElement == null)
                    valueElement = row.scoreValueText.gameObject.AddComponent<LayoutElement>();
                valueElement.flexibleWidth = 0f;
                valueElement.minWidth = 36f;
                valueElement.preferredWidth = 52f;

                row.scoreValueText.alignment = TextAlignmentOptions.Right;
                row.scoreValueText.enableAutoSizing = false;
                row.scoreValueText.transform.SetAsLastSibling();
            }
        }

        private static void DestroyChild(Transform parent, string childName)
        {
            var child = parent.Find(childName);
            if (child != null)
                UnityEngine.Object.Destroy(child.gameObject);
        }

        private static bool TryRectToScreenNorm(RectTransform rect, out Rect norm)
        {
            norm = default;
            if (rect == null)
                return false;

            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            var canvas = rect.GetComponentInParent<Canvas>();
            Camera eventCamera = null;
            if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                eventCamera = canvas.worldCamera != null ? canvas.worldCamera : Camera.main;

            var minX = float.PositiveInfinity;
            var maxX = float.NegativeInfinity;
            var minY = float.PositiveInfinity;
            var maxY = float.NegativeInfinity;
            for (var index = 0; index < 4; index++)
            {
                var screen = RectTransformUtility.WorldToScreenPoint(eventCamera, corners[index]);
                if (screen.x < minX)
                    minX = screen.x;
                if (screen.x > maxX)
                    maxX = screen.x;
                if (screen.y < minY)
                    minY = screen.y;
                if (screen.y > maxY)
                    maxY = screen.y;
            }

            if (Screen.width < 1 || Screen.height < 1)
                return false;

            norm = Rect.MinMaxRect(
                Mathf.Clamp01(minX / Screen.width),
                Mathf.Clamp01(minY / Screen.height),
                Mathf.Clamp01(maxX / Screen.width),
                Mathf.Clamp01(maxY / Screen.height));
            return norm.width > 0.02f && norm.height > 0.02f;
        }

        private Transform CreateColumn(Transform parent)
        {
            var column = new GameObject("Column", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            column.layer = gameObject.layer;
            column.transform.SetParent(parent, false);
            var layout = column.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            // Footers (bonus bar / YADZY) stay a fixed 49px; only the six score cells grow.
            layout.childForceExpandHeight = false;
            var element = column.GetComponent<LayoutElement>();
            element.flexibleWidth = 1f;
            element.flexibleHeight = 1f;
            return column.transform;
        }

        private void AddColumnRows(Transform column, YahtzeeCategory[] categories)
        {
            for (var index = 0; index < categories.Length; index++)
                scoreRows.Add(CreateScoreRow(column, categories[index], index));
        }

        private void LockYahtzeeFooterRow()
        {
            for (var index = 0; index < scoreRows.Count; index++)
            {
                var row = scoreRows[index];
                if (row?.rowButton == null || row.category != YahtzeeCategory.Yahtzee)
                    continue;

                row.rowButton.gameObject.name = "BtnCategory_YADZY";
                var element = row.rowButton.GetComponent<LayoutElement>();
                if (element == null)
                    continue;

                element.flexibleHeight = 0f;
                element.minHeight = 49f;
                element.preferredHeight = 49f;
            }
        }

        private void CreateUpperBonusBar(Transform column)
        {
            var bar = new GameObject("BonusInfo", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            bar.layer = gameObject.layer;
            bar.transform.SetParent(column, false);

            var layout = bar.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 8, 8);
            layout.spacing = 5f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var element = bar.GetComponent<LayoutElement>();
            element.minHeight = 49f;
            element.preferredHeight = 49f;
            element.flexibleHeight = 0f;
            element.flexibleWidth = 1f;

            var top = new GameObject("BonusTop", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            top.layer = gameObject.layer;
            top.transform.SetParent(bar.transform, false);
            var topLayout = top.GetComponent<HorizontalLayoutGroup>();
            topLayout.spacing = 6f;
            topLayout.childAlignment = TextAnchor.MiddleCenter;
            topLayout.childControlWidth = true;
            topLayout.childControlHeight = true;
            topLayout.childForceExpandWidth = false;
            topLayout.childForceExpandHeight = false;
            var topElement = top.GetComponent<LayoutElement>();
            topElement.minHeight = 15f;
            topElement.preferredHeight = 15f;
            topElement.flexibleHeight = 0f;
            topElement.flexibleWidth = 1f;

            var labelColor = new Color(0.420f, 0.447f, 0.502f, 1f);
            var rewardColor = new Color(0.710f, 0.384f, 0.118f, 1f);
            _upperBonusLabel = UiFactory.CreateFigmaLabel(
                top.transform,
                "BonusLabel",
                GameText.Format("ui.gameplay.upper_bonus", 0, Scorecard.UpperBonusThreshold),
                10f,
                FontWeight.Regular,
                labelColor,
                TextAlignmentOptions.MidlineLeft);
            _upperBonusLabel.fontSize = 10f;
            _upperBonusLabel.overflowMode = TextOverflowModes.Ellipsis;
            _upperBonusLabel.textWrappingMode = TextWrappingModes.NoWrap;
            var labelElement = _upperBonusLabel.gameObject.AddComponent<LayoutElement>();
            labelElement.flexibleWidth = 1f;
            labelElement.minHeight = 15f;
            labelElement.preferredHeight = 15f;

            _upperBonusReward = UiFactory.CreateFigmaLabel(
                top.transform,
                "BonusReward",
                "+" + Scorecard.UpperBonusValue.ToString(CultureInfo.InvariantCulture),
                11f,
                FontWeight.Regular,
                rewardColor,
                TextAlignmentOptions.MidlineRight);
            _upperBonusReward.fontSize = 11f;
            _upperBonusReward.textWrappingMode = TextWrappingModes.NoWrap;
            var rewardElement = _upperBonusReward.gameObject.AddComponent<LayoutElement>();
            rewardElement.flexibleWidth = 0f;
            rewardElement.minWidth = 28f;
            rewardElement.preferredWidth = 32f;
            rewardElement.minHeight = 15f;

            var trackGo = new GameObject("BonusTrack", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            trackGo.layer = gameObject.layer;
            trackGo.transform.SetParent(bar.transform, false);
            var trackImage = trackGo.GetComponent<Image>();
            trackImage.color = new Color(0.898f, 0.906f, 0.922f, 1f);
            trackImage.raycastTarget = false;
            UiFactory.EnsureRoundedImage(trackGo).Configure(2f, 160, 16, false);
            var trackElement = trackGo.GetComponent<LayoutElement>();
            trackElement.minHeight = 4f;
            trackElement.preferredHeight = 4f;
            trackElement.flexibleHeight = 0f;
            trackElement.flexibleWidth = 1f;

            var fillGo = new GameObject("BonusFill", typeof(RectTransform), typeof(Image));
            fillGo.layer = gameObject.layer;
            fillGo.transform.SetParent(trackGo.transform, false);
            var fillImage = fillGo.GetComponent<Image>();
            fillImage.color = new Color(0.624f, 0.706f, 0.949f, 1f);
            fillImage.raycastTarget = false;
            UiFactory.EnsureRoundedImage(fillGo).Configure(2f, 160, 16, false);
            _upperBonusFill = fillGo.GetComponent<RectTransform>();
            _upperBonusFill.anchorMin = Vector2.zero;
            _upperBonusFill.anchorMax = new Vector2(0f, 1f);
            _upperBonusFill.offsetMin = Vector2.zero;
            _upperBonusFill.offsetMax = Vector2.zero;
            fillGo.SetActive(false);
        }

        private void RefreshUpperBonus(Scorecard sheet)
        {
            if (_upperBonusLabel == null)
                return;

            var card = sheet ?? _scorecard;
            var sum = card != null ? card.GetUpperSectionScore() : 0;
            var threshold = Scorecard.UpperBonusThreshold;
            _upperBonusLabel.text = GameText.Format("ui.gameplay.upper_bonus", sum, threshold);
            _upperBonusLabel.fontSize = 10f;
            _upperBonusLabel.fontWeight = FontWeight.Regular;
            if (_upperBonusReward != null)
            {
                _upperBonusReward.text = "+" + Scorecard.UpperBonusValue.ToString(CultureInfo.InvariantCulture);
                _upperBonusReward.fontSize = 11f;
                _upperBonusReward.fontWeight = FontWeight.Regular;
                _upperBonusReward.color = new Color(0.710f, 0.384f, 0.118f, 1f);
            }

            if (_upperBonusFill == null)
                return;

            var progress = threshold <= 0 ? 1f : Mathf.Clamp01(sum / (float)threshold);
            _upperBonusFill.gameObject.SetActive(progress > 0.001f);
            _upperBonusFill.anchorMax = new Vector2(progress, 1f);
        }

        private ScoreRowUI CreateScoreRow(Transform parent, YahtzeeCategory category, int stripe)
        {
            var prefabCell = UiFactory.CreateScoreCell(parent, category.ToString());
            if (prefabCell != null)
                return BindScoreRowFromPrefab(prefabCell, category, stripe);

            var rowObject = new GameObject(category.ToString(), typeof(RectTransform), typeof(Image), typeof(Button), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            rowObject.layer = gameObject.layer;
            rowObject.transform.SetParent(parent, false);
            var background = rowObject.GetComponent<Image>();
            background.color = RowStripeA;
            background.raycastTarget = true;
            UiFactory.EnsureRoundedImage(rowObject).Configure(12f, 96, 48, false);

            var rowButton = rowObject.GetComponent<Button>();
            rowButton.targetGraphic = background;
            rowButton.transition = Selectable.Transition.None;

            var rowLayout = rowObject.GetComponent<HorizontalLayoutGroup>();
            // Figma score cell: px-12, content vertically centered, icon/name left-aligned.
            rowLayout.padding = new RectOffset(12, 12, 0, 0);
            rowLayout.spacing = 6f;
            rowLayout.childAlignment = TextAnchor.MiddleLeft;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = false;
            rowLayout.childForceExpandWidth = false;
            rowLayout.childForceExpandHeight = false;

            var rowElement = rowObject.GetComponent<LayoutElement>();
            rowElement.minWidth = 0f;
            rowElement.preferredWidth = -1f;
            rowElement.flexibleWidth = 1f;
            rowElement.flexibleHeight = 1f;
            rowElement.minHeight = 48.5f;
            rowElement.preferredHeight = 48.5f;

            // Left meta: icon over category name (Figma cell).
            var meta = new GameObject("Meta", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            meta.layer = gameObject.layer;
            meta.transform.SetParent(rowObject.transform, false);
            var metaLayout = meta.GetComponent<VerticalLayoutGroup>();
            metaLayout.spacing = 2f;
            metaLayout.padding = new RectOffset(0, 0, 0, 0);
            metaLayout.childAlignment = TextAnchor.UpperLeft;
            metaLayout.childControlWidth = true;
            metaLayout.childControlHeight = true;
            metaLayout.childForceExpandWidth = false;
            metaLayout.childForceExpandHeight = false;
            var metaElement = meta.GetComponent<LayoutElement>();
            metaElement.flexibleWidth = 1f;
            metaElement.minWidth = 0f;
            metaElement.preferredWidth = -1f;
            metaElement.minHeight = 37f;
            metaElement.preferredHeight = 37f;
            metaElement.flexibleHeight = 0f;

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            iconGo.layer = gameObject.layer;
            iconGo.transform.SetParent(meta.transform, false);
            var icon = iconGo.GetComponent<Image>();
            icon.sprite = CategoryIconSprite(category);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.color = Color.white;
            ApplyCategoryIconSize(icon, category);

            var caption = UiFactory.CreateFigmaLabel(
                meta.transform,
                "Name",
                CategoryLabel(category),
                10f,
                FontWeight.Medium,
                UIThemeConfig.TextMuted,
                TextAlignmentOptions.MidlineLeft);
            var captionElement = caption.gameObject.AddComponent<LayoutElement>();
            captionElement.flexibleWidth = 1f;
            captionElement.minHeight = 15f;
            captionElement.preferredHeight = 15f;
            caption.overflowMode = TextOverflowModes.Ellipsis;
            caption.textWrappingMode = TextWrappingModes.NoWrap;
            caption.fontSize = 10f;

            var value = UiFactory.CreateFigmaLabel(
                rowObject.transform,
                "Value",
                string.Empty,
                18f,
                FontWeight.Bold,
                ScoreIdleColor,
                TextAlignmentOptions.MidlineRight);
            value.enableAutoSizing = false;
            var valueElement = value.gameObject.AddComponent<LayoutElement>();
            valueElement.minWidth = 36f;
            valueElement.preferredWidth = 48f;
            valueElement.flexibleWidth = 0f;
            valueElement.minHeight = 28f;

            return new ScoreRowUI
            {
                category = category,
                rowButton = rowButton,
                rowBackground = background,
                valuePlate = null,
                categoryIcon = icon,
                scoreValueText = value,
                nameLabel = caption,
                stripe = stripe
            };
        }

        private ScoreRowUI BindScoreRowFromPrefab(GameObject rowObject, YahtzeeCategory category, int stripe)
        {
            var background = rowObject.GetComponent<Image>();
            if (background != null)
            {
                background.color = RowStripeA;
                background.raycastTarget = true;
                UiFactory.EnsureRoundedImage(rowObject).Configure(12f, 96, 48, false);
            }

            var rowButton = rowObject.GetComponent<Button>() ?? rowObject.AddComponent<Button>();
            if (background != null)
                rowButton.targetGraphic = background;
            rowButton.transition = Selectable.Transition.None;

            var rowLayout = rowObject.GetComponent<HorizontalLayoutGroup>();
            if (rowLayout != null)
            {
                rowLayout.padding = new RectOffset(12, 12, 0, 0);
                rowLayout.spacing = 6f;
                rowLayout.childAlignment = TextAnchor.MiddleLeft;
                rowLayout.childControlWidth = true;
                rowLayout.childControlHeight = true;
                rowLayout.childForceExpandWidth = false;
                rowLayout.childForceExpandHeight = false;
            }

            var rowElement = rowObject.GetComponent<LayoutElement>() ?? rowObject.AddComponent<LayoutElement>();
            rowElement.minWidth = 0f;
            rowElement.preferredWidth = -1f;
            rowElement.flexibleWidth = 1f;
            rowElement.flexibleHeight = 1f;
            rowElement.minHeight = 48.5f;
            rowElement.preferredHeight = 48.5f;

            var meta = rowObject.transform.Find("Meta");
            if (meta != null)
            {
                var metaLe = meta.GetComponent<LayoutElement>() ?? meta.gameObject.AddComponent<LayoutElement>();
                metaLe.minWidth = 0f;
                metaLe.preferredWidth = -1f;
                metaLe.flexibleWidth = 1f;

                var metaLayout = meta.GetComponent<VerticalLayoutGroup>();
                if (metaLayout != null)
                {
                    metaLayout.spacing = 2f;
                    metaLayout.padding = new RectOffset(0, 0, 0, 0);
                    metaLayout.childAlignment = TextAnchor.UpperLeft;
                    metaLayout.childControlWidth = true;
                    metaLayout.childControlHeight = true;
                    metaLayout.childForceExpandWidth = false;
                    metaLayout.childForceExpandHeight = false;
                }
            }

            var icon = rowObject.transform.Find("Meta/Icon")?.GetComponent<Image>();
            if (icon != null)
            {
                icon.sprite = CategoryIconSprite(category);
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                icon.color = Color.white;
                ApplyCategoryIconSize(icon, category);
            }

            var caption = rowObject.transform.Find("Meta/Name")?.GetComponent<TextMeshProUGUI>();
            if (caption != null)
            {
                caption.text = CategoryLabel(category);
                caption.fontSize = 10f;
                caption.fontWeight = FontWeight.Medium;
                caption.color = UIThemeConfig.TextMuted;
                caption.alignment = TextAlignmentOptions.MidlineLeft;
                caption.overflowMode = TextOverflowModes.Ellipsis;
                caption.textWrappingMode = TextWrappingModes.NoWrap;
            }

            var value = rowObject.transform.Find("Value")?.GetComponent<TextMeshProUGUI>();
            if (value != null)
            {
                value.text = string.Empty;
                value.fontSize = 18f;
                value.fontWeight = FontWeight.Bold;
                value.color = ScoreIdleColor;
                value.alignment = TextAlignmentOptions.MidlineRight;
                value.enableAutoSizing = false;
            }

            return new ScoreRowUI
            {
                category = category,
                rowButton = rowButton,
                rowBackground = background,
                valuePlate = null,
                categoryIcon = icon,
                scoreValueText = value,
                nameLabel = caption,
                stripe = stripe
            };
        }

        private TextMeshProUGUI CreateStatChip(Transform parent, string caption, string value)
        {
            var chip = new GameObject(caption, typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            chip.layer = gameObject.layer;
            chip.transform.SetParent(parent, false);
            var chipImage = chip.GetComponent<Image>();
            chipImage.sprite = UiFactory.RoundSprite;
            chipImage.type = Image.Type.Sliced;
            chipImage.color = StatChipColor;
            chipImage.raycastTarget = false;

            var layout = chip.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            layout.padding = new RectOffset(8, 8, 2, 2);

            var element = chip.GetComponent<LayoutElement>();
            element.flexibleWidth = 1f;
            element.minHeight = 34f;

            var name = UiFactory.CreateAutoLabel(chip.transform, "Name", caption, TextAlignmentOptions.MidlineLeft);
            name.color = UiFactory.MutedText;
            var nameElement = name.gameObject.AddComponent<LayoutElement>();
            nameElement.flexibleWidth = 1f;

            var number = UiFactory.CreateAutoLabel(chip.transform, "Value", value, TextAlignmentOptions.MidlineRight);
            number.fontStyle = FontStyles.Bold;
            var numberElement = number.gameObject.AddComponent<LayoutElement>();
            numberElement.minWidth = 28f;
            numberElement.preferredWidth = 44f;
            numberElement.flexibleWidth = 0f;
            return number;
        }

        private static string CategoryLabel(YahtzeeCategory category)
        {
            switch (category)
            {
                case YahtzeeCategory.Ones: return GameText.Get("ui.categories.ones");
                case YahtzeeCategory.Twos: return GameText.Get("ui.categories.twos");
                case YahtzeeCategory.Threes: return GameText.Get("ui.categories.threes");
                case YahtzeeCategory.Fours: return GameText.Get("ui.categories.fours");
                case YahtzeeCategory.Fives: return GameText.Get("ui.categories.fives");
                case YahtzeeCategory.Sixes: return GameText.Get("ui.categories.sixes");
                case YahtzeeCategory.ThreeOfAKind: return GameText.Get("ui.categories.three_of_a_kind");
                case YahtzeeCategory.FourOfAKind: return GameText.Get("ui.categories.four_of_a_kind");
                case YahtzeeCategory.FullHouse: return GameText.Get("ui.categories.full_house");
                case YahtzeeCategory.SmallStraight: return GameText.Get("ui.categories.small_straight");
                case YahtzeeCategory.LargeStraight: return GameText.Get("ui.categories.large_straight");
                case YahtzeeCategory.Yahtzee: return GameText.Get("ui.categories.yahtzee");
                case YahtzeeCategory.Chance: return GameText.Get("ui.categories.chance");
                default: return category.ToString();
            }
        }

        public override void Show()
        {
            base.Show();
            GameplayPresentation.SetActive(true);
            // Stale Offline block sits under Gameplay on the root canvas and shows through
            // transparent areas ("Проверьте интернет" behind the scorecard).
            if (NetworkManager.Instance == null || !NetworkManager.Instance.ActiveMatchId.HasValue)
                FeedbackOverlay.Instance?.DismissForLocalPlay();

            // Cheap scaler/stretch first so bot/handoff modals measure correctly this frame.
            var canvas = GetComponentInParent<Canvas>();
            ExpandGameplayCanvas(canvas);
            FitGameplayCanvas(canvas);
            StretchFull(transform as RectTransform);

            if (NeedsLocaleRefresh)
            {
                RefreshLocalizedHud();
                MarkBuiltLocale();
            }

            BindRows();
            // Session UI (bot difficulty / pass handoff) before heavy board layout.
            BeginSession();

            // ApplyPlatformLayout + FrameDiceZone are the 1–2s hitch — run next LateUpdate.
            _layoutQueued = true;

            var board = UnityEngine.Object.FindAnyObjectByType<GameBoardController>();
            if (board != null)
                board.ApplyPlayerTrayStyle(force: false);
        }

        /// <summary>
        /// Build bot-difficulty + turn-handoff overlays while the player is still in menus
        /// so the first Offline→Gameplay click does not Instantiate/style them on the click frame.
        /// </summary>
        public void PrewarmLocalOverlays()
        {
            EnsureBotDifficulty();
            EnsureHandoffOverlay();
        }

        public override void Hide(bool sanitizeRegistry = true)
        {
            GameplayPresentation.SetActive(false);
            _layoutQueued = false;
            _zonesQueued = false;
            // Gameplay switches CanvasScaler to Pilot 375×840. Restore menu 1080 ref
            // before MainMenu/OnEnable restyles icons & TMP — otherwise everything blows up.
            var canvas = GetComponentInParent<Canvas>();
            UiFactory.FitCanvas(canvas);
            RestoreCanvasSafeArea(canvas);
            base.Hide(sanitizeRegistry);
        }

        private void OnEnable()
        {
            NetworkManager.OnDiceRolledEvent += HandleDiceRolled;
            NetworkManager.OnDiceHeld += HandleDiceHeld;
            DieSelectable.SelectionChanged += OnDieSelectionChanged;
            NetworkManager.OnTurnChanged += HandleTurnChanged;
            NetworkManager.OnMatchStarted += HandleMatchStarted;
            NetworkManager.OnMatchStateCaughtUp += HandleMatchState;
            NetworkManager.OnOpponentDisconnected += HandleOpponentDisconnected;
            NetworkManager.OnPlayerReplacedByBot += HandleReplacedByBot;
            NetworkManager.OnPlayerLeft += HandlePlayerLeft;
            NetworkManager.OnPlayerReconnected += HandlePlayerReconnected;
            NetworkManager.OnMatchOver += HandleMatchOver;
            LocalNetworkManager.Instance.LocalDiceRolled += HandleLocalDice;
            LocalNetworkManager.Instance.LocalDiceHeld += HandleLocalHold;
            LocalNetworkManager.Instance.LocalCategorySelected += HandleLocalScore;
            LocalNetworkManager.Instance.LocalPlayerLeft += HandleLocalPlayerLeft;
            LocalNetworkManager.Instance.LocalPlayerRejoined += HandleLocalPlayerRejoined;
            LocalNetworkManager.Instance.MatchAborted += HandleLocalMatchAborted;
            if (BluetoothNetworkManager.IsSupported)
            {
                var radio = BluetoothNetworkManager.Instance;
                radio.DiceRolled += HandleBluetoothDice;
                radio.DiceHeld += HandleBluetoothHold;
                radio.CategorySelected += HandleBluetoothScore;
            }
            WireGameplayButtons();
        }

        private void OnDisable()
        {
            NetworkManager.OnDiceRolledEvent -= HandleDiceRolled;
            NetworkManager.OnDiceHeld -= HandleDiceHeld;
            DieSelectable.SelectionChanged -= OnDieSelectionChanged;
            DieSelectable.ClicksEnabled = true;
            NetworkManager.OnTurnChanged -= HandleTurnChanged;
            NetworkManager.OnMatchStarted -= HandleMatchStarted;
            NetworkManager.OnMatchStateCaughtUp -= HandleMatchState;
            NetworkManager.OnOpponentDisconnected -= HandleOpponentDisconnected;
            NetworkManager.OnPlayerReplacedByBot -= HandleReplacedByBot;
            NetworkManager.OnPlayerLeft -= HandlePlayerLeft;
            NetworkManager.OnPlayerReconnected -= HandlePlayerReconnected;
            NetworkManager.OnMatchOver -= HandleMatchOver;
            if (LocalNetworkManager.HasInstance)
            {
                LocalNetworkManager.Instance.LocalDiceRolled -= HandleLocalDice;
                LocalNetworkManager.Instance.LocalDiceHeld -= HandleLocalHold;
                LocalNetworkManager.Instance.LocalCategorySelected -= HandleLocalScore;
                LocalNetworkManager.Instance.LocalPlayerLeft -= HandleLocalPlayerLeft;
                LocalNetworkManager.Instance.LocalPlayerRejoined -= HandleLocalPlayerRejoined;
                LocalNetworkManager.Instance.MatchAborted -= HandleLocalMatchAborted;
            }

            if (BluetoothNetworkManager.HasInstance)
            {
                var radio = BluetoothNetworkManager.Instance;
                radio.DiceRolled -= HandleBluetoothDice;
                radio.DiceHeld -= HandleBluetoothHold;
                radio.CategorySelected -= HandleBluetoothScore;
            }

            UnwireGameplayButtons();

            // Safety if the object is disabled without Hide() — keep 3D systems idle in menus.
            if (Instance == this)
                GameplayPresentation.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
                GameplayPresentation.SetActive(false);
            }
        }

        public void InitializeMatchMode(bool online, string matchId)
        {
            RetirePlay();
            PassAndPlayManager.Close();
            if (LocalNetworkManager.HasInstance)
                LocalNetworkManager.Instance.StopSession();
            if (BluetoothNetworkManager.HasInstance)
                BluetoothNetworkManager.Instance.StopSession();

            SetHandoffVisible(false);
            _botTurn = false;
            _busy = false;
            _hasSelection = false;
            _tableMode = TableMode.Bot;

            var matchNumber = 0;
            var hasMatch = online
                && int.TryParse(matchId, NumberStyles.Integer, CultureInfo.InvariantCulture, out matchNumber)
                && matchNumber > 0;
            _online = hasMatch;
            _seenMatchId = hasMatch ? -1 : 0;
        }

        private bool ActionsLocked => _waitingDisconnect;

        public void UpdateUI(Scorecard scorecard, int[] currentDice, int rollsLeft)
        {
            var canControl = _ourTurn && !_busy && !_botTurn && !ActionsLocked;
            // Tutorial holds are scripted. A manual keep or release changes which
            // dice the next throw actually rolls and breaks the lesson.
            DieSelectable.ClicksEnabled = canControl && !_tutorial && rollsLeft > 0 && rollsLeft < RollsPerTurn;
            var sheet = scorecard ?? _scorecard;
            var dice = currentDice ?? Array.Empty<int>();
            var canScore = dice.Length == DiceGameEngine.DiceCount;
            _dice = dice;
            _rollsLeft = rollsLeft;
            if (!canScore || _botTurn || !_ourTurn || ActionsLocked)
                _hasSelection = false;

            var selectedOpen = false;
            for (var index = 0; index < scoreRows.Count; index++)
            {
                var row = scoreRows[index];
                if (row == null)
                    continue;

                int? committed = null;
                if (sheet.Scores.TryGetValue(row.category, out var stored))
                    committed = stored;

                var tutorialTarget = _tutorial
                    && CurrentTutorialStep() != null
                    && row.category == CurrentTutorialStep().Category
                    && !committed.HasValue;
                var selected = _hasSelection && row.category == _selectedCategory && !committed.HasValue;
                if (selected)
                    selectedOpen = true;

                if (committed.HasValue)
                {
                    PaintRow(row, selected, true, tutorialTarget, false);
                    WriteScore(row.scoreValueText, committed.Value, CommittedScoreColor, true, false);
                    if (row.rowButton != null)
                        row.rowButton.interactable = false;
                    continue;
                }

                if (canScore && (_ourTurn || _botTurn) && !ActionsLocked)
                {
                    var hint = DiceGameEngine.CalculateScore(row.category, dice, _shownSheet ?? _scorecard);
                    var valuable = hint > 0;
                    // Tutorial: orange marks only the row this lesson asks to score.
                    // Other modes still highlight every cell that would score points.
                    var scoreHint = valuable && !_tutorial;
                    var active = scoreHint || selected || tutorialTarget;
                    PaintRow(row, selected, false, tutorialTarget, scoreHint);
                    var hintColor = active ? UIThemeConfig.ScoreHint : ScoreIdleColor;
                    WriteScore(row.scoreValueText, hint, hintColor, false, scoreHint);
                    if (row.rowButton != null)
                    {
                        var canPick = canControl;
                        if (_tutorial)
                            canPick = canPick && tutorialTarget;
                        row.rowButton.interactable = canPick;
                    }
                    continue;
                }

                PaintRow(row, selected, false, tutorialTarget, false);

                // Figma idle cells show muted numeric 0 (#9CA3AF).
                WriteScore(row.scoreValueText, 0, ScoreIdleColor, false, false);

                if (row.rowButton != null)
                    row.rowButton.interactable = false;
            }

            if (!selectedOpen)
                _hasSelection = false;

            if (_commitLabel != null)
            {
                _commitLabel.text = _hasSelection
                    ? GameText.Format("ui.gameplay.commit_category", CategoryLabel(_selectedCategory))
                    : GameText.Get("ui.gameplay.commit");
            }

            if (_commitButton != null)
            {
                var showCommit = _hasSelection && canControl && canScore;
                if (_commitButton.gameObject.activeSelf != showCommit)
                    _commitButton.gameObject.SetActive(showCommit);
                _commitButton.interactable = showCommit;
                SyncCommitSoftGlow(showCommit);
            }

            if (_tutorial)
                PlaceTutorialBanner();
            RaiseCommitOverTutorialHint();

            var opponentTurn = OpponentIsPlaying() || ActionsLocked;
            RefreshRollChrome(rollsLeft, AnyDieKept(), opponentTurn);
            if (rollDiceButton != null)
            {
                if (rollDiceButton.gameObject.activeSelf == opponentTurn)
                    rollDiceButton.gameObject.SetActive(!opponentTurn);
                // After both rerolls (rollsLeft == 0) the button stays visible but disabled/gray.
                rollDiceButton.interactable = !opponentTurn && !_busy && rollsLeft > 0 && !ActionsLocked;
            }

            if (_opponentTurnLabel != null)
            {
                // Occupy the same flex slot as BtnRoll so BtnHome (exit) stays put.
                var labelLe = _opponentTurnLabel.GetComponent<LayoutElement>();
                if (labelLe != null)
                {
                    labelLe.flexibleWidth = 1f;
                    labelLe.minHeight = UiFactory.PilotPx(60f);
                    labelLe.preferredHeight = UiFactory.PilotPx(60f);
                    labelLe.ignoreLayout = false;
                }

                if (_opponentTurnLabel.gameObject.activeSelf != opponentTurn)
                _opponentTurnLabel.gameObject.SetActive(opponentTurn);
            }

            RefreshUpperBonus(sheet);
            RefreshScoreboard();
            Canvas.ForceUpdateCanvases();
            FitCategoryFonts();
            FitRollButtonFont();
            if (_scoreStrip != null)
                _scoreStrip.FitText();
        }

        private void RefreshScoreboard()
        {
            if (_scoreStrip == null)
                return;

            var slots = new PlayerScoreSlot[PlayerScoreStrip.Capacity];
            if (_tableMode == TableMode.PassAndPlay && PassAndPlayManager.Active != null)
            {
                var match = PassAndPlayManager.Active;
                for (var index = 0; index < match.PlayerCount && index < slots.Length; index++)
                {
                    var active = !match.AwaitingHandoff && !match.MatchOver && index == match.CurrentIndex;
                    slots[index] = new PlayerScoreSlot
                    {
                        Name = match.NameOf(index),
                        Score = match.Sheets[index].GetTotalScore(),
                        Visible = true,
                        Active = active,
                        // Keep seat order stable — do not treat "whose turn" as Local.
                        Local = false,
                        // Pass & Play has no turn deadline — hide clock.
                        ClockSeconds = -1
                    };
                }

                _scoreStrip.Show(slots, placeLocalFirst: false);
                return;
            }

            if (_tableMode == TableMode.Bluetooth && BluetoothNetworkManager.HasInstance && BluetoothNetworkManager.Instance.InMatch)
            {
                var radio = BluetoothNetworkManager.Instance;
                for (var index = 0; index < radio.PlayerCount && index < slots.Length; index++)
                {
                    var sheet = radio.SheetForSeat(index);
                    var active = radio.TurnSeat == index;
                    slots[index] = new PlayerScoreSlot
                    {
                        Name = radio.NameOf(index),
                        Score = sheet.GetTotalScore(),
                        Visible = true,
                        Active = active,
                        Local = index == radio.LocalSeat,
                        ClockSeconds = TurnClockSecondsForSeat(active, isBot: false)
                    };
                }

                _scoreStrip.Show(slots);
                return;
            }

            if (_tableMode == TableMode.LocalNetwork && LocalNetworkManager.HasInstance && LocalNetworkManager.Instance.InMatch)
            {
                var table = LocalNetworkManager.Instance;
                for (var index = 0; index < table.PlayerCount && index < slots.Length; index++)
                {
                    var sheet = table.SheetForSeat(index);
                    var active = table.TurnSeat == index;
                    slots[index] = new PlayerScoreSlot
                    {
                        Name = table.NameOf(index),
                        Score = sheet.GetTotalScore(),
                        Visible = true,
                        Active = active,
                        Local = index == table.LocalSeat,
                        ClockSeconds = TurnClockSecondsForSeat(active, isBot: false)
                    };
                }

                _scoreStrip.Show(slots);
                return;
            }

            if (!_online)
            {
                var playerTurn = _ourTurn && !_botTurn;
                slots[0] = new PlayerScoreSlot
                {
                    Name = GameText.Get("ui.common.you"),
                    Score = _scorecard.GetTotalScore(),
                    Visible = true,
                    Active = playerTurn,
                    Local = true,
                    // Vs bot / tutorial: no turn time limit.
                    ClockSeconds = -1
                };
                slots[1] = new PlayerScoreSlot
                {
                    Name = GameText.Get(_tutorial ? "ui.gameplay.coach" : "ui.common.bot"),
                    Score = _botScorecard.GetTotalScore(),
                    Visible = true,
                    Active = _botTurn,
                    Bot = true,
                    ClockSeconds = -1
                };
                _scoreStrip.Show(slots);
                return;
            }

            if (_trackedCount == 0)
            {
                slots[0] = new PlayerScoreSlot
                {
                    Name = GameText.Get("ui.common.you"),
                    Score = _scorecard.GetTotalScore(),
                    Visible = true,
                    Active = _ourTurn,
                    Local = true,
                    ClockSeconds = TurnClockSecondsForSeat(_ourTurn, isBot: false)
                };
            }
            else
            {
                for (var index = 0; index < _trackedCount; index++)
                {
                    var seat = _tracked[index];
                    var turn = IsSeatTurn(seat);
                    slots[index] = new PlayerScoreSlot
                    {
                        Name = SeatName(seat),
                        Score = seat.IsLocal ? _scorecard.GetTotalScore() : seat.Score,
                        Visible = true,
                        Active = turn,
                        Local = seat.IsLocal,
                        Bot = seat.IsBot,
                        ClockSeconds = TurnClockSecondsForSeat(turn, seat.IsBot)
                    };
                }
            }

            _scoreStrip.Show(slots);
        }

        /// <summary>
        /// Shows the turn clock only for timed seats. Bots / offline never get a countdown.
        /// Online uses server <see cref="_clockShown"/>; if missing, falls back to a local 30s tick.
        /// </summary>
        private int TurnClockSecondsForSeat(bool isTurn, bool isBot)
        {
            if (!isTurn || isBot)
                return -1;

            if (_clockShown >= 0)
                return _clockShown;

            if (_online)
            {
                EnsureLocalTurnClockFallback();
                return _clockShown >= 0 ? _clockShown : -1;
            }

            return -1;
        }

        private void EnsureLocalTurnClockFallback()
        {
            if (_isAsync || _clockShown >= 0 || !_online || _localClockFallbackArmed)
                return;

            _localClockFallbackArmed = true;
            // Server did not provide TurnExpiresAt yet — show a local 30s countdown until sync.
            var expires = DateTime.UtcNow.AddSeconds(30).ToString("o", CultureInfo.InvariantCulture);
            StartTurnClock(expires);
        }

        private bool IsSeatTurn(TrackedSeat seat)
        {
            if (_currentTurnUserId.HasValue)
                return seat.UserId == _currentTurnUserId;

            return seat.IsLocal && _ourTurn;
        }

        private static string SeatName(TrackedSeat seat)
        {
            if (!string.IsNullOrWhiteSpace(seat.Name))
                return seat.Name;

            if (seat.IsLocal)
                return GameText.Get("ui.common.you");

            return seat.IsBot ? GameText.Get("ui.common.bot") : GameText.Get("ui.gameplay.player_default");
        }

        private string WithTurnClock(string name, bool active)
        {
            if (!active)
                return name;

            var nick = string.IsNullOrWhiteSpace(name) ? GameText.Get("ui.gameplay.player_default") : name.Trim();
            const int maxNick = 12;
            if (nick.Length > maxNick)
                nick = nick.Substring(0, maxNick - 1) + "…";

            if (_isAsync)
            {
                if (string.IsNullOrEmpty(_asyncDeadlineText))
                    return nick;
                return nick + " " + _asyncDeadlineText;
            }

            if (_clockShown < 0)
                return name;

            // Keep seconds visible on narrow strip cards — shorten nick, never the timer.
            return nick + " " + _clockShown.ToString(CultureInfo.InvariantCulture);
        }

        private void RefreshLocalizedHud()
        {
            if (scoreRows != null)
            {
                for (var index = 0; index < scoreRows.Count; index++)
                {
                    var row = scoreRows[index];
                    if (row?.nameLabel != null)
                        row.nameLabel.text = CategoryLabel(row.category);
                }
            }

            if (_rollCaptionTmp != null)
                _rollCaptionTmp.text = RollCaption(_rollsLeft, AnyDieKept());

            if (_commitLabel != null)
            {
                _commitLabel.text = _hasSelection
                    ? GameText.Format("ui.gameplay.commit_category", CategoryLabel(_selectedCategory))
                    : GameText.Get("ui.gameplay.commit");
            }

            if (_opponentTurnLabel != null)
                _opponentTurnLabel.text = GameText.Get("ui.gameplay.opponent_turn");

            RefreshUpperBonus(_shownSheet ?? _scorecard);

            if (_difficultyRoot != null)
            {
                var difficulty = _difficultyRoot.GetComponent<BotDifficultyModal>();
                if (difficulty != null)
                    difficulty.ApplyFigmaChrome();
            }
        }

        private void BindRows()
        {
            if (_rowsBound)
                return;

            _rowsBound = true;
            for (var index = 0; index < scoreRows.Count; index++)
            {
                var row = scoreRows[index];
                if (row == null || row.rowButton == null)
                    continue;

                var category = row.category;
                row.rowButton.onClick.AddListener(() => OnRowClicked(category));
            }
        }

        private void BeginPassAndPlay()
        {
            var match = PassAndPlayManager.Active;
            _online = false;
            _tableMode = TableMode.PassAndPlay;
            _botTurn = false;
            _shownSheet = null;
            HideDecision();
            HideAbsence();
            StartTurnClock(null);
            if (_seenPassSession == match.SessionId)
                return;

            _seenPassSession = match.SessionId;
            PlayTelemetry.Begin("pass_" + match.PlayerCount, match.PlayerCount);
            _busy = false;
            _hasSelection = false;
            _ourTurn = false;
            _rollsLeft = 0;
            _dice = Array.Empty<int>();
            ClearPhysicalDice();
            _blankSheet.Reset();
            PresentHandoff(match.CurrentName, false);
        }

        private void BeginBluetoothTable()
        {
            var radio = BluetoothNetworkManager.Instance;
            _online = false;
            _tableMode = TableMode.Bluetooth;
            _botTurn = false;
            _shownSheet = null;
            HideDecision();
            HideAbsence();
            StartTurnClock(null);
            SetHandoffVisible(false);
            if (_seenBluetoothSession == radio.SessionId)
                return;

            _seenBluetoothSession = radio.SessionId;
            PlayTelemetry.Begin("bluetooth", Mathf.Max(1, radio.PlayerCount));
            _busy = false;
            _hasSelection = false;
            _ourTurn = radio.IsLocalTurn;
            _rollsLeft = _ourTurn ? radio.RollsLeft : 0;
            _dice = radio.CurrentDice;
            if (_dice.Length == 0)
                ClearPhysicalDice();
        }

        private void RollOverBluetooth()
        {
            var radio = BluetoothNetworkManager.Instance;
            if (!radio.IsLocalTurn || _rollsLeft <= 0)
                return;

            var keep = HeldMask();
            var throwing = 0;
            for (var index = 0; index < keep.Length; index++)
            {
                if (!keep[index])
                    throwing++;
            }

            if (throwing == 0 && _dice != null && _dice.Length == DiceGameEngine.DiceCount)
                return;

            _busy = true;
            UpdateUI(ShownSheet, _dice, _rollsLeft);
            radio.SubmitRoll(keep);
        }

        private void CommitBluetooth(YahtzeeCategory category)
        {
            var radio = BluetoothNetworkManager.Instance;
            if (!radio.IsLocalTurn)
                return;

            _busy = true;
            _hasSelection = false;
            UpdateUI(ShownSheet, _dice, _rollsLeft);
            if (radio.IsHost && !radio.SubmitCategory(category))
            {
                _busy = false;
                UpdateUI(ShownSheet, _dice, _rollsLeft);
            }
            else if (!radio.IsHost)
            {
                radio.SubmitCategory(category);
            }
        }

        private async void HandleBluetoothDice(BluetoothDiceRolled rolled)
        {
            if (!isActiveAndEnabled || _tableMode != TableMode.Bluetooth || rolled == null)
                return;

            var radio = BluetoothNetworkManager.Instance;
            var rolls = radio.IsLocalTurn ? rolled.RollsLeft : 0;
            try
            {
                _ourTurn = radio.IsLocalTurn;
                RememberRemoteHold(rolled.Held);
                await PublishDice(rolled.Dice, rolls, true);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Yahtzee bluetooth roll: " + exception.Message);
            }
            finally
            {
                _busy = false;
                if (this != null)
                    UpdateUI(ShownSheet, _dice, _rollsLeft);
            }
        }

        private void HandleBluetoothScore(BluetoothCategorySelected selected)
        {
            if (!isActiveAndEnabled || _tableMode != TableMode.Bluetooth || selected == null)
                return;

            var radio = BluetoothNetworkManager.Instance;
            _busy = false;
            _hasSelection = false;
            _ourTurn = radio.IsLocalTurn;
            _dice = radio.CurrentDice;
            _rollsLeft = _ourTurn ? radio.RollsLeft : 0;
            if (_dice.Length == 0)
                ClearPhysicalDice();

            if (selected.NextSeat < 0)
            {
                UpdateUI(ShownSheet, _dice, 0);
                PresentLocalFinish();
                return;
            }

            SetHandoffVisible(false);
            UpdateUI(ShownSheet, _dice, _rollsLeft);
        }

        private void HandleBluetoothHold(int seat, bool[] keep)
        {
            if (!isActiveAndEnabled || _tableMode != TableMode.Bluetooth)
                return;

            var radio = BluetoothNetworkManager.Instance;
            if (radio.IsLocalTurn || seat == radio.LocalSeat)
                return;

            RememberRemoteHold(keep);
            if (!_diceFlying)
                PaintRemoteHold();
        }

        private void BeginLocalTable()
        {
            var table = LocalNetworkManager.Instance;
            _online = false;
            _tableMode = TableMode.LocalNetwork;
            _botTurn = false;
            _shownSheet = null;
            HideDecision();
            HideAbsence();
            StartTurnClock(null);
            SetHandoffVisible(false);
            if (_seenLanSession == table.SessionId)
                return;

            _seenLanSession = table.SessionId;
            PlayTelemetry.Begin("wifi", Mathf.Max(1, table.PlayerCount));
            _busy = false;
            _hasSelection = false;
            _ourTurn = table.IsLocalTurn;
            _rollsLeft = _ourTurn ? table.RollsLeft : 0;
            _dice = table.CurrentDice;
            if (_dice.Length == 0)
                ClearPhysicalDice();
        }

        private void RollOverNetwork()
        {
            if (!LocalNetworkManager.HasInstance)
                return;

            var table = LocalNetworkManager.Instance;
            if (!table.IsLocalTurn || _rollsLeft <= 0)
                return;

            var keep = HeldMask();
            var throwing = 0;
            for (var index = 0; index < keep.Length; index++)
            {
                if (!keep[index])
                    throwing++;
            }

            if (throwing == 0 && _dice != null && _dice.Length == DiceGameEngine.DiceCount)
                return;

            _busy = true;
            UpdateUI(ShownSheet, _dice, _rollsLeft);
            table.SubmitRoll(keep);
        }

        private void CommitPassAndPlay(YahtzeeCategory category)
        {
            var match = PassAndPlayManager.Active;
            if (match == null || !match.TryScore(category, _dice))
                return;

            PlayScoreFeedback(category, DiceGameEngine.CalculateScore(category, _dice, _scorecard));
            _hasSelection = false;
            _dice = Array.Empty<int>();
            ClearPhysicalDice();
            _ourTurn = false;
            _rollsLeft = 0;
            _blankSheet.Reset();
            if (match.MatchOver)
            {
                UpdateUI(match.CurrentSheet, _dice, 0);
                PlayTelemetry.End("completed", MaxFilled(match.Sheets), null);
                PresentPassAndPlayResults(match);
                return;
            }

            UpdateUI(_blankSheet, _dice, 0);
            PresentHandoff(match.CurrentName, false);
        }

        private void CommitLocalNetwork(YahtzeeCategory category)
        {
            if (!LocalNetworkManager.HasInstance)
                return;

            var table = LocalNetworkManager.Instance;
            if (!table.IsLocalTurn)
                return;

            _busy = true;
            _hasSelection = false;
            UpdateUI(ShownSheet, _dice, _rollsLeft);
            if (table.IsHost && !table.SubmitCategory(category))
            {
                _busy = false;
                UpdateUI(ShownSheet, _dice, _rollsLeft);
            }
            else if (!table.IsHost)
            {
                table.SubmitCategory(category);
            }
        }

        private async void HandleLocalDice(LocalDiceRolled rolled)
        {
            if (!isActiveAndEnabled || _tableMode != TableMode.LocalNetwork || rolled == null)
                return;

            var table = LocalNetworkManager.Instance;
            var rolls = table.IsLocalTurn ? rolled.RollsLeft : 0;
            try
            {
                _ourTurn = table.IsLocalTurn;
                RememberRemoteHold(rolled.Held);
                await PublishDice(rolled.Dice, rolls, true);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Yahtzee local roll: " + exception.Message);
            }
            finally
            {
                _busy = false;
                if (this != null)
                    UpdateUI(ShownSheet, _dice, _rollsLeft);
            }
        }

        private void HandleLocalScore(LocalCategorySelected selected)
        {
            if (!isActiveAndEnabled || _tableMode != TableMode.LocalNetwork || selected == null)
                return;

            var table = LocalNetworkManager.Instance;
            _busy = false;
            _hasSelection = false;
            _ourTurn = table.IsLocalTurn;
            _dice = table.CurrentDice;
            _rollsLeft = _ourTurn ? table.RollsLeft : 0;
            if (_dice.Length == 0)
                ClearPhysicalDice();

            if (selected.NextSeat < 0)
            {
                UpdateUI(ShownSheet, _dice, 0);
                PresentLocalFinish();
                return;
            }

            SetHandoffVisible(false);
            UpdateUI(ShownSheet, _dice, _rollsLeft);
        }

        private void HandleLocalPlayerLeft(LocalPlayerLeft left)
        {
            if (!isActiveAndEnabled || _tableMode != TableMode.LocalNetwork || left == null)
                return;

            var nick = string.IsNullOrWhiteSpace(left.PlayerName)
                ? GameText.Get("ui.gameplay.player_default")
                : left.PlayerName;
            PlayerFeedback.Toast(GameText.Format("ui.local_network.player_left", nick), ToastKind.Warning);

            if (!LocalNetworkManager.HasInstance)
                return;

            var table = LocalNetworkManager.Instance;
            _ourTurn = table.IsLocalTurn;
            _dice = table.CurrentDice;
            _rollsLeft = _ourTurn ? table.RollsLeft : 0;
            if (_dice.Length == 0)
                ClearPhysicalDice();

            if (left.MatchOver || left.NextSeat < 0)
            {
                UpdateUI(ShownSheet, _dice, 0);
                PresentLocalFinish();
                return;
            }

            UpdateUI(ShownSheet, _dice, _rollsLeft);
        }

        private void HandleLocalPlayerRejoined(LocalPlayerRejoined rejoined)
        {
            if (!isActiveAndEnabled || _tableMode != TableMode.LocalNetwork || rejoined == null)
                return;

            var nick = string.IsNullOrWhiteSpace(rejoined.PlayerName)
                ? GameText.Get("ui.gameplay.player_default")
                : rejoined.PlayerName;
            PlayerFeedback.Toast(GameText.Format("ui.local_network.player_rejoined", nick), ToastKind.Info);

            if (!LocalNetworkManager.HasInstance)
                return;

            var table = LocalNetworkManager.Instance;
            _ourTurn = table.IsLocalTurn;
            _dice = table.CurrentDice;
            _rollsLeft = _ourTurn ? table.RollsLeft : 0;
            UpdateUI(ShownSheet, _dice, _rollsLeft);
        }

        private void HandleLocalMatchAborted()
        {
            if (!isActiveAndEnabled || _tableMode != TableMode.LocalNetwork)
                return;

            PlayerFeedback.Toast(GameText.Get("ui.local_network.room_closed"), ToastKind.Error);
            PlayTelemetry.End("quit", CountFilled(ShownSheet ?? _scorecard), null);
            PresentLocalFinish();
        }

        private void PresentHandoff(string playerName, bool matchOver)
        {
            _handoffReturnsToMenu = matchOver;
            _ourTurn = false;
            var title = matchOver
                ? GameText.Get("ui.pass_play.handoff_over")
                : GameText.Format("ui.pass_play.handoff_title", playerName);
            var subtitle = matchOver
                ? (PassAndPlayManager.Active != null
                    ? PassAndPlayManager.Active.StandingsText()
                    : GameText.Get("ui.pass_play.handoff_over_subtitle"))
                : GameText.Get("ui.pass_play.handoff_subtitle");
            var caption = matchOver
                ? GameText.Get("ui.common.to_menu")
                : GameText.Get("ui.pass_play.ready");
            SetHandoff(title, subtitle, caption, true);
        }

        private void PresentLocalFinish()
        {
            var rows = new System.Collections.Generic.List<MatchResultRow>();
            if (_tableMode == TableMode.Bluetooth && BluetoothNetworkManager.HasInstance)
            {
                var radio = BluetoothNetworkManager.Instance;
                for (var index = 0; index < radio.PlayerCount; index++)
                {
                    rows.Add(new MatchResultRow
                    {
                        Nickname = radio.NameOf(index),
                        Score = radio.SheetForSeat(index).GetTotalScore(),
                        IsLocal = index == radio.LocalSeat
                    });
                }

                BluetoothNetworkManager.Instance.StopSession();
            }
            else if (LocalNetworkManager.HasInstance)
            {
                var table = LocalNetworkManager.Instance;
                for (var index = 0; index < table.PlayerCount; index++)
                {
                    rows.Add(new MatchResultRow
                    {
                        Nickname = table.NameOf(index),
                        Score = table.SheetForSeat(index).GetTotalScore(),
                        IsLocal = index == table.LocalSeat
                    });
                }

                LocalNetworkManager.Instance.StopSession();
            }

            rows.Sort((a, b) => b.Score.CompareTo(a.Score));
            PlayTelemetry.End("completed", CountFilled(ShownSheet ?? _scorecard), null);
            MatchResultsBridge.Present(rows, GameText.Get("ui.gameplay.match_over"), false);
        }

        private void PresentPassAndPlayResults(PassAndPlayManager match)
        {
            var rows = new System.Collections.Generic.List<MatchResultRow>();
            for (var index = 0; index < match.PlayerCount; index++)
            {
                rows.Add(new MatchResultRow
                {
                    Nickname = match.NameOf(index),
                    Score = match.Sheets[index].GetTotalScore(),
                    IsLocal = true
                });
            }

            rows.Sort((a, b) => b.Score.CompareTo(a.Score));
            PassAndPlayManager.Close();
            MatchResultsBridge.Present(rows, GameText.Get("ui.gameplay.match_over"), false);
        }

        private void PresentBotResults()
        {
            var playerScore = _scorecard.GetTotalScore();
            var botScore = _botScorecard.GetTotalScore();
            var won = playerScore >= botScore;
            var rows = new System.Collections.Generic.List<MatchResultRow>
            {
                new MatchResultRow
                {
                    Nickname = GameText.Get("ui.common.you"),
                    Score = playerScore,
                    IsLocal = true
                },
                new MatchResultRow
                {
                    Nickname = GameText.Get("ui.common.bot"),
                    Score = botScore,
                    IsBot = true
                }
            };
            rows.Sort((a, b) => b.Score.CompareTo(a.Score));
            MatchResultsBridge.Present(rows, GameText.Get(won ? "ui.gameplay.victory" : "ui.gameplay.match_over"), true, () =>
            {
                PrepareBotChoice();
                if (UIManager.Instance != null)
                    UIManager.Instance.SwitchToScreen(ScreenType.Gameplay);
            });
        }

        private void EnsureHandoffOverlay()
        {
            if (_handoffRoot != null && _handoffModal != null)
                return;

            PurgeHandoffChildren();

            var modalGo = UiFactory.CreateTurnHandoffModal(transform);
            if (modalGo == null)
                modalGo = TurnHandoffModalBuilder.BuildRuntime(transform);

            _handoffRoot = modalGo;
            _handoffRoot.name = "TurnHandoff";
            _handoffRoot.layer = gameObject.layer;
            var root = _handoffRoot.GetComponent<RectTransform>();
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            root.anchoredPosition = Vector2.zero;
            root.sizeDelta = Vector2.zero;

            _handoffModal = _handoffRoot.GetComponent<TurnHandoffModal>()
                            ?? _handoffRoot.AddComponent<TurnHandoffModal>();
            _handoffModal.ApplyFigmaChrome();
            _handoffModal.Bind(OnHandoffClicked);
            _handoffRoot.SetActive(false);
        }

        private void PurgeHandoffChildren()
        {
            var doomed = new List<GameObject>();
            for (var i = 0; i < transform.childCount; i++)
            {
                var child = transform.GetChild(i);
                if (child.name == "Handoff"
                    || child.name == "TurnHandoff"
                    || child.GetComponent<TurnHandoffModal>() != null)
                    doomed.Add(child.gameObject);
            }

            for (var i = 0; i < doomed.Count; i++)
            {
                if (Application.isPlaying)
                    Destroy(doomed[i]);
                else
                    DestroyImmediate(doomed[i]);
            }

            _handoffRoot = null;
            _handoffModal = null;
        }

        private void SetHandoff(string title, string subtitle, string button, bool visible)
        {
            EnsureHandoffOverlay();
            if (_handoffModal != null)
                _handoffModal.SetContent(title, subtitle, button);

            SetHandoffVisible(visible);
        }

        private void SetHandoffVisible(bool visible)
        {
            if (_handoffRoot == null)
                return;

            _handoffRoot.SetActive(visible);
            if (visible)
            {
                _handoffRoot.transform.SetAsLastSibling();
                if (_handoffModal != null)
                    _handoffModal.ApplyFigmaChrome();
            }
        }

        private void OnHandoffClicked()
        {
            if (_handoffReturnsToMenu)
            {
                DiscardLocalSessions();
                if (NetworkManager.Instance != null)
                    NetworkManager.Instance.ForgetLocalMatch();

                SetHandoffVisible(false);
                if (UIManager.Instance != null)
                    UIManager.Instance.SwitchToScreen(ScreenType.MainMenu);
                return;
            }

            var match = PassAndPlayManager.Active;
            if (match == null)
                return;

            match.ConfirmReady();
            _handoffReturnsToMenu = false;
            _ourTurn = true;
            _busy = false;
            _rollsLeft = RollsPerTurn;
            _dice = Array.Empty<int>();
            ClearPhysicalDice();
            SetHandoffVisible(false);
            UpdateUI(match.CurrentSheet, _dice, _rollsLeft);
        }

        public static void PrepareBotChoice()
        {
            _pendingBotChoice = true;
        }

        public static void PrepareTutorial()
        {
            TutorialCampaign.Prepare();
            DiscardLocalSessions();
        }

        private void BeginSession()
        {
            RetirePlay();
            _onlineResultsShown = false;
            var chooseBot = _pendingBotChoice;
            _pendingBotChoice = false;
            if (!chooseBot)
                SetDifficultyVisible(false);

            if (PassAndPlayManager.Active != null)
            {
                if (PassAndPlayManager.Active.MatchOver)
                    PassAndPlayManager.Close();
                else
                {
                    BeginPassAndPlay();
                    return;
                }
            }

            if (BluetoothNetworkManager.HasInstance && BluetoothNetworkManager.Instance.InMatch)
            {
                if (BluetoothNetworkManager.Instance.TurnSeat < 0)
                    BluetoothNetworkManager.Instance.StopSession();
                else
                {
                    BeginBluetoothTable();
                    return;
                }
            }

            if (LocalNetworkManager.HasInstance && LocalNetworkManager.Instance.InMatch)
            {
                if (LocalNetworkManager.Instance.TurnSeat < 0)
                    LocalNetworkManager.Instance.StopSession();
                else
                {
                    BeginLocalTable();
                    return;
                }
            }

            _tableMode = TableMode.Bot;
            SetHandoffVisible(false);
            var network = NetworkManager.Instance;
            _online = network != null && network.IsAuthenticated && network.ActiveMatchId.HasValue;
            if (_online && network.ResumeState != null && network.ResumeState.Match != null
                && (network.ResumeState.Match.Status == "finished" || network.ResumeState.Match.Status == "cancelled"))
            {
                network.ForgetLocalMatch();
                _online = false;
            }

            if (_online && network.ResumeState != null && network.ResumeState.Match != null)
            {
                var resume = MatchReconnectResponseDto.From(network.ResumeState);
                network.ClearResumeState();
                _ = RestoreReconnectedMatch(resume, true);
                return;
            }

            if (_online && network.ActiveMatchId.Value != _seenMatchId)
            {
                _seenMatchId = network.ActiveMatchId.Value;
                _scorecard.Reset();
                _shownSheet = _scorecard;
                _botTurn = false;
                _dice = Array.Empty<int>();
                ClearPhysicalDice();
                var userId = network.CurrentUser != null ? (int?)network.CurrentUser.Id : null;
                var match = network.LastQuickMatch != null ? network.LastQuickMatch.Match : null;
                RememberMatch(match, userId);
                ApplySeat(match, userId);
                _ourTurn = userId.HasValue && match != null && match.CurrentPlayerId == userId;
                _rollsLeft = _ourTurn ? RollsPerTurn : 0;
                if (network.LastMatchStarted != null && network.LastMatchStarted.MatchId == _seenMatchId)
                    StartTurnClock(network.LastMatchStarted.TurnExpiresAt);
                UpdateUI(_scorecard, _dice, _rollsLeft);
                _ = SyncTurnClockFromServer();
                return;
            }

            if (_online)
                return;

            FeedbackOverlay.Instance?.DismissForLocalPlay();
            _seenMatchId = 0;
            _scorecard.Reset();
            _botScorecard.Reset();
            _shownSheet = _scorecard;
            _botTurn = false;
            _trackedCount = 0;
            _currentTurnUserId = null;
            _dice = Array.Empty<int>();
            ClearPhysicalDice();
            _ourTurn = true;
            _rollsLeft = RollsPerTurn;
            if (TutorialCampaign.Pending)
            {
                TutorialCampaign.ConsumePending();
                StartTutorialLesson();
                return;
            }

            _tutorial = false;
            SetTutorialBannerVisible(false);
            if (chooseBot)
            {
                _ourTurn = false;
                _rollsLeft = 0;
                _busy = true;
                ShowBotDifficulty();
                return;
            }

            _opponent.SetDifficulty(AIOpponent.RequestedDifficulty);
        }

        private void StartTutorialLesson()
        {
            _tutorial = true;
            _tutorialStep = 0;
            _tutorialRollIndex = 0;
            DiceThrowPresets.ResetMatchCounters();
            PlayTelemetry.Begin("tutorial", 1);
            _busy = false;
            _ourTurn = true;
            _botTurn = false;
            _hasSelection = false;
            _opponent.SetDifficulty(AIDifficulty.Beginner);
            _rollsLeft = RollsPerTurn;
            EnsureTutorialBanner();
            RefreshTutorialHint();
            UpdateUI(_scorecard, _dice, _rollsLeft);
        }

        private void ShowBotDifficulty()
        {
            EnsureBotDifficulty();
            _difficultyRoot.SetActive(true);
            _difficultyRoot.transform.SetAsLastSibling();
            var modal = _difficultyRoot.GetComponent<BotDifficultyModal>();
            // Chrome was applied in EnsureBotDifficulty / PrewarmLocalOverlays — only re-fit host.
            if (modal != null)
                modal.RefitToHost();
        }

        private void EnsureBotDifficulty()
        {
            if (_difficultyRoot != null)
                return;

            // Scene/prefab may still contain leftover baked duplicates — purge all of them.
            PurgeBotDifficultyChildren();

            var modalGo = UiFactory.CreateBotDifficultyModal(transform);
            if (modalGo == null)
                modalGo = BotDifficultyModalBuilder.BuildRuntime(transform);

            _difficultyRoot = modalGo;
            _difficultyRoot.name = "BotDifficulty";
            _difficultyRoot.layer = gameObject.layer;
            var root = _difficultyRoot.GetComponent<RectTransform>();
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            root.anchoredPosition = Vector2.zero;
            root.sizeDelta = Vector2.zero;

            var modal = _difficultyRoot.GetComponent<BotDifficultyModal>()
                        ?? _difficultyRoot.AddComponent<BotDifficultyModal>();
            modal.ApplyFigmaChrome();
            modal.Bind(
                () => StartBotMatch(AIDifficulty.Beginner),
                () => StartBotMatch(AIDifficulty.Professional),
                LeaveBotChoice);
            _difficultyRoot.SetActive(false);
        }

        private void PurgeBotDifficultyChildren()
        {
            var doomed = new List<GameObject>();
            for (var i = 0; i < transform.childCount; i++)
            {
                var child = transform.GetChild(i);
                if (child.name == "BotDifficulty" || child.GetComponent<BotDifficultyModal>() != null)
                    doomed.Add(child.gameObject);
            }

            for (var i = 0; i < doomed.Count; i++)
            {
                if (Application.isPlaying)
                    Destroy(doomed[i]);
                else
                    DestroyImmediate(doomed[i]);
            }
        }

        private void StartBotMatch(AIDifficulty difficulty)
        {
            _pendingBotChoice = false;
            _busy = false;
            _ourTurn = true;
            _rollsLeft = RollsPerTurn;
            DiceThrowPresets.ResetMatchCounters();
            AIOpponent.ChooseForNextMatch(difficulty);
            PlayTelemetry.Begin(difficulty == AIDifficulty.Beginner ? "bot_beginner" : "bot_professional", 2);
            if (_opponent != null)
                _opponent.SetDifficulty(difficulty);
            SetDifficultyVisible(false);
            UpdateUI(ShownSheet, _dice, _rollsLeft);
        }

        private void LeaveBotChoice()
        {
            _pendingBotChoice = false;
            _busy = false;
            SetDifficultyVisible(false);
            ReturnToMainMenu();
        }

        private void EnsureSessionButtons()
        {
            if (_closeToMenuButton == null && _footerRect != null)
            {
                var home = _footerRect.Find("BtnHome");
                if (home != null)
                    _closeToMenuButton = home.GetComponent<Button>();
            }

            if (_closeToMenuButton != null)
            {
                StripLegacyUiText(_closeToMenuButton.transform);
                if (_homeIcon == null)
                {
                    var existing = _closeToMenuButton.transform.Find("IconHome");
                    _homeIcon = existing != null ? existing.GetComponent<Image>() : null;
                }

                if (_homeIcon == null)
                {
                    var iconGo = new GameObject("IconHome", typeof(RectTransform), typeof(Image));
                    iconGo.layer = gameObject.layer;
                    iconGo.transform.SetParent(_closeToMenuButton.transform, false);
                    _homeIcon = iconGo.GetComponent<Image>();
                }

                _homeIcon.sprite = HomeIconSprite();
                _homeIcon.preserveAspect = true;
                _homeIcon.raycastTarget = false;
                _homeIcon.color = UIThemeConfig.TextPrimary;
                var iconRect = _homeIcon.rectTransform;
                iconRect.anchorMin = new Vector2(0.5f, 0.5f);
                iconRect.anchorMax = new Vector2(0.5f, 0.5f);
                iconRect.pivot = new Vector2(0.5f, 0.5f);
                iconRect.sizeDelta = new Vector2(UiFactory.PilotPx(28f), UiFactory.PilotPx(28f));
                _closeToMenuButton.onClick.RemoveListener(OnCloseToMenuClicked);
                _closeToMenuButton.onClick.AddListener(OnCloseToMenuClicked);
            }

            if (_resignRoot != null)
                return;

            _resignRoot = new GameObject("ResignConfirm", typeof(RectTransform), typeof(Image));
            _resignRoot.layer = gameObject.layer;
            _resignRoot.transform.SetParent(transform, false);
            var shade = _resignRoot.GetComponent<Image>();
            shade.color = new Color(0.1f, 0.14f, 0.22f, 0.42f);
            shade.raycastTarget = true;
            var root = _resignRoot.GetComponent<RectTransform>();
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            var card = UiFactory.CreateOverlayCard(_resignRoot.transform, "Card");
            if (card == null)
            {
                card = new GameObject("Card", typeof(RectTransform), typeof(Image));
            card.layer = gameObject.layer;
            card.transform.SetParent(_resignRoot.transform, false);
            card.GetComponent<Image>().color = UIThemeConfig.PanelBgSolid;
            UiFactory.EnsureSoftShadow(card);
            }

            UiFactory.Place(card.GetComponent<RectTransform>(), 0.12f, 0.28f, 0.88f, 0.74f);

            var prompt = UiFactory.CreateFigmaLabel(
                card.transform,
                "Prompt",
                GameText.Get("ui.gameplay.resign_confirm"),
                15f,
                FontWeight.Medium,
                UIThemeConfig.TextPrimary,
                TextAlignmentOptions.Center);
            prompt.textWrappingMode = TextWrappingModes.Normal;
            prompt.overflowMode = TextOverflowModes.Overflow;
            prompt.fontSize = UiFactory.PilotPx(15f);
            UiFactory.Place(prompt.rectTransform, 0.08f, 0.42f, 0.92f, 0.9f);

            var yes = UiFactory.CreateDestructiveButton(card.transform, GameText.Get("ui.common.yes"));
            yes.gameObject.name = "BtnResignYes";
            UiFactory.Place(yes.GetComponent<RectTransform>(), 0.1f, 0.22f, 0.48f, 0.38f);
            yes.onClick.AddListener(ConfirmResign);

            var no = UiFactory.CreateButton(card.transform, GameText.Get("ui.common.no"));
            no.gameObject.name = "BtnResignNo";
            UiFactory.Place(no.GetComponent<RectTransform>(), 0.52f, 0.22f, 0.9f, 0.38f);
            no.onClick.AddListener(DismissResign);
            _resignRoot.SetActive(false);
        }

        private void PlaceSessionButtons()
        {
            // Footer HorizontalLayoutGroup owns BtnHome / BtnRoll sizing when App tree is present.
            if (_footerRect != null)
                return;

            if (_closeToMenuButton == null)
                return;

            var menu = _closeToMenuButton.GetComponent<RectTransform>();
            var bottomPad = SafeBottomNorm();
            var rollBottom = (_layoutLandscape ? 0.018f : 0.012f) + bottomPad;
            var rollTop = (_layoutLandscape ? 0.1f : 0.088f) + bottomPad;
            var homeWidth = _layoutLandscape ? 0.09f : 0.14f;
            var menuRight = Mathf.Min(_playLeft + homeWidth, _playRight - 0.35f);
            UiFactory.Place(menu, _playLeft, rollBottom, menuRight, rollTop);
        }

        private static float SafeBottomNorm()
        {
            if (Screen.height <= 0)
                return 0f;

            return Mathf.Clamp01(Screen.safeArea.yMin / Screen.height);
        }

        private static void ExpandGameplayCanvas(Canvas canvas)
        {
            if (canvas == null)
                return;

            var fit = canvas.GetComponent<SafeAreaFit>();
            if (fit != null)
                fit.enabled = false;

            var root = canvas.transform as RectTransform;
            if (root == null)
                return;

            // Overlay canvases are sized by CanvasScaler (anchors 0,0 sizeDelta = design size).
            // Forcing stretch anchors against a non-layout parent collapses rect to 0×0 and
            // wipes App/Footer side gutters (Home/Roll look flush or clip).
            if (canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                if (root.rect.width < 8f
                    && canvas.scaleFactor > 0.01f
                    && canvas.pixelRect.width > 8f)
                {
                    var w = canvas.pixelRect.width / canvas.scaleFactor;
                    var h = canvas.pixelRect.height / canvas.scaleFactor;
                    root.anchorMin = Vector2.zero;
                    root.anchorMax = Vector2.zero;
                    root.pivot = Vector2.zero;
                    root.anchoredPosition = Vector2.zero;
                    root.sizeDelta = new Vector2(w, h);
                }

                return;
            }

            // Skip no-op writes — they still fire OnRectTransformDimensionsChange and recurse.
            var zero = Vector2.zero;
            var one = Vector2.one;
            var pivot = new Vector2(0.5f, 0.5f);
            if (root.anchorMin == zero
                && root.anchorMax == one
                && root.pivot == pivot
                && root.offsetMin == zero
                && root.offsetMax == zero)
                return;

            root.anchorMin = zero;
            root.anchorMax = one;
            root.pivot = pivot;
            root.offsetMin = zero;
            root.offsetMax = zero;
        }

        private static void RestoreCanvasSafeArea(Canvas canvas)
        {
            if (canvas == null)
                return;

            var fit = canvas.GetComponent<SafeAreaFit>();
            if (fit == null)
                return;

            fit.enabled = true;
            fit.ForceApply();
        }

        private void OnCloseToMenuClicked()
        {
            if (OnlineMatchOpen())
            {
                ShowResignConfirm();
                return;
            }

            ReturnToMainMenu();
        }

        private bool OnlineMatchOpen()
        {
            return _online
                && NetworkManager.Instance != null
                && NetworkManager.Instance.ActiveMatchId.HasValue;
        }

        private void ShowResignConfirm()
        {
            EnsureSessionButtons();
            _resignRoot.SetActive(true);
            _resignRoot.transform.SetAsLastSibling();
        }

        private void DismissResign()
        {
            if (_resignRoot != null)
                _resignRoot.SetActive(false);
        }

        private async void ConfirmResign()
        {
            if (_resigning)
                return;

            _resigning = true;
            DismissResign();
            try
            {
                if (NetworkManager.Instance != null && NetworkManager.Instance.ActiveMatchId.HasValue)
                    await NetworkManager.Instance.ResignMatch();
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Yahtzee resign: " + exception.Message);
                _resigning = false;
                return;
            }

            _resigning = false;
            ReturnToMainMenu();
        }

        private void ReturnToMainMenu()
        {
            var tutorialStep = _tutorial ? _tutorialStep : (int?)null;
            PlayTelemetry.End("quit", CountFilled(ShownSheet ?? _scorecard), tutorialStep);
            if (_tutorial)
                TutorialCampaign.MarkSeen();
            _tutorial = false;
            SetTutorialBannerVisible(false);
            _pendingBotChoice = false;
            _busy = false;
            SetDifficultyVisible(false);
            DismissResign();
            DiscardLocalSessions();
            if (NetworkManager.Instance != null)
                NetworkManager.Instance.ForgetLocalMatch();
            if (UIManager.Instance != null)
                UIManager.Instance.SwitchToScreen(ScreenType.MainMenu);
        }

        private void SetDifficultyVisible(bool visible)
        {
            if (_difficultyRoot != null)
                _difficultyRoot.SetActive(visible);
        }

        private async void OnRollClicked()
        {
            EnsureDicePhysics();
            if (dicePhysics == null)
                return;

            if (_busy || !_ourTurn || _rollsLeft <= 0 || ActionsLocked)
                return;

            // Reroll abandons an unconfirmed category pick — hide «Записать» immediately.
            if (_hasSelection)
            {
            _hasSelection = false;
                UpdateUI(ShownSheet, _dice, _rollsLeft);
            }

            if (_tableMode == TableMode.Bluetooth)
            {
                RollOverBluetooth();
                return;
            }

            if (_tableMode == TableMode.LocalNetwork)
            {
                RollOverNetwork();
                return;
            }

            if (!_online)
            {
                if (_tutorial)
                {
                    var lesson = CurrentTutorialStep();
                    if (lesson == null || _tutorialRollIndex >= lesson.Rolls.Length)
                        return;
                }

                var epoch = _playEpoch;
                _busy = true;
                try
                {
                    await RollLocal();
                }
                finally
                {
                    if (this != null && epoch == _playEpoch)
                    {
                        _busy = false;
                        UpdateUI(ShownSheet, _dice, _rollsLeft);
                    }
                }

                return;
            }

            if (NetworkManager.Instance == null)
                return;

            var reroll = RerollIndexes();
            if (reroll.Length == 0)
                return;

            _busy = true;
            _animateNextDice = true;
            UpdateUI(_scorecard, _dice, _rollsLeft);
            try
            {
                var state = await NetworkManager.Instance.RollDice(reroll);
                if (this != null)
                    await ApplyGameState(state);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Yahtzee roll: " + exception.Message);
            }
            finally
            {
                _animateNextDice = false;
                _busy = false;
                if (this != null)
                    UpdateUI(_scorecard, _dice, _rollsLeft);
            }
        }

        private void PaintRow(ScoreRowUI row, bool selected, bool committed, bool tutorialTarget = false, bool valuableHint = false)
        {
            if (row.rowBackground == null)
                return;

            // Figma Page 2 score cells:
            // inactive Background #FBF9F7, written score_Background_writed #C9CCF6,
            // active score_Background_active #FDEBD9 + 1px #F0A56A.
            EnsureScoreCellChrome(row);
            var outline = row.rowButton != null ? row.rowButton.GetComponent<Outline>() : null;

            // Category icons are authored in color — never multiply-tint them.
            if (row.categoryIcon != null)
                row.categoryIcon.color = Color.white;

            if (row.nameLabel != null)
            {
                row.nameLabel.color = UIThemeConfig.TextMuted;
                row.nameLabel.fontWeight = FontWeight.Medium;
                row.nameLabel.fontStyle = FontStyles.Normal;
            }

            if (row.scoreValueText != null)
                row.scoreValueText.fontStyle = FontStyles.Bold;

            if (committed)
            {
                if (outline != null)
                    outline.enabled = false;
                if (!row.settledVisual)
                {
                    row.settledVisual = true;
                    StartCoroutine(FadeRow(row.rowBackground, RowCommittedColor));
                }
                else
                    row.rowBackground.color = RowCommittedColor;

                return;
            }

            row.settledVisual = false;
            var active = selected || tutorialTarget || valuableHint;
            row.rowBackground.color = active ? RowSelectedColor : RowStripeA;

            if (active)
            {
                if (outline == null && row.rowButton != null)
                    outline = row.rowButton.gameObject.AddComponent<Outline>();
                if (outline != null)
                {
                    // Approximate Figma INSIDE 1px stroke #F0A56A.
                    outline.effectColor = UIThemeConfig.RowHintBorder;
                    outline.effectDistance = new Vector2(1f, -1f);
                    outline.useGraphicAlpha = true;
                    outline.enabled = true;
                }
            }
            else if (outline != null)
            {
                    outline.enabled = false;
            }
        }

        private static void EnsureScoreCellChrome(ScoreRowUI row)
        {
            if (row?.rowBackground == null)
                return;

            // Atlas 96×48 with radius 12 and 8× supersample → Figma rounded-[12px].
            // Keep UiRoundedImage's pixelsPerUnitMultiplier (do not reset to 1).
            var rounded = UiFactory.EnsureRoundedImage(row.rowBackground.gameObject);
            rounded.Configure(12f, 96, 48, false);
        }

        private static IEnumerator FadeRow(Image image, Color target)
        {
            var start = image != null ? image.color : target;
            const float duration = 0.28f;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                if (image == null)
                    yield break;

                image.color = Color.Lerp(start, target, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            if (image != null)
                image.color = target;
        }

        private void OnRowClicked(YahtzeeCategory category)
        {
            if (_busy || !_ourTurn || _botTurn || ActionsLocked || _dice == null || _dice.Length != DiceGameEngine.DiceCount)
                return;

            if (ShownSheet.Scores.TryGetValue(category, out var existing) && existing.HasValue)
                return;

            var lesson = CurrentTutorialStep();
            if (_tutorial && lesson != null && category != lesson.Category)
            {
                RefreshTutorialHint(GameText.Format("ui.tutorial.pick_row", TutorialCampaign.CategoryTitle(lesson.Category)));
                return;
            }

            if (_hasSelection && _selectedCategory == category)
                _hasSelection = false;
            else
            {
                _hasSelection = true;
                _selectedCategory = category;
            }

            UpdateUI(ShownSheet, _dice, _rollsLeft);
        }

        private void OnCommitClicked()
        {
            if (!_hasSelection)
                return;

            if (_commitButton != null)
                UiMotion.Punch(_commitButton.transform);
            var category = _selectedCategory;
            _hasSelection = false;
            CommitCategory(category);
        }

        private static void PlayScoreFeedback(YahtzeeCategory category, int score)
        {
            if (category == YahtzeeCategory.Yahtzee && score > 0)
                GameAudio.PlayYahtzee();
            else
                GameAudio.PlayScoreWrite();
        }

        private async void CommitCategory(YahtzeeCategory category)
        {
            if (_busy || !_ourTurn || ActionsLocked || _dice == null || _dice.Length != DiceGameEngine.DiceCount)
                return;

            if (_scorecard.Scores.TryGetValue(category, out var existing) && existing.HasValue)
                return;

            if (_tableMode == TableMode.PassAndPlay)
            {
                CommitPassAndPlay(category);
                return;
            }

            if (_tableMode == TableMode.Bluetooth)
            {
                CommitBluetooth(category);
                return;
            }

            if (_tableMode == TableMode.LocalNetwork)
            {
                CommitLocalNetwork(category);
                return;
            }

            var required = DiceGameEngine.RequiredUpper(_dice, _scorecard);
            if (required.HasValue && required.Value != category)
            {
                Debug.LogWarning("Yahtzee classic: must score " + required.Value);
                return;
            }

            var score = DiceGameEngine.CalculateScore(category, _dice, _scorecard);
            PlayScoreFeedback(category, score);
            if (!_online)
            {
                if (_tutorial)
                {
                    CommitTutorialCategory(category, score);
                    return;
                }

                if (!_scorecard.RegisterScore(category, score, _dice))
                    return;

                _dice = Array.Empty<int>();
                ClearPhysicalDice();
                _busy = true;
                _ourTurn = false;
                _botTurn = !_botScorecard.IsFullyCompleted();
                UpdateUI(_scorecard, _dice, 0);
                var epoch = _playEpoch;
                try
                {
                    if (!_botScorecard.IsFullyCompleted())
                        await _opponent.PlayTurn(this, dicePhysics, _botScorecard, epoch);
                }
                catch (Exception exception)
                {
                    Debug.LogWarning("Yahtzee bot: " + exception.Message);
                }
                finally
                {
                    if (this != null && epoch == _playEpoch && _tableMode == TableMode.Bot)
                    {
                        _botTurn = false;
                        _shownSheet = _scorecard;
                        _busy = false;
                        _dice = Array.Empty<int>();
                        var finished = _scorecard.IsFullyCompleted() && _botScorecard.IsFullyCompleted();
                        _ourTurn = !finished;
                        _rollsLeft = finished ? 0 : RollsPerTurn;
                        ClearPhysicalDice();
                        UpdateUI(_scorecard, _dice, _rollsLeft);
                        if (finished)
                        {
                            PlayTelemetry.End("completed", CountFilled(_scorecard), null);
                            PresentBotResults();
                        }
                    }
                }

                return;
            }

            if (NetworkManager.Instance == null)
                return;

            _busy = true;
            UpdateUI(_scorecard, _dice, _rollsLeft);
            try
            {
                var state = await NetworkManager.Instance.SelectCategory(ToApiName(category), score);
                if (this != null)
                    await ApplyGameState(state);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Yahtzee score: " + exception.Message);
            }
            finally
            {
                _busy = false;
                if (this != null)
                    UpdateUI(_scorecard, _dice, _rollsLeft);
            }
        }

        private async Task RollLocal()
        {
            if (_tutorial)
            {
                await RollTutorial();
                return;
            }

            var count = DiceGameEngine.DiceCount;
            if (_dice == null || _dice.Length != count)
                _dice = new int[count];

            var keep = HeldMask();
            var throwing = 0;
            for (var index = 0; index < count; index++)
            {
                if (keep[index])
                    continue;

                throwing++;
                _dice[index] = UnityEngine.Random.Range(1, 7);
            }

            if (throwing == 0)
                return;

            _rollsLeft--;
            await PublishDice(_dice, _rollsLeft, true);
        }

        private TutorialStep CurrentTutorialStep()
        {
            if (!_tutorial || _tutorialStep < 0 || _tutorialStep >= TutorialCampaign.Steps.Length)
                return null;

            return TutorialCampaign.Steps[_tutorialStep];
        }

        private async Task RollTutorial()
        {
            var step = CurrentTutorialStep();
            if (step == null || _tutorialRollIndex >= step.Rolls.Length)
                return;

            var faces = step.Rolls[_tutorialRollIndex];
            if (faces == null || faces.Length != DiceGameEngine.DiceCount)
                return;

            // Put the scripted keep back before the throw, in case a click landed earlier.
            if (_dice != null && _dice.Length == faces.Length)
                ApplyTutorialKeeps(_dice, faces);

            _dice = (int[])faces.Clone();
            _tutorialRollIndex++;
            _rollsLeft = _tutorialRollIndex >= step.Rolls.Length
                ? 0
                : Mathf.Max(1, RollsPerTurn - _tutorialRollIndex);
            await PublishDice(_dice, _rollsLeft, true);
            SuggestTutorialHolds(step);
            RefreshTutorialHint();
        }

        private void SuggestTutorialHolds(TutorialStep step)
        {
            if (dicePhysics == null || step == null || _tutorialRollIndex >= step.Rolls.Length)
                return;

            var next = step.Rolls[_tutorialRollIndex];
            ApplyTutorialKeeps(_dice, next);
        }

        private void ApplyTutorialKeeps(int[] current, int[] upcoming)
        {
            if (dicePhysics == null || current == null || upcoming == null || current.Length != upcoming.Length)
                return;

            var keep = new System.Collections.Generic.List<int>(current.Length);
            for (var index = 0; index < current.Length; index++)
            {
                if (current[index] == upcoming[index])
                    keep.Add(index);
            }

            dicePhysics.SetKeptDice(keep.ToArray());
        }

        private void CommitTutorialCategory(YahtzeeCategory category, int score)
        {
            var step = CurrentTutorialStep();
            if (step == null)
                return;

            if (category != step.Category)
            {
                RefreshTutorialHint(GameText.Format("ui.tutorial.pick_row", TutorialCampaign.CategoryTitle(step.Category)));
                return;
            }

            if (!_scorecard.RegisterScore(category, score))
                return;

            _dice = Array.Empty<int>();
            ClearPhysicalDice();
            _hasSelection = false;
            _tutorialStep++;
            _tutorialRollIndex = 0;

            if (_tutorialStep >= TutorialCampaign.Steps.Length)
            {
                PresentTutorialComplete();
                return;
            }

            _ourTurn = true;
            _botTurn = false;
            _busy = false;
            _rollsLeft = RollsPerTurn;
            RefreshTutorialHint();
            UpdateUI(_scorecard, _dice, _rollsLeft);
        }

        private void PresentTutorialComplete()
        {
            PlayTelemetry.End("completed", CountFilled(_scorecard), TutorialCampaign.Steps.Length);
            TutorialCampaign.MarkSeen();
            _tutorial = false;
            SetTutorialBannerVisible(false);
            var rows = new System.Collections.Generic.List<MatchResultRow>
            {
                new MatchResultRow
                {
                    Nickname = GameText.Get("ui.common.you"),
                    Score = _scorecard.GetTotalScore(),
                    IsLocal = true
                },
                new MatchResultRow
                {
                    Nickname = GameText.Get("ui.gameplay.coach"),
                    Score = 0,
                    IsBot = true
                }
            };
            MatchResultsBridge.Present(rows, GameText.Get("ui.tutorial.completed"), false);
        }

        private void EnsureTutorialBanner()
        {
            if (_tutorialBanner != null && _tutorialBanner.transform.Find("HintRow") == null)
            {
                Destroy(_tutorialBanner);
                _tutorialBanner = null;
                _tutorialTitle = null;
                _tutorialSection = null;
                _tutorialBody = null;
            }

            if (_tutorialBanner != null)
            {
                SetTutorialBannerVisible(true);
                PlaceTutorialBanner();
                return;
            }

            // Figma 128:544 — compact hint: cream card, blue step, gray topic, amber finish.
            var cardFill = new Color(0.992f, 0.988f, 0.973f, 1f);   // #FDFCF8
            var cardEdge = new Color(0.922f, 0.902f, 0.855f, 1f);   // #EBE6DA
            var stepBlue = new Color(0.231f, 0.388f, 0.945f, 1f);   // #3B63F1
            var topicGray = new Color(0.557f, 0.557f, 0.576f, 1f);  // #8E8E93
            var bodyInk = new Color(0.227f, 0.227f, 0.235f, 1f);    // #3A3A3C

            _tutorialBanner = new GameObject(
                "TutorialBanner",
                typeof(RectTransform),
                typeof(Image),
                typeof(HorizontalLayoutGroup),
                typeof(Shadow));
            _tutorialBanner.layer = gameObject.layer;
            _tutorialBanner.transform.SetParent(transform, false);

            var edge = _tutorialBanner.GetComponent<Image>();
            edge.color = cardEdge;
            edge.raycastTarget = true;
            UiFactory.EnsureRoundedImage(_tutorialBanner).Configure(12f, 323, 76, false);
            var shadow = _tutorialBanner.GetComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.06f);
            shadow.effectDistance = new Vector2(0f, -3f);
            shadow.useGraphicAlpha = true;

            var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            fillGo.layer = gameObject.layer;
            fillGo.transform.SetParent(_tutorialBanner.transform, false);
            var fill = fillGo.GetComponent<Image>();
            fill.color = cardFill;
            fill.raycastTarget = false;
            UiFactory.EnsureRoundedImage(fillGo).Configure(11f, 321, 74, false);
            fillGo.GetComponent<LayoutElement>().ignoreLayout = true;
            var fillRect = fill.rectTransform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(1f, 1f);
            fillRect.offsetMax = new Vector2(-1f, -1f);

            var row = _tutorialBanner.GetComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(16, 16, 14, 14);
            row.spacing = 10f;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;

            var textCol = new GameObject("HintRow", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            textCol.layer = gameObject.layer;
            textCol.transform.SetParent(_tutorialBanner.transform, false);
            var textLayout = textCol.GetComponent<VerticalLayoutGroup>();
            textLayout.spacing = 2f;
            textLayout.padding = new RectOffset(0, 4, 0, 0);
            textLayout.childAlignment = TextAnchor.UpperLeft;
            textLayout.childControlWidth = true;
            textLayout.childControlHeight = true;
            textLayout.childForceExpandWidth = true;
            textLayout.childForceExpandHeight = false;
            var textElement = textCol.GetComponent<LayoutElement>();
            textElement.flexibleWidth = 1f;
            textElement.minWidth = 0f;

            var meta = new GameObject("Meta", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            meta.layer = gameObject.layer;
            meta.transform.SetParent(textCol.transform, false);
            var metaLayout = meta.GetComponent<HorizontalLayoutGroup>();
            metaLayout.spacing = 4f;
            metaLayout.childAlignment = TextAnchor.MiddleLeft;
            metaLayout.childControlWidth = true;
            metaLayout.childControlHeight = true;
            metaLayout.childForceExpandWidth = false;
            metaLayout.childForceExpandHeight = false;
            var metaElement = meta.GetComponent<LayoutElement>();
            metaElement.preferredHeight = 16f;
            metaElement.minHeight = 14f;
            metaElement.flexibleWidth = 1f;

            _tutorialTitle = UiFactory.CreateFigmaLabel(
                meta.transform, "Progress", GameText.Get("ui.mode_hub.tutorial"), 11f, FontWeight.Bold,
                stepBlue, TextAlignmentOptions.MidlineLeft);
            _tutorialTitle.fontSize = UiFactory.PilotPx(11f);
            _tutorialTitle.textWrappingMode = TextWrappingModes.NoWrap;

            var dot = UiFactory.CreateFigmaLabel(
                meta.transform, "Dot", "·", 11f, FontWeight.Regular,
                topicGray, TextAlignmentOptions.Center);
            dot.fontSize = UiFactory.PilotPx(11f);

            _tutorialSection = UiFactory.CreateFigmaLabel(
                meta.transform, "Section", string.Empty, 11f, FontWeight.Medium,
                topicGray, TextAlignmentOptions.MidlineLeft);
            _tutorialSection.fontSize = UiFactory.PilotPx(11f);
            _tutorialSection.textWrappingMode = TextWrappingModes.NoWrap;
            _tutorialSection.overflowMode = TextOverflowModes.Ellipsis;
            var sectionElement = _tutorialSection.gameObject.AddComponent<LayoutElement>();
            sectionElement.flexibleWidth = 1f;
            sectionElement.minWidth = 0f;

            _tutorialBody = UiFactory.CreateFigmaLabel(
                textCol.transform, "Body", string.Empty, 13f, FontWeight.Medium,
                bodyInk, TextAlignmentOptions.TopLeft);
            _tutorialBody.fontSize = UiFactory.PilotPx(13f);
            _tutorialBody.enableWordWrapping = true;
            _tutorialBody.textWrappingMode = TextWrappingModes.Normal;
            _tutorialBody.overflowMode = TextOverflowModes.Overflow;
            var bodyElement = _tutorialBody.gameObject.AddComponent<LayoutElement>();
            bodyElement.flexibleWidth = 1f;
            bodyElement.flexibleHeight = 0f;
            bodyElement.minHeight = 0f;

            var skip = CreateTutorialFinishButton(_tutorialBanner.transform);
            skip.onClick.AddListener(GameAudio.PlayUiClick);
            skip.onClick.AddListener(SkipTutorial);

            PlaceTutorialBanner();
            SetTutorialBannerVisible(true);
        }

        private Button CreateTutorialFinishButton(Transform parent)
        {
            var go = new GameObject(
                "BtnTutorialSkip",
                typeof(RectTransform),
                typeof(Image),
                typeof(Button),
                typeof(LayoutElement));
            go.layer = gameObject.layer;
            go.transform.SetParent(parent, false);

            var face = go.GetComponent<Image>();
            face.color = new Color(0.961f, 0.620f, 0.043f, 1f); // #F59E0B
            face.raycastTarget = true;
            UiFactory.EnsureRoundedImage(go).Configure(8f, 108, 30, false);

            var button = go.GetComponent<Button>();
            button.targetGraphic = face;
            var colors = button.colors;
            colors.fadeDuration = 0.05f;
            button.colors = colors;

            var element = go.GetComponent<LayoutElement>();
            element.minWidth = 96f;
            element.preferredWidth = 108f;
            element.flexibleWidth = 0f;
            element.minHeight = 30f;
            element.preferredHeight = 30f;

            var label = UiFactory.CreateFigmaLabel(
                go.transform, "Label", GameText.Get("ui.tutorial.finish"), 12f, FontWeight.Bold,
                Color.white, TextAlignmentOptions.Center);
            label.fontSize = UiFactory.PilotPx(12f);
            var labelRect = label.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(12f, 4f);
            labelRect.offsetMax = new Vector2(-12f, -4f);
            return button;
        }

        private bool TutorialHintCoversLowerRows()
        {
            var step = CurrentTutorialStep();
            if (step == null)
                return true;

            // Top rows of the sheet stay visible: the card sits on the lower rows.
            // Bottom rows (and YADZY) stay visible: the card sits on the upper rows.
            switch (step.Category)
            {
                case YahtzeeCategory.Ones:
                case YahtzeeCategory.Twos:
                case YahtzeeCategory.Threes:
                case YahtzeeCategory.ThreeOfAKind:
                case YahtzeeCategory.FourOfAKind:
                case YahtzeeCategory.FullHouse:
                    return true;
                default:
                    return false;
            }
        }

        private float MeasureTutorialBannerHeight(float bannerWidth)
        {
            var row = _tutorialBanner != null ? _tutorialBanner.GetComponent<HorizontalLayoutGroup>() : null;
            var padX = row != null ? row.padding.left + row.padding.right : 32f;
            var padY = row != null ? row.padding.top + row.padding.bottom : 28f;
            var gap = row != null ? row.spacing : 10f;

            var buttonWidth = 108f;
            var buttonHeight = 30f;
            var button = _tutorialBanner != null ? _tutorialBanner.transform.Find("BtnTutorialSkip") : null;
            if (button != null)
            {
                var buttonElement = button.GetComponent<LayoutElement>();
                if (buttonElement != null)
                {
                    if (buttonElement.preferredWidth > 0f)
                        buttonWidth = buttonElement.preferredWidth;
                    if (buttonElement.preferredHeight > 0f)
                        buttonHeight = buttonElement.preferredHeight;
                }
            }

            var textPad = 4f;
            var textWidth = Mathf.Max(40f, bannerWidth - padX - gap - buttonWidth - textPad);
            var bodyHeight = 0f;
            if (_tutorialBody != null)
            {
                _tutorialBody.enableWordWrapping = true;
                _tutorialBody.textWrappingMode = TextWrappingModes.Normal;
                bodyHeight = Mathf.Ceil(
                    _tutorialBody.GetPreferredValues(_tutorialBody.text ?? string.Empty, textWidth, 0f).y);
                var bodyElement = _tutorialBody.GetComponent<LayoutElement>();
                if (bodyElement != null)
                {
                    bodyElement.minHeight = bodyHeight;
                    bodyElement.preferredHeight = bodyHeight;
                    bodyElement.flexibleHeight = 0f;
                }
            }

            var metaHeight = 16f;
            var textSpacing = 2f;
            var textColumn = metaHeight + textSpacing + bodyHeight;
            return padY + Mathf.Max(buttonHeight, textColumn);
        }

        private void PlaceTutorialBanner()
        {
            if (_tutorialBanner == null || !_tutorial)
                return;

            var parent = transform as RectTransform;
            var banner = _tutorialBanner.GetComponent<RectTransform>();
            if (parent == null || banner == null)
                return;

            if (banner.parent != parent)
                banner.SetParent(parent, false);

            var grid = _sheetRect != null ? _sheetRect.Find("ScoreGrid") as RectTransform : null;
            var target = grid != null ? grid : _sheetRect;
            if (!TryLocalBounds(parent, target, out var xMin, out var yMin, out var xMax, out var yMax))
                return;

            var inset = 8f;
            var left = xMin + inset;
            var right = xMax - inset;
            var height = MeasureTutorialBannerHeight(right - left);
            float bottom;
            float top;
            if (TutorialHintCoversLowerRows())
            {
                // «Записать» sits on the sheet's bottom edge and must stay tappable.
                var gap = 8f;
                var aboveCommit = CommitFaceTopLocal(parent) + gap;
                bottom = Mathf.Max(yMin + 4f, aboveCommit);
                top = bottom + height;
            }
            else
            {
                top = yMax - 4f;
                bottom = top - height;
            }

            PlaceOverlay(banner, left, bottom, right, top);
            LayoutRebuilder.ForceRebuildLayoutImmediate(banner);
            banner.SetAsLastSibling();
        }

        private float CommitFaceTopLocal(RectTransform parent)
        {
            if (_sheetRect == null || parent == null)
                return float.NegativeInfinity;

            var rise = UiFactory.PilotPx(CommitButtonChrome.BottomPadPx + CommitButtonChrome.ButtonHeightPx);
            var sheet = _sheetRect.rect;
            var world = _sheetRect.TransformPoint(new Vector3(sheet.center.x, sheet.yMin + rise, 0f));
            return parent.InverseTransformPoint(world).y;
        }

        private static bool TryLocalBounds(
            RectTransform root,
            RectTransform target,
            out float xMin,
            out float yMin,
            out float xMax,
            out float yMax)
        {
            xMin = float.PositiveInfinity;
            yMin = float.PositiveInfinity;
            xMax = float.NegativeInfinity;
            yMax = float.NegativeInfinity;
            if (root == null || target == null)
                return false;

            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            for (var index = 0; index < 4; index++)
            {
                var local = root.InverseTransformPoint(corners[index]);
                if (local.x < xMin) xMin = local.x;
                if (local.x > xMax) xMax = local.x;
                if (local.y < yMin) yMin = local.y;
                if (local.y > yMax) yMax = local.y;
            }

            return xMax - xMin > 8f && yMax - yMin > 8f;
        }

        private static void PlaceOverlay(RectTransform rect, float xMin, float yMin, float xMax, float yMax)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2((xMin + xMax) * 0.5f, (yMin + yMax) * 0.5f);
            rect.sizeDelta = new Vector2(Mathf.Max(8f, xMax - xMin), Mathf.Max(8f, yMax - yMin));
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
        }

        private void RaiseCommitOverTutorialHint()
        {
            // The hint covers the opposite half of the score grid. Leave «Записать»
            // in the sheet, under the cells, so it is not floating over the card.
            if (!_tutorial || _commitRect == null || _sheetRect == null)
                return;

            if (_commitRect.parent != _sheetRect)
                _commitRect.SetParent(_sheetRect, false);

            CommitButtonChrome.ApplySheetWidthLayout(_commitRect);
            SyncCommitSoftGlow(_commitButton != null && _commitButton.gameObject.activeSelf);
        }

        private void SkipTutorial()
        {
            if (!_tutorial)
                return;

            ReturnToMainMenu();
        }

        private void SetTutorialBannerVisible(bool visible)
        {
            if (_tutorialBanner != null)
                _tutorialBanner.SetActive(visible);
            if (visible)
                PlaceTutorialBanner();
        }

        private void RefreshTutorialHint(string overrideBody = null)
        {
            EnsureTutorialBanner();
            var step = CurrentTutorialStep();
            if (step == null)
            {
                SetTutorialBannerVisible(false);
                return;
            }

            var lesson = (_tutorialStep + 1).ToString(CultureInfo.InvariantCulture)
                + "/" + TutorialCampaign.Steps.Length.ToString(CultureInfo.InvariantCulture);
            if (_tutorialTitle != null)
                _tutorialTitle.text = GameText.Format("ui.tutorial.progress", lesson);
            if (_tutorialSection != null)
                _tutorialSection.text = TutorialCampaign.CategoryTitle(step.Category);

            if (_tutorialBody != null)
            {
                if (!string.IsNullOrEmpty(overrideBody))
                    _tutorialBody.text = overrideBody;
                else if (_tutorialRollIndex == 0)
                    _tutorialBody.text = step.Hint + " " + GameText.Get("ui.tutorial.press_roll");
                else if (_tutorialRollIndex < step.Rolls.Length)
                    _tutorialBody.text = step.HoldHint;
                else
                    _tutorialBody.text = TutorialCampaign.ScoreHint(step);
            }

            PlaceTutorialBanner();
        }

        private bool ListensToOnlineMatch()
        {
            return _online && _tableMode == TableMode.Bot;
        }

        private void HandleDiceRolled(DiceRolledEvent rolled)
        {
            if (!isActiveAndEnabled || !ListensToOnlineMatch() || rolled == null)
                return;

            var userId = LocalUserId();
            if (userId.HasValue && rolled.UserId == userId)
                return;

            var faces = rolled.Dice;
            if (faces == null || faces.Length != DiceGameEngine.DiceCount)
                return;

            _ourTurn = false;
            _dice = faces;
            _rollsLeft = rolled.RollsRemaining;
            if (!string.IsNullOrEmpty(rolled.TurnExpiresAt))
                StartTurnClock(rolled.TurnExpiresAt);
            RememberRemoteHold(rolled.Held);
            _ = PublishDice(_dice, _rollsLeft, true);
        }

        private void HandleDiceHeld(DiceHeldEvent held)
        {
            if (!isActiveAndEnabled || !ListensToOnlineMatch() || held == null)
                return;

            var userId = LocalUserId();
            if (userId.HasValue && held.UserId == userId)
                return;

            RememberRemoteHold(held.Held);
            if (!_diceFlying)
                PaintRemoteHold();
        }

        private void HandleLocalHold(int seat, bool[] keep)
        {
            if (!isActiveAndEnabled || _tableMode != TableMode.LocalNetwork)
                return;

            var table = LocalNetworkManager.Instance;
            if (table.IsLocalTurn || seat == table.LocalSeat)
                return;

            RememberRemoteHold(keep);
            if (!_diceFlying)
                PaintRemoteHold();
        }

        private void OnDieSelectionChanged()
        {
            if (!_applyingRemoteHold && rollsLeftText != null && !OpponentIsPlaying())
                RefreshRollChrome(_rollsLeft, AnyDieKept(), false);

            if (_applyingRemoteHold || _busy || !_ourTurn || _botTurn || ActionsLocked)
                return;

            // Selecting/keeping dice abandons an unconfirmed score pick — hide «Записать»
            // until the player taps a category again.
            if (_hasSelection)
            {
                _hasSelection = false;
                UpdateUI(ShownSheet, _dice, _rollsLeft);
            }

            if (_tableMode != TableMode.LocalNetwork && _tableMode != TableMode.Bluetooth && !_online)
                return;

            var ticket = ++_holdTicket;
            _ = SendHoldSoon(ticket);
        }

        private async Task SendHoldSoon(int ticket)
        {
            await Task.Delay(160);
            if (ticket != _holdTicket || this == null || !_ourTurn || ActionsLocked)
                return;

            var mask = dicePhysics != null ? dicePhysics.HeldMask() : Array.Empty<bool>();
            if (_tableMode == TableMode.LocalNetwork)
            {
                LocalNetworkManager.Instance.SubmitHold(mask);
                return;
            }

            if (_tableMode == TableMode.Bluetooth)
            {
                BluetoothNetworkManager.Instance.SubmitHold(mask);
                return;
            }

            if (!_online || NetworkManager.Instance == null)
                return;

            try
            {
                await NetworkManager.Instance.HoldDice(mask);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Yahtzee hold: " + exception.Message);
            }
        }

        private void RememberRemoteHold(bool[] held)
        {
            var copy = new bool[DiceGameEngine.DiceCount];
            if (held != null)
            {
                var length = held.Length < copy.Length ? held.Length : copy.Length;
                Array.Copy(held, copy, length);
            }

            _remoteHold = copy;
        }

        private void PaintRemoteHold()
        {
            if (_ourTurn || _botTurn || dicePhysics == null || _remoteHold == null)
                return;

            _applyingRemoteHold = true;
            try
            {
                dicePhysics.SetKeptDice(HeldIndexes(_remoteHold));
            }
            finally
            {
                _applyingRemoteHold = false;
            }
        }

        private void HandleTurnChanged(TurnChangedEvent turn)
        {
            if (!isActiveAndEnabled || !ListensToOnlineMatch() || turn == null)
                return;

            var userId = LocalUserId();
            if (userId.HasValue && turn.ScoredUserId == userId && turn.ScoreSheet != null)
                ApplySheet(_scorecard, turn.ScoreSheet);

            RememberScored(turn.ScoredUserId, turn.ScoredMatchPlayerId, turn.ScoreSheet);
            _currentTurnUserId = turn.CurrentPlayerId;
            _ourTurn = userId.HasValue && turn.CurrentPlayerId == userId;
            _dice = Array.Empty<int>();
            _remoteHold = null;
            ClearPhysicalDice();
            _rollsLeft = _ourTurn ? RollsPerTurn : 0;
            StartTurnClock(turn.TurnExpiresAt);
            UpdateUI(_scorecard, _dice, _rollsLeft);
        }

        private void HandleMatchStarted(MatchStartedEvent started)
        {
            if (!isActiveAndEnabled || !ListensToOnlineMatch() || started == null)
                return;

            _scorecard.Reset();
            _dice = Array.Empty<int>();
            ClearPhysicalDice();
            var userId = LocalUserId();
            RememberStarted(started.Players, userId, started.CurrentPlayerId);
            _ourTurn = userId.HasValue && started.CurrentPlayerId == userId;
            _rollsLeft = _ourTurn ? RollsPerTurn : 0;
            StartTurnClock(started.TurnExpiresAt);
            UpdateUI(_scorecard, _dice, _rollsLeft);
        }

        private async Task SyncTurnClockFromServer()
        {
            if (!_online || NetworkManager.Instance == null || !NetworkManager.Instance.ActiveMatchId.HasValue)
                return;

            try
            {
                var state = await NetworkManager.Instance.ExpireTurn();
                if (this == null || !isActiveAndEnabled || !_online)
                    return;

                if (state == null || state.Match == null)
                    return;

                if (state.Match.Status == "finished" || state.Match.Status == "cancelled")
                {
                    await PresentOnlineFinishFromMatch(state.Match, state.Match.Status);
                    return;
                }

                StartTurnClock(state.Turn != null ? state.Turn.ExpiresAt : null);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Yahtzee turn sync: " + exception.Message);
            }
        }

        private void HandleMatchState(GameStateResponse state)
        {
            if (!isActiveAndEnabled || !ListensToOnlineMatch() || state == null || state.Match == null)
                return;

            _ = RestoreReconnectedMatch(MatchReconnectResponseDto.From(state), false);
        }

        private async Task ApplyGameState(GameStateResponse state)
        {
            if (state == null || state.Match == null)
                return;

            if (state.Match.Status == "cancelled")
            {
                LeaveClosedMatch();
                return;
            }

            if (state.Match.Status == "finished")
            {
                await PresentOnlineFinishFromMatch(state.Match, "completed");
                return;
            }

            var userId = LocalUserId();
            RememberMatch(state.Match, userId);
            ApplySeat(state.Match, userId);
            RefreshAbsence(state.Match);
            StartTurnClock(state.Turn != null ? state.Turn.ExpiresAt : null);
            _ourTurn = userId.HasValue && state.Match.CurrentPlayerId == userId;
            var faces = state.Turn != null ? ConcreteFaces(state.Turn.Dice) : Array.Empty<int>();
            if (faces.Length == DiceGameEngine.DiceCount)
            {
                _dice = faces;
                _rollsLeft = state.Turn.RollsRemaining;
                await PublishDice(_dice, _rollsLeft);
                return;
            }

            _dice = Array.Empty<int>();
            ClearPhysicalDice();
            _rollsLeft = _ourTurn ? RollsPerTurn : 0;
            UpdateUI(_scorecard, _dice, _rollsLeft);
        }

        private bool[] HeldMask()
        {
            var count = DiceGameEngine.DiceCount;
            var keep = new bool[count];
            if (dicePhysics == null)
                return keep;

            var held = dicePhysics.GetSelectedDiceIndices();
            for (var index = 0; index < held.Length; index++)
            {
                var slot = held[index];
                if (slot >= 0 && slot < count)
                    keep[slot] = true;
            }

            return keep;
        }

        private int[] RerollIndexes()
        {
            var keep = HeldMask();
            var count = 0;
            for (var index = 0; index < keep.Length; index++)
            {
                if (!keep[index])
                    count++;
            }

            var reroll = new int[count];
            var write = 0;
            for (var index = 0; index < keep.Length; index++)
            {
                if (keep[index])
                    continue;

                reroll[write] = index;
                write++;
            }

            return reroll;
        }

        public static void DiscardLocalSessions()
        {
            if (Instance != null)
                Instance.RetirePlay();

            PassAndPlayManager.Close();
            if (LocalNetworkManager.HasInstance)
                LocalNetworkManager.Instance.StopSession();
            if (BluetoothNetworkManager.HasInstance)
                BluetoothNetworkManager.Instance.StopSession();
        }

        private void RetirePlay()
        {
            _playEpoch++;
            _settleId++;
            _botTurn = false;
            ClearPhysicalDice();
        }

        public bool BotStillPlaying(int epoch)
        {
            return epoch == _playEpoch && _tableMode == TableMode.Bot;
        }

        private void ClearPhysicalDice()
        {
            _settledValues = Array.Empty<int>();
            if (dicePhysics != null)
                dicePhysics.ClearTable();
        }

        private async Task PublishDice(int[] dice, int rollsLeft, bool forceRoll = false)
        {
            dice ??= Array.Empty<int>();
            var rollAgain = forceRoll || _animateNextDice;
            _animateNextDice = false;
            if (dice.Length == DiceGameEngine.DiceCount && (rollAgain || !SameDice(_settledValues, dice)))
            {
                var id = ++_settleId;
                var copy = new int[dice.Length];
                Array.Copy(dice, copy, dice.Length);
                _settledValues = copy;
                _diceFlying = true;

                if (dicePhysics != null)
                {
                    try
                    {
                        FrameDiceZone(reapplyCamera: false);
                        _settling = dicePhysics.RollDicePhysical(copy);
                        await _settling;
                    }
                    catch (Exception exception)
                    {
                        Debug.LogWarning("Yahtzee dice: " + exception.Message);
                    }
                }
                else
                {
                    Debug.LogWarning("DicePhysicsController не назначен на GameplayScreen.");
                }

                _diceFlying = false;
                if (id != _settleId || this == null)
                    return;
            }
            else if (dice.Length == DiceGameEngine.DiceCount)
            {
                try
                {
                    await _settling;
                }
                catch (Exception exception)
                {
                    Debug.LogWarning("Yahtzee dice: " + exception.Message);
                }

                if (this == null)
                    return;
            }

            _dice = dice;
            _rollsLeft = rollsLeft;
            UpdateUI(ShownSheet, _dice, _rollsLeft);
            PaintRemoteHold();
        }

        public async Task PresentBotRoll(Scorecard botSheet, int[] dice, int rollsLeft)
        {
            _shownSheet = botSheet ?? _botScorecard;
            _botTurn = true;
            _ourTurn = false;
            _busy = true;
            await PublishDice(dice, rollsLeft, true);
        }

        public void ShowBotResult(Scorecard botSheet)
        {
            _shownSheet = botSheet ?? _botScorecard;
            _botTurn = true;
            _ourTurn = false;
            _busy = true;
            _dice = Array.Empty<int>();
            _rollsLeft = 0;
            UpdateUI(_shownSheet, _dice, _rollsLeft);
        }

        private Scorecard ShownSheet
        {
            get
            {
                if (_tableMode == TableMode.PassAndPlay || _tableMode == TableMode.LocalNetwork || _tableMode == TableMode.Bluetooth)
                    return PlayingSheet;

                return _shownSheet ?? _scorecard;
            }
        }

        private Scorecard PlayingSheet
        {
            get
            {
                if (_tableMode == TableMode.PassAndPlay)
                {
                    var match = PassAndPlayManager.Active;
                    if (match == null || match.AwaitingHandoff)
                        return _blankSheet;

                    return match.CurrentSheet;
                }

                if (_tableMode == TableMode.LocalNetwork && LocalNetworkManager.HasInstance)
                    return LocalNetworkManager.Instance.LocalSheet ?? _scorecard;

                if (_tableMode == TableMode.Bluetooth && BluetoothNetworkManager.HasInstance)
                    return BluetoothNetworkManager.Instance.LocalSheet ?? _scorecard;

                return _scorecard;
            }
        }

        private static bool SameDice(int[] left, int[] right)
        {
            if (left == null || right == null || left.Length != right.Length)
                return false;

            for (var index = 0; index < left.Length; index++)
            {
                if (left[index] != right[index])
                    return false;
            }

            return true;
        }

        private void RememberMatch(MatchState match, int? localUserId)
        {
            _currentTurnUserId = match != null ? match.CurrentPlayerId : null;
            _matchType = match != null ? match.Type : null;
            _isAsync = match != null && match.IsAsync;
            if (match == null || match.Players == null)
            {
                _trackedCount = 0;
                return;
            }

            var order = OrderedIndexes(match.Players.Length, index => match.Players[index] != null ? match.Players[index].TurnOrder : int.MaxValue, index => match.Players[index] != null);
            _trackedCount = 0;
            for (var index = 0; index < order.Length && _trackedCount < PlayerScoreStrip.Capacity; index++)
            {
                var seat = match.Players[order[index]];
                _tracked[_trackedCount++] = new TrackedSeat
                {
                    UserId = seat.UserId,
                    MatchPlayerId = 0,
                    Name = seat.Nickname,
                    IsBot = seat.IsBot,
                    IsLocal = localUserId.HasValue && seat.UserId == localUserId,
                    Score = seat.FinalScore ?? SheetTotal(seat.ScoreSheet)
                };
            }
        }

        private void RememberStarted(StartedPlayer[] players, int? localUserId, int? currentPlayerId)
        {
            _currentTurnUserId = currentPlayerId;
            if (players == null)
            {
                _trackedCount = 0;
                return;
            }

            var order = OrderedIndexes(players.Length, index => players[index] != null ? players[index].TurnOrder : int.MaxValue, index => players[index] != null);
            var next = new TrackedSeat[PlayerScoreStrip.Capacity];
            var count = 0;
            for (var index = 0; index < order.Length && count < PlayerScoreStrip.Capacity; index++)
            {
                var seat = players[order[index]];
                next[count++] = new TrackedSeat
                {
                    UserId = seat.UserId,
                    MatchPlayerId = seat.MatchPlayerId,
                    Name = seat.Nickname,
                    IsBot = seat.IsBot,
                    IsLocal = localUserId.HasValue && seat.UserId == localUserId,
                    Score = FindTracked(seat.UserId, seat.MatchPlayerId)
                };
            }

            for (var index = 0; index < count; index++)
                _tracked[index] = next[index];

            _trackedCount = count;
        }

        private int FindTracked(int? userId, int matchPlayerId)
        {
            for (var index = 0; index < _trackedCount; index++)
            {
                var seat = _tracked[index];
                if (matchPlayerId != 0 && seat.MatchPlayerId == matchPlayerId)
                    return seat.Score;

                if (userId.HasValue && seat.UserId == userId)
                    return seat.Score;
            }

            return 0;
        }

        private void RememberScored(int? userId, int matchPlayerId, ScoreSheet sheet)
        {
            if (sheet == null)
                return;

            var total = SheetTotal(sheet);
            for (var index = 0; index < _trackedCount; index++)
            {
                var seat = _tracked[index];
                var samePlayer = matchPlayerId != 0 && seat.MatchPlayerId == matchPlayerId;
                var sameUser = userId.HasValue && seat.UserId == userId;
                if (!samePlayer && !sameUser)
                    continue;

                seat.Score = total;
                if (matchPlayerId != 0)
                    seat.MatchPlayerId = matchPlayerId;
                _tracked[index] = seat;
                return;
            }
        }

        private static int[] OrderedIndexes(int length, Func<int, int> turnOrder, Func<int, bool> present)
        {
            var count = 0;
            var indexes = new int[length];
            for (var index = 0; index < length; index++)
            {
                if (!present(index))
                    continue;

                indexes[count++] = index;
            }

            for (var index = 1; index < count; index++)
            {
                var key = indexes[index];
                var cursor = index - 1;
                while (cursor >= 0 && turnOrder(indexes[cursor]) > turnOrder(key))
                {
                    indexes[cursor + 1] = indexes[cursor];
                    cursor--;
                }

                indexes[cursor + 1] = key;
            }

            if (count == length)
                return indexes;

            var trimmed = new int[count];
            Array.Copy(indexes, trimmed, count);
            return trimmed;
        }

        private static int SheetTotal(ScoreSheet sheet)
        {
            if (sheet == null)
                return 0;

            var upper = Value(sheet.Ones) + Value(sheet.Twos) + Value(sheet.Threes) + Value(sheet.Fours) + Value(sheet.Fives) + Value(sheet.Sixes);
            var lower = Value(sheet.ThreeOfAKind) + Value(sheet.FourOfAKind) + Value(sheet.FullHouse) + Value(sheet.SmallStraight) + Value(sheet.LargeStraight) + Value(sheet.Yahtzee) + Value(sheet.Chance);
            var upperBonus = upper >= Scorecard.UpperBonusThreshold ? Scorecard.UpperBonusValue : 0;
            var yahtzeeBonus = sheet.YahtzeeBonusCount * Scorecard.YahtzeeBonusPoints;
            return upper + upperBonus + lower + yahtzeeBonus;
        }

        private static int Value(int? score)
        {
            return score ?? 0;
        }

        private sealed class TrackedSeat
        {
            public int? UserId;
            public int MatchPlayerId;
            public string Name;
            public bool IsBot;
            public bool IsLocal;
            public int Score;
        }

        private void ApplySeat(MatchState match, int? userId)
        {
            if (match == null || match.Players == null || !userId.HasValue)
                return;

            for (var index = 0; index < match.Players.Length; index++)
            {
                var seat = match.Players[index];
                if (seat == null || seat.UserId != userId)
                    continue;

                ApplySheet(_scorecard, seat.ScoreSheet);
                return;
            }
        }

        private static void ApplySheet(Scorecard card, ScoreSheet sheet)
        {
            card.Scores[YahtzeeCategory.Ones] = sheet != null ? sheet.Ones : null;
            card.Scores[YahtzeeCategory.Twos] = sheet != null ? sheet.Twos : null;
            card.Scores[YahtzeeCategory.Threes] = sheet != null ? sheet.Threes : null;
            card.Scores[YahtzeeCategory.Fours] = sheet != null ? sheet.Fours : null;
            card.Scores[YahtzeeCategory.Fives] = sheet != null ? sheet.Fives : null;
            card.Scores[YahtzeeCategory.Sixes] = sheet != null ? sheet.Sixes : null;
            card.Scores[YahtzeeCategory.ThreeOfAKind] = sheet != null ? sheet.ThreeOfAKind : null;
            card.Scores[YahtzeeCategory.FourOfAKind] = sheet != null ? sheet.FourOfAKind : null;
            card.Scores[YahtzeeCategory.FullHouse] = sheet != null ? sheet.FullHouse : null;
            card.Scores[YahtzeeCategory.SmallStraight] = sheet != null ? sheet.SmallStraight : null;
            card.Scores[YahtzeeCategory.LargeStraight] = sheet != null ? sheet.LargeStraight : null;
            card.Scores[YahtzeeCategory.Yahtzee] = sheet != null ? sheet.Yahtzee : null;
            card.Scores[YahtzeeCategory.Chance] = sheet != null ? sheet.Chance : null;
            card.SetYahtzeeBonusCount(sheet != null ? sheet.YahtzeeBonusCount : 0);
        }

        private static int[] HeldIndexes(bool[] held)
        {
            if (held == null || held.Length == 0)
                return Array.Empty<int>();

            var count = 0;
            for (var index = 0; index < held.Length; index++)
            {
                if (held[index])
                    count++;
            }

            var selected = new int[count];
            var write = 0;
            for (var index = 0; index < held.Length; index++)
            {
                if (!held[index])
                    continue;

                selected[write++] = index;
            }

            return selected;
        }

        private static int[] ConcreteFaces(int?[] faces)
        {
            if (faces == null || faces.Length != DiceGameEngine.DiceCount)
                return Array.Empty<int>();

            var copy = new int[DiceGameEngine.DiceCount];
            for (var index = 0; index < copy.Length; index++)
            {
                if (!faces[index].HasValue)
                    return Array.Empty<int>();

                copy[index] = faces[index].Value;
            }

            return copy;
        }

        private static int? LocalUserId()
        {
            var user = NetworkManager.Instance != null ? NetworkManager.Instance.CurrentUser : null;
            return user != null ? user.Id : (int?)null;
        }

        private void FitRollButtonFont()
        {
            var canvas = GetComponentInParent<Canvas>();
            // Caption + badge + dice scale together via UiRollButtonFit (fits any button width).
            if (rollDiceButton != null)
            {
                var fit = rollDiceButton.GetComponent<UiRollButtonFit>();
                if (fit != null)
                    fit.Fit(true);
            }

            if (_opponentTurnLabel != null)
            {
                _opponentTurnLabel.enableAutoSizing = false;
                _opponentTurnLabel.fontSize = UiFactory.CaptionSizeForCanvas(canvas, 15f);
            }

            if (_commitLabel != null)
            {
                _commitLabel.enableAutoSizing = false;
                _commitLabel.fontWeight = FontWeight.Bold;
                _commitLabel.fontStyle = FontStyles.Normal;
                _commitLabel.fontSize = UiFactory.CaptionSizeForCanvas(canvas, CommitButtonChrome.LabelSizePx);
                _commitLabel.alignment = TextAlignmentOptions.Center;
            }

            MatchCommitToRollButton();
        }


        private void SyncCommitSoftGlow(bool visible)
        {
            if (_commitButton == null || _commitButton.transform.parent == null)
                return;
            var glow = _commitButton.transform.parent.Find("BtnCommitSoftGlow");
            if (glow != null && glow.gameObject.activeSelf != visible)
                glow.gameObject.SetActive(visible);
        }

        private void MatchCommitToRollButton()
        {
            if (_commitRect == null)
                return;

            if (_tutorial && _commitButton != null && _commitButton.gameObject.activeSelf)
            {
                RaiseCommitOverTutorialHint();
                return;
            }

            if (_sheetRect != null && _commitRect.parent != _sheetRect)
                _commitRect.SetParent(_sheetRect, false);

            CommitButtonChrome.ApplySheetWidthLayout(_commitRect);
            SyncCommitSoftGlow(_commitButton != null && _commitButton.gameObject.activeSelf);
            UiFollowSoftGlow follow = null;
            if (_commitButton != null && _commitButton.transform.parent != null)
            {
                var glow = _commitButton.transform.parent.Find("BtnCommitSoftGlow");
                if (glow != null)
                    follow = glow.GetComponent<UiFollowSoftGlow>();
            }
            if (follow == null && _commitButton != null)
                follow = _commitButton.GetComponentInChildren<UiFollowSoftGlow>(true);
            if (follow != null)
                follow.Sync();
        }

        private float _categoryFontSize = 17f;

        private void FitCategoryFonts()
        {
            if (scoreRows == null || scoreRows.Count == 0)
                return;

            // Fixed Pilot sizes — binary-search autosize fought the dense 7-row sheet.
            _categoryFontSize = 17f;
            for (var index = 0; index < scoreRows.Count; index++)
            {
                var row = scoreRows[index];
                if (row == null || row.rowButton == null)
                    continue;

                var name = row.nameLabel;
                if (name == null)
                {
                    var nameTransform = row.rowButton.transform.Find("Meta/Name")
                                       ?? row.rowButton.transform.Find("Name");
                    if (nameTransform != null)
                        name = nameTransform.GetComponent<TextMeshProUGUI>();
                }

                if (name != null)
                {
                    name.enableAutoSizing = false;
                    name.fontSize = UiFactory.PilotPx(10.5f);
                    name.fontStyle = FontStyles.Normal;
                    name.color = UIThemeConfig.TextMuted;
                    name.overflowMode = TextOverflowModes.Truncate;
                    name.textWrappingMode = TextWrappingModes.NoWrap;
                }

                if (row.scoreValueText != null)
                {
                    row.scoreValueText.enableAutoSizing = false;
                    row.scoreValueText.fontSize = UiFactory.PilotPx(17f);
                    row.scoreValueText.fontStyle = FontStyles.Bold;
                }

                var valueElement = row.scoreValueText != null
                    ? row.scoreValueText.GetComponent<LayoutElement>()
                    : null;
                if (valueElement != null)
                {
                    valueElement.minWidth = 40f;
                    valueElement.preferredWidth = 48f;
                    valueElement.flexibleWidth = 0f;
                }
            }
        }

        private void LockCategoryFont(TextMeshProUGUI label)
        {
            if (label == null)
                return;

            UIThemeConfig.ApplyFont(label);
            label.enableAutoSizing = false;
            label.fontSize = UiFactory.PilotPx(10.5f);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Truncate;
        }

        private void WriteScore(TextMeshProUGUI label, int score, Color color, bool committed, bool valuableHint = false)
        {
            var text = valuableHint && !committed
                ? "+" + score.ToString(CultureInfo.InvariantCulture)
                : score.ToString(CultureInfo.InvariantCulture);
            UiFactory.ApplyAutoText(label, text, color);
            if (label == null)
                return;

            label.enableAutoSizing = false;
            label.fontSize = UiFactory.PilotPx(18f);
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.MidlineRight;
            KeepScoreAlignment(label);
        }

        private void WriteHint(TextMeshProUGUI label, string value)
        {
            UiFactory.ApplyAutoText(label, value, HintScoreColor);
            if (label == null)
                return;

            label.enableAutoSizing = false;
            label.fontSize = UiFactory.PilotPx(13f);
            label.fontStyle = FontStyles.Normal;
            KeepScoreAlignment(label);
        }

        private void KeepScoreAlignment(TextMeshProUGUI label)
        {
            if (label == null)
                return;

            label.alignment = TextAlignmentOptions.Right;
            label.enableAutoSizing = false;
        }

        private bool OpponentIsPlaying()
        {
            if (_ourTurn && !_botTurn)
                return false;

            if (_tableMode == TableMode.PassAndPlay)
                return false;

            return _online || _botTurn || _tableMode == TableMode.LocalNetwork || _tableMode == TableMode.Bluetooth;
        }

        private bool AnyDieKept()
        {
            if (dicePhysics == null)
                return false;

            var mask = dicePhysics.HeldMask();
            for (var index = 0; index < mask.Length; index++)
            {
                if (mask[index])
                    return true;
            }

            return false;
        }

        private static string RollCaption(int rollsLeft, bool anyKept)
        {
            _ = anyKept;
            if (rollsLeft <= 0)
                return GameText.Get("ui.gameplay.no_rolls_left");

            // First action of the turn is a throw; later actions are rerolls.
            if (rollsLeft >= RollsPerTurn)
                return GameText.Get("ui.gameplay.roll_dice");

            return GameText.Get("ui.gameplay.reroll");
        }

        private void StyleRollButtonChrome()
        {
            if (rollDiceButton == null)
                return;

            SoftenFooterButtonDepth(rollDiceButton);
            _rollsBadgeTmp = UiFactory.LayoutRollButton(
                rollDiceButton,
                GameText.Get("ui.gameplay.roll_dice"),
                "2/2");
            _rollCaptionTmp = UiFactory.GetButtonCaptionTmp(rollDiceButton);
            if (_rollsBadgeTmp != null && _rollsBadgeTmp.transform.parent != null)
                _rollsBadgeTmp.transform.parent.gameObject.SetActive(false);

            var diceIcon = rollDiceButton.transform.Find("Content/DiceIcon")?.GetComponent<Image>()
                           ?? rollDiceButton.transform.Find("DiceIcon")?.GetComponent<Image>();
            if (diceIcon != null)
                diceIcon.sprite = RollDiceIconSprite();
        }

        private void EnsurePilotScoreRows()
        {
            if (scoreRows == null)
                return;

            // Always refresh procedural Pilot glyphs after design iterations.
            CategoryIcons.Clear();
            _rollDiceSprite = null;
            _homeSprite = null;
            UiFactory.InvalidatePilotSprites();
            _categoryIconsWarmed = true;

            for (var index = 0; index < scoreRows.Count; index++)
            {
                var row = scoreRows[index];
                if (row?.rowButton == null)
                    continue;

                var rowLayout = row.rowButton.GetComponent<HorizontalLayoutGroup>();
                if (rowLayout != null)
                {
                    rowLayout.padding = new RectOffset(12, 12, 0, 0);
                    rowLayout.spacing = 6f;
                    rowLayout.childAlignment = TextAnchor.MiddleLeft;
                    rowLayout.childControlWidth = true;
                    rowLayout.childControlHeight = true;
                    rowLayout.childForceExpandWidth = false;
                    rowLayout.childForceExpandHeight = false;
                }

                var rowElement = row.rowButton.GetComponent<LayoutElement>();
                if (rowElement != null)
                {
                    // Figma ~48.5 preferred (active 50.5 with border); allow shrink on short phones.
                    // YADZY is the right-column footer and stays 49px, matching the bonus bar.
                    var isYadzy = row.category == YahtzeeCategory.Yahtzee;
                    rowElement.minWidth = 0f;
                    rowElement.preferredWidth = -1f;
                    rowElement.flexibleWidth = 1f;
                    rowElement.minHeight = isYadzy ? 49f : 36f;
                    rowElement.preferredHeight = isYadzy ? 49f : 48.5f;
                    rowElement.flexibleHeight = isYadzy ? 0f : 1f;
                }

                EnsureScoreCellChrome(row);

                // Ensure Meta / Icon / Name hierarchy matches Pilot cell.
                var meta = row.rowButton.transform.Find("Meta");
                if (meta == null)
                {
                    // Legacy flat Name — wrap into Meta stack when possible.
                    var legacyName = row.rowButton.transform.Find("Name");
                    meta = new GameObject("Meta", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement)).transform;
                    meta.gameObject.layer = gameObject.layer;
                    meta.SetParent(row.rowButton.transform, false);
                    meta.SetAsFirstSibling();
                    if (legacyName != null)
                        legacyName.SetParent(meta, false);
                }

                var metaLayout = meta.GetComponent<VerticalLayoutGroup>();
                if (metaLayout == null)
                    metaLayout = meta.gameObject.AddComponent<VerticalLayoutGroup>();
                metaLayout.spacing = 2f;
                metaLayout.padding = new RectOffset(0, 0, 0, 0);
                metaLayout.childAlignment = TextAnchor.UpperLeft;
                metaLayout.childControlWidth = true;
                metaLayout.childControlHeight = true;
                metaLayout.childForceExpandWidth = false;
                metaLayout.childForceExpandHeight = false;

                var metaElement = meta.GetComponent<LayoutElement>();
                if (metaElement == null)
                    metaElement = meta.gameObject.AddComponent<LayoutElement>();
                metaElement.flexibleWidth = 1f;
                metaElement.minWidth = 0f;
                metaElement.preferredWidth = -1f;
                // Icon 20 + gap 2 + caption 15 (Figma).
                metaElement.preferredHeight = 37f;
                metaElement.minHeight = 37f;
                metaElement.flexibleHeight = 0f;

                var iconTf = meta.Find("Icon");
                if (iconTf == null && row.categoryIcon != null)
                    iconTf = row.categoryIcon.transform;
                if (iconTf == null)
                {
                    var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
                    iconGo.layer = gameObject.layer;
                    iconGo.transform.SetParent(meta, false);
                    iconGo.transform.SetAsFirstSibling();
                    iconTf = iconGo.transform;
                    row.categoryIcon = iconGo.GetComponent<Image>();
                }
                else if (iconTf.parent != meta)
                {
                    iconTf.SetParent(meta, false);
                    iconTf.SetAsFirstSibling();
                }

                if (row.categoryIcon == null)
                    row.categoryIcon = iconTf.GetComponent<Image>();

                row.categoryIcon.sprite = CategoryIconSprite(row.category);
                row.categoryIcon.preserveAspect = true;
                row.categoryIcon.raycastTarget = false;
                row.categoryIcon.color = Color.white;
                ApplyCategoryIconSize(row.categoryIcon, row.category);

                var nameTf = meta.Find("Name");
                if (nameTf == null)
                    nameTf = row.rowButton.transform.Find("Name");
                if (nameTf != null && nameTf.parent != meta)
                {
                    nameTf.SetParent(meta, false);
                    nameTf.SetAsLastSibling();
                }

                if (row.nameLabel == null && nameTf != null)
                    row.nameLabel = nameTf.GetComponent<TextMeshProUGUI>();
                if (row.nameLabel != null)
                {
                    // Figma caption text-[10px] under the icon.
                    row.nameLabel.enableAutoSizing = false;
                    row.nameLabel.fontSize = UiFactory.PilotPx(10f);
                    row.nameLabel.fontWeight = FontWeight.Medium;
                    row.nameLabel.color = UIThemeConfig.TextMuted;
                    row.nameLabel.alignment = TextAlignmentOptions.MidlineLeft;
                    row.nameLabel.fontStyle = FontStyles.Normal;
                    row.nameLabel.overflowMode = TextOverflowModes.Truncate;
                    row.nameLabel.textWrappingMode = TextWrappingModes.NoWrap;
                    row.nameLabel.text = CategoryLabel(row.category);
                    row.nameLabel.gameObject.SetActive(true);
                    var nameLe = row.nameLabel.GetComponent<LayoutElement>();
                    if (nameLe == null)
                        nameLe = row.nameLabel.gameObject.AddComponent<LayoutElement>();
                    nameLe.minHeight = 15f;
                    nameLe.preferredHeight = 15f;
                    nameLe.flexibleWidth = 1f;
                    nameLe.minWidth = 0f;
                    nameLe.preferredWidth = -1f;
                    nameLe.ignoreLayout = false;
                }

                LayoutRebuilder.ForceRebuildLayoutImmediate(row.rowButton.transform as RectTransform);

                if (row.scoreValueText != null)
                {
                    row.scoreValueText.transform.SetAsLastSibling();
                    row.scoreValueText.fontSize = UiFactory.PilotPx(18f);
                    row.scoreValueText.enableAutoSizing = false;
                    row.scoreValueText.alignment = TextAlignmentOptions.MidlineRight;
                    var valueElement = row.scoreValueText.GetComponent<LayoutElement>();
                    if (valueElement == null)
                        valueElement = row.scoreValueText.gameObject.AddComponent<LayoutElement>();
                    valueElement.minWidth = 36f;
                    valueElement.preferredWidth = 40f;
                    valueElement.flexibleWidth = 0f;
                }
            }

            if (_sheetRect != null)
            {
                var sheetLayout = _sheetRect.GetComponent<VerticalLayoutGroup>();
                if (sheetLayout != null)
                {
                    sheetLayout.padding = new RectOffset(8, 8, 8, 8);
                    sheetLayout.spacing = 6f;
                }

                if (_sheetImage != null)
                {
                    _sheetImage.sprite = UiFactory.PilotPanelSprite;
                    _sheetImage.type = Image.Type.Sliced;
                    _sheetImage.color = SheetBodyColor;
                }

                var columns = _sheetRect.Find("ScoreGrid") ?? _sheetRect.Find("Columns");
                if (columns != null)
                {
                    var columnsLayout = columns.GetComponent<HorizontalLayoutGroup>();
                    if (columnsLayout != null)
                        columnsLayout.spacing = 6f;
                    for (var c = 0; c < columns.childCount; c++)
                    {
                        var colLayout = columns.GetChild(c).GetComponent<VerticalLayoutGroup>();
                        if (colLayout != null)
                            colLayout.spacing = 6f;
                    }
                }
            }
        }

        private static void ApplyCategoryIconSize(Image icon, YahtzeeCategory category)
        {
            if (icon == null)
                return;

            var le = icon.GetComponent<LayoutElement>();
            if (le == null)
                le = icon.gameObject.AddComponent<LayoutElement>();

            // Figma: shared icon height 20 (Chance 22). Width follows sprite aspect so the
            // left edge of the art lines up with the category caption (no extra left pad).
            var heightDesign = category == YahtzeeCategory.Chance ? 22f : 20f;
            var height = UiFactory.PilotPx(heightDesign);
            var width = height;
            var sprite = icon.sprite;
            if (sprite != null && sprite.rect.height > 0.01f)
                width = height * (sprite.rect.width / sprite.rect.height);

            le.minWidth = width;
            le.preferredWidth = width;
            le.minHeight = height;
            le.preferredHeight = height;
            le.flexibleWidth = 0f;
            le.flexibleHeight = 0f;
            icon.preserveAspect = true;
            icon.type = Image.Type.Simple;
        }

        private void RefreshRollChrome(int rollsLeft, bool anyKept, bool opponentTurn)
        {
            if (opponentTurn)
                return;

            var total = Mathf.Max(1, RollsPerTurn);
            var left = Mathf.Clamp(rollsLeft, 0, total);
            var firstThrow = left >= total;
            var exhausted = left <= 0;
            // Badge counts remaining rerolls only (first throw is separate).
            var rerollMax = Mathf.Max(1, total - 1);

            if (_rollCaptionTmp != null)
            {
                _rollCaptionTmp.text = RollCaption(rollsLeft, anyKept);
                _rollCaptionTmp.fontWeight = FontWeight.Bold;
            }

            if (_rollsBadgeTmp != null)
            {
                var badgeRoot = _rollsBadgeTmp.transform.parent != null
                    ? _rollsBadgeTmp.transform.parent.gameObject
                    : _rollsBadgeTmp.gameObject;
                // Hide before the first throw and after all rerolls are spent.
                var showBadge = !firstThrow && !exhausted;
                badgeRoot.SetActive(showBadge);

                if (showBadge)
                {
                    var remainingRerolls = Mathf.Clamp(left, 0, rerollMax);
                    _rollsBadgeTmp.text = remainingRerolls.ToString(CultureInfo.InvariantCulture) + "/" +
                                          rerollMax.ToString(CultureInfo.InvariantCulture);
                    _rollsBadgeTmp.fontWeight = FontWeight.Bold;
                }
            }
            else if (rollsLeftText != null && rollsLeftText.gameObject.activeSelf)
            {
                rollsLeftText.text = firstThrow
                    ? RollCaption(rollsLeft, anyKept)
                    : Mathf.Clamp(left, 0, rerollMax).ToString(CultureInfo.InvariantCulture) + "/" +
                      rerollMax.ToString(CultureInfo.InvariantCulture);
            }

            ApplyRollButtonEnabledVisual(!exhausted);
            FitRollButtonFont();
        }

        private void ApplyRollButtonEnabledVisual(bool enabled)
        {
            if (rollDiceButton == null)
                return;

            // Keep Button + feedback in sync so a spent roll cannot animate/press.
            rollDiceButton.interactable = enabled
                && !_busy
                && !OpponentIsPlaying()
                && !ActionsLocked;

            var faceColor = enabled ? UIThemeConfig.ButtonAccent : RollDisabledFace;
            var depthColor = enabled ? UIThemeConfig.ButtonAccentDepth : RollDisabledDepth;
            var labelColor = enabled ? UIThemeConfig.TextOnAccent : RollDisabledLabel;
            var iconColor = enabled ? Color.white : RollDisabledIcon;

            var face = rollDiceButton.transform.Find("Face")?.GetComponent<Image>();
            if (face != null)
                face.color = faceColor;

            var depth = rollDiceButton.transform.Find("DepthLedge")?.GetComponent<Image>();
            if (depth != null)
                depth.color = depthColor;

            var feedback = rollDiceButton.GetComponent<UiButtonPressMotion>();
            if (feedback != null)
                feedback.BindRestFace(faceColor, UiFactory.PilotPx(3f), enabled ? 1.06f : 1f, enabled ? 1.02f : 1f);

            if (_rollCaptionTmp != null)
                _rollCaptionTmp.color = labelColor;

            if (_rollsBadgeTmp != null)
            {
                _rollsBadgeTmp.color = labelColor;
                var badgeImage = _rollsBadgeTmp.transform.parent != null
                    ? _rollsBadgeTmp.transform.parent.GetComponent<Image>()
                    : null;
                if (badgeImage != null)
                    badgeImage.color = enabled ? new Color(1f, 1f, 1f, 0.12f) : new Color(0f, 0f, 0f, 0.14f);
            }

            var diceIcon = rollDiceButton.transform.Find("Content/DiceIcon")?.GetComponent<Image>()
                           ?? rollDiceButton.transform.Find("DiceIcon")?.GetComponent<Image>();
            if (diceIcon != null)
                diceIcon.color = iconColor;
        }

        private static Sprite HomeIconSprite()
        {
            if (_homeSprite != null)
                return _homeSprite;

            var figma = UiFactory.FigmaMenuIcon("game_home");
            if (figma != null)
            {
                _homeSprite = figma;
                return _homeSprite;
            }

            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            for (var i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32(0, 0, 0, 0);

            var fill = new Color32(31, 36, 32, 255);

            for (var y = 22; y < 72; y++)
            {
                var t = (y - 22) / 50f;
                var half = Mathf.RoundToInt(Mathf.Lerp(2f, 50f, t));
                for (var x = 64 - half; x <= 64 + half; x++)
                {
                    if (x >= 0 && x < size)
                        pixels[y * size + x] = fill;
                }
            }

            for (var y = 60; y < 112; y++)
            for (var x = 34; x < 94; x++)
                pixels[y * size + x] = fill;

            for (var y = 28; y < 58; y++)
            for (var x = 82; x < 96; x++)
                pixels[y * size + x] = fill;

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            _homeSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            _homeSprite.name = "HomeIconFallback";
            return _homeSprite;
        }

        private static Sprite _homeSprite;
        private static bool _categoryIconsWarmed;
        private static readonly Dictionary<YahtzeeCategory, Sprite> CategoryIcons = new Dictionary<YahtzeeCategory, Sprite>();

        private static Sprite CategoryIconSprite(YahtzeeCategory category)
        {
            if (CategoryIcons.TryGetValue(category, out var cached) && cached != null)
                return cached;

            var resourceName = category switch
            {
                YahtzeeCategory.Ones => "icon_ones",
                YahtzeeCategory.Twos => "icon_twos",
                YahtzeeCategory.Threes => "icon_threes",
                YahtzeeCategory.Fours => "icon_fours",
                YahtzeeCategory.Fives => "icon_fives",
                YahtzeeCategory.Sixes => "icon_sixes",
                YahtzeeCategory.ThreeOfAKind => "icon_three_kind",
                YahtzeeCategory.FourOfAKind => "icon_four_kind",
                YahtzeeCategory.FullHouse => "icon_full_house",
                YahtzeeCategory.SmallStraight => "icon_small_street",
                YahtzeeCategory.LargeStraight => "icon_big_street",
                YahtzeeCategory.Chance => "icon_chance",
                YahtzeeCategory.Yahtzee => "icon_yadzy",
                _ => null
            };

            Sprite sprite = null;
            if (!string.IsNullOrEmpty(resourceName))
                sprite = Resources.Load<Sprite>("UI/Game/Combinations/" + resourceName);

            if (sprite == null)
            {
                var face = category switch
                {
                    YahtzeeCategory.Ones => 1,
                    YahtzeeCategory.Twos => 2,
                    YahtzeeCategory.Threes => 3,
                    YahtzeeCategory.Fours => 4,
                    YahtzeeCategory.Fives => 5,
                    YahtzeeCategory.Sixes => 6,
                    _ => 0
                };
                sprite = face > 0 ? BuildFaceDieIcon(face) : BuildComboIconSprite(category);
            }

            CategoryIcons[category] = sprite;
            return sprite;
        }

        private static Sprite RollDiceIconSprite()
        {
            if (_rollDiceSprite != null)
                return _rollDiceSprite;

            var figma = UiFactory.FigmaMenuIcon("game_roll");
            if (figma != null)
            {
                _rollDiceSprite = figma;
                return _rollDiceSprite;
            }

            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[size * size];
            for (var i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32(0, 0, 0, 0);

            var dieA = new Color32(255, 255, 255, 255);
            var dieB = new Color32(255, 255, 255, 235);
            var clear = new Color32(0, 0, 0, 0);

            void Die(int ox, int oy, int s, Color32 face, int[] pips)
            {
                FillRoundedRect(pixels, size, ox, oy, ox + s, oy + s, 6, face);
                var step = s / 3;
                var origin = ox + step / 2;
                var originY = oy + step / 2;
                foreach (var idx in pips)
                {
                    var cx = origin + (idx % 3) * step;
                    var cy = originY + (idx / 3) * step;
                    FillCircle(pixels, size, cx, cy, Mathf.Max(2, s / 10), clear);
                }
            }

            Die(22, 8, 30, dieB, new[] { 0, 2, 4, 6, 8 });
            Die(8, 20, 32, dieA, new[] { 0, 8 });

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            _rollDiceSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            _rollDiceSprite.name = "RollDiceFallback";
            return _rollDiceSprite;
        }

        private static Sprite _rollDiceSprite;

        private static Sprite BuildFaceDieIcon(int face)
        {
            // Figma upper-section die: 20×20 white, border #D9D9E0, radius 2, pip #2D2D2D.
            const int size = 40;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[size * size];
            var clear = new Color32(0, 0, 0, 0);
            var body = new Color32(255, 255, 255, 255);
            var ring = new Color32(217, 217, 224, 255); // #D9D9E0
            var pip = new Color32(45, 45, 45, 255);     // #2D2D2D
            for (var i = 0; i < pixels.Length; i++)
                pixels[i] = clear;

            FillRoundedRect(pixels, size, 2, 2, size - 2, size - 2, 4, body);
            StrokeRoundedRect(pixels, size, 2, 2, size - 2, size - 2, 4, ring);

            int[] Pips(int v) => v switch
            {
                1 => new[] { 4 },
                2 => new[] { 0, 8 },
                3 => new[] { 0, 4, 8 },
                4 => new[] { 0, 2, 6, 8 },
                5 => new[] { 0, 2, 4, 6, 8 },
                _ => new[] { 0, 2, 3, 5, 6, 8 }
            };

            foreach (var idx in Pips(face))
            {
                var col = idx % 3;
                var row = idx / 3;
                var cx = 10 + col * 10;
                var cy = 10 + row * 10;
                FillRoundedRect(pixels, size, cx - 2, cy - 2, cx + 2, cy + 2, 2, pip);
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = "DieFace" + face;
            return sprite;
        }

        private static Sprite BuildComboIconSprite(YahtzeeCategory category)
        {
            // Figma lower-section: spaced 20×20 dice (gap 2), orange blanks for YADZY, star for Chance.
            var orange = new Color32(240, 165, 106, 255); // #F0A56A
            var white = new Color32(255, 255, 255, 217);  // opacity ~0.85
            var ring = new Color32(209, 213, 219, 255);   // #D1D5DB
            var pip = new Color32(26, 26, 26, 255);

            const int die = 20;
            const int gap = 2;
            const int height = 22;
            int count;
            switch (category)
            {
                case YahtzeeCategory.ThreeOfAKind: count = 3; break;
                case YahtzeeCategory.FourOfAKind:
                case YahtzeeCategory.SmallStraight: count = 4; break;
                case YahtzeeCategory.FullHouse:
                case YahtzeeCategory.LargeStraight:
                case YahtzeeCategory.Yahtzee: count = 5; break;
                case YahtzeeCategory.Chance: count = 1; break;
                default: count = 3; break;
            }

            var width = category == YahtzeeCategory.Chance
                ? 22
                : die * count + gap * Mathf.Max(0, count - 1);

            if (category == YahtzeeCategory.Chance)
            {
                var star = UiFactory.FigmaMenuIcon("game_chance");
                if (star != null)
                {
                    star.name = "Combo_Chance";
                    return star;
                }
            }

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            var pixels = new Color32[width * height];
            for (var i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32(0, 0, 0, 0);

            void MiniFace(int x, int y, int faceValue, bool solidOrange)
            {
                var face = solidOrange ? orange : white;
                FillRoundedRect(pixels, width, x, y, x + die, y + die, 3, face);
                StrokeRoundedRect(pixels, width, x, y, x + die, y + die, 3, ring);
                if (solidOrange)
                    return;

                int[] map = faceValue switch
                {
                    1 => new[] { 4 },
                    2 => new[] { 0, 8 },
                    3 => new[] { 0, 4, 8 },
                    4 => new[] { 0, 2, 6, 8 },
                    5 => new[] { 0, 2, 4, 6, 8 },
                    _ => new[] { 0, 2, 3, 5, 6, 8 }
                };
                foreach (var idx in map)
                {
                    var cx = x + 4 + (idx % 3) * 6;
                    var cy = y + 4 + (idx / 3) * 6;
                    FillRoundedRect(pixels, width, cx, cy, cx + 3, cy + 3, 1, pip);
                }
            }

            switch (category)
            {
                case YahtzeeCategory.ThreeOfAKind:
                    MiniFace(0, 1, 1, false);
                    MiniFace(die + gap, 1, 1, false);
                    MiniFace((die + gap) * 2, 1, 1, false);
                    break;
                case YahtzeeCategory.FourOfAKind:
                    for (var i = 0; i < 4; i++)
                        MiniFace(i * (die + gap), 1, 1, false);
                    break;
                case YahtzeeCategory.FullHouse:
                    MiniFace(0, 1, 1, false);
                    MiniFace(die + gap, 1, 1, false);
                    MiniFace((die + gap) * 2, 1, 1, false);
                    MiniFace((die + gap) * 3, 1, 6, false);
                    MiniFace((die + gap) * 4, 1, 6, false);
                    break;
                case YahtzeeCategory.SmallStraight:
                    for (var i = 0; i < 4; i++)
                        MiniFace(i * (die + gap), 1, i + 1, false);
                    break;
                case YahtzeeCategory.LargeStraight:
                    for (var i = 0; i < 5; i++)
                        MiniFace(i * (die + gap), 1, i + 1, false);
                    break;
                case YahtzeeCategory.Yahtzee:
                    for (var i = 0; i < 5; i++)
                        MiniFace(i * (die + gap), 1, 0, true);
                    break;
                case YahtzeeCategory.Chance:
                    FillRoundedRect(pixels, width, 1, 1, 21, 21, 2, white);
                    StrokeRoundedRect(pixels, width, 1, 1, 21, 21, 2, ring);
                    DrawStar(pixels, width, 11, 11, 7, 3, new Color32(58, 75, 196, 255));
                    break;
                default:
                    MiniFace(0, 1, 1, false);
                    break;
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = "Combo_" + category;
            return sprite;
        }

        private static void FillRoundedRect(Color32[] pixels, int stride, int x0, int y0, int x1, int y1, int radius, Color32 color)
        {
            if (x1 <= x0 || y1 <= y0)
                return;

            radius = Mathf.Clamp(radius, 0, Mathf.Min((x1 - x0) / 2, (y1 - y0) / 2));
            for (var y = y0; y < y1; y++)
            for (var x = x0; x < x1; x++)
            {
                if (x < 0 || y < 0 || x >= stride || y * stride + x >= pixels.Length)
                    continue;

                var inside = true;
                if (x < x0 + radius && y < y0 + radius)
                    inside = (x - (x0 + radius)) * (x - (x0 + radius)) + (y - (y0 + radius)) * (y - (y0 + radius)) <= radius * radius;
                else if (x >= x1 - radius && y < y0 + radius)
                    inside = (x - (x1 - 1 - radius)) * (x - (x1 - 1 - radius)) + (y - (y0 + radius)) * (y - (y0 + radius)) <= radius * radius;
                else if (x < x0 + radius && y >= y1 - radius)
                    inside = (x - (x0 + radius)) * (x - (x0 + radius)) + (y - (y1 - 1 - radius)) * (y - (y1 - 1 - radius)) <= radius * radius;
                else if (x >= x1 - radius && y >= y1 - radius)
                    inside = (x - (x1 - 1 - radius)) * (x - (x1 - 1 - radius)) + (y - (y1 - 1 - radius)) * (y - (y1 - 1 - radius)) <= radius * radius;

                if (inside)
                    pixels[y * stride + x] = color;
            }
        }

        private static void StrokeRoundedRect(Color32[] pixels, int stride, int x0, int y0, int x1, int y1, int radius, Color32 color)
        {
            // Thin ring via difference of fills — keep cheap: only edge band.
            for (var y = y0; y < y1; y++)
            for (var x = x0; x < x1; x++)
            {
                if (x < 0 || y < 0 || x >= stride)
                    continue;
                var onEdge = x == x0 || y == y0 || x == x1 - 1 || y == y1 - 1;
                if (!onEdge)
                    continue;
                pixels[y * stride + x] = color;
            }
        }

        private static void FillCircle(Color32[] pixels, int stride, int cx, int cy, int radius, Color32 color)
        {
            var r2 = radius * radius;
            var height = pixels.Length / Mathf.Max(1, stride);
            for (var y = cy - radius; y <= cy + radius; y++)
            for (var x = cx - radius; x <= cx + radius; x++)
            {
                if (x < 0 || y < 0 || x >= stride || y >= height)
                    continue;
                var idx = y * stride + x;
                if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r2)
                    pixels[idx] = color;
            }
        }

        private static void DrawStar(Color32[] pixels, int stride, int cx, int cy, int outer, int inner, Color32 color)
        {
            var height = pixels.Length / Mathf.Max(1, stride);
            for (var y = cy - outer; y <= cy + outer; y++)
            for (var x = cx - outer; x <= cx + outer; x++)
            {
                if (x < 0 || y < 0 || x >= stride || y >= height)
                    continue;
                var dx = x - cx;
                var dy = y - cy;
                var angle = Mathf.Atan2(dy, dx);
                var dist = Mathf.Sqrt(dx * dx + dy * dy);
                // 5-point star radius modulation
                var sector = (angle + Mathf.PI / 2f + Mathf.PI * 2f) % (Mathf.PI * 2f / 5f);
                var t = Mathf.Abs(sector - Mathf.PI / 5f) / (Mathf.PI / 5f);
                var edge = Mathf.Lerp(outer, inner, t);
                if (dist <= edge)
                    pixels[y * stride + x] = color;
            }
        }

        private void StartTurnClock(string expiresAt)
        {
            _clockGeneration++;
            _expireSent = false;
            _turnWarningSent = false;
            _asyncDeadlineText = null;

            if (_isAsync)
            {
                _expireSent = true;
                _localClockFallbackArmed = true;
                WriteClock(-1);
                if (!string.IsNullOrEmpty(expiresAt)
                    && DateTimeOffset.TryParse(
                        expiresAt,
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind,
                        out var asyncExpires))
                {
                    var left = asyncExpires.UtcDateTime - DateTime.UtcNow;
                    if (left.TotalDays >= 1d)
                        _asyncDeadlineText = Math.Ceiling(left.TotalDays).ToString(CultureInfo.InvariantCulture) + "д";
                    else if (left.TotalHours >= 1d)
                        _asyncDeadlineText = Math.Ceiling(left.TotalHours).ToString(CultureInfo.InvariantCulture) + "ч";
                    else if (left.TotalSeconds > 0d)
                        _asyncDeadlineText = Math.Ceiling(left.TotalMinutes).ToString(CultureInfo.InvariantCulture) + "м";
                }

                if (isActiveAndEnabled)
                    RefreshScoreboard();
                return;
            }

            if (string.IsNullOrEmpty(expiresAt))
            {
                _localClockFallbackArmed = false;
                WriteClock(-1);
                return;
            }

            if (!DateTimeOffset.TryParse(
                    expiresAt,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind,
                    out var expires))
            {
                _localClockFallbackArmed = false;
                WriteClock(-1);
                return;
            }

            // Real server deadline replaces any local 30s fallback.
            if (!_localClockFallbackArmed)
                _localClockFallbackArmed = true;

            var generation = _clockGeneration;
            _ = RunTurnClock(generation, expires.UtcDateTime);
        }

        private async Task RunTurnClock(int generation, DateTime expiresUtc)
        {
            while (generation == _clockGeneration && this != null)
            {
                var left = (int)Math.Ceiling((expiresUtc - DateTime.UtcNow).TotalSeconds);
                if (left < 0)
                    left = 0;

                WriteClock(left);
                if (!_turnWarningSent && _online && _ourTurn && left > 0 && left <= 30)
                {
                    _turnWarningSent = true;
                    PlayTurnAttention();
                }

                if (left == 0)
                {
                    if (_online && !_expireSent && NetworkManager.Instance != null)
                    {
                        _expireSent = true;
                        try
                        {
                            var state = await NetworkManager.Instance.ExpireTurn();
                            if (generation != _clockGeneration || this == null)
                                return;

                            if (state != null && state.Match != null && state.Match.Status == "cancelled")
                                LeaveClosedMatch();
                            else if (state != null && state.Match != null && state.Match.Status != "finished")
                                await ApplyGameState(state);
                        }
                        catch (Exception exception)
                        {
                            Debug.LogWarning("Yahtzee turn clock: " + exception.Message);
                        }
                    }

                    return;
                }

                try
                {
                    await Task.Delay(250);
                }
                catch (Exception)
                {
                    return;
                }
            }
        }

        private void WriteClock(int seconds)
        {
            if (seconds == _clockShown)
                return;

            _clockShown = seconds;
            if (isActiveAndEnabled)
                RefreshScoreboard();
        }

        private void HandleOpponentDisconnected(OpponentDisconnectedEvent notice)
        {
            if (!ListensToOnlineMatch() || notice == null)
                return;

            // Async matches ignore disconnect / reconnect banners.
            if (_isAsync)
                return;

            var me = LocalUserId();
            var seconds = Mathf.Max(1, notice.ReconnectSeconds > 0 ? notice.ReconnectSeconds : 30);
            var name = string.IsNullOrWhiteSpace(notice.Nickname) ? GameText.Get("ui.gameplay.player_default") : notice.Nickname;

            // Local player lost connection — MainMenu shows «Переподключиться»; keep a prompt if still here.
            if (me.HasValue && notice.UserId == me)
            {
                if (!isActiveAndEnabled)
                    return;

                HideAbsence();
                ShowReturnPrompt(GameText.Format(
                    "ui.gameplay.link_lost_prompt",
                    seconds.ToString(CultureInfo.InvariantCulture)));
                return;
            }

            if (!isActiveAndEnabled)
                return;

            HideDecision();
            StartDisconnectGrace(seconds, name);
        }

        private void HandleReplacedByBot(PlayerReplacedByBotEvent replaced)
        {
            if (!isActiveAndEnabled || !ListensToOnlineMatch() || replaced == null)
                return;

            HideDecision();
            var me = LocalUserId();
            if (me.HasValue && replaced.ReplacedUserId == me)
            {
                ShowAbsence(GameText.Get("ui.gameplay.bot_for_you"), true);
                return;
            }

            ShowAbsence(GameText.Get("ui.gameplay.bot_for_player"), false);
        }

        private bool _onlineResultsShown;

        private void HandleMatchOver(MatchOverEvent over)
        {
            if (!isActiveAndEnabled || !ListensToOnlineMatch() || over == null)
                return;

            if (_onlineResultsShown)
                return;

            HideDecision();
            HideAbsence();
            _waitingDisconnect = false;
            _graceGeneration++;
            WriteClock(-1);
            DiscardLocalSessions();
            if (NetworkManager.Instance != null)
                NetworkManager.Instance.ForgetLocalMatch();

            if (over.Standings != null && over.Standings.Length > 0)
            {
                _onlineResultsShown = true;
                MatchResultsBridge.PresentFromStandings(
                    over.Standings,
                    LocalUserId(),
                    over.Reason,
                    over.WinnerUserIds);
                return;
            }

            LeaveClosedMatch();
        }

        private async Task PresentOnlineFinishFromMatch(MatchState match, string reason)
        {
            if (_onlineResultsShown || match == null)
                return;

            _onlineResultsShown = true;
            HideDecision();
            HideAbsence();
            WriteClock(-1);
            DiscardLocalSessions();
            if (NetworkManager.Instance != null)
                NetworkManager.Instance.ForgetLocalMatch();

            if (match.Players == null || match.Players.Length == 0)
            {
                LeaveClosedMatch();
                return;
            }

            var localId = LocalUserId();
            var rows = new List<MatchResultRow>();
            var top = 0;
            for (var index = 0; index < match.Players.Length; index++)
            {
                var seat = match.Players[index];
                if (seat == null)
                    continue;

                var score = seat.FinalScore ?? 0;
                if (score > top)
                    top = score;
                rows.Add(new MatchResultRow
                {
                    Nickname = string.IsNullOrWhiteSpace(seat.Nickname) ? (seat.IsBot ? GameText.Get("ui.common.bot") : GameText.Get("ui.gameplay.player_default")) : seat.Nickname,
                    Score = score,
                    IsLocal = localId.HasValue && seat.UserId == localId,
                    IsBot = seat.IsBot
                });
            }

            rows.Sort((a, b) => b.Score.CompareTo(a.Score));
            var won = string.Equals(reason, "forfeit", StringComparison.OrdinalIgnoreCase);
            if (!won)
            {
                for (var index = 0; index < rows.Count; index++)
                {
                    if (rows[index].IsLocal && rows[index].Score >= top)
                        won = true;
                }
            }
            else
            {
                for (var index = 0; index < rows.Count; index++)
                {
                    if (rows[index].IsLocal)
                    {
                        won = true;
                        break;
                    }
                }
            }

            MatchResultsBridge.Present(rows, GameText.Get(won ? "ui.gameplay.victory" : "ui.gameplay.match_over"), false);
            await Task.CompletedTask;
        }

        private void LeaveClosedMatch()
        {
            HideDecision();
            HideAbsence();
            WriteClock(-1);
            DiscardLocalSessions();
            if (NetworkManager.Instance != null)
                NetworkManager.Instance.ForgetLocalMatch();
            if (UIManager.Instance != null)
                UIManager.Instance.SwitchToScreen(ScreenType.MainMenu);
        }

        private void HandlePlayerReconnected(PlayerReconnectedEvent returned)
        {
            if (!isActiveAndEnabled || !ListensToOnlineMatch() || returned == null)
                return;

            var me = LocalUserId();
            // Ignore own reconnect echo; only clear the waiting banner when the opponent is back.
            if (me.HasValue && returned.UserId == me)
                return;

            _graceGeneration++;
            _waitingDisconnect = false;
            HideDecision();
            HideAbsence();
            StartTurnClock(returned.TurnExpiresAt);
            UpdateUI(_scorecard, _dice, _rollsLeft);
        }

        /// <summary>
        /// 3–4p table: a seat left permanently (frozen sheet, no bot). Refresh authoritative state.
        /// </summary>
        private async void HandlePlayerLeft(PlayerLeftEvent left)
        {
            if (!isActiveAndEnabled || !ListensToOnlineMatch() || left == null || NetworkManager.Instance == null)
                return;

            if (NetworkManager.Instance.ActiveMatchId.HasValue
                && left.MatchId != NetworkManager.Instance.ActiveMatchId.Value)
                return;

            var me = LocalUserId();
            if (me.HasValue && left.UserId == me)
                return;

            _graceGeneration++;
            _waitingDisconnect = false;
            HideDecision();
            HideAbsence();

            var nick = string.IsNullOrWhiteSpace(left.Nickname)
                ? GameText.Get("ui.gameplay.player_default")
                : left.Nickname;
            PlayerFeedback.Report(new FeedbackEvent(
                "PLAYER_LEFT",
                GameText.Format("ui.gameplay.player_left", nick),
                FeedbackSeverity.Toast,
                ApiErrorCategory.Gameplay,
                false));

            try
            {
                var state = await NetworkManager.Instance.ExpireTurn();
                if (this == null || state == null)
                    return;
                await ApplyGameState(state);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Yahtzee player left catch-up: " + exception.Message);
            }
        }

        private void RefreshAbsence(MatchState match)
        {
            if (match == null)
                return;

            var missing = DisconnectedSeat(match);
            var me = LocalUserId();
            if (missing != null)
            {
                if (me.HasValue && missing.UserId == me)
                {
                    HideAbsence();
                    var left = RemainingReconnectSeconds(match);
                    ShowReturnPrompt(GameText.Format(
                        "ui.gameplay.link_lost_prompt",
                        left.ToString(CultureInfo.InvariantCulture)));
                    return;
                }

                HideDecision();
                if (!_waitingDisconnect)
                {
                    var nick = string.IsNullOrWhiteSpace(missing.Nickname) ? GameText.Get("ui.gameplay.player_default") : missing.Nickname;
                    StartDisconnectGrace(RemainingReconnectSeconds(match), nick);
                }

                return;
            }

            if (!string.IsNullOrEmpty(match.ReconnectDeadlineAt))
            {
                HideDecision();
                if (!_waitingDisconnect)
                    StartDisconnectGrace(RemainingReconnectSeconds(match), GameText.Get("ui.gameplay.player_default"));
                return;
            }

            HideDecision();
            // Keep the waiting banner until PlayerReconnected — don't clear it on unrelated state sync.
            if (_waitingDisconnect)
                return;

            if (match.Players == null)
            {
                HideAbsence();
                return;
            }

            var local = LocalUserId();
            for (var index = 0; index < match.Players.Length; index++)
            {
                var seat = match.Players[index];
                if (seat == null || !seat.IsBot || !seat.OriginUserId.HasValue)
                    continue;

                if (local.HasValue && seat.OriginUserId == local)
                    ShowAbsence(GameText.Get("ui.gameplay.bot_for_you"), true);
                else
                    ShowAbsence(GameText.Get("ui.gameplay.bot_for_player"), false);

                return;
            }

            HideAbsence();
        }

        private static int RemainingReconnectSeconds(MatchState match)
        {
            if (match == null || string.IsNullOrWhiteSpace(match.ReconnectDeadlineAt))
                return 30;

            if (!DateTimeOffset.TryParse(
                    match.ReconnectDeadlineAt,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind,
                    out var until))
                return 30;

            return Mathf.Max(1, (int)Math.Ceiling((until - DateTimeOffset.UtcNow).TotalSeconds));
        }

        private string _waitingDisconnectName = string.Empty;

        private void StartDisconnectGrace(int seconds, string opponentName)
        {
            if (_waitingDisconnect)
                return;

            _waitingDisconnectName = string.IsNullOrWhiteSpace(opponentName) ? GameText.Get("ui.gameplay.player_default") : opponentName;
            var left = Mathf.Max(1, seconds);
            _waitingDisconnect = true;
            _hasSelection = false;
            WriteClock(-1);
            var generation = ++_graceGeneration;
            ShowWaitingDisconnect(left);
            // Freeze roll / hold / score while waiting for the opponent to return.
            UpdateUI(_scorecard, _dice, _rollsLeft);
            _ = WaitDisconnectGrace(generation, left);
        }

        private void ShowWaitingDisconnect(int secondsLeft)
        {
            ShowAbsence(
                GameText.Format(
                    "ui.gameplay.waiting_named",
                    _waitingDisconnectName,
                    secondsLeft.ToString(CultureInfo.InvariantCulture)),
                false);
        }

        private async Task WaitDisconnectGrace(int generation, int seconds)
        {
            var left = Mathf.Max(1, seconds);
            try
            {
                while (left > 0)
                {
                    if (generation != _graceGeneration || this == null || !isActiveAndEnabled)
                        return;

                    ShowWaitingDisconnect(left);
                    await Task.Delay(TimeSpan.FromSeconds(1));
                    left--;
                }
            }
            catch (Exception)
            {
                return;
            }

            if (generation != _graceGeneration || this == null || !isActiveAndEnabled || NetworkManager.Instance == null)
            {
                _waitingDisconnect = false;
                return;
            }

            ShowWaitingDisconnect(0);
            _waitingDisconnect = false;

            try
            {
                // Queues resolve via reconnect deadline → forfeit. Custom 1v1 keeps waiting (no claim/bot).
                var state = await NetworkManager.Instance.ExpireTurn();
                if (generation != _graceGeneration || this == null)
                    return;

                if (state?.Match == null)
                    return;

                if (state.Match.Status == "finished")
                {
                    await PresentOnlineFinishFromMatch(state.Match, "forfeit");
                    return;
                }

                if (state.Match.Status == "cancelled")
                {
                    LeaveClosedMatch();
                    return;
                }

                await ApplyGameState(state);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Yahtzee disconnect grace: " + exception.Message);
            }
        }

        private void PlayTurnAttention()
        {
#if UNITY_ANDROID || UNITY_IOS
            if (Application.platform == RuntimePlatform.Android || Application.platform == RuntimePlatform.IPhonePlayer)
            {
                Handheld.Vibrate();
                return;
            }
#endif
            PlayTurnChime();
        }

        private void PlayTurnChime()
        {
            if (_turnChime == null)
                _turnChime = BuildTurnChime();

            var source = GetComponent<AudioSource>();
            if (source == null)
                source = gameObject.AddComponent<AudioSource>();

            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.PlayOneShot(_turnChime, 0.35f);
        }

        private static AudioClip BuildTurnChime()
        {
            const int sampleRate = 44100;
            const float duration = 0.16f;
            var count = Mathf.CeilToInt(sampleRate * duration);
            var data = new float[count];
            for (var index = 0; index < count; index++)
            {
                var time = index / (float)sampleRate;
                var envelope = Mathf.Sin(Mathf.PI * index / count);
                data[index] = Mathf.Sin(2f * Mathf.PI * 880f * time) * envelope * 0.22f;
            }

            var clip = AudioClip.Create("TurnWarning", count, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static MatchSeat DisconnectedSeat(MatchState match)
        {
            if (match == null || match.Players == null)
                return null;

            for (var index = 0; index < match.Players.Length; index++)
            {
                var seat = match.Players[index];
                if (seat != null && seat.ConnectionStatus == "disconnected")
                    return seat;
            }

            return null;
        }

        private void ShowReturnPrompt(string message)
        {
            EnsureDecision();
            if (_decisionLabel != null)
            {
                _decisionLabel.text = message;
                WrapInside(_decisionLabel);
            }

            if (_decisionRoot != null)
                _decisionRoot.SetActive(true);
        }

        private void HideDecision()
        {
            if (_decisionRoot != null)
                _decisionRoot.SetActive(false);
        }

        private void ShowAbsence(string message, bool canReturn)
        {
            EnsureAbsence(canReturn);
            if (_absenceLabel != null)
            {
                _absenceLabel.text = message;
                WrapInside(_absenceLabel);
            }

            if (_absenceRoot != null)
                _absenceRoot.SetActive(true);
        }

        private void HideAbsence()
        {
            if (_absenceRoot != null)
                _absenceRoot.SetActive(false);
        }

        private void EnsureDecision()
        {
            if (_decisionRoot == null)
            {
                _decisionRoot = new GameObject("TurnDecision", typeof(RectTransform), typeof(Image));
                _decisionRoot.layer = gameObject.layer;
                _decisionRoot.transform.SetParent(transform, false);
                var image = _decisionRoot.GetComponent<Image>();
                image.color = UIThemeConfig.PanelBgSolid;
                UiFactory.EnsureSoftShadow(_decisionRoot);
                var rect = _decisionRoot.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0.08f, 0.28f);
                rect.anchorMax = new Vector2(0.92f, 0.72f);
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                _decisionLabel = UiFactory.CreateFigmaLabel(
                    _decisionRoot.transform, "Text", string.Empty, 15f, FontWeight.Medium,
                    UIThemeConfig.TextPrimary, TextAlignmentOptions.Center);
                WrapInside(_decisionLabel);
                UiFactory.Place(_decisionLabel.rectTransform, 0.06f, 0.5f, 0.94f, 0.94f);
            }

            _decisionRoot.transform.SetAsLastSibling();
            // Queues: reconnect window then W/L. Custom 1v1: wait indefinitely. No claim/bot choice UI.
            var back = FindOrCreateDecisionButton(
                "BtnReturnTurn",
                GameText.Get("ui.connection.reconnect"),
                0.18f,
                0.16f,
                0.82f,
                0.36f,
                OnReturnToTurn);
            SetButtonCaption(back, GameText.Get("ui.connection.reconnect"));
            back.gameObject.SetActive(true);
            var staleWait = _decisionRoot.transform.Find("WaitBot");
            if (staleWait != null)
                staleWait.gameObject.SetActive(false);
            var staleClaim = _decisionRoot.transform.Find("ClaimWin");
            if (staleClaim != null)
                staleClaim.gameObject.SetActive(false);
            WrapInside(back.GetComponentInChildren<TextMeshProUGUI>(true));
        }

        private static void WrapInside(TextMeshProUGUI label)
        {
            if (label == null)
                return;

            label.textWrappingMode = TextWrappingModes.Normal;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.enableAutoSizing = true;
            label.fontSizeMin = UiFactory.PilotPx(12f);
            label.fontSizeMax = Mathf.Max(UiFactory.PilotPx(12f), label.fontSize);
        }

        private Button FindOrCreateDecisionButton(string name, string caption, float xMin, float yMin, float xMax, float yMax, UnityEngine.Events.UnityAction action)
        {
            var existing = _decisionRoot.transform.Find(name);
            Button button;
            if (existing == null)
            {
                button = UiFactory.CreateButton(_decisionRoot.transform, caption);
                button.name = name;
            }
            else
            {
                button = existing.GetComponent<Button>();
            }

            if (button != null && action != null)
            {
                button.onClick.RemoveListener(action);
                button.onClick.AddListener(action);
            }

            UiFactory.Place(button.GetComponent<RectTransform>(), xMin, yMin, xMax, yMax);
            return button;
        }

        private void WireGameplayButtons()
        {
            if (rollDiceButton != null)
            {
                rollDiceButton.onClick.RemoveListener(OnRollClicked);
                rollDiceButton.onClick.AddListener(OnRollClicked);
            }

            if (_commitButton != null)
            {
                _commitButton.onClick.RemoveListener(OnCommitClicked);
                _commitButton.onClick.AddListener(OnCommitClicked);
            }

            if (_closeToMenuButton != null)
            {
                _closeToMenuButton.onClick.RemoveListener(OnCloseToMenuClicked);
                _closeToMenuButton.onClick.AddListener(OnCloseToMenuClicked);
            }
        }

        private void UnwireGameplayButtons()
        {
            if (rollDiceButton != null)
                rollDiceButton.onClick.RemoveListener(OnRollClicked);
            if (_commitButton != null)
                _commitButton.onClick.RemoveListener(OnCommitClicked);
            if (_closeToMenuButton != null)
                _closeToMenuButton.onClick.RemoveListener(OnCloseToMenuClicked);
        }

        private static void SetButtonCaption(Button button, string caption)
        {
            if (button == null)
                return;

            var label = button.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null)
                label.text = caption ?? string.Empty;
        }

        private void EnsureAbsence(bool canReturn)
        {
            if (_absenceRoot == null)
            {
                _absenceRoot = new GameObject("AbsenceNotice", typeof(RectTransform), typeof(Image));
                _absenceRoot.layer = gameObject.layer;
                _absenceRoot.transform.SetParent(transform, false);
                var image = _absenceRoot.GetComponent<Image>();
                image.color = UIThemeConfig.PanelBgSolid;
                UiFactory.EnsureSoftShadow(_absenceRoot);
                var rect = _absenceRoot.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0.1f, 0.34f);
                rect.anchorMax = new Vector2(0.9f, 0.72f);
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                _absenceLabel = UiFactory.CreateFigmaLabel(
                    _absenceRoot.transform, "Text", string.Empty, 15f, FontWeight.Medium,
                    UIThemeConfig.TextPrimary, TextAlignmentOptions.Center);
                WrapInside(_absenceLabel);
                UiFactory.Place(_absenceLabel.rectTransform, 0.06f, 0.12f, 0.94f, 0.88f);
                var back = UiFactory.CreatePrimaryButton(_absenceRoot.transform, GameText.Get("ui.gameplay.return_to_match"));
                back.name = "BtnReturnMatch";
                UiFactory.Place(back.GetComponent<RectTransform>(), 0.25f, 0.08f, 0.75f, 0.42f);
                back.onClick.AddListener(OnReturnToMatch);
            }

            var returnButton = _absenceRoot.transform.Find("BtnReturnMatch")
                               ?? _absenceRoot.transform.Find("ReturnMatch");
            if (returnButton != null)
                returnButton.gameObject.SetActive(canReturn);

            _absenceRoot.transform.SetAsLastSibling();
        }

        private async void OnReturnToTurn()
        {
            await ReturnToMatch();
        }

        private async void OnReturnToMatch()
        {
            await ReturnToMatch();
        }

        private async Task ReturnToMatch()
        {
            var network = NetworkManager.Instance;
            if (network == null || !network.ActiveMatchId.HasValue)
                return;

            try
            {
                var snapshot = await network.SendReconnectRequest(
                    network.ActiveMatchId.Value.ToString(CultureInfo.InvariantCulture));
                if (this == null)
                    return;

                await RestoreReconnectedMatch(snapshot, true);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Yahtzee reconnect: " + exception.Message);
            }
        }

        public async Task RestoreReconnectedMatch(MatchReconnectResponseDto snapshot, bool openSocket)
        {
            if (snapshot == null || snapshot.Match == null || snapshot.Match.Status != "playing")
                return;

            var matchKey = snapshot.Match.Id.ToString(CultureInfo.InvariantCulture);
            InitializeMatchMode(true, matchKey);
            _online = true;
            _tableMode = TableMode.Bot;
            _seenMatchId = snapshot.Match.Id;
            _botTurn = false;
            _busy = false;
            _hasSelection = false;
            HideDecision();
            HideAbsence();
            SetHandoffVisible(false);

            _scorecard.Reset();
            _botScorecard.Reset();
            var userId = LocalUserId();
            ApplySeat(snapshot.Match, userId);
            ApplyOpponentSheet(snapshot.Match, userId);
            RememberMatch(snapshot.Match, userId);
            _shownSheet = _scorecard;
            _ourTurn = userId.HasValue && snapshot.CurrentTurnPlayerId == userId.Value;
            _rollsLeft = snapshot.RollsLeft;
            var faces = snapshot.Turn != null ? ConcreteFaces(snapshot.Turn.Dice) : Array.Empty<int>();
            if (faces.Length == DiceGameEngine.DiceCount)
            {
                _dice = faces;
                var settled = new int[faces.Length];
                Array.Copy(faces, settled, faces.Length);
                _settledValues = settled;
                if (dicePhysics != null)
                {
                    dicePhysics.ShowSettledDice(faces);
                    dicePhysics.SetKeptDice(HeldIndexes(snapshot.Turn.Held));
                }
            }
            else
            {
                _dice = Array.Empty<int>();
                ClearPhysicalDice();
                if (_ourTurn && _rollsLeft <= 0)
                    _rollsLeft = RollsPerTurn;
            }

            StartTurnClock(snapshot.TurnExpiresAt);
            UpdateUI(_scorecard, _dice, _rollsLeft);
            RefreshScoreboard();

            if (!openSocket || NetworkManager.Instance == null || !NetworkManager.Instance.ActiveMatchId.HasValue)
                return;

            try
            {
                await NetworkManager.Instance.ConnectToMatchWebSocket(matchKey);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Yahtzee reconnect socket: " + exception.Message);
            }
        }

        private void ApplyOpponentSheet(MatchState match, int? userId)
        {
            if (match == null || match.Players == null)
                return;

            for (var index = 0; index < match.Players.Length; index++)
            {
                var seat = match.Players[index];
                if (seat == null || (userId.HasValue && seat.UserId == userId))
                    continue;

                ApplySheet(_botScorecard, seat.ScoreSheet);
                return;
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
                NotePlayProgress();

            if (!_online || NetworkManager.Instance == null || !NetworkManager.Instance.ActiveMatchId.HasValue)
                return;

            if (paused)
                _ = LeaveMatchQuietly();
            else
                _ = ReturnToMatch();
        }

        private void NotePlayProgress()
        {
            if (_online)
                return;

            PlayTelemetry.NoteProgress(CountFilled(ShownSheet ?? _scorecard), _tutorial ? _tutorialStep : (int?)null);
        }

        private static int CountFilled(Scorecard sheet)
        {
            if (sheet == null)
                return 0;

            var filled = 0;
            foreach (var pair in sheet.Scores)
            {
                if (pair.Value.HasValue)
                    filled++;
            }

            return filled;
        }

        private static int MaxFilled(Scorecard[] sheets)
        {
            var filled = 0;
            if (sheets == null)
                return 0;

            for (var index = 0; index < sheets.Length; index++)
                filled = Mathf.Max(filled, CountFilled(sheets[index]));

            return filled;
        }

        private async Task LeaveMatchQuietly()
        {
            try
            {
                if (NetworkManager.Instance != null)
                    await NetworkManager.Instance.DisconnectSelf();
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Yahtzee disconnect: " + exception.Message);
            }
        }

        private static string ToApiName(YahtzeeCategory category)
        {
            switch (category)
            {
                case YahtzeeCategory.Ones:
                    return "ones";
                case YahtzeeCategory.Twos:
                    return "twos";
                case YahtzeeCategory.Threes:
                    return "threes";
                case YahtzeeCategory.Fours:
                    return "fours";
                case YahtzeeCategory.Fives:
                    return "fives";
                case YahtzeeCategory.Sixes:
                    return "sixes";
                case YahtzeeCategory.ThreeOfAKind:
                    return "threeOfAKind";
                case YahtzeeCategory.FourOfAKind:
                    return "fourOfAKind";
                case YahtzeeCategory.FullHouse:
                    return "fullHouse";
                case YahtzeeCategory.SmallStraight:
                    return "smallStraight";
                case YahtzeeCategory.LargeStraight:
                    return "largeStraight";
                case YahtzeeCategory.Yahtzee:
                    return "yahtzee";
                case YahtzeeCategory.Chance:
                    return "chance";
                default:
                    throw new ArgumentOutOfRangeException(nameof(category), category, "Неизвестная категория Yahtzee.");
            }
        }
    }
}
