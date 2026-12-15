using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Yahtzee.Audio;
using Yahtzee.Core;
using Yahtzee.Feedback;
using Yahtzee.Localization;

namespace Yahtzee.UI
{
    public sealed class MainMenuScreen : UIScreen
    {
        public override ScreenType Type => ScreenType.MainMenu;

        // Figma frame 442×889 — Yadzy — Tactile minimalism (node 4:2)
        private const float FrameW = 442f;
        private const float FrameH = 889f;
        private const float MarginX = 24f / FrameW;
        private const float ContentRight = (24f + 394f) / FrameW;

        /// <summary>
        /// Shop and Customization stay in the row, but the first release only explains that they ship later.
        /// </summary>
        private static readonly bool ShowShopAndCustomization = true;

        [SerializeField] private Button quickMatchButton;
        [SerializeField] private Button rankedMatchButton;
        [SerializeField] private Button tournamentButton;
        [SerializeField] private Button leaderboardButton;
        [SerializeField] private Button customLobbyButton;
        [SerializeField] private Button beginnerBotButton;
        [SerializeField] private Button professionalBotButton;
        [SerializeField] private Button passAndPlayButton;
        [SerializeField] private Button localTableButton;
        [SerializeField] private Sprite menuBackdropSprite;

        public Sprite MenuBackdropSprite => menuBackdropSprite;

        private Button _offlineButton;
        private Button _settingsButton;
        private Button _shopButton;
        private Button _customButton;
        private Button _feedbackButton;
#if UNITY_STANDALONE || UNITY_ANDROID
        private Button _quitButton;
#endif
        private bool _menuLocked;
        private bool _onlineAvailable = true;
        private bool _shopAvailable = true;

        private bool _quickMatchBusy;
        private bool _chromeReady;
        private Vector2 _chromeScalerRef;
        private float _chromeCanvasWidth;

        private void HandleLocaleChanged()
        {
            _chromeReady = false;
            UiFactory.ClearMenuIconCache();
        }

        private void Awake()
        {
            GameText.Reload();
            UiFactory.PrepareScreen((RectTransform)transform, true);
            UiFactory.FitCanvas(GetComponentInParent<Canvas>());
            EnsureBackdrop();
            ApplyGameTitle();
            EnsureOnlineButton();
            EnsureOfflineButton();
            EnsureStubButtons();
            EnsureMenuChrome(force: true);
            EnsureMenuController();
        }

        public override void Show()
        {
            // Re-fit after Gameplay may have left Pilot 375×840 on the shared Canvas.
            // UIManager already FitCanvas for non-Gameplay; early-out inside FitCanvas is cheap.
            UiFactory.FitCanvas(GetComponentInParent<Canvas>());
            base.Show();
            EnsureBackdrop();
            ApplyGameTitle();
            if (NeedsLocaleRefresh)
                _chromeReady = false;
            var fullLayout = !_chromeReady || NeedsChromeRebuild();
            EnsureMenuChrome(force: fullLayout);
            var profile = GetComponent<MainMenuController>();
            if (profile != null)
                profile.RefreshMenuChrome(fullLayout: fullLayout);
        }

        private void EnsureMenuChrome(bool force)
        {
            if (!force && _chromeReady && !NeedsChromeRebuild())
                return;

            StyleMenuChrome();
            ArrangeMainButtons();
            _chromeReady = true;
            MarkBuiltLocale();
            CacheScalerRef();
        }

        private bool NeedsChromeRebuild()
        {
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null)
                return false;
            var scaler = canvas.GetComponent<UnityEngine.UI.CanvasScaler>();
            if (scaler == null)
                return false;
            if (scaler.referenceResolution != _chromeScalerRef)
                return true;

            var canvasRect = canvas.transform as RectTransform;
            return canvasRect != null && Mathf.Abs(canvasRect.rect.width - _chromeCanvasWidth) > 1f;
        }

        private void CacheScalerRef()
        {
            var canvas = GetComponentInParent<Canvas>();
            var scaler = canvas != null ? canvas.GetComponent<UnityEngine.UI.CanvasScaler>() : null;
            _chromeScalerRef = scaler != null ? scaler.referenceResolution : Vector2.zero;
            var canvasRect = canvas != null ? canvas.transform as RectTransform : null;
            _chromeCanvasWidth = canvasRect != null ? canvasRect.rect.width : 0f;
        }

        private void EnsureOnlineButton()
        {
            if (quickMatchButton != null)
                return;

            quickMatchButton = UiFactory.CreatePrimaryButton(transform, GameText.Get("ui.menu.online"));
        }

        private void EnsureOfflineButton()
        {
            if (_offlineButton != null)
                return;

            _offlineButton = UiFactory.CreateMenuRow(transform, GameText.Get("ui.menu.offline"));
        }

        private void EnsureStubButtons()
        {
            if (_settingsButton == null)
                _settingsButton = UiFactory.CreateMenuTile(transform, GameText.Get("ui.menu.settings"));

            if (!ShowShopAndCustomization)
                return;

            if (_shopButton == null)
                _shopButton = UiFactory.CreateMenuTile(transform, GameText.Get("ui.menu.shop"));

            if (_customButton == null)
                _customButton = UiFactory.CreateMenuTile(transform, GameText.Get("ui.menu.customization"));
        }

        private void EnsureMenuController()
        {
            if (GetComponent<MainMenuController>() == null)
                gameObject.AddComponent<MainMenuController>();
        }

        public void SetOnlinePlayAvailable(bool available)
        {
            _onlineAvailable = available;
            ApplyButtonLocks();
        }

        public void SetShopAvailable(bool available)
        {
            _shopAvailable = available;
            ApplyButtonLocks();
        }

        public void SetMenuLocked(bool locked)
        {
            _menuLocked = locked;
            ApplyButtonLocks();
        }

        private void ApplyButtonLocks()
        {
            var localPlay = !_menuLocked;
            var onlinePlay = localPlay && _onlineAvailable;
            if (quickMatchButton != null)
                quickMatchButton.interactable = onlinePlay && !_quickMatchBusy;
            if (rankedMatchButton != null)
                rankedMatchButton.interactable = onlinePlay && !_quickMatchBusy;
            if (tournamentButton != null)
                tournamentButton.interactable = onlinePlay && !_quickMatchBusy;
            if (leaderboardButton != null)
                leaderboardButton.interactable = onlinePlay;
            if (customLobbyButton != null)
                customLobbyButton.interactable = onlinePlay;
            if (_offlineButton != null)
                _offlineButton.interactable = localPlay;
            if (_shopButton != null)
                _shopButton.interactable = localPlay;
        }

        private void OnEnable()
        {
            GameLocale.OnChanged += HandleLocaleChanged;
            if (quickMatchButton != null)
                quickMatchButton.onClick.AddListener(OpenOnlineMenu);
            if (_offlineButton != null)
                _offlineButton.onClick.AddListener(OpenOfflineMenu);
            if (_settingsButton != null)
                _settingsButton.onClick.AddListener(OpenSettings);
            if (_shopButton != null)
                _shopButton.onClick.AddListener(OpenShop);
            if (_customButton != null)
                _customButton.onClick.AddListener(OpenCustomization);
            if (_feedbackButton != null)
                _feedbackButton.onClick.AddListener(OpenFeedback);
#if UNITY_STANDALONE || UNITY_ANDROID
            if (_quitButton != null)
                _quitButton.onClick.AddListener(QuitGame);
#endif
        }

        private void EnsureBackdrop()
        {
            UiFactory.ApplyMenuBackdrop((RectTransform)transform, menuBackdropSprite);
        }

        private void OnDisable()
        {
            GameLocale.OnChanged -= HandleLocaleChanged;
            if (quickMatchButton != null)
                quickMatchButton.onClick.RemoveListener(OpenOnlineMenu);
            if (_offlineButton != null)
                _offlineButton.onClick.RemoveListener(OpenOfflineMenu);
            if (_settingsButton != null)
                _settingsButton.onClick.RemoveListener(OpenSettings);
            if (_shopButton != null)
                _shopButton.onClick.RemoveListener(OpenShop);
            if (_customButton != null)
                _customButton.onClick.RemoveListener(OpenCustomization);
            if (_feedbackButton != null)
                _feedbackButton.onClick.RemoveListener(OpenFeedback);
#if UNITY_STANDALONE || UNITY_ANDROID
            if (_quitButton != null)
                _quitButton.onClick.RemoveListener(QuitGame);
#endif
        }

        public void OpenShopFromProfile()
        {
            OpenShop();
        }

        private void OpenOnlineMenu()
        {
            if (_menuLocked || !_onlineAvailable || UIManager.Instance == null)
                return;

            UIManager.Instance.SwitchToScreen(ScreenType.OnlineMenu);
        }

        private void OpenOfflineMenu()
        {
            if (_menuLocked || UIManager.Instance == null)
                return;

            UIManager.Instance.SwitchToScreen(ScreenType.OfflineMenu);
        }

        private void OpenSettings()
        {
            if (_menuLocked || UIManager.Instance == null)
                return;

            GameAudio.PlayUiClick();
            UIManager.Instance.SwitchToScreen(ScreenType.Settings);
        }

        private void OpenShop()
        {
            if (_menuLocked)
                return;

            AnnounceComingSoon();
        }

        private void OpenCustomization()
        {
            if (_menuLocked)
                return;

            AnnounceComingSoon();
        }

        private static void AnnounceComingSoon()
        {
            GameAudio.PlayUiClick();
            PlayerFeedback.Toast(GameText.Get("ui.menu.coming_soon"), ToastKind.Info);
        }

        private void OpenFeedback()
        {
            if (_menuLocked)
                return;

            GameAudio.PlayUiClick();
            Application.OpenURL(YahtzeeConfig.Current.FeedbackUrl);
        }

        private bool _titleIntroPlayed;

        private void ApplyGameTitle()
        {
            // Never Destroy+recreate Title/Subtitle in the same frame: Unity's Destroy is deferred,
            // CreateFigmaLabel would reuse the doomed object, then EOF delete leaves a blank header.
            var rule = transform.Find("TitleRule");
            if (rule != null)
                Destroy(rule.gameObject);

            EnsureHeroDice();

            // Measured from Figma PNG (509×1024 → 442×889): title ~289–329
            var title = UiFactory.CreateFigmaLabel(
                transform,
                "Title",
                YahtzeeConfig.Current.GameName,
                57f,
                FontWeight.Heavy,
                UIThemeConfig.TextPrimary,
                TextAlignmentOptions.Center,
                -3f);
            title.gameObject.SetActive(true);
            title.enableAutoSizing = false;
            title.fontSize = UiFactory.FigmaPx(57f);
            // Lock scale: Show()/Arrange can re-enter and must not leave PopIn mid-scale or stack growth.
            title.rectTransform.localScale = Vector3.one;
            UiFactory.PlaceExact(title.rectTransform, 100f / FrameW, YMin(342f), 342f / FrameW, YMax(285f));
            title.transform.SetAsLastSibling();

            // Subtitle sits just under title, above Online @ 398
            var sub = UiFactory.CreateFigmaLabel(
                transform,
                "Subtitle",
                GameText.Get("ui.menu.subtitle"),
                13f,
                FontWeight.Medium,
                UIThemeConfig.TextMuted,
                TextAlignmentOptions.Center);
            sub.gameObject.SetActive(true);
            sub.enableAutoSizing = false;
            sub.fontSize = UiFactory.FigmaPx(13f);
            sub.rectTransform.localScale = Vector3.one;
            UiFactory.PlaceExact(sub.rectTransform, 100f / FrameW, YMin(368f), 342f / FrameW, YMax(348f));
            sub.transform.SetAsLastSibling();

            if (!_titleIntroPlayed)
            {
                _titleIntroPlayed = true;
                UiMotion.PopIn(title.transform);
            }
        }

        private void EnsureHeroDice()
        {
            // Remove legacy root dice from earlier layouts.
            var legacyThree = transform.Find("HeroDieThree");
            if (legacyThree != null)
                Destroy(legacyThree.gameObject);
            var legacyFive = transform.Find("HeroDieFive");
            if (legacyFive != null)
                Destroy(legacyFive.gameObject);

            // Parent cluster so the pair is truly screen-centered (rotation doesn't skew anchors).
            var cluster = transform.Find("HeroDice") as RectTransform;
            if (cluster == null)
            {
                var go = new GameObject("HeroDice", typeof(RectTransform));
                go.layer = gameObject.layer;
                go.transform.SetParent(transform, false);
                cluster = go.GetComponent<RectTransform>();
            }

            const float clusterW = 210f;
            const float clusterH = 130f;
            var clusterLeft = (FrameW - clusterW) * 0.5f;
            UiFactory.PlaceExact(cluster, clusterLeft / FrameW, YMin(152f + clusterH), (clusterLeft + clusterW) / FrameW, YMax(142f));
            cluster.SetSiblingIndex(Mathf.Min(4, transform.childCount - 1));

            // Exports already bake Figma tilt (3° CW / 5° CCW). Extra z would over-rotate.
            PlaceDieOn(cluster, "HeroDieThree", "die_three", 2f, 8f, 100f, 0f);
            PlaceDieOn(cluster, "HeroDieFive", "die_five", 92f, 0f, 112f, 0f);
            var five = cluster.Find("HeroDieFive");
            if (five != null)
                five.SetAsLastSibling();
        }

        private void PlaceDieOn(RectTransform parent, string name, string iconKey, float left, float top, float size, float zRotation)
        {
            var existing = parent.Find(name);
            Image image;
            if (existing == null)
            {
                var go = new GameObject(name, typeof(RectTransform), typeof(Image));
                go.layer = gameObject.layer;
                go.transform.SetParent(parent, false);
                image = go.GetComponent<Image>();
            }
            else
            {
                image = existing.GetComponent<Image>();
            }

            var sprite = UiFactory.FigmaMenuIcon(iconKey);
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.color = Color.white;
            image.enabled = sprite != null;

            var rect = image.rectTransform;
            rect.anchorMin = new Vector2(left / 210f, 1f - (top + size) / 130f);
            rect.anchorMax = new Vector2((left + size) / 210f, 1f - top / 130f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localEulerAngles = new Vector3(0f, 0f, zRotation);
            rect.localScale = Vector3.one;
        }

        private void PlaceDie(string name, string iconKey, float left, float top, float size, float zRotation)
        {
            var existing = transform.Find(name);
            Image image;
            if (existing == null)
            {
                var go = new GameObject(name, typeof(RectTransform), typeof(Image));
                go.layer = gameObject.layer;
                go.transform.SetParent(transform, false);
                image = go.GetComponent<Image>();
            }
            else
            {
                image = existing.GetComponent<Image>();
            }

            var sprite = UiFactory.FigmaMenuIcon(iconKey);
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.color = Color.white;
            image.enabled = sprite != null;

            var rect = image.rectTransform;
            var xMin = left / FrameW;
            var xMax = (left + size) / FrameW;
            UiFactory.PlaceExact(rect, xMin, YMin(top + size), xMax, YMax(top));
            rect.localEulerAngles = new Vector3(0f, 0f, zRotation);
        }

        private void StyleMenuChrome()
        {
            var staleCard = transform.Find("MenuCard");
            if (staleCard != null)
                Destroy(staleCard.gameObject);

            UiFactory.StyleAccent(quickMatchButton);
            UiFactory.StyleGlass(_offlineButton);
            UiFactory.StyleMenuTile(_settingsButton);
            if (ShowShopAndCustomization)
            {
                UiFactory.StyleMenuTile(_shopButton);
                UiFactory.StyleMenuTile(_customButton);
            }
        }

        private void ArrangeMainButtons()
        {
            // Pixel-measured from Figma PNG → 442×889:
            // Online 398–480, Offline 502–582, tiles 611–726, feedback 752–800, quit 828–860
            // Do not ClearMenuIconCache here — that forced Resources.LoadAll on every Show.
            PlaceRowCaption(quickMatchButton, GameText.Get("ui.menu.online"), MarginX, YMin(480f), ContentRight, YMax(398f));
            PlaceRowCaption(_offlineButton, GameText.Get("ui.menu.offline"), MarginX, YMin(582f), ContentRight, YMax(502f));
            UiFactory.StyleAccent(quickMatchButton);
            UiFactory.StyleGlass(_offlineButton);
            // ~18% larger than default row icons (22 → 26 Figma px).
            UiFactory.AttachRowMenuIcon(quickMatchButton, "wifi", true, 26f);
            UiFactory.AttachRowMenuIcon(_offlineButton, "people", true, 26f);
            // Shared caption size for Online / Offline — must stay identical across locales.
            const float rowLabelCapFigmaPx = 20f;
            ApplyMainMenuCaption(quickMatchButton, GameText.Get("ui.menu.online"), rowLabelCapFigmaPx);
            ApplyMainMenuCaption(_offlineButton, GameText.Get("ui.menu.offline"), rowLabelCapFigmaPx);

            var tileTop = YMax(611f);
            var tileBottom = YMin(726f);
            var settingsCaption = GameText.Get("ui.menu.settings");
            var shopCaption = GameText.Get("ui.menu.shop");
            var customCaption = GameText.Get("ui.menu.customization");
            if (ShowShopAndCustomization)
            {
                PlaceTileCaption(_settingsButton, settingsCaption,
                    24f / FrameW, tileBottom, 147.33f / FrameW, tileTop);
                PlaceTileCaption(_shopButton, shopCaption,
                    159.33f / FrameW, tileBottom, 282.66f / FrameW, tileTop);
                PlaceTileCaption(_customButton, customCaption,
                    294.66f / FrameW, tileBottom, 418f / FrameW, tileTop);
            }
            else
            {
                // Same tile size, centered in the 24–418 row.
                const float tileWidth = 123.33f;
                const float rowLeft = 24f;
                const float rowRight = 418f;
                var left = (rowLeft + rowRight - tileWidth) * 0.5f;
                PlaceTileCaption(_settingsButton, settingsCaption,
                    left / FrameW, tileBottom, (left + tileWidth) / FrameW, tileTop);
            }

            UiFactory.StyleMenuTile(_settingsButton);
            if (ShowShopAndCustomization)
            {
                UiFactory.StyleMenuTile(_shopButton);
                UiFactory.StyleMenuTile(_customButton);
            }

            // Shared tile label: never larger than Online/Offline (≤20 Figma px), shrink to fit longest caption.
            const float onlineLabelCapFigmaPx = 20f;
            Canvas.ForceUpdateCanvases();
            var rowLabelFigmaPx = Mathf.Min(
                onlineLabelCapFigmaPx,
                ResolveRowLabelFigmaPx(quickMatchButton, _offlineButton, fallbackFigmaPx: onlineLabelCapFigmaPx));
            var tiles = ShowShopAndCustomization
                ? new[] { _settingsButton, _shopButton, _customButton }
                : new[] { _settingsButton };
            var tileCaptions = ShowShopAndCustomization
                ? new[] { settingsCaption, shopCaption, customCaption }
                : new[] { settingsCaption };
            var tileLabelFigma = ComputeSharedTileLabelFigmaPx(
                tiles,
                tileCaptions,
                maxFigmaPx: rowLabelFigmaPx,
                minFigmaPx: 8f);

            UiFactory.AttachTileMenuIcon(_settingsButton, "settings", tileLabelFigma);
            ApplyMainMenuCaption(_settingsButton, settingsCaption, tileLabelFigma, allowWrap: false);
            if (ShowShopAndCustomization)
            {
                UiFactory.AttachTileMenuIcon(_shopButton, "shop", tileLabelFigma);
                UiFactory.AttachTileMenuIcon(_customButton, "custom", tileLabelFigma);
                ApplyMainMenuCaption(_shopButton, shopCaption, tileLabelFigma, allowWrap: false);
                ApplyMainMenuCaption(_customButton, customCaption, tileLabelFigma, allowWrap: false);
            }

            // Caption rects exist only after AttachTileMenuIcon — clamp again against real label bounds.
            Canvas.ForceUpdateCanvases();
            tileLabelFigma = ClampSharedTileLabelToCaptionRects(
                tiles,
                tileCaptions,
                maxFigmaPx: tileLabelFigma,
                minFigmaPx: 8f);
            ApplyMainMenuCaption(_settingsButton, settingsCaption, tileLabelFigma, allowWrap: false);
            if (ShowShopAndCustomization)
            {
                ApplyMainMenuCaption(_shopButton, shopCaption, tileLabelFigma, allowWrap: false);
                ApplyMainMenuCaption(_customButton, customCaption, tileLabelFigma, allowWrap: false);
            }

            EnsureFeedbackButton();
            EnsureQuitButton();
            HideButton(rankedMatchButton);
            HideButton(tournamentButton);
            HideButton(leaderboardButton);
            HideButton(customLobbyButton);
            HideButton(beginnerBotButton);
            HideButton(professionalBotButton);
            HideButton(passAndPlayButton);
            HideButton(localTableButton);
        }

        private void EnsureFeedbackButton()
        {
            var caption = GameText.Get("ui.menu.feedback");
            if (_feedbackButton == null)
                _feedbackButton = UiFactory.CreateButton(transform, caption);

            _feedbackButton.gameObject.name = "Feedback";
            _feedbackButton.gameObject.SetActive(true);
            var legacy = _feedbackButton.GetComponentInChildren<Text>(true);
            if (legacy != null)
                legacy.text = caption;
            UiFactory.StyleGhostOutline(_feedbackButton);
            var tmp = UiFactory.GetButtonCaptionTmp(_feedbackButton);
            if (tmp != null)
                tmp.text = caption;
            // Narrow centered chip (~200px), not full content width.
            const float feedbackW = 200f;
            var feedbackLeft = (FrameW - feedbackW) * 0.5f;
            UiFactory.PlaceExact(
                _feedbackButton.GetComponent<RectTransform>(),
                feedbackLeft / FrameW,
                YMin(800f),
                (feedbackLeft + feedbackW) / FrameW,
                YMax(752f));
            _feedbackButton.transform.SetAsLastSibling();
        }

        private static void PlaceRowCaption(Button button, string caption, float xMin, float yMin, float xMax, float yMax)
        {
            if (button == null)
                return;

            button.gameObject.SetActive(true);
            UiFactory.PlaceExact(button.GetComponent<RectTransform>(), xMin, yMin, xMax, yMax);
            ApplyMainMenuCaption(button, caption);
        }

        private static void PlaceTileCaption(Button button, string caption, float xMin, float yMin, float xMax, float yMax)
        {
            if (button == null)
                return;

            button.gameObject.SetActive(true);
            UiFactory.PlaceExact(button.GetComponent<RectTransform>(), xMin, yMin, xMax, yMax);
            ApplyMainMenuCaption(button, caption, allowWrap: false);
        }

        private static void ApplyMainMenuCaption(Button button, string caption, float labelFigmaPx = -1f, bool allowWrap = true)
        {
            if (button == null)
                return;

            var legacy = button.GetComponentInChildren<Text>(true);
            if (legacy != null)
                legacy.text = caption;

            var tmp = UiFactory.GetButtonCaptionTmp(button);
            if (tmp == null)
                return;

            tmp.text = caption;
            // Prefer FontWeight when available; Bold style kept for legacy UI.Text paths.
            tmp.enableAutoSizing = false;
            tmp.fontWeight = FontWeight.Bold;
            tmp.fontStyle = FontStyles.Bold;
            tmp.enableWordWrapping = allowWrap;
            tmp.textWrappingMode = allowWrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            tmp.overflowMode = allowWrap ? TextOverflowModes.Overflow : TextOverflowModes.Ellipsis;
            // Rows: MiddleLeft. Tiles: centered in the caption band under the icon.
            if (allowWrap)
                tmp.alignment = TextAlignmentOptions.Left;
            else
                tmp.alignment = TextAlignmentOptions.Center;
            if (labelFigmaPx > 0f)
                tmp.fontSize = UiFactory.FigmaPx(labelFigmaPx);
        }

        private static float ResolveRowLabelFigmaPx(Button online, Button offline, float fallbackFigmaPx)
        {
            var scale = UiFactory.UnityRefWidth / UiFactory.FigmaFrameWidth;
            if (scale < 0.01f)
                return fallbackFigmaPx;

            float Resolve(Button button)
            {
                var tmp = UiFactory.GetButtonCaptionTmp(button);
                if (tmp == null || tmp.fontSize < 1f)
                    return -1f;
                return tmp.fontSize / scale;
            }

            var a = Resolve(online);
            var b = Resolve(offline);
            float resolved;
            if (a > 0f && b > 0f)
                resolved = Mathf.Min(a, b);
            else if (a > 0f)
                resolved = a;
            else if (b > 0f)
                resolved = b;
            else
                resolved = fallbackFigmaPx;

            return Mathf.Min(fallbackFigmaPx, resolved);
        }

        /// <summary>
        /// Figma tile content width (147.33 − 24). Caption uses ~84% after 0.08→0.92 anchors + gutter.
        /// </summary>
        private const float TileContentWidthFigmaPx = 123.33f;

        /// <summary>
        /// Picks one Figma px size for all tiles so the longest caption still fits.
        /// Uses design-space width so early layout (rect.width == 0) cannot fall back to the Online cap.
        /// </summary>
        private static float ComputeSharedTileLabelFigmaPx(
            Button[] tiles,
            string[] captions,
            float maxFigmaPx,
            float minFigmaPx)
        {
            maxFigmaPx = Mathf.Max(minFigmaPx, maxFigmaPx);
            if (tiles == null || captions == null || tiles.Length == 0)
                return maxFigmaPx;

            // Deterministic design width — never depend solely on live rects during first arrange.
            var innerWidth = UiFactory.FigmaPx(TileContentWidthFigmaPx * 0.84f);
            TextMeshProUGUI probe = null;
            for (var i = 0; i < tiles.Length; i++)
            {
                var button = tiles[i];
                if (button == null)
                    continue;

                var rect = button.GetComponent<RectTransform>();
                if (rect != null)
                {
                    var live = rect.rect.width * 0.84f;
                    if (live > 1f)
                        innerWidth = Mathf.Min(innerWidth, live);
                }

                probe ??= UiFactory.GetButtonCaptionTmp(button);
            }

            return FitSharedLabelFigmaPx(probe, CollectFitSamples(captions), innerWidth, maxFigmaPx, minFigmaPx);
        }

        /// <summary>
        /// Final pass after caption RectTransforms are placed — shrink until every label fits its box.
        /// </summary>
        private static float ClampSharedTileLabelToCaptionRects(
            Button[] tiles,
            string[] captions,
            float maxFigmaPx,
            float minFigmaPx)
        {
            maxFigmaPx = Mathf.Max(minFigmaPx, maxFigmaPx);
            if (tiles == null || captions == null || tiles.Length == 0)
                return maxFigmaPx;

            var innerWidth = float.MaxValue;
            var innerHeight = float.MaxValue;
            TextMeshProUGUI probe = null;
            for (var i = 0; i < tiles.Length; i++)
            {
                var button = tiles[i];
                if (button == null)
                    continue;

                probe ??= UiFactory.GetButtonCaptionTmp(button);
                var tmp = UiFactory.GetButtonCaptionTmp(button);
                if (tmp == null)
                    continue;

                var rect = tmp.rectTransform.rect;
                if (rect.width > 1f)
                    innerWidth = Mathf.Min(innerWidth, rect.width);
                if (rect.height > 1f)
                    innerHeight = Mathf.Min(innerHeight, rect.height);
            }

            if (innerWidth > 1e6f || innerWidth < 1f)
                innerWidth = UiFactory.FigmaPx(TileContentWidthFigmaPx * 0.84f);
            if (innerHeight > 1e6f || innerHeight < 1f)
                innerHeight = UiFactory.FigmaPx(28f);

            return FitSharedLabelFigmaPx(probe, CollectFitSamples(captions), innerWidth, innerHeight, maxFigmaPx, minFigmaPx);
        }

        private static float FitSharedLabelFigmaPx(
            TextMeshProUGUI probe,
            List<string> samples,
            float innerWidth,
            float maxFigmaPx,
            float minFigmaPx)
        {
            return FitSharedLabelFigmaPx(probe, samples, innerWidth, float.MaxValue, maxFigmaPx, minFigmaPx);
        }

        private static float FitSharedLabelFigmaPx(
            TextMeshProUGUI probe,
            List<string> samples,
            float innerWidth,
            float innerHeight,
            float maxFigmaPx,
            float minFigmaPx)
        {
            if (probe == null || samples == null || samples.Count == 0 || innerWidth < 1f)
                return maxFigmaPx;

            var previousSize = probe.fontSize;
            var previousStyle = probe.fontStyle;
            var previousWeight = probe.fontWeight;
            var previousWrap = probe.enableWordWrapping;
            var previousOverflow = probe.overflowMode;
            var previousAuto = probe.enableAutoSizing;
            var best = minFigmaPx;

            probe.enableAutoSizing = false;
            probe.enableWordWrapping = false;
            probe.textWrappingMode = TextWrappingModes.NoWrap;
            probe.overflowMode = TextOverflowModes.Overflow;

            for (var figma = maxFigmaPx; figma >= minFigmaPx - 0.01f; figma -= 0.25f)
            {
                probe.fontSize = UiFactory.FigmaPx(figma);
                probe.fontWeight = FontWeight.Bold;
                probe.fontStyle = FontStyles.Bold;

                var fits = true;
                for (var w = 0; w < samples.Count; w++)
                {
                    var preferred = probe.GetPreferredValues(samples[w]);
                    if (preferred.x <= innerWidth + 0.5f
                        && preferred.y <= innerHeight + 0.5f)
                        continue;
                    fits = false;
                    break;
                }

                if (!fits)
                    continue;

                best = figma;
                break;
            }

            probe.fontSize = previousSize;
            probe.fontStyle = previousStyle;
            probe.fontWeight = previousWeight;
            probe.enableWordWrapping = previousWrap;
            probe.textWrappingMode = previousWrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            probe.overflowMode = previousOverflow;
            probe.enableAutoSizing = previousAuto;
            return best;
        }

        private static List<string> CollectFitSamples(string[] captions)
        {
            var samples = new List<string>(8);
            if (captions == null)
                return samples;

            for (var i = 0; i < captions.Length; i++)
            {
                var caption = captions[i];
                if (string.IsNullOrWhiteSpace(caption))
                    continue;

                var trimmed = caption.Trim();
                samples.Add(trimmed);

                var parts = trimmed.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                for (var p = 0; p < parts.Length; p++)
                {
                    if (!string.IsNullOrWhiteSpace(parts[p]) && parts[p] != trimmed)
                        samples.Add(parts[p]);
                }
            }

            return samples;
        }

        private void EnsureQuitButton()
        {
#if UNITY_STANDALONE || UNITY_ANDROID
            if (_quitButton == null)
            {
                _quitButton = UiFactory.CreateButton(transform, GameText.Get("ui.menu.quit"));
            }

            _quitButton.gameObject.SetActive(true);
            var legacy = _quitButton.GetComponentInChildren<Text>(true);
            if (legacy != null)
                legacy.text = GameText.Get("ui.menu.quit");
            UiFactory.StyleQuitLink(_quitButton);
            UiFactory.PlaceExact(_quitButton.GetComponent<RectTransform>(), MarginX, YMin(860f), ContentRight, YMax(828f));
            _quitButton.transform.SetAsLastSibling();
#endif
        }

#if UNITY_STANDALONE || UNITY_ANDROID
        private static void QuitGame()
        {
            Application.Quit();
        }
#endif

        private static void HideButton(Button button)
        {
            if (button != null)
                button.gameObject.SetActive(false);
        }

        private static float YMax(float topFromFrameTop) => 1f - topFromFrameTop / FrameH;

        private static float YMin(float bottomFromFrameTop) => 1f - bottomFromFrameTop / FrameH;
    }
}
