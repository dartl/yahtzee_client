using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Yahtzee.Core;
using Yahtzee.Localization;

namespace Yahtzee.UI
{
    /// <summary>
    /// Figma «Online / Offline режим» (75:95 / 75:169) — sticky header + tutorial,
    /// scrollable mode cards, sticky outline Back. Sizes/colors match Figma 375 artboard.
    /// </summary>
    public static class ModeHubFactory
    {
        public static readonly Color PageBgOnline = Hex(0xFDFCF7);
        public static readonly Color PageBgOffline = Hex(0xFDF9F3);
        public static readonly Color PageBgPassPlay = Hex(0xFDFCF7);
        public static readonly Color Accent = Hex(0x3B59FF);
        // Hard 4px shadow rgba(40,60,180,0.3) over cream page.
        public static readonly Color AccentDepth = new Color(40f / 255f, 60f / 255f, 180f / 255f, 0.55f);
        public static readonly Color Subtitle = Hex(0x6D665D);
        public static readonly Color CardTitle = Hex(0x4A453E);
        public static readonly Color CardDesc = Hex(0x8A8276);
        public static readonly Color CardBorder = Hex(0xF0EDE4);
        // drop-shadow 0 4 0 rgba(215,210,190,0.4)
        public static readonly Color CardDepth = new Color(215f / 255f, 210f / 255f, 190f / 255f, 0.55f);
        // Figma 82:371 — cream face + 5px hard ledge #DFE0D5.
        public static readonly Color NeutralFace = Hex(0xFFFEFA);
        public static readonly Color NeutralLabel = Hex(0x222720);
        public static readonly Color NeutralDepth = new Color(223f / 255f, 224f / 255f, 213f / 255f, 0.55f);
        public static readonly Color Divider = Hex(0xE8E4D8);
        public static readonly Color IconBlue = Hex(0xEFF6FF);
        public static readonly Color IconOrange = Hex(0xFFF7ED);
        public static readonly Color IconGreen = Hex(0xF0FDF4);
        public static readonly Color IconYellow = Hex(0xFEFCE8);
        public static readonly Color PrimaryDesc = new Color(1f, 1f, 1f, 0.85f);
        public static readonly Color PrimaryIconBadge = new Color(1f, 1f, 1f, 0.20f);

        public const float PagePadX = 20f;
        public const float PagePadTop = 48f;
        public const float PagePadTopPassPlay = PagePadTop;
        public const float PagePadBottom = 40f;
        public const float TitleSize = 36f;
        public const float TitleLine = 45f;
        public const float SubtitleSize = 17f;
        public const float SubtitleLeading = 25.5f;
        public const float SubtitleLine = 26f;
        public const float HeaderGap = 8f;
        public const float HeaderHeight = 79f;
        public const float SectionGap = 24f;
        public const float CardGap = 12f;
        public const float NeutralGap = 16f;
        public const float DepthPx = 4f;
        public const float NeutralDepthPx = 5f;
        public const float CardRadius = 24f;
        public const float NeutralRadius = 28f;
        public const float NeutralHeight = 80f;
        public const float BackRadius = 24f;
        public const float BackHeight = 52f;
        public const float BackBorder = 2f;
        public const float NavRowHeight = 64f;
        public const float PrimaryCardHeight = 119f;
        public const float SecondaryCardHeight = 114f;
        public const float PrimaryIconBadgeSize = 64f;
        public const float SecondaryIconBadgeSize = 56f;
        public const float NavIconBadgeSize = 40f;
        public const float BorderPx = 1f;

        // Figma ExtraBold (800) → TMP Heavy.
        public const FontWeight ExtraBold = FontWeight.Heavy;

        public sealed class Shell
        {
            public RectTransform Root;
            public RectTransform Header;
            public RectTransform Content;
            public ScrollRect Scroll;
            public Button TutorialButton;
            public Button BackButton;
        }

        public sealed class ModeCardSpec
        {
            public string Title;
            public string Description;
            public string IconKey;
            public bool Primary;
            public Color IconBadgeBg;
            public float IconWidth = 24f;
            public float IconHeight = 24f;
            public float TitleTracking;
            public float DescTracking = 0.0273f;
            public UnityAction OnClick;
        }

        public static Shell Begin(
            Transform screen,
            string title,
            string subtitle,
            Color pageBg,
            UnityAction onTutorial,
            UnityAction onBack)
        {
            UiFactory.ClearContent(screen);
            var screenRect = screen as RectTransform;
            UiFactory.EnsureScreenFillsCanvas(screenRect);
            UiFactory.ApplyOpaqueMenuBackground(screenRect);
            PaintBackdrop(screen, pageBg);

            var shellGo = new GameObject("ModeHub", typeof(RectTransform), typeof(VerticalLayoutGroup));
            shellGo.layer = screen.gameObject.layer;
            shellGo.transform.SetParent(screen, false);
            var shellRect = shellGo.GetComponent<RectTransform>();
            UiFactory.Stretch(shellRect);

            var shellLayout = shellGo.GetComponent<VerticalLayoutGroup>();
            shellLayout.padding = new RectOffset(
                Mathf.RoundToInt(UiFactory.FigmaPx(PagePadX)),
                Mathf.RoundToInt(UiFactory.FigmaPx(PagePadX)),
                Mathf.RoundToInt(UiFactory.FigmaPx(PagePadTop)),
                Mathf.RoundToInt(UiFactory.FigmaPx(PagePadBottom)));
            shellLayout.spacing = UiFactory.FigmaPx(SectionGap);
            shellLayout.childAlignment = TextAnchor.UpperCenter;
            shellLayout.childControlWidth = true;
            shellLayout.childControlHeight = true;
            shellLayout.childForceExpandWidth = true;
            shellLayout.childForceExpandHeight = false;

            var header = BuildHeader(shellGo.transform, title, subtitle, onTutorial, out var tutorial);
            var scrollContent = BuildScroll(shellGo.transform, out var scroll);
            var back = BuildBack(shellGo.transform, onBack, pageBg);

            return new Shell
            {
                Root = shellRect,
                Header = header,
                Content = scrollContent,
                Scroll = scroll,
                TutorialButton = tutorial,
                BackButton = back
            };
        }

        public static void Finalize(Shell shell)
        {
            if (shell?.Scroll == null)
                return;
            ModeHubScrollFitter.Bind(shell.Scroll);
            Rebuild(shell.Root);
        }

        public static void Rebuild(RectTransform root)
        {
            if (root == null || !root.gameObject.activeInHierarchy)
                return;
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(root);
        }

        /// <summary>
        /// Figma 82:364 «Offline Pass &amp; Play» — centered title, neutral option stack,
        /// outline Back. Cards vertically center between header and Back on tall phones.
        /// </summary>
        public static Shell BeginPassPlay(
            Transform host,
            string title,
            string subtitle,
            UnityAction onBack)
        {
            if (host == null)
                return null;

            UiFactory.ClearContent(host);
            var hostRect = host as RectTransform;
            if (hostRect != null)
                UiFactory.Stretch(hostRect);

            var hostImg = host.GetComponent<Image>();
            if (hostImg == null)
                hostImg = host.gameObject.AddComponent<Image>();
            hostImg.sprite = UiFactory.SolidSprite;
            hostImg.type = Image.Type.Simple;
            hostImg.color = PageBgPassPlay;
            hostImg.raycastTarget = true;

            var shellGo = new GameObject("PassPlayHub", typeof(RectTransform), typeof(VerticalLayoutGroup));
            shellGo.layer = host.gameObject.layer;
            shellGo.transform.SetParent(host, false);
            var shellRect = shellGo.GetComponent<RectTransform>();
            UiFactory.Stretch(shellRect);

            var shellLayout = shellGo.GetComponent<VerticalLayoutGroup>();
            shellLayout.padding = new RectOffset(
                Mathf.RoundToInt(UiFactory.FigmaPx(PagePadX)),
                Mathf.RoundToInt(UiFactory.FigmaPx(PagePadX)),
                Mathf.RoundToInt(UiFactory.FigmaPx(PagePadTopPassPlay)),
                Mathf.RoundToInt(UiFactory.FigmaPx(PagePadBottom)));
            shellLayout.spacing = UiFactory.FigmaPx(SectionGap);
            shellLayout.childAlignment = TextAnchor.UpperCenter;
            shellLayout.childControlWidth = true;
            shellLayout.childControlHeight = true;
            shellLayout.childForceExpandWidth = true;
            shellLayout.childForceExpandHeight = false;

            var header = BuildCenteredHeader(shellGo.transform, title, subtitle);
            var scrollContent = BuildScroll(shellGo.transform, out var scroll);
            var stack = BeginNeutralStack(scrollContent);
            var back = BuildBack(shellGo.transform, onBack, PageBgPassPlay);

            return new Shell
            {
                Root = shellRect,
                Header = header,
                Content = stack,
                Scroll = scroll,
                TutorialButton = null,
                BackButton = back
            };
        }

        public static Button AddNeutralOption(Transform parent, string label, UnityAction onClick = null)
        {
            return BuildNeutralOption(parent, label, onClick);
        }

        public static Button AddPrimaryCard(Transform parent, ModeCardSpec spec)
        {
            return BuildCard(parent, spec, primary: true);
        }

        public static Button AddSecondaryCard(Transform parent, ModeCardSpec spec)
        {
            return BuildCard(parent, spec, primary: false);
        }

        public static RectTransform BeginCardStack(Transform parent)
        {
            var go = new GameObject("CardStack", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            go.GetComponent<LayoutElement>().flexibleWidth = 1f;
            var layout = go.GetComponent<VerticalLayoutGroup>();
            layout.spacing = UiFactory.FigmaPx(CardGap);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return go.GetComponent<RectTransform>();
        }

        public static RectTransform BeginNeutralStack(Transform parent)
        {
            var go = new GameObject("NeutralStack", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            go.GetComponent<LayoutElement>().flexibleWidth = 1f;
            var layout = go.GetComponent<VerticalLayoutGroup>();
            layout.spacing = UiFactory.FigmaPx(NeutralGap);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return go.GetComponent<RectTransform>();
        }

        public static Button CreateTutorialChip(Transform parent, UnityAction onClick = null)
        {
            return BuildTutorialButton(parent, onClick);
        }

        public static Button CreateBackOutline(Transform parent, UnityAction onClick = null)
        {
            return CreateBackOutline(parent, PageBgOnline, onClick);
        }

        public static Button CreateBackOutline(Transform parent, Color pageBg, UnityAction onClick = null)
        {
            return BuildBack(parent, onClick, pageBg);
        }

        public static Button AddLeadersRow(Transform parent, UnityAction onClick)
        {
            var wrap = new GameObject("LeadersSection", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            wrap.layer = parent.gameObject.layer;
            wrap.transform.SetParent(parent, false);
            wrap.GetComponent<LayoutElement>().flexibleWidth = 1f;
            var wrapLayout = wrap.GetComponent<VerticalLayoutGroup>();
            wrapLayout.padding = new RectOffset(0, 0, Mathf.RoundToInt(UiFactory.FigmaPx(8f)), 0);
            wrapLayout.spacing = UiFactory.FigmaPx(8f);
            wrapLayout.childControlWidth = true;
            wrapLayout.childControlHeight = true;
            wrapLayout.childForceExpandWidth = true;
            wrapLayout.childForceExpandHeight = false;

            var divider = new GameObject("Divider", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            divider.layer = parent.gameObject.layer;
            divider.transform.SetParent(wrap.transform, false);
            var divImg = divider.GetComponent<Image>();
            divImg.sprite = UiFactory.SolidSprite;
            divImg.color = Divider;
            divImg.raycastTarget = false;
            var divLe = divider.GetComponent<LayoutElement>();
            divLe.preferredHeight = 1f;
            divLe.minHeight = 1f;
            divLe.flexibleWidth = 1f;

            var catalog = UiPrefabCatalog.Active;
            var prefab = catalog != null ? catalog.btnModeNavRow : null;
            if (prefab != null)
            {
                var go = UiFactory.InstantiateControl(prefab, wrap.transform, "BtnLeaders");
                var canvas = parent != null ? parent.GetComponentInParent<Canvas>() : null;
                var scale = UiFactory.CaptionSizeForCanvas(canvas, 1f);
                StretchWidth(go, NavRowHeight * scale);
                if (!Mathf.Approximately(scale, 1f))
                    ScaleDesignSubtree(go.transform, scale);

                BindLeadersIcon(go.transform, scale);
                SetLabelText(go.transform, "Face/Content/Title", GameText.Get("ui.mode_hub.leaders"));

                var button = go.GetComponent<Button>() ?? go.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                ModeCardChrome.ApplyWhiteSurface(button);
                if (onClick != null)
                    button.onClick.AddListener(onClick);
                return button;
            }

            var fallback = CreateShadowedButton(
                wrap.transform,
                "BtnLeaders",
                UiFactory.FigmaPx(NavRowHeight),
                CardRadius,
                Color.white,
                CardDepth,
                withBorder: true);
            StretchWidth(fallback, UiFactory.FigmaPx(NavRowHeight));

            var face = fallback.transform.Find("Face");
            var row = CreateRow(face, 16f, 16f, 0f, 0f);

            BuildIconBadge(
                row.transform,
                ModeHubIcons.Leaders,
                IconYellow,
                UiFactory.FigmaPx(NavIconBadgeSize),
                8f,
                UiFactory.FigmaPx(ModeHubIcons.LeadersIconBox),
                UiFactory.FigmaPx(ModeHubIcons.LeadersIconBox));

            var titleHost = new GameObject("TitleHost", typeof(RectTransform), typeof(LayoutElement));
            titleHost.layer = fallback.layer;
            titleHost.transform.SetParent(row.transform, false);
            titleHost.GetComponent<LayoutElement>().flexibleWidth = 1f;
            var title = UiFactory.CreateFigmaLabel(
                titleHost.transform, "Title", GameText.Get("ui.mode_hub.leaders"), 18f, FontWeight.Bold, CardTitle,
                TextAlignmentOptions.MidlineLeft, 0.0879f);
            ApplyLineHeight(title, 18f, 27f);
            StretchLabel(title);

            var chevron = new GameObject("Chevron", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            chevron.layer = fallback.layer;
            chevron.transform.SetParent(row.transform, false);
            var chevronLe = chevron.GetComponent<LayoutElement>();
            chevronLe.preferredWidth = UiFactory.FigmaPx(10f);
            chevronLe.preferredHeight = UiFactory.FigmaPx(16f);
            var chevronImg = chevron.GetComponent<Image>();
            chevronImg.sprite = LoadIcon("UI/ModeHub/icon_chevron");
            chevronImg.preserveAspect = true;
            chevronImg.raycastTarget = false;
            chevronImg.color = Color.white;

            var fallbackButton = fallback.GetComponent<Button>();
            ModeCardChrome.ApplyWhiteSurface(fallbackButton);
            if (onClick != null)
                fallbackButton.onClick.AddListener(onClick);
            return fallbackButton;
        }

        private static RectTransform BuildHeader(
            Transform parent,
            string title,
            string subtitle,
            UnityAction onTutorial,
            out Button tutorial)
        {
            var go = new GameObject("Header", typeof(RectTransform), typeof(LayoutElement));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var le = go.GetComponent<LayoutElement>();
            // Figma header block 79; tutorial chip 70 overlays top-right.
            le.preferredHeight = UiFactory.FigmaPx(79f);
            le.minHeight = le.preferredHeight;
            le.flexibleWidth = 1f;
            le.flexibleHeight = 0f;

            var copy = new GameObject("Copy", typeof(RectTransform), typeof(VerticalLayoutGroup));
            copy.layer = go.layer;
            copy.transform.SetParent(go.transform, false);
            // Figma: title/subtitle span full 335 width; tutorial overlays (absolute).
            UiFactory.Stretch(copy.GetComponent<RectTransform>());
            var copyLayout = copy.GetComponent<VerticalLayoutGroup>();
            copyLayout.spacing = UiFactory.FigmaPx(8f);
            copyLayout.childAlignment = TextAnchor.UpperLeft;
            copyLayout.childControlWidth = true;
            copyLayout.childControlHeight = true;
            copyLayout.childForceExpandWidth = true;
            copyLayout.childForceExpandHeight = false;

            var titleLabel = UiFactory.CreateFigmaLabel(
                copy.transform, "Title", title, TitleSize, ExtraBold, Accent, TextAlignmentOptions.TopLeft);
            StyleMenuTitle(titleLabel, centered: false);
            var titleLe = titleLabel.gameObject.AddComponent<LayoutElement>();
            titleLe.preferredHeight = UiFactory.FigmaPx(TitleLine);
            titleLe.minHeight = titleLe.preferredHeight;
            titleLe.flexibleWidth = 1f;

            var subtitleLabel = UiFactory.CreateFigmaLabel(
                copy.transform, "Subtitle", subtitle, SubtitleSize, FontWeight.Medium, Subtitle, TextAlignmentOptions.TopLeft);
            StyleMenuSubtitle(subtitleLabel, centered: false);
            var subtitleLe = subtitleLabel.gameObject.AddComponent<LayoutElement>();
            subtitleLe.preferredHeight = UiFactory.FigmaPx(SubtitleLine);
            subtitleLe.minHeight = subtitleLe.preferredHeight;
            subtitleLe.flexibleWidth = 1f;

            tutorial = BuildTutorialButton(go.transform, onTutorial);
            return go.GetComponent<RectTransform>();
        }

        private static RectTransform BuildCenteredHeader(Transform parent, string title, string subtitle)
        {
            var go = new GameObject("Header", typeof(RectTransform), typeof(LayoutElement));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var le = go.GetComponent<LayoutElement>();
            // Figma 82:365 — 45 + 8 + 26 = 79.
            le.preferredHeight = UiFactory.FigmaPx(79f);
            le.minHeight = le.preferredHeight;
            le.flexibleWidth = 1f;
            le.flexibleHeight = 0f;

            var copy = new GameObject("Copy", typeof(RectTransform), typeof(VerticalLayoutGroup));
            copy.layer = go.layer;
            copy.transform.SetParent(go.transform, false);
            UiFactory.Stretch(copy.GetComponent<RectTransform>());
            var copyLayout = copy.GetComponent<VerticalLayoutGroup>();
            copyLayout.spacing = UiFactory.FigmaPx(8f);
            copyLayout.childAlignment = TextAnchor.UpperCenter;
            copyLayout.childControlWidth = true;
            copyLayout.childControlHeight = true;
            copyLayout.childForceExpandWidth = true;
            copyLayout.childForceExpandHeight = false;

            var titleLabel = UiFactory.CreateFigmaLabel(
                copy.transform, "Title", title, TitleSize, ExtraBold, Accent, TextAlignmentOptions.Center);
            StyleMenuTitle(titleLabel, centered: true);
            var titleLe = titleLabel.gameObject.AddComponent<LayoutElement>();
            titleLe.preferredHeight = UiFactory.FigmaPx(TitleLine);
            titleLe.minHeight = titleLe.preferredHeight;
            titleLe.flexibleWidth = 1f;

            var subtitleLabel = UiFactory.CreateFigmaLabel(
                copy.transform, "Subtitle", subtitle, SubtitleSize, FontWeight.Medium, Subtitle, TextAlignmentOptions.Center);
            StyleMenuSubtitle(subtitleLabel, centered: true);
            var subtitleLe = subtitleLabel.gameObject.AddComponent<LayoutElement>();
            subtitleLe.preferredHeight = UiFactory.FigmaPx(SubtitleLine);
            subtitleLe.minHeight = subtitleLe.preferredHeight;
            subtitleLe.flexibleWidth = 1f;

            return go.GetComponent<RectTransform>();
        }

        /// <summary>
        /// Centered submenu header with the same type metrics as Online/Offline.
        /// </summary>
        public static RectTransform CreateCenteredMenuHeader(Transform parent, string title, string subtitle)
        {
            return BuildCenteredHeader(parent, title, subtitle);
        }

        public static void StyleMenuTitle(TextMeshProUGUI label, bool centered)
        {
            if (label == null)
                return;

            label.fontSize = UiFactory.FigmaPx(TitleSize);
            label.fontWeight = ExtraBold;
            label.fontStyle = FontStyles.Normal;
            label.alignment = centered ? TextAlignmentOptions.Center : TextAlignmentOptions.TopLeft;
            label.characterSpacing = 0f;
            label.enableAutoSizing = false;
            label.enableWordWrapping = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            ApplyLineHeight(label, TitleSize, TitleLine);
        }

        public static void StyleMenuSubtitle(TextMeshProUGUI label, bool centered)
        {
            if (label == null)
                return;

            label.fontSize = UiFactory.FigmaPx(SubtitleSize);
            label.fontWeight = FontWeight.Medium;
            label.fontStyle = FontStyles.Normal;
            label.alignment = centered ? TextAlignmentOptions.Center : TextAlignmentOptions.TopLeft;
            label.characterSpacing = 0f;
            label.enableAutoSizing = false;
            label.enableWordWrapping = true;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.overflowMode = TextOverflowModes.Ellipsis;
            ApplyLineHeight(label, SubtitleSize, SubtitleLeading);
        }

        public static void PinMenuHeader(RectTransform header)
        {
            if (header == null)
                return;

            var padX = Mathf.Round(UiFactory.FigmaPx(PagePadX));
            var padTop = Mathf.Round(UiFactory.FigmaPx(PagePadTop));
            var height = Mathf.Round(UiFactory.FigmaPx(HeaderHeight));
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = new Vector2(1f, 1f);
            header.pivot = new Vector2(0.5f, 1f);
            header.offsetMin = new Vector2(padX, -(padTop + height));
            header.offsetMax = new Vector2(-padX, -padTop);
            header.localScale = Vector3.one;
        }

        public static void PlaceMenuBand(RectTransform rect, float topFigma, float heightFigma)
        {
            if (rect == null)
                return;

            var parent = rect.parent as RectTransform;
            if (parent == null || parent.rect.width < 1f || parent.rect.height < 1f)
                return;

            var left = Mathf.Round(UiFactory.FigmaPx(PagePadX));
            var top = Mathf.Round(UiFactory.FigmaPx(topFigma));
            var height = Mathf.Round(UiFactory.FigmaPx(heightFigma));
            rect.anchorMin = new Vector2(left / parent.rect.width, 1f - (top + height) / parent.rect.height);
            rect.anchorMax = new Vector2(1f - left / parent.rect.width, 1f - top / parent.rect.height);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
        }

        public static void ApplyPagePadding(VerticalLayoutGroup layout)
        {
            if (layout == null)
                return;

            layout.padding = new RectOffset(
                Mathf.RoundToInt(UiFactory.FigmaPx(PagePadX)),
                Mathf.RoundToInt(UiFactory.FigmaPx(PagePadX)),
                Mathf.RoundToInt(UiFactory.FigmaPx(PagePadTop)),
                layout.padding.bottom);
        }

        private static Button BuildNeutralOption(Transform parent, string label, UnityAction onClick)
        {
            var canvas = parent != null ? parent.GetComponentInParent<Canvas>() : null;
            var scale = UiFactory.CaptionSizeForCanvas(canvas, 1f);
            var heightPx = NeutralHeight * scale;

            var catalog = UiPrefabCatalog.Active;
            var prefab = catalog != null ? catalog.btnModeNeutral : null;
            if (prefab != null)
            {
                var go = UiFactory.InstantiateControl(prefab, parent, "BtnNeutral");
                StretchWidth(go, heightPx);
                if (!Mathf.Approximately(scale, 1f))
                    ScaleDesignSubtree(go.transform, scale);

                SetLabelText(go.transform, "Face/Label", label);

                var button = go.GetComponent<Button>() ?? go.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                ModeCardChrome.ApplyNeutral(button);
                if (onClick != null)
                    button.onClick.AddListener(onClick);
                return button;
            }

            var fallback = CreateShadowedButton(
                parent,
                "BtnNeutral",
                heightPx,
                NeutralRadius,
                NeutralFace,
                NeutralDepth,
                withBorder: true,
                designAtlasH: Mathf.RoundToInt(NeutralHeight));
            StretchWidth(fallback, heightPx);

            var depth = fallback.transform.Find("DepthLedge") as RectTransform;
            if (depth != null)
                ApplyDepthLedgeRect(depth, UiFactory.FigmaPx(NeutralDepthPx));
            var depthImg = depth != null ? depth.GetComponent<Image>() : null;
            if (depthImg != null)
                depthImg.color = NeutralDepth;

            var caption = UiFactory.CreateFigmaLabel(
                fallback.transform.Find("Face"),
                "Label",
                label ?? string.Empty,
                20f,
                FontWeight.SemiBold,
                NeutralLabel,
                TextAlignmentOptions.Center,
                0.0781f);
            ApplyLineHeight(caption, 20f, 30f);
            StretchLabel(caption);

            var fallbackButton = fallback.GetComponent<Button>();
            fallbackButton.transition = Selectable.Transition.None;
            ModeCardChrome.ApplyNeutral(fallbackButton);
            if (onClick != null)
                fallbackButton.onClick.AddListener(onClick);
            return fallbackButton;
        }

        private static Button BuildTutorialButton(Transform parent, UnityAction onClick)
        {
            var catalog = UiPrefabCatalog.Active;
            var prefab = catalog != null ? catalog.btnModeTutorial : null;
            GameObject go;
            if (prefab != null)
            {
                go = UiFactory.InstantiateControl(prefab, parent, "BtnTutorial");
                var canvas = parent != null ? parent.GetComponentInParent<Canvas>() : null;
                var scale = UiFactory.CaptionSizeForCanvas(canvas, 1f);
                if (!Mathf.Approximately(scale, 1f))
                    ScaleDesignSubtree(go.transform, scale);

                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(1f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(1f, 1f);
                rt.sizeDelta = new Vector2(79f * scale, 70f * scale);
                rt.anchoredPosition = Vector2.zero;
                var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
                le.ignoreLayout = true;
                le.preferredWidth = 79f * scale;
                le.preferredHeight = 70f * scale;
                le.minWidth = le.preferredWidth;
                le.minHeight = le.preferredHeight;
                le.flexibleWidth = 0f;

                BindTutorialIcon(go.transform, scale);
                SetLabelText(go.transform, "Face/Label", GameText.Get("ui.mode_hub.tutorial"));

                var button = go.GetComponent<Button>() ?? go.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                ModeCardChrome.ApplyWhiteSurface(button);
                if (onClick != null)
                    button.onClick.AddListener(onClick);
                return button;
            }

            // Procedural fallback — Figma Help button 79×70.
            go = CreateShadowedButton(
                parent,
                "BtnTutorial",
                UiFactory.FigmaPx(70f),
                CardRadius,
                Color.white,
                CardDepth,
                withBorder: true,
                fixedWidth: UiFactory.FigmaPx(79f));

            var fallbackRt = go.GetComponent<RectTransform>();
            fallbackRt.anchorMin = new Vector2(1f, 1f);
            fallbackRt.anchorMax = new Vector2(1f, 1f);
            fallbackRt.pivot = new Vector2(1f, 1f);
            fallbackRt.sizeDelta = new Vector2(UiFactory.FigmaPx(79f), UiFactory.FigmaPx(70f));
            fallbackRt.anchoredPosition = Vector2.zero;
            var ignore = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            ignore.ignoreLayout = true;

            var face = go.transform.Find("Face");
            var v = face.gameObject.GetComponent<VerticalLayoutGroup>() ?? face.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(
                Mathf.RoundToInt(UiFactory.FigmaPx(10f)),
                Mathf.RoundToInt(UiFactory.FigmaPx(10f)),
                Mathf.RoundToInt(UiFactory.FigmaPx(8f)),
                Mathf.RoundToInt(UiFactory.FigmaPx(8f)));
            v.spacing = UiFactory.FigmaPx(4f);
            v.childAlignment = TextAnchor.MiddleCenter;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            iconGo.layer = go.layer;
            iconGo.transform.SetParent(face, false);
            var iconLe = iconGo.GetComponent<LayoutElement>();
            iconLe.preferredWidth = UiFactory.FigmaPx(ModeHubIcons.TutorialIconBox);
            iconLe.preferredHeight = UiFactory.FigmaPx(ModeHubIcons.TutorialIconBox);
            var iconImg = iconGo.GetComponent<Image>();
            iconImg.sprite = ModeHubIcons.Load(ModeHubIcons.Tutorial);
            iconImg.preserveAspect = true;
            iconImg.type = Image.Type.Simple;
            iconImg.raycastTarget = false;
            iconImg.color = Color.white;

            var caption = UiFactory.CreateFigmaLabel(
                face, "Label", GameText.Get("ui.mode_hub.tutorial"), 12f, FontWeight.SemiBold, Accent, TextAlignmentOptions.Center);
            caption.enableWordWrapping = false;

            var fallbackButton = go.GetComponent<Button>();
            ModeCardChrome.ApplyWhiteSurface(fallbackButton);
            if (onClick != null)
                fallbackButton.onClick.AddListener(onClick);
            return fallbackButton;
        }

        private static RectTransform BuildScroll(Transform parent, out ScrollRect scroll)
        {
            var scrollGo = new GameObject("ModeScroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(LayoutElement));
            scrollGo.layer = parent.gameObject.layer;
            scrollGo.transform.SetParent(parent, false);
            var scrollLe = scrollGo.GetComponent<LayoutElement>();
            scrollLe.flexibleWidth = 1f;
            scrollLe.flexibleHeight = 1f;
            scrollLe.minHeight = UiFactory.FigmaPx(120f);

            var scrollImg = scrollGo.GetComponent<Image>();
            scrollImg.color = Color.clear;
            scrollImg.raycastTarget = true;

            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            viewport.layer = scrollGo.layer;
            viewport.transform.SetParent(scrollGo.transform, false);
            var viewportImg = viewport.GetComponent<Image>();
            viewportImg.color = Color.clear;
            viewportImg.raycastTarget = true;
            UiFactory.Stretch(viewport.GetComponent<RectTransform>());

            var content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            content.layer = scrollGo.layer;
            content.transform.SetParent(viewport.transform, false);
            var contentRt = content.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = Vector2.zero;

            var contentLayout = content.GetComponent<VerticalLayoutGroup>();
            contentLayout.padding = new RectOffset(0, 0, 0, Mathf.RoundToInt(UiFactory.FigmaPx(DepthPx)));
            contentLayout.spacing = UiFactory.FigmaPx(SectionGap);
            contentLayout.childAlignment = TextAnchor.UpperCenter;
            contentLayout.childControlWidth = true;
            contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = true;
            contentLayout.childForceExpandHeight = false;

            var fitter = content.GetComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll = scrollGo.GetComponent<ScrollRect>();
            scroll.viewport = viewport.GetComponent<RectTransform>();
            scroll.content = contentRt;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 48f;
            scroll.inertia = true;
            return contentRt;
        }

        private static Button BuildBack(Transform parent, UnityAction onClick, Color pageBg)
        {
            var canvas = parent != null ? parent.GetComponentInParent<Canvas>() : null;
            var scale = UiFactory.CaptionSizeForCanvas(canvas, 1f);
            var heightPx = BackHeight * scale;

            var wrap = new GameObject("Footer", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            wrap.layer = parent.gameObject.layer;
            wrap.transform.SetParent(parent, false);
            var wrapLe = wrap.GetComponent<LayoutElement>();
            wrapLe.preferredHeight = heightPx;
            wrapLe.minHeight = wrapLe.preferredHeight;
            wrapLe.flexibleWidth = 1f;
            wrapLe.flexibleHeight = 0f;
            var wrapLayout = wrap.GetComponent<VerticalLayoutGroup>();
            wrapLayout.padding = new RectOffset(0, 0, 0, 0);
            wrapLayout.childControlWidth = true;
            wrapLayout.childControlHeight = true;
            wrapLayout.childForceExpandWidth = true;
            wrapLayout.childForceExpandHeight = false;

            var catalog = UiPrefabCatalog.Active;
            var prefab = catalog != null ? catalog.btnModeBackOutline : null;
            if (prefab != null)
            {
                var go = UiFactory.InstantiateControl(prefab, wrap.transform, "BtnBack");
                StretchWidth(go, heightPx);
                if (!Mathf.Approximately(scale, 1f))
                    ScaleDesignSubtree(go.transform, scale);
                SetLabelText(go.transform, "Face/Label", GameText.Get("ui.common.back"));

                var button = go.GetComponent<Button>() ?? go.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                ModeCardChrome.ApplyBackOutline(button, pageBg);
                if (onClick != null)
                    button.onClick.AddListener(onClick);
                return button;
            }

            var fallback = new GameObject("BtnBack", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            fallback.layer = wrap.layer;
            fallback.transform.SetParent(wrap.transform, false);
            StretchWidth(fallback, heightPx);

            var rootImg = fallback.GetComponent<Image>();
            rootImg.sprite = UiFactory.SolidSprite;
            rootImg.color = Color.clear;
            rootImg.raycastTarget = true;

            var border = new GameObject("Border", typeof(RectTransform), typeof(Image));
            border.layer = fallback.layer;
            border.transform.SetParent(fallback.transform, false);
            UiFactory.Stretch(border.GetComponent<RectTransform>());
            var borderImg = border.GetComponent<Image>();
            borderImg.sprite = UiFactory.SolidSprite;
            borderImg.color = Accent;
            borderImg.raycastTarget = false;
            UiFactory.EnsureRoundedImage(border).Configure(UiFactory.FigmaPx(BackRadius), 335, Mathf.RoundToInt(BackHeight), false);

            var face = new GameObject("Face", typeof(RectTransform), typeof(Image));
            face.layer = fallback.layer;
            face.transform.SetParent(fallback.transform, false);
            var faceRt = face.GetComponent<RectTransform>();
            faceRt.anchorMin = Vector2.zero;
            faceRt.anchorMax = Vector2.one;
            var inset = BackBorder * scale;
            faceRt.offsetMin = new Vector2(inset, inset);
            faceRt.offsetMax = new Vector2(-inset, -inset);
            var faceImg = face.GetComponent<Image>();
            faceImg.sprite = UiFactory.SolidSprite;
            faceImg.color = pageBg;
            faceImg.raycastTarget = false;
            UiFactory.EnsureRoundedImage(face).Configure(
                Mathf.Max(1f, UiFactory.FigmaPx(BackRadius - BackBorder)),
                331,
                Mathf.RoundToInt(BackHeight - 4f),
                false);

            var caption = UiFactory.CreateFigmaLabel(
                face.transform, "Label", GameText.Get("ui.common.back"), 17f, ExtraBold, Accent, TextAlignmentOptions.Center, 0.0996f);
            ApplyLineHeight(caption, 17f, 25.5f);
            StretchLabel(caption);

            var fallbackButton = fallback.GetComponent<Button>();
            fallbackButton.transition = Selectable.Transition.None;
            ModeCardChrome.ApplyBackOutline(fallbackButton, pageBg);
            if (onClick != null)
                fallbackButton.onClick.AddListener(onClick);
            return fallbackButton;
        }

        private static Button BuildCard(Transform parent, ModeCardSpec spec, bool primary)
        {
            var catalog = UiPrefabCatalog.Active;
            var prefab = primary
                ? catalog != null ? catalog.btnModeCardPrimary : null
                : catalog != null ? catalog.btnModeCardSecondary : null;
            if (prefab != null)
                return BuildCardFromPrefab(parent, prefab, spec, primary);

            return BuildCardProcedural(parent, spec, primary);
        }

        /// <summary>
        /// Prefabs are authored in 375 design units. Scale to the live canvas (1080 menus)
        /// and stretch width to the parent column (page pad stays on ModeHub shell).
        /// </summary>
        private static Button BuildCardFromPrefab(Transform parent, GameObject prefab, ModeCardSpec spec, bool primary)
        {
            var name = primary ? "BtnModePrimary" : "BtnModeSecondary";
            var go = UiFactory.InstantiateControl(prefab, parent, name);
            var canvas = parent != null ? parent.GetComponentInParent<Canvas>() : null;
            var scale = UiFactory.CaptionSizeForCanvas(canvas, 1f);
            var designH = primary ? PrimaryCardHeight : SecondaryCardHeight;

            StretchWidth(go, designH * scale);
            if (!Mathf.Approximately(scale, 1f))
                ScaleDesignSubtree(go.transform, scale);

            ApplyCardContent(go.transform, spec, primary, scale);

            var button = go.GetComponent<Button>() ?? go.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            if (primary)
                ModeCardChrome.ApplyPrimary(button);
            else
                ModeCardChrome.ApplySecondary(button);
            if (spec.OnClick != null)
                button.onClick.AddListener(spec.OnClick);
            return button;
        }

        private static void StretchWidth(GameObject go, float heightPx)
        {
            var rt = go.GetComponent<RectTransform>();
            if (rt != null)
            {
                // Layout group drives width; keep height via LayoutElement.
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(0f, heightPx);
            }

            var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            le.preferredWidth = -1f;
            le.minWidth = -1f;
            le.flexibleWidth = 1f;
            le.preferredHeight = heightPx;
            le.minHeight = heightPx;
            le.flexibleHeight = 0f;
        }

        private static void ScaleDesignSubtree(Transform root, float scale)
        {
            if (root == null || Mathf.Approximately(scale, 1f))
                return;

            var rects = root.GetComponentsInChildren<RectTransform>(true);
            for (var i = 0; i < rects.Length; i++)
            {
                var rt = rects[i];
                if (rt == root)
                    continue;

                var stretchX = Mathf.Approximately(rt.anchorMin.x, 0f) && Mathf.Approximately(rt.anchorMax.x, 1f);
                var stretchY = Mathf.Approximately(rt.anchorMin.y, 0f) && Mathf.Approximately(rt.anchorMax.y, 1f);
                if (stretchX || stretchY)
                {
                    var min = rt.offsetMin;
                    var max = rt.offsetMax;
                    if (stretchX)
                    {
                        min.x *= scale;
                        max.x *= scale;
                    }
                    else
                    {
                        min.x *= scale;
                        max.x *= scale;
                        var sd = rt.sizeDelta;
                        sd.x *= scale;
                        rt.sizeDelta = sd;
                    }

                    if (stretchY)
                    {
                        min.y *= scale;
                        max.y *= scale;
                    }
                    else
                    {
                        min.y *= scale;
                        max.y *= scale;
                        var sd = rt.sizeDelta;
                        sd.y *= scale;
                        rt.sizeDelta = sd;
                    }

                    rt.offsetMin = min;
                    rt.offsetMax = max;
                }
                else
                {
                    rt.sizeDelta *= scale;
                    rt.anchoredPosition *= scale;
                }
            }

            var layouts = root.GetComponentsInChildren<LayoutElement>(true);
            for (var i = 0; i < layouts.Length; i++)
            {
                var le = layouts[i];
                if (le.gameObject == root.gameObject)
                    continue;
                if (le.minWidth > 0f) le.minWidth *= scale;
                if (le.minHeight > 0f) le.minHeight *= scale;
                if (le.preferredWidth > 0f) le.preferredWidth *= scale;
                if (le.preferredHeight > 0f) le.preferredHeight *= scale;
            }

            var labels = root.GetComponentsInChildren<TextMeshProUGUI>(true);
            for (var i = 0; i < labels.Length; i++)
                labels[i].fontSize *= scale;

            // Prefabs are authored at 375; scale corner atlases to the live menu canvas.
            // Cost is paid during Mode Hub Prewarm, not on the click that opens the screen.
            var rounded = root.GetComponentsInChildren<UiRoundedImage>(true);
            for (var i = 0; i < rounded.Length; i++)
                rounded[i].ScaleCornerRadius(scale);
        }

        private static void BindTutorialIcon(Transform root, float scale)
        {
            var icon = root.Find("Face/Icon");
            if (icon == null)
                return;
            var img = icon.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = ModeHubIcons.Load(ModeHubIcons.Tutorial);
                img.preserveAspect = true;
                img.type = Image.Type.Simple;
                img.color = Color.white;
            }

            var rt = icon as RectTransform;
            if (rt != null)
            {
                var box = ModeHubIcons.TutorialIconBox * scale;
                rt.sizeDelta = new Vector2(box, box);
            }
        }

        private static void BindLeadersIcon(Transform root, float scale)
        {
            var badge = root.Find("Face/Content/IconBadge");
            if (badge != null)
            {
                var badgeImg = badge.GetComponent<Image>();
                if (badgeImg != null)
                    badgeImg.color = IconYellow;
                var badgeRt = badge as RectTransform;
                if (badgeRt != null)
                {
                    var badgeSize = NavIconBadgeSize * scale;
                    badgeRt.sizeDelta = new Vector2(badgeSize, badgeSize);
                }
            }

            var icon = root.Find("Face/Content/IconBadge/Icon");
            if (icon == null)
                return;
            var img = icon.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = ModeHubIcons.Load(ModeHubIcons.Leaders);
                img.preserveAspect = true;
                img.type = Image.Type.Simple;
                img.color = Color.white;
            }

            var rt = icon as RectTransform;
            if (rt != null)
            {
                var box = ModeHubIcons.LeadersIconBox * scale;
                rt.sizeDelta = new Vector2(box, box);
            }
        }

        private static void ApplyCardContent(Transform root, ModeCardSpec spec, bool primary, float scale)
        {
            var badge = root.Find("Face/Content/IconBadge");
            if (badge != null)
            {
                var badgeImg = badge.GetComponent<Image>();
                if (badgeImg != null)
                    badgeImg.color = primary ? PrimaryIconBadge : spec.IconBadgeBg;

                var badgeSize = (primary ? PrimaryIconBadgeSize : SecondaryIconBadgeSize) * scale;
                var badgeRt = badge as RectTransform;
                if (badgeRt != null)
                    badgeRt.sizeDelta = new Vector2(badgeSize, badgeSize);

                var icon = badge.Find("Icon");
                if (icon != null)
                {
                    var iconImg = icon.GetComponent<Image>();
                    if (iconImg != null)
                    {
                        iconImg.sprite = ModeHubIcons.Load(spec.IconKey) ?? LoadIcon(spec.IconKey);
                        iconImg.preserveAspect = true;
                        iconImg.color = Color.white;
                        iconImg.type = Image.Type.Simple;
                    }

                    var iconRt = icon as RectTransform;
                    if (iconRt != null)
                    {
                        var box = (primary ? ModeHubIcons.PrimaryIconBox : ModeHubIcons.SecondaryIconBox) * scale;
                        if (spec.IconWidth > 0f && Mathf.Approximately(spec.IconWidth, spec.IconHeight))
                            box = spec.IconWidth * scale;
                        iconRt.sizeDelta = new Vector2(box, box);
                    }
                }
            }

            var text = root.Find("Face/Content/Text");
            if (text != null)
            {
                var textRt = text as RectTransform;
                if (textRt != null)
                {
                    var badgeSize = (primary ? PrimaryIconBadgeSize : SecondaryIconBadgeSize) * scale;
                    var gap = 16f * scale;
                    textRt.offsetMin = new Vector2(badgeSize + gap, textRt.offsetMin.y);
                }
            }

            var title = root.Find("Face/Content/Text/Title");
            var titleTmp = title != null ? title.GetComponent<TextMeshProUGUI>() : null;
            if (titleTmp != null)
            {
                var titleSize = primary ? 20f : 18f;
                var titleLeading = primary ? 30f : 27f;
                var titleTracking = spec.TitleTracking > 0f
                    ? spec.TitleTracking
                    : (primary ? 0.1758f : 0.0176f);
                titleTmp.text = spec.Title ?? string.Empty;
                titleTmp.fontSize = titleSize * scale;
                titleTmp.characterSpacing = UiFactory.FigmaTracking(titleTracking, titleSize);
                ApplyLineHeight(titleTmp, titleSize, titleLeading);
                var titleRt = titleTmp.rectTransform;
                titleRt.sizeDelta = new Vector2(titleRt.sizeDelta.x, titleLeading * scale);
            }

            var desc = root.Find("Face/Content/Text/Desc");
            var descTmp = desc != null ? desc.GetComponent<TextMeshProUGUI>() : null;
            if (descTmp != null)
            {
                descTmp.text = spec.Description ?? string.Empty;
                descTmp.fontSize = 14f * scale;
                descTmp.characterSpacing = UiFactory.FigmaTracking(spec.DescTracking, 14f);
                descTmp.enableWordWrapping = true;
                descTmp.textWrappingMode = TextWrappingModes.Normal;
                descTmp.overflowMode = TextOverflowModes.Overflow;
                ApplyLineHeight(descTmp, 14f, 17.5f);
            }
        }

        private static Button BuildCardProcedural(Transform parent, ModeCardSpec spec, bool primary)
        {
            var height = primary ? PrimaryCardHeight : SecondaryCardHeight;
            var badgeSize = primary ? PrimaryIconBadgeSize : SecondaryIconBadgeSize;
            var faceColor = primary ? Accent : Color.white;
            var depthColor = primary ? AccentDepth : CardDepth;

            var go = CreateShadowedButton(
                parent,
                primary ? "BtnModePrimary" : "BtnModeSecondary",
                UiFactory.FigmaPx(height),
                CardRadius,
                faceColor,
                depthColor,
                withBorder: !primary,
                fixedWidth: -1f,
                designAtlasH: Mathf.RoundToInt(height));

            StretchWidth(go, UiFactory.FigmaPx(height));

            var face = go.transform.Find("Face");
            var row = CreateRow(face, 16f, 16f, 16f, 16f);

            var badgeBg = primary ? PrimaryIconBadge : spec.IconBadgeBg;
            BuildIconBadge(
                row.transform,
                spec.IconKey,
                badgeBg,
                UiFactory.FigmaPx(badgeSize),
                12f,
                UiFactory.FigmaPx(spec.IconWidth > 0 ? spec.IconWidth : 24f),
                UiFactory.FigmaPx(spec.IconHeight > 0 ? spec.IconHeight : 24f));

            var textCol = new GameObject("Text", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            textCol.layer = go.layer;
            textCol.transform.SetParent(row.transform, false);
            textCol.GetComponent<LayoutElement>().flexibleWidth = 1f;
            var textLayout = textCol.GetComponent<VerticalLayoutGroup>();
            textLayout.spacing = primary ? UiFactory.FigmaPx(4f) : 0f;
            textLayout.childAlignment = TextAnchor.MiddleLeft;
            textLayout.childControlWidth = true;
            textLayout.childControlHeight = true;
            textLayout.childForceExpandWidth = true;
            textLayout.childForceExpandHeight = false;

            var titleColor = primary ? Color.white : CardTitle;
            var descColor = primary ? PrimaryDesc : CardDesc;
            var titleSize = primary ? 20f : 18f;
            var titleLeading = primary ? 30f : 27f;
            var titleTracking = spec.TitleTracking > 0f
                ? spec.TitleTracking
                : (primary ? 0.1758f : 0.0176f);

            var title = UiFactory.CreateFigmaLabel(
                textCol.transform, "Title", spec.Title ?? string.Empty, titleSize, FontWeight.Bold, titleColor,
                TextAlignmentOptions.TopLeft, titleTracking);
            title.enableWordWrapping = false;
            title.overflowMode = TextOverflowModes.Ellipsis;
            ApplyLineHeight(title, titleSize, titleLeading);
            var titleLe = title.gameObject.AddComponent<LayoutElement>();
            titleLe.preferredHeight = UiFactory.FigmaPx(titleLeading);
            titleLe.minHeight = titleLe.preferredHeight;

            var desc = UiFactory.CreateFigmaLabel(
                textCol.transform, "Desc", spec.Description ?? string.Empty, 14f, FontWeight.Regular, descColor,
                TextAlignmentOptions.TopLeft, spec.DescTracking);
            desc.enableWordWrapping = true;
            desc.overflowMode = TextOverflowModes.Overflow;
            desc.textWrappingMode = TextWrappingModes.Normal;
            ApplyLineHeight(desc, 14f, 17.5f);
            var descLe = desc.gameObject.AddComponent<LayoutElement>();
            descLe.flexibleWidth = 1f;
            descLe.minHeight = UiFactory.FigmaPx(35f);

            var button = go.GetComponent<Button>();
            if (primary)
                ModeCardChrome.ApplyPrimary(button);
            else
                ModeCardChrome.ApplySecondary(button);
            if (spec.OnClick != null)
                button.onClick.AddListener(spec.OnClick);
            return button;
        }

        private static GameObject CreateShadowedButton(
            Transform parent,
            string name,
            float faceHeight,
            float radius,
            Color faceColor,
            Color depthColor,
            bool withBorder,
            float fixedWidth = -1f,
            int designAtlasH = 0)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);

            var le = go.GetComponent<LayoutElement>();
            // Layout height = face only; 4px hard shadow paints below without eating gap.
            le.preferredHeight = faceHeight;
            le.minHeight = faceHeight;
            le.flexibleWidth = 1f;
            if (fixedWidth > 0f)
            {
                le.preferredWidth = fixedWidth;
                le.minWidth = fixedWidth;
                le.flexibleWidth = 0f;
            }

            var rootImg = go.GetComponent<Image>();
            rootImg.sprite = UiFactory.SolidSprite;
            rootImg.color = Color.clear;
            rootImg.raycastTarget = true;

            var atlasH = designAtlasH > 0 ? designAtlasH : Mathf.RoundToInt(faceHeight);
            AddDepthLedge(go.transform, depthColor, radius, 335, atlasH);

            var radiusPx = UiFactory.FigmaPx(radius);
            if (withBorder)
            {
                var border = new GameObject("Border", typeof(RectTransform), typeof(Image));
                border.layer = go.layer;
                border.transform.SetParent(go.transform, false);
                UiFactory.Stretch(border.GetComponent<RectTransform>());
                var borderImg = border.GetComponent<Image>();
                borderImg.sprite = UiFactory.SolidSprite;
                borderImg.color = CardBorder;
                borderImg.raycastTarget = false;
                UiFactory.EnsureRoundedImage(border).Configure(radiusPx, 335, Mathf.Max(16, designAtlasH > 0 ? designAtlasH : Mathf.RoundToInt(radius * 4f)), false);
            }

            var face = new GameObject("Face", typeof(RectTransform), typeof(Image));
            face.layer = go.layer;
            face.transform.SetParent(go.transform, false);
            var faceRt = face.GetComponent<RectTransform>();
            faceRt.anchorMin = Vector2.zero;
            faceRt.anchorMax = Vector2.one;
            if (withBorder)
            {
                var inset = UiFactory.FigmaPx(BorderPx);
                faceRt.offsetMin = new Vector2(inset, inset);
                faceRt.offsetMax = new Vector2(-inset, -inset);
            }
            else
            {
                faceRt.offsetMin = Vector2.zero;
                faceRt.offsetMax = Vector2.zero;
            }

            var faceImg = face.GetComponent<Image>();
            faceImg.sprite = UiFactory.SolidSprite;
            faceImg.color = faceColor;
            faceImg.raycastTarget = false;
            var innerRadius = withBorder ? Mathf.Max(1f, radiusPx - UiFactory.FigmaPx(BorderPx)) : radiusPx;
            var faceAtlasH = designAtlasH > 0 ? designAtlasH : Mathf.RoundToInt(radius * 8f);
            UiFactory.EnsureRoundedImage(face).Configure(innerRadius, 335, Mathf.Max(16, faceAtlasH), false);

            var button = go.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            UiButtonPressMotion.Ensure(button);
            return go;
        }

        private static Transform CreateRow(Transform face, float padL, float padR, float padT, float padB)
        {
            var row = new GameObject("Row", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.layer = face.gameObject.layer;
            row.transform.SetParent(face, false);
            UiFactory.Stretch(row.GetComponent<RectTransform>());
            var h = row.GetComponent<HorizontalLayoutGroup>();
            h.padding = new RectOffset(
                Mathf.RoundToInt(UiFactory.FigmaPx(padL)),
                Mathf.RoundToInt(UiFactory.FigmaPx(padR)),
                Mathf.RoundToInt(UiFactory.FigmaPx(padT)),
                Mathf.RoundToInt(UiFactory.FigmaPx(padB)));
            h.spacing = UiFactory.FigmaPx(16f);
            h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = false;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = true;
            return row.transform;
        }

        private static void BuildIconBadge(
            Transform parent,
            string iconResource,
            Color bg,
            float badgeSize,
            float badgeRadius,
            float iconW,
            float iconH)
        {
            var badge = new GameObject("IconBadge", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            badge.layer = parent.gameObject.layer;
            badge.transform.SetParent(parent, false);
            var le = badge.GetComponent<LayoutElement>();
            le.preferredWidth = badgeSize;
            le.preferredHeight = badgeSize;
            le.minWidth = badgeSize;
            le.minHeight = badgeSize;
            var img = badge.GetComponent<Image>();
            img.sprite = UiFactory.SolidSprite;
            img.color = bg;
            img.raycastTarget = false;
            UiFactory.EnsureRoundedImage(badge).Configure(
                UiFactory.FigmaPx(badgeRadius),
                Mathf.Max(16, Mathf.RoundToInt(badgeSize)),
                Mathf.Max(16, Mathf.RoundToInt(badgeSize)),
                false);

            var icon = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            icon.layer = badge.layer;
            icon.transform.SetParent(badge.transform, false);
            var iconRt = icon.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0.5f, 0.5f);
            iconRt.anchorMax = new Vector2(0.5f, 0.5f);
            iconRt.pivot = new Vector2(0.5f, 0.5f);
            iconRt.sizeDelta = new Vector2(iconW, iconH);
            var iconImg = icon.GetComponent<Image>();
            iconImg.sprite = ModeHubIcons.Load(iconResource) ?? LoadIcon(iconResource);
            iconImg.preserveAspect = true;
            iconImg.type = Image.Type.Simple;
            iconImg.raycastTarget = false;
            iconImg.color = Color.white;
        }

        /// <summary>
        /// Hard drop-shadow like Figma / CommitButtonChrome: full-size rounded rect
        /// shifted down by DepthPx so only the bottom ledge peeks under Face.
        /// </summary>
        private static void AddDepthLedge(Transform parent, Color color, float radius, int atlasW, int atlasH)
        {
            var ledge = new GameObject("DepthLedge", typeof(RectTransform), typeof(Image));
            ledge.layer = parent.gameObject.layer;
            ledge.transform.SetParent(parent, false);
            ledge.transform.SetAsFirstSibling();
            ApplyDepthLedgeRect(ledge.GetComponent<RectTransform>(), UiFactory.FigmaPx(DepthPx));
            var img = ledge.GetComponent<Image>();
            img.sprite = UiFactory.SolidSprite;
            img.color = color;
            img.raycastTarget = false;
            UiFactory.EnsureRoundedImage(ledge).Configure(UiFactory.FigmaPx(radius), atlasW, Mathf.Max(16, atlasH), false);
        }

        public static void ApplyDepthLedgeRect(RectTransform rt, float depthPx)
        {
            if (rt == null)
                return;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = Vector2.zero;
            rt.offsetMin = new Vector2(0f, -depthPx);
            rt.offsetMax = Vector2.zero;
        }

        private static void SetLabelText(Transform root, string relativePath, string text)
        {
            if (root == null || string.IsNullOrEmpty(relativePath))
                return;

            var node = root.Find(relativePath);
            var label = node != null ? node.GetComponent<TextMeshProUGUI>() : null;
            if (label != null)
                label.text = text ?? string.Empty;
        }

        private static void ApplyLineHeight(TextMeshProUGUI label, float fontPx, float leadingPx)
        {
            if (label == null || fontPx < 0.01f)
                return;
            // TMP lineSpacing is % of font size added on top of face line metrics.
            // Approximate CSS line-height by boosting spacing toward target leading.
            var target = leadingPx / fontPx;
            label.lineSpacing = (target - 1.15f) * 100f;
        }

        private static void StretchLabel(TextMeshProUGUI label)
        {
            if (label == null)
                return;
            var rt = label.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void PaintBackdrop(Transform screen, Color color)
        {
            var backdrop = screen.Find("MenuBackdrop");
            if (backdrop == null)
                return;
            var image = backdrop.GetComponent<Image>();
            if (image != null)
                image.color = color;
        }

        private static readonly Dictionary<string, Sprite> IconCache = new Dictionary<string, Sprite>();

        private static Sprite LoadIcon(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath))
                return null;
            if (IconCache.TryGetValue(resourcePath, out var cached) && cached != null)
                return cached;

            Sprite sprite = null;
            var all = Resources.LoadAll<Sprite>(resourcePath);
            if (all != null && all.Length > 0)
                sprite = all[0];
            if (sprite == null)
                sprite = Resources.Load<Sprite>(resourcePath);
            if (sprite != null)
                IconCache[resourcePath] = sprite;
            return sprite;
        }

        private static Color Hex(int rgb)
        {
            return new Color(
                ((rgb >> 16) & 0xFF) / 255f,
                ((rgb >> 8) & 0xFF) / 255f,
                (rgb & 0xFF) / 255f,
                1f);
        }
    }
}
