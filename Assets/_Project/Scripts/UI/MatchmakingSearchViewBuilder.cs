using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Yahtzee.Localization;

namespace Yahtzee.UI
{
    /// <summary>
    /// Builds Figma Quick Search chrome (97:155 / 97:206) for runtime and prefab bake.
    /// </summary>
    public static class MatchmakingSearchViewBuilder
    {
        public static readonly Color PageBg = Hex(0xF5F3EF);
        public static readonly Color Title = Hex(0x2D2D2D);
        public static readonly Color Subtitle = Hex(0x9CA3AF);
        public static readonly Color Muted = Hex(0x6B7280);
        public static readonly Color Estimate = Hex(0x4B5563);
        public static readonly Color AccentBlue = Hex(0x3355F5);
        public static readonly Color AccentOutline = ModeHubFactory.Accent;
        public static readonly Color AccentDepth = Hex(0x2A44CC);
        public static readonly Color DotActive = Hex(0x22C55E);
        public static readonly Color DotIdle = Hex(0x9CA3AF);
        public static readonly Color TipBg = Hex(0xE9EEFF);
        public static readonly Color TipBorder = Hex(0xD9E3FF);
        public static readonly Color TipText = Hex(0x3D5BB9);
        public static readonly Color BadgeBorder = Hex(0xF3F4F6);
        public static readonly Color RingActive = new Color(51f / 255f, 85f / 255f, 245f / 255f, 0.15f);
        public static readonly Color RingIdle = new Color(227f / 255f, 230f / 255f, 238f / 255f, 0.35f);
        public static readonly Color IconMuted = Hex(0x9AA3B8);

        public const string PrefabPath = "Assets/Prefabs/UI/Screens/MatchmakingSearchView.prefab";
        public const string ResourcesPrefabPath = "UI/Matchmaking/MatchmakingSearchView";
        public const string BackPrefabPath = "Assets/Prefabs/UI/Controls/BtnMatchmakingBack.prefab";
        public const string ContinuePrefabPath = "Assets/Prefabs/UI/Controls/BtnMatchmakingContinue.prefab";

        public static MatchmakingSearchView Ensure(Transform screen)
        {
            if (screen == null)
                return null;

            PaintBackdrop(screen, PageBg);

            // Exactly one search root — duplicates stack timers and tip layout.
            MatchmakingSearchView keep = null;
            var all = screen.GetComponentsInChildren<MatchmakingSearchView>(true);
            for (var i = 0; i < all.Length; i++)
            {
                var candidate = all[i];
                if (candidate == null)
                    continue;
                if (keep == null && IsCurrentChrome(candidate.transform))
                {
                    keep = candidate;
                    continue;
                }

                UiFactory.DestroyUiObject(candidate.gameObject);
            }

            if (keep != null)
            {
                ApplySharedMenuHeader(keep.transform);
                return keep;
            }

            DestroyLegacy(screen);

            var baked = LoadBakedSearchView(screen);
            if (baked != null)
            {
                ApplySharedMenuHeader(baked.transform);
                return baked;
            }

            var built = Build(screen).GetComponent<MatchmakingSearchView>();
            ApplySharedMenuHeader(built.transform);
            return built;
        }

        private static void ApplySharedMenuHeader(Transform root)
        {
            if (root == null)
                return;

            var column = root.Find("Column");
            var columnLayout = column != null ? column.GetComponent<VerticalLayoutGroup>() : null;
            if (columnLayout != null)
            {
                columnLayout.padding = new RectOffset(
                    Px(ModeHubFactory.PagePadX),
                    Px(ModeHubFactory.PagePadX),
                    Px(ModeHubFactory.PagePadTop),
                    columnLayout.padding.bottom);
            }

            // Design: online-count badge sits top-right, titles stay centered under it.
            var queueRow = column != null ? column.Find("QueueRow") : null;
            if (queueRow != null)
                queueRow.SetAsFirstSibling();

            var titleBlock = column != null ? column.Find("TitleBlock") : null;
            if (titleBlock != null && queueRow != null)
                titleBlock.SetSiblingIndex(1);

            var labels = root.GetComponentsInChildren<TextMeshProUGUI>(true);
            TextMeshProUGUI titleLabel = null;
            TextMeshProUGUI subtitleLabel = null;
            for (var i = 0; i < labels.Length; i++)
            {
                if (labels[i] == null)
                    continue;
                if (labels[i].name == "Title" && titleLabel == null)
                    titleLabel = labels[i];
                else if (labels[i].name == "Subtitle" && subtitleLabel == null)
                    subtitleLabel = labels[i];
            }

            if (titleLabel != null)
            {
                ModeHubFactory.StyleMenuTitle(titleLabel, centered: true);
                var titleLe = titleLabel.GetComponent<LayoutElement>() ?? titleLabel.gameObject.AddComponent<LayoutElement>();
                titleLe.preferredHeight = PxF(ModeHubFactory.TitleLine);
                titleLe.minHeight = titleLe.preferredHeight;
            }

            if (subtitleLabel != null)
            {
                ModeHubFactory.StyleMenuSubtitle(subtitleLabel, centered: true);
                var subtitleLe = subtitleLabel.GetComponent<LayoutElement>() ?? subtitleLabel.gameObject.AddComponent<LayoutElement>();
                subtitleLe.preferredHeight = PxF(ModeHubFactory.SubtitleLine);
                subtitleLe.minHeight = subtitleLe.preferredHeight;
            }

            FitQueueBadge(column != null ? column.Find("QueueRow/QueueBadge") : null);

            if (titleBlock != null)
            {
                var blockLayout = titleBlock.GetComponent<VerticalLayoutGroup>();
                if (blockLayout != null)
                {
                    blockLayout.spacing = PxF(ModeHubFactory.HeaderGap);
                    blockLayout.padding = new RectOffset(0, 0, 0, 0);
                    blockLayout.childAlignment = TextAnchor.UpperCenter;
                }

                var blockLe = titleBlock.GetComponent<LayoutElement>();
                if (blockLe != null)
                {
                    blockLe.preferredHeight = PxF(ModeHubFactory.HeaderHeight);
                    blockLe.minHeight = blockLe.preferredHeight;
                }
            }
        }

        private static bool IsCurrentChrome(Transform root)
        {
            if (root == null)
                return false;

            var queue = root.Find("Column/QueueRow/QueueBadge");
            if (queue == null)
                return false;
            var queueFit = queue.GetComponent<ContentSizeFitter>();
            if (queueFit == null || queueFit.verticalFit != ContentSizeFitter.FitMode.Unconstrained)
                return false;
            // Tip lives in Footer above Back; old column-level TipCard is stale.
            var tip = root.Find("Column/Footer/TipCard");
            if (tip == null || tip.GetComponent<ContentSizeFitter>() != null)
                return false;
            // Figma 97:192 — rounded fill, 1px border, circular info badge.
            if (tip.Find("Border") == null || tip.Find("Fill") == null || tip.GetComponent<Outline>() != null)
                return false;
            var info = tip.Find("Margin/Info");
            var infoImg = info != null ? info.GetComponent<Image>() : null;
            if (infoImg == null || infoImg.type != Image.Type.Simple || info.GetComponent<UiRoundedImage>() != null)
                return false;

            // Radar sits between title and timer/body (not nested under Searching).
            var radar = root.Find("Column/Center/RadarSearching");
            if (radar == null || radar.GetComponent<MatchmakingRadarPulse>() == null)
                return false;
            var core = radar.Find("Core");
            if (core == null)
                return false;
            var coreImg = core.GetComponent<Image>();
            // Must be a true disc (Simple), not a sliced pill/rounded-rect; no drop shadow.
            if (coreImg == null || coreImg.type != Image.Type.Simple || core.GetComponent<UiRoundedImage>() != null)
                return false;
            if (core.GetComponent<Shadow>() != null)
                return false;
            var lupa = core.Find("Lupa");
            var lupaImg = lupa != null ? lupa.GetComponent<Image>() : null;
            if (lupaImg == null || lupaImg.sprite == null)
                return false;
            if (lupaImg.sprite.name.IndexOf("lupa", System.StringComparison.OrdinalIgnoreCase) < 0
                && lupaImg.sprite.name.IndexOf("icon_search", System.StringComparison.OrdinalIgnoreCase) < 0)
                return false;
            if (root.Find("Column/Center/SpacerTop") == null || root.Find("Column/Center/SpacerMid") == null)
                return false;

            var buttons = root.GetComponentsInChildren<Button>(true);
            for (var i = 0; i < buttons.Length; i++)
            {
                var n = buttons[i] != null ? buttons[i].gameObject.name : null;
                if (n == "BtnMatchmakingBack" || n == "BtnMatchmakingContinue")
                    return true;
            }

            return false;
        }

        private static MatchmakingSearchView LoadBakedSearchView(Transform screen)
        {
            var prefab = Resources.Load<GameObject>(ResourcesPrefabPath);
            if (prefab == null)
                return null;

            var instance = Object.Instantiate(prefab, screen, false);
            instance.name = "MatchmakingSearch";
            instance.layer = screen.gameObject.layer;
            var view = instance.GetComponent<MatchmakingSearchView>();
            if (view == null)
            {
                UiFactory.DestroyUiObject(instance);
                return null;
            }

            view.RefreshLocalizedCopy();
            view.SetState(MatchmakingSearchView.ViewState.Searching);
            return view;
        }

        public static GameObject Build(Transform parent)
        {
            var root = new GameObject("MatchmakingSearch", typeof(RectTransform), typeof(MatchmakingSearchView));
            root.layer = parent != null ? parent.gameObject.layer : 0;
            if (parent != null)
                root.transform.SetParent(parent, false);

            var rootRt = root.GetComponent<RectTransform>();
            UiFactory.Stretch(rootRt);

            var column = new GameObject("Column", typeof(RectTransform), typeof(VerticalLayoutGroup));
            column.layer = root.layer;
            column.transform.SetParent(root.transform, false);
            UiFactory.Stretch(column.GetComponent<RectTransform>());
            var col = column.GetComponent<VerticalLayoutGroup>();
            col.padding = new RectOffset(
                Px(ModeHubFactory.PagePadX),
                Px(ModeHubFactory.PagePadX),
                Px(ModeHubFactory.PagePadTop),
                Px(40));
            col.spacing = 0f;
            col.childAlignment = TextAnchor.UpperCenter;
            col.childControlWidth = true;
            col.childControlHeight = true;
            col.childForceExpandWidth = true;
            col.childForceExpandHeight = false;

            var (queueRow, queueDot, queueLabel) = BuildQueueBadge(column.transform);
            var (title, subtitle) = BuildTitleBlock(column.transform);

            // Flexible center: equal spacers pin the lupa circle between title and timer/body.
            var center = new GameObject("Center", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            center.layer = root.layer;
            center.transform.SetParent(column.transform, false);
            var centerLe = center.GetComponent<LayoutElement>();
            centerLe.flexibleHeight = 1f;
            centerLe.minHeight = Px(220);
            var centerLayout = center.GetComponent<VerticalLayoutGroup>();
            centerLayout.spacing = 0f;
            centerLayout.childAlignment = TextAnchor.UpperCenter;
            centerLayout.childControlWidth = true;
            centerLayout.childControlHeight = true;
            centerLayout.childForceExpandWidth = true;
            centerLayout.childForceExpandHeight = false;

            BuildFlexSpacer(center.transform, "SpacerTop");
            var radarSearching = BuildRadar(center.transform, "RadarSearching", active: true, coreSize: 80f, lupaSize: 42f, fieldSize: 192f);
            var radarEmpty = BuildRadar(center.transform, "RadarEmpty", active: false, coreSize: 53.333f, lupaSize: 28f, fieldSize: 128f);
            BuildFlexSpacer(center.transform, "SpacerMid");

            var searching = BuildSearchingBlock(center.transform, out var timer, out var estimate);
            var empty = BuildEmptyBlock(center.transform, out var emptyBody);

            // Tip sits in the footer stack directly above Back (Figma 97:191 → 97:253).
            var footer = new GameObject("Footer", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            footer.layer = root.layer;
            footer.transform.SetParent(column.transform, false);
            var footerLe = footer.GetComponent<LayoutElement>();
            footerLe.flexibleHeight = 0f;
            footerLe.flexibleWidth = 1f;
            var footerLayout = footer.GetComponent<VerticalLayoutGroup>();
            footerLayout.spacing = Px(24);
            footerLayout.padding = new RectOffset(0, 0, Px(16), 0);
            footerLayout.childAlignment = TextAnchor.UpperCenter;
            footerLayout.childControlWidth = true;
            footerLayout.childControlHeight = true;
            footerLayout.childForceExpandWidth = true;
            footerLayout.childForceExpandHeight = false;

            var tip = BuildTipCard(footer.transform, out var tipLabel);
            var continueBtn = BuildContinueButton(footer.transform);
            var backBtn = BuildBackButton(footer.transform);

            var view = root.GetComponent<MatchmakingSearchView>();
            view.Bind(
                queueRow,
                queueLabel,
                queueDot,
                title,
                subtitle,
                radarSearching,
                radarEmpty,
                searching,
                empty,
                timer,
                estimate,
                emptyBody,
                tip,
                tipLabel,
                continueBtn,
                backBtn);
            view.SetState(MatchmakingSearchView.ViewState.Searching);
            view.SetQueueCount(1);
            view.SetTimer("00:00");
            view.SetEstimate(GameText.Get("ui.matchmaking.eta_unknown"));
            return root;
        }

        private static Button BuildBackButton(Transform parent)
        {
            var fromPrefab = TryInstantiateControl(BackPrefabPath, parent, "BtnMatchmakingBack");
            if (fromPrefab != null)
            {
                StretchButton(fromPrefab, Px(64));
                ModeCardChrome.ApplyBackOutline(fromPrefab.GetComponent<Button>(), PageBg);
                return fromPrefab.GetComponent<Button>();
            }

            return BuildBackProcedural(parent);
        }

        private static Button BuildBackProcedural(Transform parent)
        {
            const float height = 64f;
            const float radius = 12f;
            const float border = 2f;
            var h = Px(height);
            var r = PxF(radius);
            var b = PxF(border);

            var go = new GameObject("BtnMatchmakingBack", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            StretchButton(go, h);

            var rootImg = go.GetComponent<Image>();
            rootImg.sprite = UiFactory.SolidSprite;
            rootImg.color = Color.clear;
            rootImg.raycastTarget = true;

            var borderGo = new GameObject("Border", typeof(RectTransform), typeof(Image));
            borderGo.layer = go.layer;
            borderGo.transform.SetParent(go.transform, false);
            UiFactory.Stretch(borderGo.GetComponent<RectTransform>());
            var borderImg = borderGo.GetComponent<Image>();
            borderImg.sprite = UiFactory.SolidSprite;
            borderImg.color = AccentOutline;
            borderImg.raycastTarget = false;
            // Atlas uses design units; radius uses canvas units (FigmaPx).
            UiFactory.EnsureRoundedImage(borderGo).Configure(r, 400, Mathf.Max(80, Mathf.RoundToInt(h)), false);

            var face = new GameObject("Face", typeof(RectTransform), typeof(Image));
            face.layer = go.layer;
            face.transform.SetParent(go.transform, false);
            var faceRt = face.GetComponent<RectTransform>();
            faceRt.anchorMin = Vector2.zero;
            faceRt.anchorMax = Vector2.one;
            faceRt.offsetMin = new Vector2(b, b);
            faceRt.offsetMax = new Vector2(-b, -b);
            var faceImg = face.GetComponent<Image>();
            faceImg.sprite = UiFactory.SolidSprite;
            faceImg.color = PageBg;
            faceImg.raycastTarget = false;
            UiFactory.EnsureRoundedImage(face).Configure(
                Mathf.Max(1f, r - b),
                400,
                Mathf.Max(80, Mathf.RoundToInt(h - b * 2f)),
                false);

            var caption = UiFactory.CreateFigmaLabel(
                face.transform,
                "Label",
                GameText.Get("ui.common.back"),
                17f,
                ModeHubFactory.ExtraBold,
                AccentOutline,
                TextAlignmentOptions.Center,
                0.0996f);
            StretchLabel(caption);

            var button = go.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            ModeCardChrome.ApplyBackOutline(button, PageBg);
            return button;
        }

        private static GameObject TryInstantiateControl(string assetPath, Transform parent, string name)
        {
#if UNITY_EDITOR
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null)
                return null;
            var go = Object.Instantiate(prefab, parent, false);
            go.name = name;
            go.layer = parent.gameObject.layer;
            return go;
#else
            return null;
#endif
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

        private static (GameObject row, Image dot, TextMeshProUGUI label) BuildQueueBadge(Transform parent)
        {
            // Figma pill: h≈30 (py-6 + 18lh), rounded-full. Section margin below = 32.
            const float badgeH = 30f;
            var row = new GameObject("QueueRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            row.layer = parent.gameObject.layer;
            row.transform.SetParent(parent, false);
            var rowLe = row.GetComponent<LayoutElement>();
            rowLe.preferredHeight = Px(badgeH + 32f);
            rowLe.minHeight = rowLe.preferredHeight;
            rowLe.flexibleWidth = 1f;
            var rowLayout = row.GetComponent<HorizontalLayoutGroup>();
            rowLayout.childAlignment = TextAnchor.UpperRight;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = false;
            rowLayout.childForceExpandHeight = false;
            rowLayout.padding = new RectOffset(0, 0, 0, Px(32));

            var badge = BuildPillBadge(row.transform, "QueueBadge", badgeH, 16, 6, 8);
            FitQueueBadge(badge.transform);

            var dotGo = new GameObject("Dot", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            dotGo.layer = badge.layer;
            dotGo.transform.SetParent(badge.transform, false);
            var dotLe = dotGo.GetComponent<LayoutElement>();
            dotLe.preferredWidth = Px(8);
            dotLe.preferredHeight = Px(8);
            dotLe.minWidth = dotLe.preferredWidth;
            dotLe.minHeight = dotLe.preferredHeight;
            var dotImg = dotGo.GetComponent<Image>();
            dotImg.sprite = UiFactory.SolidSprite;
            dotImg.color = DotActive;
            dotImg.raycastTarget = false;
            RoundPill(dotGo, 8f);

            var label = UiFactory.CreateFigmaLabel(
                badge.transform,
                "Label",
                GameText.Get("ui.matchmaking.queue_now_one"),
                12f,
                FontWeight.SemiBold,
                Muted,
                TextAlignmentOptions.MidlineLeft,
                0.0352f);
            label.enableWordWrapping = false;
            label.overflowMode = TextOverflowModes.Overflow;
            var labelLe = label.gameObject.AddComponent<LayoutElement>();
            labelLe.flexibleWidth = 0f;
            labelLe.preferredHeight = Px(18);
            labelLe.minHeight = labelLe.preferredHeight;

            return (row, dotImg, label);
        }

        public static void FitQueueBadge(Transform badge)
        {
            if (badge == null)
                return;

            var layout = badge.GetComponent<HorizontalLayoutGroup>();
            var width = layout != null ? layout.padding.left + layout.padding.right : 0f;
            var spacing = layout != null ? layout.spacing : 0f;
            var gaps = 0;
            for (var i = 0; i < badge.childCount; i++)
            {
                var child = badge.GetChild(i);
                if (child == null || !child.gameObject.activeSelf)
                    continue;

                if (gaps > 0)
                    width += spacing;
                gaps++;

                var label = child.GetComponent<TextMeshProUGUI>();
                if (label != null)
                {
                    width += label.preferredWidth;
                    continue;
                }

                var childLayout = child.GetComponent<LayoutElement>();
                if (childLayout != null && childLayout.preferredWidth > 0f)
                    width += childLayout.preferredWidth;
                else if (child is RectTransform childRect)
                    width += childRect.rect.width;
            }

            var element = badge.GetComponent<LayoutElement>() ?? badge.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = Mathf.Ceil(width);
            element.minWidth = element.preferredWidth;
            element.flexibleWidth = 0f;

            var height = element.preferredHeight > 0f ? element.preferredHeight : PxF(30f);
            var round = UiFactory.EnsureRoundedImage(badge.gameObject);
            round.SetStretchToRect(true);
            round.Configure(height * 0.5f, Mathf.Max(32, Mathf.CeilToInt(width)), Mathf.Max(16, Mathf.CeilToInt(height)), false);

            var image = badge.GetComponent<Image>();
            if (image != null)
            {
                image.preserveAspect = false;
                image.type = Image.Type.Sliced;
                // Match the rounded-sprite supersample so the capsule ends stay round.
                image.pixelsPerUnitMultiplier = 8f;
            }
        }

        private static void BuildFlexSpacer(Transform parent, string name)
        {
            var spacer = new GameObject(name, typeof(RectTransform), typeof(LayoutElement));
            spacer.layer = parent.gameObject.layer;
            spacer.transform.SetParent(parent, false);
            var le = spacer.GetComponent<LayoutElement>();
            le.flexibleHeight = 1f;
            le.flexibleWidth = 1f;
            le.minHeight = 0f;
            le.preferredHeight = 0f;
        }

        /// <summary>Figma rounded-full chip: fixed height, width hugs content.</summary>
        private static GameObject BuildPillBadge(
            Transform parent,
            string name,
            float designHeight,
            float padX,
            float padY,
            float gap)
        {
            var h = Px(designHeight);
            var badge = new GameObject(
                name,
                typeof(RectTransform),
                typeof(Image),
                typeof(HorizontalLayoutGroup),
                typeof(ContentSizeFitter),
                typeof(LayoutElement));
            badge.layer = parent.gameObject.layer;
            badge.transform.SetParent(parent, false);

            var badgeLe = badge.GetComponent<LayoutElement>();
            badgeLe.preferredHeight = h;
            badgeLe.minHeight = h;
            badgeLe.flexibleHeight = 0f;

            var badgeImg = badge.GetComponent<Image>();
            // PillSprite + fullPill radius = true capsule (Outline squares the silhouette).
            badgeImg.sprite = UiFactory.PillSprite;
            badgeImg.type = Image.Type.Sliced;
            badgeImg.color = new Color(1f, 1f, 1f, 0.92f);
            badgeImg.raycastTarget = false;
            RoundPill(badge, designHeight);

            var badgeLayout = badge.GetComponent<HorizontalLayoutGroup>();
            badgeLayout.padding = new RectOffset(Px(padX), Px(padX), Px(padY), Px(padY));
            badgeLayout.spacing = Px(gap);
            badgeLayout.childAlignment = TextAnchor.MiddleCenter;
            badgeLayout.childControlWidth = true;
            badgeLayout.childControlHeight = true;
            badgeLayout.childForceExpandWidth = false;
            badgeLayout.childForceExpandHeight = false;

            var fitter = badge.GetComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

            var shadow = badge.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.05f);
            shadow.effectDistance = new Vector2(0f, -3f);
            return badge;
        }

        private static void RoundPill(GameObject target, float designHeight)
        {
            // Capsule: radius == half height (fullPill), atlas tall enough not to clamp.
            var h = Mathf.Max(24, Px(designHeight));
            var atlasH = Mathf.Max(h, 64);
            var atlasW = Mathf.Max(atlasH * 6, 256);
            UiFactory.EnsureRoundedImage(target).Configure(atlasH * 0.5f, atlasW, atlasH, true);
        }

        private static (TextMeshProUGUI title, TextMeshProUGUI subtitle) BuildTitleBlock(Transform parent)
        {
            var block = new GameObject("TitleBlock", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            block.layer = parent.gameObject.layer;
            block.transform.SetParent(parent, false);
            var le = block.GetComponent<LayoutElement>();
            le.preferredHeight = PxF(ModeHubFactory.HeaderHeight);
            le.minHeight = le.preferredHeight;
            le.flexibleWidth = 1f;
            var layout = block.GetComponent<VerticalLayoutGroup>();
            layout.spacing = PxF(ModeHubFactory.HeaderGap);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var title = UiFactory.CreateFigmaLabel(
                block.transform,
                "Title",
                GameText.Get("ui.matchmaking.title_quick"),
                ModeHubFactory.TitleSize,
                ModeHubFactory.ExtraBold,
                Title,
                TextAlignmentOptions.Center);
            ModeHubFactory.StyleMenuTitle(title, centered: true);
            var titleLe = title.gameObject.AddComponent<LayoutElement>();
            titleLe.preferredHeight = PxF(ModeHubFactory.TitleLine);
            titleLe.minHeight = titleLe.preferredHeight;

            var subtitle = UiFactory.CreateFigmaLabel(
                block.transform,
                "Subtitle",
                GameText.Get("ui.matchmaking.subtitle_searching"),
                ModeHubFactory.SubtitleSize,
                FontWeight.Medium,
                Subtitle,
                TextAlignmentOptions.Center);
            ModeHubFactory.StyleMenuSubtitle(subtitle, centered: true);
            var subtitleLe = subtitle.gameObject.AddComponent<LayoutElement>();
            subtitleLe.preferredHeight = PxF(ModeHubFactory.SubtitleLine);
            subtitleLe.minHeight = subtitleLe.preferredHeight;

            return (title, subtitle);
        }

        private static GameObject BuildSearchingBlock(Transform parent, out TextMeshProUGUI timer, out TextMeshProUGUI estimate)
        {
            // Timer + ETA only — radar lives in Center between flex spacers.
            var root = new GameObject("Searching", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            root.layer = parent.gameObject.layer;
            root.transform.SetParent(parent, false);
            var le = root.GetComponent<LayoutElement>();
            le.flexibleWidth = 1f;
            le.flexibleHeight = 0f;
            var layout = root.GetComponent<VerticalLayoutGroup>();
            layout.spacing = Px(12);
            layout.padding = new RectOffset(0, 0, Px(8), 0);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            var timerBlock = new GameObject("TimerBlock", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            timerBlock.layer = root.layer;
            timerBlock.transform.SetParent(root.transform, false);
            var timerBlockLe = timerBlock.GetComponent<LayoutElement>();
            timerBlockLe.flexibleWidth = 1f;
            timerBlockLe.minWidth = Px(160);
            var timerLayout = timerBlock.GetComponent<VerticalLayoutGroup>();
            timerLayout.spacing = Px(3);
            timerLayout.childAlignment = TextAnchor.MiddleCenter;
            timerLayout.childControlWidth = true;
            timerLayout.childControlHeight = true;
            timerLayout.childForceExpandWidth = true;
            timerLayout.childForceExpandHeight = false;

            timer = UiFactory.CreateFigmaLabel(
                timerBlock.transform,
                "Timer",
                "00:00",
                40f,
                ModeHubFactory.ExtraBold,
                Title,
                TextAlignmentOptions.Center,
                0.1563f);
            ApplyLineHeight(timer, 40f, 40f);
            var timerLe = timer.gameObject.AddComponent<LayoutElement>();
            timerLe.preferredHeight = Px(40);

            var searchTime = UiFactory.CreateFigmaLabel(
                timerBlock.transform,
                "SearchTime",
                GameText.Get("ui.matchmaking.search_time"),
                14f,
                FontWeight.SemiBold,
                Subtitle,
                TextAlignmentOptions.Center,
                0.7f);
            searchTime.enableWordWrapping = false;
            ApplyLineHeight(searchTime, 14f, 21f);
            var searchTimeLe = searchTime.gameObject.AddComponent<LayoutElement>();
            searchTimeLe.preferredHeight = Px(21);

            // Figma ETA pill: py-8 + ~19.5 line ≈ 36h, rounded-full.
            var eta = BuildPillBadge(root.transform, "EtaBadge", 36f, 20, 8, 8);
            var etaImg = eta.GetComponent<Image>();
            etaImg.color = new Color(1f, 1f, 1f, 0.65f);
            // Sliced capsule fills the label width. Full-pill + preserveAspect shrinks the fill.
            var etaRound = eta.GetComponent<UiRoundedImage>();
            if (etaRound != null)
                etaRound.ForceFullPill = false;
            etaImg.type = Image.Type.Sliced;
            etaImg.preserveAspect = false;

            var clock = new GameObject("Clock", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            clock.layer = eta.layer;
            clock.transform.SetParent(eta.transform, false);
            var clockLe = clock.GetComponent<LayoutElement>();
            clockLe.preferredWidth = Px(14);
            clockLe.preferredHeight = Px(14);
            clockLe.minWidth = clockLe.preferredWidth;
            clockLe.minHeight = clockLe.preferredHeight;
            var clockImg = clock.GetComponent<Image>();
            clockImg.sprite = LoadSprite("UI/Game/Icons/time") ?? LoadSprite("UI/Matchmaking/icon_clock_blue") ?? UiFactory.SolidSprite;
            clockImg.preserveAspect = true;
            clockImg.color = Color.white;
            clockImg.raycastTarget = false;

            estimate = UiFactory.CreateFigmaLabel(
                eta.transform,
                "Estimate",
                GameText.Get("ui.matchmaking.eta_unknown"),
                13f,
                FontWeight.SemiBold,
                Estimate,
                TextAlignmentOptions.MidlineLeft,
                0.0127f);
            estimate.enableWordWrapping = false;
            estimate.overflowMode = TextOverflowModes.Overflow;
            var estimateLe = estimate.gameObject.AddComponent<LayoutElement>();
            estimateLe.preferredHeight = Px(20);
            estimateLe.minHeight = estimateLe.preferredHeight;

            return root;
        }

        private static GameObject BuildEmptyBlock(Transform parent, out TextMeshProUGUI emptyBody)
        {
            // Body copy only — radar lives in Center between flex spacers.
            var root = new GameObject("Empty", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            root.layer = parent.gameObject.layer;
            root.transform.SetParent(parent, false);
            var le = root.GetComponent<LayoutElement>();
            le.flexibleWidth = 1f;
            le.flexibleHeight = 0f;
            var layout = root.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 0f;
            layout.padding = new RectOffset(0, 0, Px(8), 0);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            emptyBody = UiFactory.CreateFigmaLabel(
                root.transform,
                "Body",
                GameText.Get("ui.matchmaking.patience_body"),
                16f,
                FontWeight.SemiBold,
                Title,
                TextAlignmentOptions.Center,
                0.0156f);
            emptyBody.enableWordWrapping = true;
            emptyBody.textWrappingMode = TextWrappingModes.Normal;
            emptyBody.overflowMode = TextOverflowModes.Overflow;
            ApplyLineHeight(emptyBody, 16f, 26f);
            var bodyLe = emptyBody.gameObject.AddComponent<LayoutElement>();
            bodyLe.flexibleWidth = 1f;
            bodyLe.minHeight = Px(78);

            root.SetActive(false);
            return root;
        }

        private static GameObject BuildRadar(Transform parent, string name, bool active, float coreSize, float lupaSize, float fieldSize)
        {
            var field = new GameObject(name, typeof(RectTransform), typeof(LayoutElement), typeof(MatchmakingRadarPulse));
            field.layer = parent.gameObject.layer;
            field.transform.SetParent(parent, false);
            var fieldLe = field.GetComponent<LayoutElement>();
            // Field must fit the outermost Figma ring (216 on a 192 design slot).
            var layoutSize = Mathf.Max(fieldSize, 216f);
            fieldLe.preferredWidth = Px(layoutSize);
            fieldLe.preferredHeight = Px(layoutSize);
            fieldLe.minWidth = fieldLe.preferredWidth;
            fieldLe.minHeight = fieldLe.preferredHeight;
            fieldLe.flexibleWidth = 0f;
            fieldLe.flexibleHeight = 0f;

            var fieldRt = field.GetComponent<RectTransform>();
            fieldRt.anchorMin = new Vector2(0.5f, 0.5f);
            fieldRt.anchorMax = new Vector2(0.5f, 0.5f);
            fieldRt.sizeDelta = new Vector2(Px(layoutSize), Px(layoutSize));

            // Figma 97:184–186 — three outline rings (no fill). Animated while searching.
            var ringColor = active
                ? new Color(AccentBlue.r, AccentBlue.g, AccentBlue.b, 0.35f)
                : RingIdle;
            var corePx = PxF(coreSize);
            var maxRingPx = PxF(216f);
            var ringRects = new RectTransform[3];
            var ringImages = new Image[3];
            for (var i = 0; i < 3; i++)
            {
                var ring = CreateRing(field.transform, "Ring" + i, ringColor);
                ringRects[i] = ring.GetComponent<RectTransform>();
                ringImages[i] = ring.GetComponent<Image>();
            }

            var core = new GameObject("Core", typeof(RectTransform), typeof(Image));
            core.layer = field.layer;
            core.transform.SetParent(field.transform, false);
            var coreRt = core.GetComponent<RectTransform>();
            coreRt.anchorMin = new Vector2(0.5f, 0.5f);
            coreRt.anchorMax = new Vector2(0.5f, 0.5f);
            coreRt.sizeDelta = new Vector2(corePx, corePx);
            var coreImg = core.GetComponent<Image>();
            coreImg.color = active ? AccentBlue : IconMuted;
            coreImg.raycastTarget = false;
            RoundCircle(core, coreSize);

            var lupa = new GameObject("Lupa", typeof(RectTransform), typeof(Image));
            lupa.layer = field.layer;
            lupa.transform.SetParent(core.transform, false);
            var lupaRt = lupa.GetComponent<RectTransform>();
            lupaRt.anchorMin = new Vector2(0.5f, 0.5f);
            lupaRt.anchorMax = new Vector2(0.5f, 0.5f);
            lupaRt.sizeDelta = new Vector2(PxF(lupaSize), PxF(lupaSize));
            var lupaImg = lupa.GetComponent<Image>();
            lupaImg.sprite = LoadSprite("UI/Game/Icons/lupa")
                ?? LoadSprite(active ? "UI/Matchmaking/icon_search_lupa" : "UI/Matchmaking/icon_search_lupa_muted")
                ?? UiFactory.SolidSprite;
            lupaImg.preserveAspect = true;
            lupaImg.color = Color.white;
            lupaImg.raycastTarget = false;

            var pulse = field.GetComponent<MatchmakingRadarPulse>();
            pulse.Bind(ringRects, ringImages, corePx, maxRingPx, ringColor, play: active);

            if (!active)
                field.SetActive(false);

            return field;
        }

        private static GameObject CreateRing(Transform parent, string name, Color color)
        {
            var ring = new GameObject(name, typeof(RectTransform), typeof(Image));
            ring.layer = parent.gameObject.layer;
            ring.transform.SetParent(parent, false);
            ring.transform.SetAsFirstSibling();
            var rt = ring.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(Px(120f), Px(120f));

            var img = ring.GetComponent<Image>();
            img.sprite = MatchmakingRadarPulse.SharedRingSprite;
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.color = color;
            img.raycastTarget = false;
            return ring;
        }

        /// <summary>
        /// True disc. Avoid UiRoundedImage/Sliced — a wide pill atlas or 9-slice full-pill
        /// reads as a rounded square on square rects. Simple + square circle sprite = real circle.
        /// </summary>
        private static GameObject CreateTipChrome(Transform parent, string name, Color color, float designRadius, float inset)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var le = go.GetComponent<LayoutElement>();
            le.ignoreLayout = true;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
            var img = go.GetComponent<Image>();
            img.sprite = UiFactory.SolidSprite;
            img.color = color;
            img.raycastTarget = false;
            RoundTipChrome(go, PxF(designRadius));
            return go;
        }

        /// <summary>
        /// Tip corners must render at the Figma radius. The shared sliced atlas is
        /// supersampled, and the current pixels-per-unit multiplier draws that radius short.
        /// </summary>
        private static void RoundTipChrome(GameObject target, float canvasRadius)
        {
            const float supersample = 8f;
            const float pixelsPerUnit = 100f;
            var configured = canvasRadius * pixelsPerUnit / (supersample * supersample);
            var atlasH = Mathf.Max(180, Mathf.CeilToInt(configured * 2f) + 8);
            UiFactory.EnsureRoundedImage(target).Configure(configured, 400, atlasH, false);
        }

        private static void RoundCircle(GameObject target, float designDiameter)
        {
            var existing = target.GetComponent<UiRoundedImage>();
            if (existing != null)
            {
                if (Application.isPlaying)
                    Object.Destroy(existing);
                else
                    Object.DestroyImmediate(existing);
            }

            var img = target.GetComponent<Image>();
            if (img == null)
                return;

            // 8× pixel density vs on-screen diameter for smooth edges.
            var onScreen = Mathf.Max(24, Px(designDiameter));
            var atlas = Mathf.Clamp(onScreen * 8, 128, 1024);
            var radius = atlas / 2;
            img.sprite = UiFactory.CreateRoundedSprite(atlas, atlas, radius);
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.pixelsPerUnitMultiplier = 1f;
        }

        private static GameObject BuildTipCard(Transform parent, out TextMeshProUGUI tipLabel)
        {
            var card = new GameObject(
                "TipCard",
                typeof(RectTransform),
                typeof(Image),
                typeof(HorizontalLayoutGroup),
                typeof(LayoutElement));
            card.layer = parent.gameObject.layer;
            card.transform.SetParent(parent, false);
            var cardLe = card.GetComponent<LayoutElement>();
            cardLe.flexibleWidth = 1f;
            cardLe.flexibleHeight = 0f;
            cardLe.minHeight = -1f;
            cardLe.preferredHeight = -1f;

            var cardImg = card.GetComponent<Image>();
            cardImg.sprite = UiFactory.SolidSprite;
            cardImg.color = Color.clear;
            cardImg.raycastTarget = false;

            // Figma 97:192 — 1px #d9e3ff stroke around a 24px rounded #e9eeff fill.
            // A sliced border rect keeps the stroke on the corner; Outline does not.
            var borderPx = Mathf.Max(1f, PxF(1f));
            var border = CreateTipChrome(card.transform, "Border", TipBorder, 24f, 0f);
            var fill = CreateTipChrome(card.transform, "Fill", TipBg, 23f, borderPx);
            border.transform.SetAsFirstSibling();
            fill.transform.SetSiblingIndex(1);

            var layout = card.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(
                Px(16),
                Mathf.RoundToInt(PxF(16f) + PxF(10.25f)),
                Px(16),
                Px(16));
            layout.spacing = Px(16);
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            // Figma margin pt-2 above the 24px badge.
            var margin = new GameObject(
                "Margin",
                typeof(RectTransform),
                typeof(VerticalLayoutGroup),
                typeof(LayoutElement));
            margin.layer = card.layer;
            margin.transform.SetParent(card.transform, false);
            var marginLayout = margin.GetComponent<VerticalLayoutGroup>();
            marginLayout.padding = new RectOffset(0, 0, Px(2), 0);
            marginLayout.spacing = 0f;
            marginLayout.childAlignment = TextAnchor.UpperCenter;
            marginLayout.childControlWidth = true;
            marginLayout.childControlHeight = true;
            marginLayout.childForceExpandWidth = false;
            marginLayout.childForceExpandHeight = false;
            var marginLe = margin.GetComponent<LayoutElement>();
            marginLe.preferredWidth = Px(24);
            marginLe.minWidth = marginLe.preferredWidth;
            marginLe.flexibleWidth = 0f;

            var info = new GameObject("Info", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            info.layer = card.layer;
            info.transform.SetParent(margin.transform, false);
            var infoLe = info.GetComponent<LayoutElement>();
            infoLe.preferredWidth = Px(24);
            infoLe.preferredHeight = Px(24);
            infoLe.minWidth = infoLe.preferredWidth;
            infoLe.minHeight = infoLe.preferredHeight;
            var infoImg = info.GetComponent<Image>();
            infoImg.color = AccentBlue;
            infoImg.raycastTarget = false;
            RoundCircle(info, 24f);

            var iIcon = new GameObject("I", typeof(RectTransform), typeof(Image));
            iIcon.layer = info.layer;
            iIcon.transform.SetParent(info.transform, false);
            var iRt = iIcon.GetComponent<RectTransform>();
            iRt.anchorMin = new Vector2(0.5f, 0.5f);
            iRt.anchorMax = new Vector2(0.5f, 0.5f);
            var iImg = iIcon.GetComponent<Image>();
            iImg.sprite = LoadSprite("UI/Matchmaking/icon_info_i")
                ?? LoadSprite("UI/Game/Icons/info")
                ?? UiFactory.SolidSprite;
            // The PNG is a 32px square; the white mark itself is 17px tall.
            // Scale the square so that mark matches the Figma 10px glyph.
            var glyphSide = PxF(10f);
            if (iImg.sprite != null && iImg.sprite.name.IndexOf("icon_info_i", System.StringComparison.OrdinalIgnoreCase) >= 0)
                glyphSide = PxF(10f) * 32f / 17f;
            iRt.sizeDelta = new Vector2(glyphSide, glyphSide);
            iImg.preserveAspect = true;
            iImg.color = Color.white;
            iImg.raycastTarget = false;

            tipLabel = UiFactory.CreateFigmaLabel(
                card.transform,
                "Tip",
                GameText.Get("ui.matchmaking.tip_fish"),
                14f,
                FontWeight.SemiBold,
                TipText,
                TextAlignmentOptions.TopLeft);
            tipLabel.enableWordWrapping = true;
            tipLabel.textWrappingMode = TextWrappingModes.Normal;
            tipLabel.overflowMode = TextOverflowModes.Overflow;
            ApplyLineHeight(tipLabel, 14f, 19.25f);
            var tipLe = tipLabel.gameObject.AddComponent<LayoutElement>();
            tipLe.flexibleWidth = 1f;
            tipLe.minHeight = -1f;
            tipLe.preferredHeight = -1f;

            // Seed a compact height; FitTipCardHeight refines after layout width is known.
            FitTipCardHeight(card, tipLabel);
            return card;
        }

        /// <summary>Height = padding + wrapped tip text. Call once the card has a real width.</summary>
        public static void FitTipCardHeight(GameObject tipCard, TextMeshProUGUI tipLabel)
        {
            if (tipCard == null || tipLabel == null)
                return;

            var cardLe = tipCard.GetComponent<LayoutElement>();
            var tipLe = tipLabel.GetComponent<LayoutElement>();
            var layout = tipCard.GetComponent<HorizontalLayoutGroup>();
            if (cardLe == null || tipLe == null || layout == null)
                return;

            cardLe.flexibleHeight = 0f;
            var padY = layout.padding.top + layout.padding.bottom;
            var padX = layout.padding.left + layout.padding.right;
            var gap = layout.spacing;
            var iconW = Px(24);
            var iconH = Px(26);

            var cardRt = tipCard.transform as RectTransform;
            var width = cardRt != null ? cardRt.rect.width : 0f;
            if (width < 200f)
            {
                // Fallback ~3 lines until LateUpdate measures against the real column width.
                var fallbackTextH = Px(19.25f * 3f);
                tipLe.preferredHeight = fallbackTextH;
                tipLe.minHeight = fallbackTextH;
                cardLe.preferredHeight = Mathf.Max(iconH, fallbackTextH) + padY;
                cardLe.minHeight = cardLe.preferredHeight;
                return;
            }

            var textWidth = Mathf.Max(80f, width - padX - iconW - gap);
            tipLabel.enableWordWrapping = true;
            tipLabel.textWrappingMode = TextWrappingModes.Normal;
            var textH = tipLabel.GetPreferredValues(tipLabel.text ?? string.Empty, textWidth, 0f).y;
            textH = Mathf.Max(Px(19.25f), textH);
            tipLe.preferredHeight = textH;
            tipLe.minHeight = textH;
            cardLe.preferredHeight = Mathf.Max(iconH, textH) + padY;
            cardLe.minHeight = cardLe.preferredHeight;

            if (cardRt != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(cardRt);
        }

        private static Button BuildContinueButton(Transform parent)
        {
            var fromPrefab = TryInstantiateControl(ContinuePrefabPath, parent, "BtnMatchmakingContinue");
            if (fromPrefab != null)
            {
                StretchButton(fromPrefab, Px(64));
                fromPrefab.SetActive(false);
                return fromPrefab.GetComponent<Button>();
            }

            var go = new GameObject("BtnMatchmakingContinue", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            StretchButton(go, Px(64));

            var rootImg = go.GetComponent<Image>();
            rootImg.sprite = UiFactory.SolidSprite;
            rootImg.color = Color.clear;
            rootImg.raycastTarget = true;

            var ledge = new GameObject("DepthLedge", typeof(RectTransform), typeof(Image));
            ledge.layer = go.layer;
            ledge.transform.SetParent(go.transform, false);
            var ledgeRt = ledge.GetComponent<RectTransform>();
            ledgeRt.anchorMin = Vector2.zero;
            ledgeRt.anchorMax = Vector2.one;
            ledgeRt.offsetMin = new Vector2(0f, -Px(4));
            ledgeRt.offsetMax = new Vector2(0f, -1f);
            var ledgeImg = ledge.GetComponent<Image>();
            ledgeImg.sprite = UiFactory.SolidSprite;
            ledgeImg.color = AccentDepth;
            ledgeImg.raycastTarget = false;
            RoundRect(ledge, 16f, 64f);

            var face = new GameObject("Face", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup));
            face.layer = go.layer;
            face.transform.SetParent(go.transform, false);
            UiFactory.Stretch(face.GetComponent<RectTransform>());
            var faceImg = face.GetComponent<Image>();
            faceImg.sprite = UiFactory.SolidSprite;
            faceImg.color = AccentBlue;
            faceImg.raycastTarget = false;
            RoundRect(face, 16f, 64f);

            var faceLayout = face.GetComponent<HorizontalLayoutGroup>();
            faceLayout.spacing = Px(12);
            faceLayout.childAlignment = TextAnchor.MiddleCenter;
            faceLayout.childControlWidth = true;
            faceLayout.childControlHeight = true;
            faceLayout.childForceExpandWidth = false;
            faceLayout.childForceExpandHeight = false;
            faceLayout.padding = new RectOffset(Px(16), Px(16), 0, 0);

            var icon = new GameObject("Retry", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            icon.layer = go.layer;
            icon.transform.SetParent(face.transform, false);
            var iconLe = icon.GetComponent<LayoutElement>();
            iconLe.preferredWidth = Px(18);
            iconLe.preferredHeight = Px(18);
            var iconImg = icon.GetComponent<Image>();
            iconImg.sprite = LoadSprite("UI/Matchmaking/icon_retry") ?? UiFactory.SolidSprite;
            iconImg.preserveAspect = true;
            iconImg.color = Color.white;
            iconImg.raycastTarget = false;

            var caption = UiFactory.CreateFigmaLabel(
                face.transform,
                "Label",
                GameText.Get("ui.matchmaking.continue_search"),
                18f,
                ModeHubFactory.ExtraBold,
                Color.white,
                TextAlignmentOptions.Center,
                0.45f);
            caption.enableWordWrapping = false;
            var captionLe = caption.gameObject.AddComponent<LayoutElement>();
            captionLe.preferredHeight = Px(27);

            var button = go.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            UiButtonPressMotion.Ensure(button);
            var feedback = button.GetComponent<UiButtonPressMotion>();
            if (feedback != null)
                feedback.BindRestFace(AccentBlue, 4f, 1.04f, 1.01f);

            go.SetActive(false);
            return button;
        }

        private static void RoundRect(GameObject target, float designRadius, float designHeight)
        {
            var radius = PxF(designRadius);
            var atlasH = Mathf.Max(Mathf.RoundToInt(designHeight * 2f), Mathf.RoundToInt(radius * 2f) + 8);
            UiFactory.EnsureRoundedImage(target).Configure(radius, 400, atlasH, false);
        }

        private static void StretchButton(GameObject go, float heightPx)
        {
            var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            le.preferredHeight = heightPx;
            le.minHeight = heightPx;
            le.flexibleWidth = 1f;

            var rt = go.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.sizeDelta = new Vector2(0f, heightPx);
            }
        }

        private static void DestroyLegacy(Transform screen)
        {
            string[] names =
            {
                "Title", "Timer", "Estimate", "QueueCount", "PatiencePopup",
                "MatchmakingSearch", "Cancel", "BtnContinueSearch"
            };
            for (var i = screen.childCount - 1; i >= 0; i--)
            {
                var child = screen.GetChild(i);
                if (child == null)
                    continue;
                var n = child.name;
                if (n == "MenuBackdrop" || n == "MenuVignette")
                    continue;

                var remove = false;
                for (var k = 0; k < names.Length; k++)
                {
                    if (n == names[k])
                    {
                        remove = true;
                        break;
                    }
                }

                // Old UiFactory.CreateButton used the caption as the GameObject name.
                if (!remove && child.GetComponent<Button>() != null)
                    remove = true;

                if (remove)
                    UiFactory.DestroyUiObject(child.gameObject);
            }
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

        private static Sprite LoadSprite(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath))
                return null;

            var all = Resources.LoadAll<Sprite>(resourcePath);
            if (all != null && all.Length > 0 && all[0] != null)
                return all[0];

            return Resources.Load<Sprite>(resourcePath);
        }

        private static void ApplyLineHeight(TextMeshProUGUI label, float fontPx, float leadingPx)
        {
            if (label == null || fontPx < 0.01f)
                return;
            var target = leadingPx / fontPx;
            label.lineSpacing = (target - 1.15f) * 100f;
        }

        private static int Px(float designPx)
        {
            return Mathf.RoundToInt(UiFactory.FigmaPx(designPx));
        }

        private static float PxF(float designPx)
        {
            return UiFactory.FigmaPx(designPx);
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
