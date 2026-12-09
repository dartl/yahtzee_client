#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Yahtzee.Core;
using Yahtzee.UI;

namespace Yahtzee.Editor
{
    /// <summary>
    /// Builds / refreshes Assets/Prefabs/UI library and the Resources catalog.
    /// Menu: Yahtzee → Prefabs → Rebuild UI Prefab Library
    /// </summary>
    public static class UiPrefabBuilder
    {
        private const string Root = "Assets/Prefabs/UI";
        private const string CatalogDir = "Assets/_Project/Resources/UI";
        private const string CatalogAsset = CatalogDir + "/UiPrefabCatalog.asset";

        [MenuItem("Yahtzee/Prefabs/Mode Hub/Build Primary Card Only")]
        public static void BuildPrimaryCardOnly()
        {
            EnsureFolders();
            var canvas = EnsureTempCanvas();
            try
            {
                var catalog = LoadOrCreateCatalog();
                catalog.btnModeCardPrimary = SaveControl(canvas.transform, "BtnModeCardPrimary", BuildModeCardPrimary);
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                UiPrefabCatalog.InvalidateCache();
                Debug.Log("[UiPrefabBuilder] BtnModeCardPrimary rebuilt");
                Selection.activeObject = catalog.btnModeCardPrimary;
            }
            finally
            {
                if (canvas != null)
                    Object.DestroyImmediate(canvas.gameObject);
            }
        }

        [MenuItem("Yahtzee/Prefabs/Mode Hub/Build Secondary Card Only")]
        public static void BuildSecondaryCardOnly()
        {
            EnsureFolders();
            var canvas = EnsureTempCanvas();
            try
            {
                var catalog = LoadOrCreateCatalog();
                catalog.btnModeCardSecondary = SaveControl(canvas.transform, "BtnModeCardSecondary", BuildModeCardSecondary);
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                UiPrefabCatalog.InvalidateCache();
                Debug.Log("[UiPrefabBuilder] BtnModeCardSecondary rebuilt");
                Selection.activeObject = catalog.btnModeCardSecondary;
            }
            finally
            {
                if (canvas != null)
                    Object.DestroyImmediate(canvas.gameObject);
            }
        }

        [MenuItem("Yahtzee/Prefabs/Mode Hub/Build Tutorial Back Nav")]
        public static void BuildTutorialBackNavOnly()
        {
            EnsureFolders();
            var canvas = EnsureTempCanvas();
            try
            {
                var catalog = LoadOrCreateCatalog();
                catalog.btnModeTutorial = SaveControl(canvas.transform, "BtnModeTutorial", BuildModeTutorial);
                catalog.btnModeBackOutline = SaveControl(canvas.transform, "BtnModeBackOutline", BuildModeBackOutline);
                catalog.btnModeNeutral = SaveControl(canvas.transform, "BtnModeNeutral", BuildModeNeutral);
                catalog.btnModeNavRow = SaveControl(canvas.transform, "BtnModeNavRow", BuildModeNavRow);
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                UiPrefabCatalog.InvalidateCache();
                Debug.Log("[UiPrefabBuilder] Tutorial/Back/Nav rebuilt");
                Selection.activeObject = catalog.btnModeTutorial;
            }
            finally
            {
                if (canvas != null)
                    Object.DestroyImmediate(canvas.gameObject);
            }
        }

        [MenuItem("Yahtzee/Prefabs/Mode Hub/Build Neutral Option Only")]
        public static void BuildNeutralOptionOnly()
        {
            EnsureFolders();
            var canvas = EnsureTempCanvas();
            try
            {
                var catalog = LoadOrCreateCatalog();
                catalog.btnModeNeutral = SaveControl(canvas.transform, "BtnModeNeutral", BuildModeNeutral);
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                UiPrefabCatalog.InvalidateCache();
                Debug.Log("[UiPrefabBuilder] BtnModeNeutral rebuilt");
                Selection.activeObject = catalog.btnModeNeutral;
            }
            finally
            {
                if (canvas != null)
                    Object.DestroyImmediate(canvas.gameObject);
            }
        }

        [MenuItem("Yahtzee/Prefabs/Rebuild UI Prefab Library")]
        public static void RebuildAll()
        {
            UIThemeConfig.ResolveFromResources();
            BoardSkinConfig.ResolveFromResources();
            EnsureFolders();

            var catalog = LoadOrCreateCatalog();
            var canvas = EnsureTempCanvas();

            try
            {
                catalog.btnSecondary = SaveControl(canvas.transform, "BtnSecondary", () =>
                {
                    var btn = UiFactory.CreateButton(canvas.transform, "Кнопка");
                    UiFactory.StyleGlass(btn);
                    PadButtonCaption(btn, 20f, 12f);
                    return btn.gameObject;
                });

                catalog.btnPrimary = SaveControl(canvas.transform, "BtnPrimary", () =>
                {
                    var btn = UiFactory.CreateButton(canvas.transform, "Продолжить");
                    UiFactory.StylePill(btn);
                    PadButtonCaption(btn, 20f, 12f);
                    return btn.gameObject;
                });

                catalog.btnCommit = SaveControl(canvas.transform, "BtnCommit", () =>
                {
                    var btn = UiFactory.CreateButton(canvas.transform, "Записать");
                    CommitButtonChrome.Apply(btn, "Записать");
                    return btn.gameObject;
                });

                catalog.btnDestructive = SaveControl(canvas.transform, "BtnDestructive", () =>
                {
                    var btn = UiFactory.CreateButton(canvas.transform, "Удалить");
                    UiFactory.StyleDestructive(btn);
                    PadButtonCaption(btn, 20f, 12f);
                    return btn.gameObject;
                });

                catalog.btnHome = SaveControl(canvas.transform, "BtnHome", BuildHomeButton);
                catalog.btnRoll = SaveControl(canvas.transform, "BtnRoll", BuildRollButton);

                catalog.btnMenuRow = SaveControl(canvas.transform, "BtnMenuRow", () =>
                {
                    var btn = UiFactory.CreateMenuRow(canvas.transform, "Офлайн");
                    UiFactory.AttachRowMenuIcon(btn, "people", true);
                    return btn.gameObject;
                });

                catalog.btnMenuTile = SaveControl(canvas.transform, "BtnMenuTile", () =>
                {
                    var btn = UiFactory.CreateMenuTile(canvas.transform, "Настройки");
                    UiFactory.AttachTileMenuIcon(btn, "settings", 13);
                    return btn.gameObject;
                });

                catalog.btnCoinsPlus = SaveControl(canvas.transform, "BtnCoinsPlus", () =>
                    UiFactory.BuildCoinsPlusButton(canvas.transform).gameObject);

                catalog.labelTmp = SaveControl(canvas.transform, "LabelTMP", () =>
                {
                    var label = UiFactory.CreateFigmaLabel(
                        canvas.transform,
                        "LabelTMP",
                        "Текст",
                        15f,
                        FontWeight.Medium,
                        UIThemeConfig.TextPrimary,
                        TextAlignmentOptions.Center);
                    return label.gameObject;
                });

                catalog.badgeScore = SaveControl(canvas.transform, "BadgeScore", BuildBadgeScore);

                catalog.btnModeCardPrimary = SaveControl(canvas.transform, "BtnModeCardPrimary", BuildModeCardPrimary);

                catalog.btnModeCardSecondary = SaveControl(canvas.transform, "BtnModeCardSecondary", BuildModeCardSecondary);

                catalog.btnModeNavRow = SaveControl(canvas.transform, "BtnModeNavRow", BuildModeNavRow);
                catalog.btnModeTutorial = SaveControl(canvas.transform, "BtnModeTutorial", BuildModeTutorial);
                catalog.btnModeBackOutline = SaveControl(canvas.transform, "BtnModeBackOutline", BuildModeBackOutline);
                catalog.btnModeNeutral = SaveControl(canvas.transform, "BtnModeNeutral", BuildModeNeutral);

                catalog.scoreCell = SaveControl(canvas.transform, "ScoreCell", BuildScoreCell);
                catalog.playerChip = SaveControl(canvas.transform, "PlayerChip", BuildPlayerChip);
                catalog.playerScoreStrip = SaveControl(canvas.transform, "PlayerScoreStrip", BuildPlayerScoreStrip);
                catalog.gameplayHeader = SaveControl(canvas.transform, "GameplayHeader", BuildGameplayHeader);
                catalog.gameplayFooter = SaveControl(canvas.transform, "GameplayFooter", BuildGameplayFooter);
                catalog.scorecard = SaveControl(canvas.transform, "Scorecard", BuildScorecard);
                catalog.overlayCard = SaveControl(canvas.transform, "OverlayCard", BuildOverlayCard);
                catalog.overlayConnection = SaveControl(canvas.transform, "OverlayConnection", BuildConnectionOverlay);

                catalog.diceTrayClassic = SaveWorldPrefab("DiceTray_Classic", BuildDiceTray);

                SaveScreenPrefabsFromScene(catalog);

                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                UiPrefabCatalog.InvalidateCache();

                Debug.Log("[UiPrefabBuilder] Prefab library rebuilt under " + Root + " | catalog=" + CatalogAsset);
            }
            finally
            {
                if (canvas != null)
                    Object.DestroyImmediate(canvas.gameObject);
            }
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets/Prefabs");
            EnsureFolder(Root);
            EnsureFolder(Root + "/Controls");
            EnsureFolder(Root + "/Gameplay");
            EnsureFolder(Root + "/Overlays");
            EnsureFolder(Root + "/Screens");
            EnsureFolder(Root + "/World");
            EnsureFolder("Assets/_Project/Resources");
            EnsureFolder(CatalogDir);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            var parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            var name = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }

        private static UiPrefabCatalog LoadOrCreateCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<UiPrefabCatalog>(CatalogAsset);
            if (catalog != null)
                return catalog;

            catalog = ScriptableObject.CreateInstance<UiPrefabCatalog>();
            AssetDatabase.CreateAsset(catalog, CatalogAsset);
            return catalog;
        }

        private static Canvas EnsureTempCanvas()
        {
            var go = new GameObject(
                "__UiPrefabBuilderCanvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            go.hideFlags = HideFlags.HideAndDontSave;
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(375f, 840f);
            return canvas;
        }

        /// <summary>
        /// Figma 75:102 «Быстрая игра» — 335×119, pad 16, badge 64, bolt 26.25×30.
        /// Authored in 375 design units (same as BtnPrimary). Runtime scales via canvas / LayoutElement.
        /// </summary>
        private static GameObject BuildModeCardPrimary()
        {
            const float w = 335f;
            const float h = 119f;
            const float pad = 16f;
            const float gap = 16f;
            const float badge = 64f;
            const float radius = 16f;

            var root = new GameObject(
                "BtnModeCardPrimary",
                typeof(RectTransform),
                typeof(Image),
                typeof(Button),
                typeof(LayoutElement));
            var rt = root.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(w, h);
            var le = root.GetComponent<LayoutElement>();
            le.preferredHeight = h;
            le.minHeight = h;
            le.flexibleWidth = 1f;
            le.preferredWidth = -1f;
            le.minWidth = -1f;

            var rootImg = root.GetComponent<Image>();
            rootImg.sprite = UiFactory.SolidSprite;
            rootImg.color = Color.clear;
            rootImg.raycastTarget = true;

            AddModeDepthLedge(root.transform, new Color(40f / 255f, 60f / 255f, 180f / 255f, 0.55f), radius, 335, 119);

            var face = new GameObject("Face", typeof(RectTransform), typeof(Image));
            face.transform.SetParent(root.transform, false);
            var fRt = face.GetComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.offsetMin = Vector2.zero;
            fRt.offsetMax = Vector2.zero;
            var fImg = face.GetComponent<Image>();
            fImg.sprite = UiFactory.SolidSprite;
            fImg.color = new Color(0x3B / 255f, 0x59 / 255f, 1f);
            fImg.raycastTarget = false;
            UiFactory.EnsureRoundedImage(face).Configure(radius, 335, 119, false);

            var content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(face.transform, false);
            var cRt = content.GetComponent<RectTransform>();
            cRt.anchorMin = Vector2.zero;
            cRt.anchorMax = Vector2.one;
            cRt.offsetMin = new Vector2(pad, pad);
            cRt.offsetMax = new Vector2(-pad, -pad);

            var badgeGo = new GameObject("IconBadge", typeof(RectTransform), typeof(Image));
            badgeGo.transform.SetParent(content.transform, false);
            var bRt = badgeGo.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0f, 0.5f);
            bRt.anchorMax = new Vector2(0f, 0.5f);
            bRt.pivot = new Vector2(0f, 0.5f);
            bRt.sizeDelta = new Vector2(badge, badge);
            bRt.anchoredPosition = Vector2.zero;
            var bImg = badgeGo.GetComponent<Image>();
            bImg.sprite = UiFactory.SolidSprite;
            bImg.color = new Color(1f, 1f, 1f, 0.2f);
            bImg.raycastTarget = false;
            UiFactory.EnsureRoundedImage(badgeGo).Configure(12f, 64, 64, false);

            var icon = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            icon.transform.SetParent(badgeGo.transform, false);
            var iRt = icon.GetComponent<RectTransform>();
            iRt.anchorMin = iRt.anchorMax = iRt.pivot = new Vector2(0.5f, 0.5f);
            iRt.sizeDelta = new Vector2(ModeHubIcons.PrimaryIconBox, ModeHubIcons.PrimaryIconBox);
            var iImg = icon.GetComponent<Image>();
            iImg.sprite = ModeHubIcons.Load(ModeHubIcons.QuickPlay);
            iImg.preserveAspect = true;
            iImg.type = Image.Type.Simple;
            iImg.raycastTarget = false;
            iImg.color = Color.white;

            var text = new GameObject("Text", typeof(RectTransform));
            text.transform.SetParent(content.transform, false);
            var tRt = text.GetComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero;
            tRt.anchorMax = Vector2.one;
            tRt.offsetMin = new Vector2(badge + gap, 0f);
            tRt.offsetMax = Vector2.zero;

            var title = UiFactory.CreateFigmaLabel(
                text.transform, "Title", "Быстрая игра", 20f, FontWeight.Bold, Color.white,
                TextAlignmentOptions.TopLeft, 0.1758f);
            // Prefab authoring canvas is 375 — bake design px, not FigmaPx(1080).
            title.fontSize = 20f;
            title.enableWordWrapping = false;
            title.overflowMode = TextOverflowModes.Ellipsis;
            title.lineSpacing = (30f / 20f - 1.15f) * 100f;
            var titleRt = title.rectTransform;
            titleRt.anchorMin = new Vector2(0f, 1f);
            titleRt.anchorMax = new Vector2(1f, 1f);
            titleRt.pivot = new Vector2(0f, 1f);
            titleRt.sizeDelta = new Vector2(0f, 30f);
            titleRt.anchoredPosition = Vector2.zero;

            var desc = UiFactory.CreateFigmaLabel(
                text.transform, "Desc",
                "Подберём соперника вашего уровня по всему миру и сразу запустим партию.",
                14f, FontWeight.Regular, new Color(1f, 1f, 1f, 0.85f),
                TextAlignmentOptions.TopLeft, 0.0137f);
            desc.fontSize = 14f;
            desc.enableWordWrapping = true;
            desc.textWrappingMode = TextWrappingModes.Normal;
            desc.overflowMode = TextOverflowModes.Overflow;
            desc.lineSpacing = (17.5f / 14f - 1.15f) * 100f;
            var descRt = desc.rectTransform;
            descRt.anchorMin = Vector2.zero;
            descRt.anchorMax = Vector2.one;
            descRt.offsetMin = Vector2.zero;
            descRt.offsetMax = new Vector2(-16f, -34f);

            var button = root.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            ModeCardChrome.ApplyPrimary(button);
            return root;
        }

        private static void AddModeDepthLedge(Transform parent, Color color, float radius, int atlasW, int atlasH)
        {
            var depth = new GameObject("DepthLedge", typeof(RectTransform), typeof(Image));
            depth.transform.SetParent(parent, false);
            depth.transform.SetAsFirstSibling();
            ModeHubFactory.ApplyDepthLedgeRect(depth.GetComponent<RectTransform>(), 4f);
            var dImg = depth.GetComponent<Image>();
            dImg.sprite = UiFactory.SolidSprite;
            dImg.color = color;
            dImg.raycastTarget = false;
            UiFactory.EnsureRoundedImage(depth).Configure(radius, atlasW, atlasH, false);
        }

        /// <summary>
        /// Figma 75:118 «Рейтинговый матч» — 335×114, 1px border, badge 56, icon 27×24.
        /// Authored in 375 design units (same as Primary).
        /// </summary>
        private static GameObject BuildModeCardSecondary()
        {
            const float w = 335f;
            const float h = 114f;
            const float pad = 16f;
            const float gap = 16f;
            const float badge = 56f;
            const float radius = 16f;
            const float border = 1f;

            var root = new GameObject(
                "BtnModeCardSecondary",
                typeof(RectTransform),
                typeof(Image),
                typeof(Button),
                typeof(LayoutElement));
            var rt = root.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(w, h);
            var le = root.GetComponent<LayoutElement>();
            le.preferredHeight = h;
            le.minHeight = h;
            le.flexibleWidth = 1f;
            le.preferredWidth = -1f;
            le.minWidth = -1f;

            var rootImg = root.GetComponent<Image>();
            rootImg.sprite = UiFactory.SolidSprite;
            rootImg.color = Color.clear;
            rootImg.raycastTarget = true;

            AddModeDepthLedge(root.transform, new Color(215f / 255f, 210f / 255f, 190f / 255f, 0.55f), radius, 335, 114);

            var borderGo = new GameObject("Border", typeof(RectTransform), typeof(Image));
            borderGo.transform.SetParent(root.transform, false);
            var borderRt = borderGo.GetComponent<RectTransform>();
            borderRt.anchorMin = Vector2.zero;
            borderRt.anchorMax = Vector2.one;
            borderRt.offsetMin = Vector2.zero;
            borderRt.offsetMax = Vector2.zero;
            var borderImg = borderGo.GetComponent<Image>();
            borderImg.sprite = UiFactory.SolidSprite;
            borderImg.color = ModeHubFactory.CardBorder;
            borderImg.raycastTarget = false;
            UiFactory.EnsureRoundedImage(borderGo).Configure(radius, 335, 114, false);

            var face = new GameObject("Face", typeof(RectTransform), typeof(Image));
            face.transform.SetParent(root.transform, false);
            var fRt = face.GetComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.offsetMin = new Vector2(border, border);
            fRt.offsetMax = new Vector2(-border, -border);
            var fImg = face.GetComponent<Image>();
            fImg.sprite = UiFactory.SolidSprite;
            fImg.color = Color.white;
            fImg.raycastTarget = false;
            UiFactory.EnsureRoundedImage(face).Configure(radius - border, 333, 112, false);

            var content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(face.transform, false);
            var cRt = content.GetComponent<RectTransform>();
            cRt.anchorMin = Vector2.zero;
            cRt.anchorMax = Vector2.one;
            cRt.offsetMin = new Vector2(pad - border, pad - border);
            cRt.offsetMax = new Vector2(-(pad - border), -(pad - border));

            var badgeGo = new GameObject("IconBadge", typeof(RectTransform), typeof(Image));
            badgeGo.transform.SetParent(content.transform, false);
            var bRt = badgeGo.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0f, 0.5f);
            bRt.anchorMax = new Vector2(0f, 0.5f);
            bRt.pivot = new Vector2(0f, 0.5f);
            bRt.sizeDelta = new Vector2(badge, badge);
            bRt.anchoredPosition = Vector2.zero;
            var bImg = badgeGo.GetComponent<Image>();
            bImg.sprite = UiFactory.SolidSprite;
            bImg.color = ModeHubFactory.IconBlue;
            bImg.raycastTarget = false;
            UiFactory.EnsureRoundedImage(badgeGo).Configure(12f, 56, 56, false);

            var icon = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            icon.transform.SetParent(badgeGo.transform, false);
            var iRt = icon.GetComponent<RectTransform>();
            iRt.anchorMin = iRt.anchorMax = iRt.pivot = new Vector2(0.5f, 0.5f);
            iRt.sizeDelta = new Vector2(ModeHubIcons.SecondaryIconBox, ModeHubIcons.SecondaryIconBox);
            var iImg = icon.GetComponent<Image>();
            iImg.sprite = ModeHubIcons.Load(ModeHubIcons.Ranked);
            iImg.preserveAspect = true;
            iImg.type = Image.Type.Simple;
            iImg.raycastTarget = false;
            iImg.color = Color.white;

            var text = new GameObject("Text", typeof(RectTransform));
            text.transform.SetParent(content.transform, false);
            var tRt = text.GetComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero;
            tRt.anchorMax = Vector2.one;
            tRt.offsetMin = new Vector2(badge + gap, 0f);
            tRt.offsetMax = Vector2.zero;

            var title = UiFactory.CreateFigmaLabel(
                text.transform, "Title", "Рейтинговый матч", 18f, FontWeight.Bold, ModeHubFactory.CardTitle,
                TextAlignmentOptions.TopLeft, 0.0176f);
            title.fontSize = 18f;
            title.enableWordWrapping = false;
            title.overflowMode = TextOverflowModes.Ellipsis;
            title.lineSpacing = (27f / 18f - 1.15f) * 100f;
            var titleRt = title.rectTransform;
            titleRt.anchorMin = new Vector2(0f, 1f);
            titleRt.anchorMax = new Vector2(1f, 1f);
            titleRt.pivot = new Vector2(0f, 1f);
            titleRt.sizeDelta = new Vector2(0f, 27f);
            titleRt.anchoredPosition = Vector2.zero;

            var desc = UiFactory.CreateFigmaLabel(
                text.transform, "Desc",
                "Сражайтесь за очки рейтинга и поднимайтесь в глобальной таблице лучших игроков сезона.",
                14f, FontWeight.Regular, ModeHubFactory.CardDesc,
                TextAlignmentOptions.TopLeft, 0.0273f);
            desc.fontSize = 14f;
            desc.enableWordWrapping = true;
            desc.textWrappingMode = TextWrappingModes.Normal;
            desc.overflowMode = TextOverflowModes.Overflow;
            desc.lineSpacing = (17.5f / 14f - 1.15f) * 100f;
            var descRt = desc.rectTransform;
            descRt.anchorMin = Vector2.zero;
            descRt.anchorMax = Vector2.one;
            descRt.offsetMin = Vector2.zero;
            descRt.offsetMax = new Vector2(-12f, -27f);

            var button = root.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            ModeCardChrome.ApplySecondary(button);
            return root;
        }

        /// <summary>Figma 75:337 «Обучение» — fixed 79×70 chip (does not stretch).</summary>
        private static GameObject BuildModeTutorial()
        {
            const float w = 79f;
            const float h = 70f;
            const float radius = 16f;

            var root = new GameObject(
                "BtnModeTutorial",
                typeof(RectTransform),
                typeof(Image),
                typeof(Button),
                typeof(LayoutElement));
            var rt = root.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(w, h);
            var le = root.GetComponent<LayoutElement>();
            le.preferredWidth = w;
            le.preferredHeight = h;
            le.minWidth = w;
            le.minHeight = h;
            le.flexibleWidth = 0f;
            le.ignoreLayout = true;

            var rootImg = root.GetComponent<Image>();
            rootImg.sprite = UiFactory.SolidSprite;
            rootImg.color = Color.clear;
            rootImg.raycastTarget = true;

            AddModeDepthLedge(root.transform, new Color(215f / 255f, 210f / 255f, 190f / 255f, 0.55f), radius, 79, 70);

            var borderGo = new GameObject("Border", typeof(RectTransform), typeof(Image));
            borderGo.transform.SetParent(root.transform, false);
            var borderRt = borderGo.GetComponent<RectTransform>();
            borderRt.anchorMin = Vector2.zero;
            borderRt.anchorMax = Vector2.one;
            borderRt.offsetMin = Vector2.zero;
            borderRt.offsetMax = Vector2.zero;
            var borderImg = borderGo.GetComponent<Image>();
            borderImg.sprite = UiFactory.SolidSprite;
            borderImg.color = ModeHubFactory.CardBorder;
            borderImg.raycastTarget = false;
            UiFactory.EnsureRoundedImage(borderGo).Configure(radius, 79, 70, false);

            var face = new GameObject("Face", typeof(RectTransform), typeof(Image));
            face.transform.SetParent(root.transform, false);
            var fRt = face.GetComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.offsetMin = new Vector2(1f, 1f);
            fRt.offsetMax = new Vector2(-1f, -1f);
            var fImg = face.GetComponent<Image>();
            fImg.sprite = UiFactory.SolidSprite;
            fImg.color = Color.white;
            fImg.raycastTarget = false;
            UiFactory.EnsureRoundedImage(face).Configure(radius - 1f, 77, 68, false);

            var icon = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            icon.transform.SetParent(face.transform, false);
            var iRt = icon.GetComponent<RectTransform>();
            iRt.anchorMin = iRt.anchorMax = new Vector2(0.5f, 1f);
            iRt.pivot = new Vector2(0.5f, 1f);
            iRt.anchoredPosition = new Vector2(0f, -8f);
            iRt.sizeDelta = new Vector2(ModeHubIcons.TutorialIconBox, ModeHubIcons.TutorialIconBox);
            var iImg = icon.GetComponent<Image>();
            iImg.sprite = ModeHubIcons.Load(ModeHubIcons.Tutorial);
            iImg.preserveAspect = true;
            iImg.type = Image.Type.Simple;
            iImg.raycastTarget = false;
            iImg.color = Color.white;

            var label = UiFactory.CreateFigmaLabel(
                face.transform, "Label", "Обучение", 12f, FontWeight.SemiBold, ModeHubFactory.Accent,
                TextAlignmentOptions.Center);
            label.fontSize = 12f;
            label.enableWordWrapping = false;
            var lRt = label.rectTransform;
            lRt.anchorMin = new Vector2(0f, 0f);
            lRt.anchorMax = new Vector2(1f, 0f);
            lRt.pivot = new Vector2(0.5f, 0f);
            lRt.anchoredPosition = new Vector2(0f, 8f);
            lRt.sizeDelta = new Vector2(-8f, 16f);

            var button = root.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            ModeCardChrome.ApplyWhiteSurface(button);
            return root;
        }

        /// <summary>Figma 75:162 «Назад» — 335×52, 2px accent outline, stretches width.</summary>
        private static GameObject BuildModeBackOutline()
        {
            const float w = 335f;
            const float h = 52f;
            const float radius = 12f;
            const float border = 2f;

            var root = new GameObject(
                "BtnModeBackOutline",
                typeof(RectTransform),
                typeof(Image),
                typeof(Button),
                typeof(LayoutElement));
            var rt = root.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(w, h);
            var le = root.GetComponent<LayoutElement>();
            le.preferredHeight = h;
            le.minHeight = h;
            le.preferredWidth = -1f;
            le.minWidth = -1f;
            le.flexibleWidth = 1f;

            var rootImg = root.GetComponent<Image>();
            rootImg.sprite = UiFactory.SolidSprite;
            rootImg.color = Color.clear;
            rootImg.raycastTarget = true;

            var borderGo = new GameObject("Border", typeof(RectTransform), typeof(Image));
            borderGo.transform.SetParent(root.transform, false);
            var borderRt = borderGo.GetComponent<RectTransform>();
            borderRt.anchorMin = Vector2.zero;
            borderRt.anchorMax = Vector2.one;
            borderRt.offsetMin = Vector2.zero;
            borderRt.offsetMax = Vector2.zero;
            var borderImg = borderGo.GetComponent<Image>();
            borderImg.sprite = UiFactory.SolidSprite;
            borderImg.color = ModeHubFactory.Accent;
            borderImg.raycastTarget = false;
            UiFactory.EnsureRoundedImage(borderGo).Configure(radius, 335, 52, false);

            var face = new GameObject("Face", typeof(RectTransform), typeof(Image));
            face.transform.SetParent(root.transform, false);
            var fRt = face.GetComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.offsetMin = new Vector2(border, border);
            fRt.offsetMax = new Vector2(-border, -border);
            var fImg = face.GetComponent<Image>();
            fImg.sprite = UiFactory.SolidSprite;
            // Figma outline has no white fill — match Online page cream so it reads transparent.
            fImg.color = ModeHubFactory.PageBgOnline;
            fImg.raycastTarget = false;
            UiFactory.EnsureRoundedImage(face).Configure(radius - border, 331, 48, false);

            var label = UiFactory.CreateFigmaLabel(
                face.transform, "Label", "Назад", 17f, ModeHubFactory.ExtraBold, ModeHubFactory.Accent,
                TextAlignmentOptions.Center, 0.0996f);
            label.fontSize = 17f;
            label.enableWordWrapping = false;
            var lRt = label.rectTransform;
            lRt.anchorMin = Vector2.zero;
            lRt.anchorMax = Vector2.one;
            lRt.offsetMin = Vector2.zero;
            lRt.offsetMax = Vector2.zero;

            var button = root.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            ModeCardChrome.ApplyBackOutline(button);
            return root;
        }

        /// <summary>Figma 82:371 neutral option — 335×80, cream face, 5px ledge, stretches width.</summary>
        private static GameObject BuildModeNeutral()
        {
            const float w = 335f;
            const float h = 80f;
            const float radius = 22f;
            const float border = 1f;

            var root = new GameObject(
                "BtnModeNeutral",
                typeof(RectTransform),
                typeof(Image),
                typeof(Button),
                typeof(LayoutElement));
            var rt = root.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(w, h);
            var le = root.GetComponent<LayoutElement>();
            le.preferredHeight = h;
            le.minHeight = h;
            le.preferredWidth = -1f;
            le.minWidth = -1f;
            le.flexibleWidth = 1f;

            var rootImg = root.GetComponent<Image>();
            rootImg.sprite = UiFactory.SolidSprite;
            rootImg.color = Color.clear;
            rootImg.raycastTarget = true;

            var depth = new GameObject("DepthLedge", typeof(RectTransform), typeof(Image));
            depth.transform.SetParent(root.transform, false);
            depth.transform.SetAsFirstSibling();
            ModeHubFactory.ApplyDepthLedgeRect(depth.GetComponent<RectTransform>(), ModeHubFactory.NeutralDepthPx);
            var dImg = depth.GetComponent<Image>();
            dImg.sprite = UiFactory.SolidSprite;
            dImg.color = ModeHubFactory.NeutralDepth;
            dImg.raycastTarget = false;
            UiFactory.EnsureRoundedImage(depth).Configure(radius, 335, 80, false);

            var borderGo = new GameObject("Border", typeof(RectTransform), typeof(Image));
            borderGo.transform.SetParent(root.transform, false);
            var borderRt = borderGo.GetComponent<RectTransform>();
            borderRt.anchorMin = Vector2.zero;
            borderRt.anchorMax = Vector2.one;
            borderRt.offsetMin = Vector2.zero;
            borderRt.offsetMax = Vector2.zero;
            var borderImg = borderGo.GetComponent<Image>();
            borderImg.sprite = UiFactory.SolidSprite;
            borderImg.color = ModeHubFactory.CardBorder;
            borderImg.raycastTarget = false;
            UiFactory.EnsureRoundedImage(borderGo).Configure(radius, 335, 80, false);

            var face = new GameObject("Face", typeof(RectTransform), typeof(Image));
            face.transform.SetParent(root.transform, false);
            var fRt = face.GetComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.offsetMin = new Vector2(border, border);
            fRt.offsetMax = new Vector2(-border, -border);
            var fImg = face.GetComponent<Image>();
            fImg.sprite = UiFactory.SolidSprite;
            fImg.color = ModeHubFactory.NeutralFace;
            fImg.raycastTarget = false;
            UiFactory.EnsureRoundedImage(face).Configure(radius - border, 333, 78, false);

            var label = UiFactory.CreateFigmaLabel(
                face.transform, "Label", "2 игрока", 20f, FontWeight.SemiBold, ModeHubFactory.NeutralLabel,
                TextAlignmentOptions.Center, 0.0781f);
            label.fontSize = 20f;
            label.enableWordWrapping = false;
            label.lineSpacing = (30f / 20f - 1.15f) * 100f;
            var lRt = label.rectTransform;
            lRt.anchorMin = Vector2.zero;
            lRt.anchorMax = Vector2.one;
            lRt.offsetMin = Vector2.zero;
            lRt.offsetMax = Vector2.zero;

            var button = root.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            ModeCardChrome.ApplyNeutral(button);
            return root;
        }

        /// <summary>Figma 75:150 «Лидеры» — 335×64 nav row, stretches width.</summary>
        private static GameObject BuildModeNavRow()
        {
            const float w = 335f;
            const float h = 64f;
            const float pad = 16f;
            const float radius = 16f;
            const float badge = 40f;

            var root = new GameObject(
                "BtnModeNavRow",
                typeof(RectTransform),
                typeof(Image),
                typeof(Button),
                typeof(LayoutElement));
            var rt = root.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(w, h);
            var le = root.GetComponent<LayoutElement>();
            le.preferredHeight = h;
            le.minHeight = h;
            le.preferredWidth = -1f;
            le.minWidth = -1f;
            le.flexibleWidth = 1f;

            var rootImg = root.GetComponent<Image>();
            rootImg.sprite = UiFactory.SolidSprite;
            rootImg.color = Color.clear;
            rootImg.raycastTarget = true;

            AddModeDepthLedge(root.transform, new Color(215f / 255f, 210f / 255f, 190f / 255f, 0.55f), radius, 335, 64);

            var borderGo = new GameObject("Border", typeof(RectTransform), typeof(Image));
            borderGo.transform.SetParent(root.transform, false);
            var borderRt = borderGo.GetComponent<RectTransform>();
            borderRt.anchorMin = Vector2.zero;
            borderRt.anchorMax = Vector2.one;
            borderRt.offsetMin = Vector2.zero;
            borderRt.offsetMax = Vector2.zero;
            var borderImg = borderGo.GetComponent<Image>();
            borderImg.sprite = UiFactory.SolidSprite;
            borderImg.color = ModeHubFactory.CardBorder;
            borderImg.raycastTarget = false;
            UiFactory.EnsureRoundedImage(borderGo).Configure(radius, 335, 64, false);

            var face = new GameObject("Face", typeof(RectTransform), typeof(Image));
            face.transform.SetParent(root.transform, false);
            var fRt = face.GetComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.offsetMin = new Vector2(1f, 1f);
            fRt.offsetMax = new Vector2(-1f, -1f);
            var fImg = face.GetComponent<Image>();
            fImg.sprite = UiFactory.SolidSprite;
            fImg.color = Color.white;
            fImg.raycastTarget = false;
            UiFactory.EnsureRoundedImage(face).Configure(radius - 1f, 333, 62, false);

            var content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(face.transform, false);
            var cRt = content.GetComponent<RectTransform>();
            cRt.anchorMin = Vector2.zero;
            cRt.anchorMax = Vector2.one;
            cRt.offsetMin = new Vector2(pad - 1f, pad - 1f);
            cRt.offsetMax = new Vector2(-(pad - 1f), -(pad - 1f));

            var badgeGo = new GameObject("IconBadge", typeof(RectTransform), typeof(Image));
            badgeGo.transform.SetParent(content.transform, false);
            var bRt = badgeGo.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0f, 0.5f);
            bRt.anchorMax = new Vector2(0f, 0.5f);
            bRt.pivot = new Vector2(0f, 0.5f);
            bRt.sizeDelta = new Vector2(badge, badge);
            var bImg = badgeGo.GetComponent<Image>();
            bImg.sprite = UiFactory.SolidSprite;
            bImg.color = ModeHubFactory.IconYellow;
            bImg.raycastTarget = false;
            UiFactory.EnsureRoundedImage(badgeGo).Configure(8f, 40, 40, false);

            var icon = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            icon.transform.SetParent(badgeGo.transform, false);
            var iRt = icon.GetComponent<RectTransform>();
            iRt.anchorMin = iRt.anchorMax = iRt.pivot = new Vector2(0.5f, 0.5f);
            iRt.sizeDelta = new Vector2(ModeHubIcons.LeadersIconBox, ModeHubIcons.LeadersIconBox);
            var iImg = icon.GetComponent<Image>();
            iImg.sprite = ModeHubIcons.Load(ModeHubIcons.Leaders);
            iImg.preserveAspect = true;
            iImg.type = Image.Type.Simple;
            iImg.raycastTarget = false;
            iImg.color = Color.white;

            var title = UiFactory.CreateFigmaLabel(
                content.transform, "Title", "Лидеры", 18f, FontWeight.Bold, ModeHubFactory.CardTitle,
                TextAlignmentOptions.MidlineLeft, 0.0879f);
            title.fontSize = 18f;
            title.enableWordWrapping = false;
            var tRt = title.rectTransform;
            tRt.anchorMin = new Vector2(0f, 0f);
            tRt.anchorMax = new Vector2(1f, 1f);
            tRt.offsetMin = new Vector2(badge + 16f, 0f);
            tRt.offsetMax = new Vector2(-26f, 0f);

            var chevron = new GameObject("Chevron", typeof(RectTransform), typeof(Image));
            chevron.transform.SetParent(content.transform, false);
            var chRt = chevron.GetComponent<RectTransform>();
            chRt.anchorMin = chRt.anchorMax = new Vector2(1f, 0.5f);
            chRt.pivot = new Vector2(1f, 0.5f);
            chRt.anchoredPosition = Vector2.zero;
            chRt.sizeDelta = new Vector2(10f, 16f);
            var chImg = chevron.GetComponent<Image>();
            var chev = Resources.LoadAll<Sprite>("UI/ModeHub/icon_chevron");
            chImg.sprite = chev != null && chev.Length > 0 ? chev[0] : Resources.Load<Sprite>("UI/ModeHub/icon_chevron");
            chImg.preserveAspect = true;
            chImg.raycastTarget = false;
            chImg.color = Color.white;

            var button = root.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            ModeCardChrome.ApplyWhiteSurface(button);
            return root;
        }

        private static GameObject SaveControl(Transform parent, string fileName, System.Func<GameObject> build)
        {
            var folder = fileName.StartsWith("Btn") || fileName is "LabelTMP" or "BadgeScore"
                ? "Controls"
                : fileName.StartsWith("Overlay")
                    ? "Overlays"
                    : "Gameplay";
            return SaveBuilt(parent, Root + "/" + folder + "/" + fileName + ".prefab", build);
        }

        private static GameObject SaveWorldPrefab(string fileName, System.Func<GameObject> build)
        {
            return SaveBuilt(null, Root + "/World/" + fileName + ".prefab", build);
        }

        private static GameObject SaveBuilt(Transform parent, string path, System.Func<GameObject> build)
        {
            var built = build();
            if (built == null)
                return null;

            if (parent != null && built.transform.parent != parent)
                built.transform.SetParent(parent, false);

            built.name = Path.GetFileNameWithoutExtension(path);
            ApplyDesignPreviewSize(built, built.name);
            Canvas.ForceUpdateCanvases();
            var builtRect = built.GetComponent<RectTransform>();
            if (builtRect != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(builtRect);
            var prefab = PrefabUtility.SaveAsPrefabAsset(built, path);
            Object.DestroyImmediate(built);
            return prefab;
        }

        /// <summary>
        /// Prefab Mode has no parent layout, so baked roots defaulted to 100×100.
        /// Stamp Figma/Pilot preview sizes so controls are editable WYSIWYG.
        /// Runtime layout still overrides via LayoutElement / parent groups.
        /// </summary>
        private static void ApplyDesignPreviewSize(GameObject root, string name)
        {
            if (root == null)
                return;

            var rect = root.GetComponent<RectTransform>();
            if (rect == null)
                return;

            // Pilot phone column ≈ 351 content width (375 − 12×2 padding).
            const float contentW = 351f;
            float width;
            float height;
            switch (name)
            {
                case "BtnHome":
                    width = 60f;
                    height = 60f;
                    break;
                case "BtnRoll":
                    width = contentW - 60f - 12f; // footer: home + gap + roll
                    height = 60f;
                    break;
                case "BtnPrimary":
                case "BtnSecondary":
                case "BtnDestructive":
                    width = contentW;
                    height = 56f;
                    break;
                case "BtnModeCardPrimary":
                    width = 335f;
                    height = 119f;
                    break;
                case "BtnModeCardSecondary":
                    width = 335f;
                    height = 114f;
                    break;
                case "BtnModeTutorial":
                    width = 79f;
                    height = 70f;
                    break;
                case "BtnModeBackOutline":
                    width = 335f;
                    height = 52f;
                    break;
                case "BtnModeNeutral":
                    width = 335f;
                    height = 80f;
                    break;
                case "BtnModeNavRow":
                    width = 335f;
                    height = 64f;
                    break;
                case "BtnMenuRow":
                    width = 394f;
                    height = 72f;
                    break;
                case "BtnMenuTile":
                    width = 160f;
                    height = 160f;
                    break;
                case "LabelTMP":
                    width = 220f;
                    height = 28f;
                    break;
                case "BadgeScore":
                    width = 32f;
                    height = 24f;
                    break;
                case "ScoreCell":
                    width = (contentW - 6f) * 0.5f;
                    height = 48.5f;
                    break;
                case "PlayerChip":
                    width = 168f;
                    height = 36f;
                    break;
                case "PlayerScoreStrip":
                case "GameplayHeader":
                    width = contentW;
                    height = 36f;
                    break;
                case "GameplayFooter":
                    width = contentW;
                    height = 60f;
                    break;
                case "Scorecard":
                    width = contentW;
                    height = 420f;
                    break;
                case "OverlayCard":
                    width = 300f;
                    height = 280f;
                    break;
                case "OverlayConnection":
                    // Full-bleed dimmer at Pilot frame size for Prefab Mode.
                    rect.anchorMin = Vector2.zero;
                    rect.anchorMax = Vector2.one;
                    rect.offsetMin = Vector2.zero;
                    rect.offsetMax = Vector2.zero;
                    rect.pivot = new Vector2(0.5f, 0.5f);
                    rect.anchoredPosition = Vector2.zero;
                    rect.sizeDelta = Vector2.zero;
                    rect.localScale = Vector3.one;
                    // Nested card still needs a concrete size when the overlay fills the stage.
                    var nestedCard = root.transform.Find("OverlayCard") as RectTransform;
                    if (nestedCard != null)
                    {
                        nestedCard.anchorMin = nestedCard.anchorMax = new Vector2(0.5f, 0.5f);
                        nestedCard.pivot = new Vector2(0.5f, 0.5f);
                        nestedCard.anchoredPosition = Vector2.zero;
                        nestedCard.sizeDelta = new Vector2(300f, 220f);
                    }

                    return;
                default:
                    if (name.StartsWith("Screen_"))
                    {
                        rect.anchorMin = Vector2.zero;
                        rect.anchorMax = Vector2.one;
                        rect.offsetMin = Vector2.zero;
                        rect.offsetMax = Vector2.zero;
                        rect.pivot = new Vector2(0.5f, 0.5f);
                        rect.anchoredPosition = Vector2.zero;
                        rect.sizeDelta = Vector2.zero;
                        rect.localScale = Vector3.one;
                        return;
                    }

                    return;
            }

            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(width, height);
            rect.localScale = Vector3.one;

            var le = root.GetComponent<LayoutElement>();
            if (le != null)
            {
                // Mode cards stretch to parent width at runtime — never bake preferredWidth.
                var stretchWidth = name is "BtnModeCardPrimary" or "BtnModeCardSecondary"
                    or "BtnModeNavRow" or "BtnModeBackOutline" or "BtnModeNeutral";
                if (stretchWidth)
                {
                    le.preferredWidth = -1f;
                    le.minWidth = -1f;
                    le.flexibleWidth = 1f;
                }
                else if (le.preferredWidth < 0f && width > 0f)
                {
                    le.preferredWidth = width;
                }

                if (le.preferredHeight < 0f && height > 0f)
                    le.preferredHeight = height;
                if (le.minHeight < 0f && height > 0f)
                    le.minHeight = height;
            }
        }

        private static void PadButtonCaption(Button button, float horizontal, float vertical)
        {
            var caption = UiFactory.GetButtonCaptionTmp(button);
            if (caption == null)
                return;

            var rect = caption.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(horizontal, vertical);
            rect.offsetMax = new Vector2(-horizontal, -vertical);
            rect.localScale = Vector3.one;
        }

        private static GameObject BuildHomeButton()
        {
            var root = new GameObject("BtnHome", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            var image = root.GetComponent<Image>();
            image.sprite = UiFactory.PilotButtonSprite;
            image.type = Image.Type.Sliced;
            image.color = Color.clear;
            var button = root.GetComponent<Button>();
            UiFactory.StyleGlass(button);
            var le = root.GetComponent<LayoutElement>();
            le.minWidth = 60f;
            le.preferredWidth = 60f;
            le.minHeight = 60f;
            le.preferredHeight = 60f;
            UiFactory.LayoutHomeButton(button);
            return root;
        }

        private static GameObject BuildRollButton()
        {
            var host = new GameObject("__RollHost", typeof(RectTransform));
            var btn = UiFactory.CreateButton(host.transform, "Перебросить");
            btn.gameObject.name = "BtnRoll";
            btn.transform.SetParent(null, false);
            Object.DestroyImmediate(host);
            var le = btn.gameObject.GetComponent<LayoutElement>() ?? btn.gameObject.AddComponent<LayoutElement>();
            le.flexibleWidth = 1f;
            le.minWidth = 200f;
            le.preferredWidth = 279f;
            le.minHeight = 60f;
            le.preferredHeight = 60f;
            UiFactory.LayoutRollButton(btn, "Перебросить", "1/3");
            return btn.gameObject;
        }

        private static GameObject BuildBadgeScore()
        {
            var go = new GameObject("BadgeScore", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            var image = go.GetComponent<Image>();
            image.sprite = UiFactory.PillSprite;
            image.type = Image.Type.Sliced;
            image.color = UIThemeConfig.ButtonAccent;
            var le = go.GetComponent<LayoutElement>();
            le.minWidth = 28f;
            le.preferredWidth = 32f;
            le.minHeight = 24f;
            le.preferredHeight = 24f;
            var label = UiFactory.CreateFigmaLabel(
                go.transform,
                "Score",
                "0",
                13f,
                FontWeight.Regular,
                UIThemeConfig.TextOnAccent,
                TextAlignmentOptions.Center);
            Stretch(label.rectTransform);
            return go;
        }

        private static GameObject BuildScoreCell()
        {
            var row = new GameObject(
                "ScoreCell",
                typeof(RectTransform),
                typeof(Image),
                typeof(Button),
                typeof(HorizontalLayoutGroup),
                typeof(LayoutElement));
            var bg = row.GetComponent<Image>();
            bg.color = UIThemeConfig.RowA;
            UiFactory.EnsureRoundedImage(row).Configure(12f, 96, 48, false);
            var button = row.GetComponent<Button>();
            button.targetGraphic = bg;
            button.transition = Selectable.Transition.None;
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 0, 0);
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            var le = row.GetComponent<LayoutElement>();
            le.flexibleWidth = 1f;
            le.flexibleHeight = 1f;
            le.minHeight = 36f;
            le.preferredHeight = 48.5f;

            var meta = new GameObject("Meta", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            meta.transform.SetParent(row.transform, false);
            var metaLayout = meta.GetComponent<VerticalLayoutGroup>();
            metaLayout.spacing = 2f;
            metaLayout.padding = new RectOffset(0, 0, 0, 0);
            metaLayout.childAlignment = TextAnchor.UpperLeft;
            metaLayout.childControlWidth = true;
            metaLayout.childControlHeight = true;
            metaLayout.childForceExpandWidth = false;
            metaLayout.childForceExpandHeight = false;
            var metaLe = meta.GetComponent<LayoutElement>();
            metaLe.flexibleWidth = 1f;
            metaLe.minWidth = 64f;
            metaLe.minHeight = 37f;
            metaLe.preferredHeight = 37f;

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            iconGo.transform.SetParent(meta.transform, false);
            var icon = iconGo.GetComponent<Image>();
            icon.sprite = Resources.Load<Sprite>("UI/Game/Combinations/icon_fives")
                          ?? UiFactory.FigmaMenuIcon("die_five");
            icon.color = Color.white;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            var iconLe = iconGo.GetComponent<LayoutElement>();
            var iconH = 20f;
            var iconW = iconH;
            if (icon.sprite != null && icon.sprite.rect.height > 0.01f)
                iconW = iconH * (icon.sprite.rect.width / icon.sprite.rect.height);
            iconLe.minWidth = iconLe.preferredWidth = iconW;
            iconLe.minHeight = iconLe.preferredHeight = iconH;

            var name = UiFactory.CreateFigmaLabel(
                meta.transform,
                "Name",
                "Пятёрки",
                10f,
                FontWeight.Medium,
                UIThemeConfig.TextMuted,
                TextAlignmentOptions.MidlineLeft);
            var nameLe = name.gameObject.AddComponent<LayoutElement>();
            nameLe.flexibleWidth = 1f;
            nameLe.minHeight = nameLe.preferredHeight = 15f;

            var value = UiFactory.CreateFigmaLabel(
                row.transform,
                "Value",
                "25",
                18f,
                FontWeight.Bold,
                new Color(0.612f, 0.639f, 0.686f, 1f),
                TextAlignmentOptions.MidlineRight);
            var valueLe = value.gameObject.AddComponent<LayoutElement>();
            valueLe.minWidth = 36f;
            valueLe.preferredWidth = 48f;
            valueLe.flexibleWidth = 0f;
            valueLe.minHeight = 28f;
            return row;
        }

        private static GameObject BuildPlayerChip()
        {
            var root = new GameObject(
                "PlayerChip",
                typeof(RectTransform),
                typeof(Image),
                typeof(HorizontalLayoutGroup),
                typeof(LayoutElement));
            var bg = root.GetComponent<Image>();
            bg.sprite = UiFactory.PillSprite;
            bg.type = Image.Type.Sliced;
            bg.color = new Color(0.902f, 0.922f, 0.996f, 1f);
            var row = root.GetComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(12, 6, 4, 4);
            row.spacing = 6f;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            var le = root.GetComponent<LayoutElement>();
            le.flexibleWidth = 1f;
            le.minHeight = le.preferredHeight = 36f;

            var dotGo = new GameObject("Dot", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            dotGo.transform.SetParent(root.transform, false);
            var dot = dotGo.GetComponent<Image>();
            dot.sprite = UiFactory.CircleSprite;
            dot.color = UIThemeConfig.ButtonAccent;
            var dotLe = dotGo.GetComponent<LayoutElement>();
            dotLe.minWidth = dotLe.preferredWidth = 8f;
            dotLe.minHeight = dotLe.preferredHeight = 8f;

            var name = UiFactory.CreateFigmaLabel(
                root.transform,
                "Name",
                "Игрок",
                13f,
                FontWeight.Regular,
                new Color(0.153f, 0.267f, 0.788f, 1f),
                TextAlignmentOptions.MidlineLeft);
            var nameLe = name.gameObject.AddComponent<LayoutElement>();
            nameLe.flexibleWidth = 1f;
            nameLe.minHeight = 20f;

            var badge = BuildBadgeScore();
            badge.transform.SetParent(root.transform, false);
            return root;
        }

        private static GameObject BuildPlayerScoreStrip()
        {
            var go = new GameObject(
                "PlayerScoreStrip",
                typeof(RectTransform),
                typeof(Image),
                typeof(HorizontalLayoutGroup),
                typeof(LayoutElement),
                typeof(PlayerScoreStrip));
            var image = go.GetComponent<Image>();
            image.sprite = UiFactory.SolidSprite;
            image.color = new Color(1f, 1f, 1f, 0f);
            image.raycastTarget = false;
            var layout = go.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var le = go.GetComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = 36f;
            return go;
        }

        private static GameObject BuildGameplayHeader()
        {
            var strip = BuildPlayerScoreStrip();
            strip.name = "GameplayHeader";
            return strip;
        }

        private static GameObject BuildGameplayFooter()
        {
            var footer = new GameObject(
                "GameplayFooter",
                typeof(RectTransform),
                typeof(HorizontalLayoutGroup),
                typeof(LayoutElement));
            var layout = footer.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 12f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
            var le = footer.GetComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = 60f;

            var home = BuildHomeButton();
            home.transform.SetParent(footer.transform, false);
            var roll = BuildRollButton();
            roll.transform.SetParent(footer.transform, false);
            // Preview: give footer a concrete width before save so HLG lays children out.
            var footerRect = footer.GetComponent<RectTransform>();
            footerRect.sizeDelta = new Vector2(351f, 60f);
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(footerRect);
            return footer;
        }

        private static GameObject BuildScorecard()
        {
            var sheet = new GameObject(
                "Scorecard",
                typeof(RectTransform),
                typeof(Image),
                typeof(VerticalLayoutGroup),
                typeof(LayoutElement));
            var image = sheet.GetComponent<Image>();
            image.sprite = UiFactory.PilotPanelSprite;
            image.type = Image.Type.Sliced;
            image.color = UIThemeConfig.PanelBgSolid;
            var layout = sheet.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(8, 8, 8, 8);
            layout.spacing = 6f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var le = sheet.GetComponent<LayoutElement>();
            le.flexibleWidth = 1f;
            le.flexibleHeight = 1f;
            le.minHeight = 300f;

            var grid = new GameObject(
                "ScoreGrid",
                typeof(RectTransform),
                typeof(HorizontalLayoutGroup),
                typeof(LayoutElement));
            grid.transform.SetParent(sheet.transform, false);
            var gridLayout = grid.GetComponent<HorizontalLayoutGroup>();
            gridLayout.spacing = 6f;
            gridLayout.childControlWidth = true;
            gridLayout.childControlHeight = true;
            gridLayout.childForceExpandWidth = true;
            gridLayout.childForceExpandHeight = true;
            return sheet;
        }

        private static GameObject BuildOverlayCard()
        {
            var card = new GameObject(
                "OverlayCard",
                typeof(RectTransform),
                typeof(Image),
                typeof(VerticalLayoutGroup));
            var image = card.GetComponent<Image>();
            image.sprite = UiFactory.PilotPanelSprite;
            image.type = Image.Type.Sliced;
            image.color = UIThemeConfig.PanelBgSolid;
            var layout = card.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(20, 20, 20, 20);
            layout.spacing = 12f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var rect = card.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(320f, 220f);
            return card;
        }

        private static GameObject BuildConnectionOverlay()
        {
            var root = new GameObject(
                "OverlayConnection",
                typeof(RectTransform),
                typeof(Image),
                typeof(VerticalLayoutGroup));
            var image = root.GetComponent<Image>();
            image.sprite = UiFactory.SolidSprite;
            image.color = new Color(0f, 0f, 0f, 0.45f);
            Stretch(root.GetComponent<RectTransform>());
            var layout = root.GetComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.padding = new RectOffset(24, 24, 24, 24);
            layout.spacing = 16f;

            var card = BuildOverlayCard();
            card.transform.SetParent(root.transform, false);
            UiFactory.CreateFigmaLabel(
                card.transform,
                "Text",
                "Нет соединения",
                15f,
                FontWeight.Medium,
                UIThemeConfig.TextPrimary,
                TextAlignmentOptions.Center);
            var btn = UiFactory.CreateButton(card.transform, "Переподключиться");
            UiFactory.StylePill(btn);
            return root;
        }

        private static GameObject BuildDiceTray()
        {
            var tray = new GameObject(
                "DiceTray_Classic",
                typeof(Transform),
                typeof(ProceduralDiceTray));
            tray.tag = "Untagged";
            var procedural = tray.GetComponent<ProceduralDiceTray>();
            procedural.Rebuild();
            return tray;
        }

        private static void SaveScreenPrefabsFromScene(UiPrefabCatalog catalog)
        {
            var canvas = GameObject.Find("Canvas");
            if (canvas == null)
                return;

            catalog.screenMainMenu = SaveSceneScreen(canvas.transform, "Screen_MainMenu");
            catalog.screenMatchmaking = SaveSceneScreen(canvas.transform, "Screen_Matchmaking");
            catalog.screenCustomLobby = SaveSceneScreen(canvas.transform, "Screen_CustomLobby");
            catalog.screenGameplay = SaveSceneScreen(canvas.transform, "Screen_Gameplay");
            catalog.screenBannedOverlay = SaveSceneScreen(canvas.transform, "Screen_BannedOverlay");
            catalog.screenLocalNetwork = SaveSceneScreen(canvas.transform, "Screen_LocalNetwork");

            // Runtime-only screens: empty shells with the right component.
            catalog.screenOnlineMenu = EnsureShellScreen(typeof(OnlineMenuScreen), "Screen_OnlineMenu");
            catalog.screenOfflineMenu = EnsureShellScreen(typeof(OfflineMenuScreen), "Screen_OfflineMenu");
            catalog.screenLobbyList = EnsureShellScreen(typeof(LobbyListScreen), "Screen_LobbyList");
            catalog.screenLeaderboard = EnsureShellScreen(typeof(LeaderboardScreen), "Screen_Leaderboard");
            catalog.screenShop = EnsureShellScreen(typeof(ShopWindowController), "Screen_Shop");
            catalog.screenCustomization = EnsureShellScreen(typeof(CustomizationWindowController), "Screen_Customization");
            catalog.screenMatchResults = EnsureShellScreen(typeof(MatchResultsScreen), "Screen_MatchResults");
            catalog.screenSettings = EnsureShellScreen(typeof(SettingsScreen), "Screen_Settings");
        }

        private static GameObject SaveSceneScreen(Transform canvas, string name)
        {
            var existing = canvas.Find(name);
            if (existing == null)
                return null;

            var path = Root + "/Screens/" + name + ".prefab";
            // Save a copy only — keep the live scene object untouched.
            // Instantiating a temp copy lets us stamp preview size without mutating the scene.
            var clone = Object.Instantiate(existing.gameObject);
            clone.name = name;
            ApplyDesignPreviewSize(clone, name);
            var prefab = PrefabUtility.SaveAsPrefabAsset(clone, path);
            Object.DestroyImmediate(clone);
            return prefab;
        }

        private static GameObject EnsureShellScreen(System.Type screenType, string name)
        {
            var path = Root + "/Screens/" + name + ".prefab";
            var go = new GameObject(name, typeof(RectTransform));
            go.SetActive(false);
            if (go.GetComponent(screenType) == null)
                go.AddComponent(screenType);
            ApplyDesignPreviewSize(go, name);
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static void Stretch(RectTransform rect)
        {
            if (rect == null)
                return;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
#endif
