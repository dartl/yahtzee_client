using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Yahtzee.UI
{
    /// <summary>
    /// Figma lobby chrome (103:11 / 103:110 / 103:204) — cream page, accent chips, hard depth.
    /// </summary>
    public static class LobbyChrome
    {
        public static readonly Color PageBg = Hex(0xF8F6F0);
        public static readonly Color FieldBg = Hex(0xF1EFE7);
        public static readonly Color Accent = Hex(0x3B59FF);
        public static readonly Color AccentAlt = Hex(0x3B5BF0);
        public static readonly Color AccentDepth = Hex(0x2A43B1);
        public static readonly Color TextDark = Hex(0x1A1A1A);
        public static readonly Color TextMuted = Hex(0x6B6B6B);
        public static readonly Color TextHint = Hex(0xA0A0A0);
        public static readonly Color TextPlaceholder = Hex(0xD1D1D1);
        public static readonly Color ProgressTrack = Hex(0xE0E0E0);
        public static readonly Color BorderMuted = Hex(0xD1D1D1);
        public static readonly Color Error = Hex(0xEF4444);
        public static readonly Color White = Color.white;
        /// <summary>Figma hard shadow — e.g. Input 103:173 <c>0px 4px #0000000d</c>.</summary>
        public static readonly Color SoftDepth = new Color(0f, 0f, 0f, 13f / 255f);
        public static readonly Color SoftDepthStrong = new Color(0f, 0f, 0f, 0.10f);
        public static readonly Color DimOverlay = new Color(0.08f, 0.09f, 0.12f, 0.45f);
        public static readonly Color LockRing = new Color(59f / 255f, 91f / 255f, 240f / 255f, 0.10f);
        public static readonly Color ActiveBorder = new Color(59f / 255f, 91f / 255f, 240f / 255f, 0.20f);

        public const FontWeight ExtraBold = FontWeight.Heavy;
        public const float DepthPx = 4f;

        /// <summary>When false, factories always build procedurally (used by LobbyPrefabBuilder).</summary>
        public static bool PreferPrefabs = true;

        public const string IconSearch = "UI/Game/Icons/lupa";
        public const string IconLock = "UI/Game/Icons/lobby_locked";
        public const string IconTrophy = "UI/Game/Icons/lobby_trophy";
        public const string IconRefresh = "UI/Game/Icons/lobby_refresh";
        public const string IconPlus = "UI/Game/Icons/lobby_add";
        public const string IconPlusWhite = "UI/Game/Icons/lobby_add";
        public const string IconEye = "UI/Game/Icons/password_visible";
        public const string IconEyeSlash = "UI/Game/Icons/password_invisible";
        public const string IconInfo = "UI/Game/Icons/lobby_info";
        public const string IconChevron = "UI/Game/Icons/lobby_chevron";
        public const string IconLockWhite = "UI/Game/Icons/lobby_lock_white";

        private static readonly Dictionary<string, Sprite> IconCache = new Dictionary<string, Sprite>();

        public static Color Hex(int rgb)
        {
            return new Color(
                ((rgb >> 16) & 0xFF) / 255f,
                ((rgb >> 8) & 0xFF) / 255f,
                (rgb & 0xFF) / 255f,
                1f);
        }

        public static void PaintPage(Transform screen)
        {
            var rect = screen as RectTransform;
            UiFactory.EnsureScreenFillsCanvas(rect);
            UiFactory.ApplyOpaqueMenuBackground(rect);
            var image = screen.GetComponent<Image>() ?? screen.gameObject.AddComponent<Image>();
            image.sprite = UiFactory.SolidSprite;
            image.type = Image.Type.Simple;
            image.color = PageBg;
            image.raycastTarget = true;
        }

        public static Sprite LoadIcon(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath))
                return null;
            if (IconCache.TryGetValue(resourcePath, out var cached) && cached != null)
                return cached;

            Sprite sprite = null;
            // Prefer cropped PNG siblings when present (SVG imports as padded 512²).
            var sprites = Resources.LoadAll<Sprite>(resourcePath);
            if (sprites != null && sprites.Length > 0)
            {
                for (var i = 0; i < sprites.Length; i++)
                {
                    if (sprites[i] == null)
                        continue;
                    // UI Image needs a textured sprite. SVG imports often have a tight rect but no texture.
                    var candidateHasTexture = sprites[i].texture != null;
                    var currentHasTexture = sprite != null && sprite.texture != null;
                    if (sprite == null || (candidateHasTexture && !currentHasTexture))
                    {
                        sprite = sprites[i];
                        continue;
                    }

                    if (candidateHasTexture == currentHasTexture
                        && sprites[i].rect.width * sprites[i].rect.height < sprite.rect.width * sprite.rect.height)
                        sprite = sprites[i];
                }
            }

            if (sprite == null)
                sprite = Resources.Load<Sprite>(resourcePath);
            if (sprite != null)
                IconCache[resourcePath] = sprite;
            return sprite;
        }

        /// <summary>
        /// Places an SVG/PNG glyph at exact Figma design size (via <see cref="UiFactory.FigmaPx"/>).
        /// Always sets <see cref="RectTransform.sizeDelta"/> — never stretch icons to parent.
        /// </summary>
        public static Image AddIcon(Transform parent, string resourcePath, float figmaW, float figmaH, Color tint)
        {
            var go = new GameObject("Icon", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var w = UiFactory.FigmaPx(figmaW);
            var h = UiFactory.FigmaPx(figmaH);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            var le = go.GetComponent<LayoutElement>();
            le.preferredWidth = w;
            le.preferredHeight = h;
            le.minWidth = w;
            le.minHeight = h;
            le.flexibleWidth = 0f;
            le.flexibleHeight = 0f;
            var img = go.GetComponent<Image>();
            img.sprite = LoadIcon(resourcePath);
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.raycastTarget = false;
            img.color = tint;
            // No sprite (e.g. Default texture import) → hide the tinted quad instead of a solid square.
            if (img.sprite == null)
                img.enabled = false;
            return img;
        }

        /// <summary>Removes baked Face/Label (or prior Row) so icon+caption can be rebuilt cleanly.</summary>
        public static void ClearFaceChrome(Transform buttonRoot)
        {
            var face = buttonRoot != null ? buttonRoot.Find("Face") : null;
            if (face == null)
                return;

            for (var i = face.childCount - 1; i >= 0; i--)
            {
                var child = face.GetChild(i);
                if (child == null)
                    continue;
                // Immediate — deferred Destroy would leave duplicate Label for the rest of the frame.
                UnityEngine.Object.DestroyImmediate(child.gameObject);
            }
        }

        /// <summary>
        /// Icon + caption centered on the Face. Positions are set in local space — no HLG/CSF
        /// (those left the icon at center and spilled the label to the right).
        /// </summary>
        public static void BuildIconCaption(
            Button button,
            string iconPath,
            float iconWFigma,
            float iconHFigma,
            Color iconTint,
            string caption,
            float captionSizeFigma,
            FontWeight captionWeight,
            Color captionColor,
            float gapFigma = 8f,
            float padLeftFigma = 0f)
        {
            if (button == null)
                return;
            ClearFaceChrome(button.transform);
            var face = button.transform.Find("Face");
            if (face == null)
                return;

            // Face must not drive children — strip any leftover layout components.
            var faceHlg = face.GetComponent<HorizontalLayoutGroup>();
            if (faceHlg != null)
                UnityEngine.Object.DestroyImmediate(faceHlg);
            var faceVlg = face.GetComponent<VerticalLayoutGroup>();
            if (faceVlg != null)
                UnityEngine.Object.DestroyImmediate(faceVlg);
            var faceFitter = face.GetComponent<ContentSizeFitter>();
            if (faceFitter != null)
                UnityEngine.Object.DestroyImmediate(faceFitter);

            var iconW = UiFactory.FigmaPx(iconWFigma);
            var iconH = UiFactory.FigmaPx(iconHFigma);
            var gap = UiFactory.FigmaPx(gapFigma);
            var textH = UiFactory.FigmaPx(28f);

            var icon = AddIcon(face, iconPath, iconWFigma, iconHFigma, iconTint);
            var iconLe = icon.GetComponent<LayoutElement>();
            if (iconLe != null)
                iconLe.ignoreLayout = true;

            var label = UiFactory.CreateFigmaLabel(
                face,
                "Label",
                caption ?? string.Empty,
                captionSizeFigma,
                captionWeight,
                captionColor,
                TextAlignmentOptions.Center);
            label.enableWordWrapping = false;
            label.overflowMode = TextOverflowModes.Overflow;
            Canvas.ForceUpdateCanvases();
            label.ForceMeshUpdate(true);
            // TMP often reports ~0 width while the canvas is still settling — never trust that alone.
            var measured = Mathf.Max(
                label.preferredWidth,
                label.GetPreferredValues(caption ?? string.Empty, Mathf.Infinity, textH).x);
            var fallback = Mathf.Max(1f, (caption?.Length ?? 0) * label.fontSize * 0.62f);
            var textW = Mathf.Ceil(Mathf.Max(measured, fallback));

            var totalW = iconW + gap + textW;
            var left = -totalW * 0.5f;

            var iconRt = icon.rectTransform;
            iconRt.anchorMin = new Vector2(0.5f, 0.5f);
            iconRt.anchorMax = new Vector2(0.5f, 0.5f);
            iconRt.pivot = new Vector2(0.5f, 0.5f);
            iconRt.sizeDelta = new Vector2(iconW, iconH);
            iconRt.anchoredPosition = new Vector2(left + iconW * 0.5f, 0f);

            var labelRt = label.rectTransform;
            labelRt.anchorMin = new Vector2(0.5f, 0.5f);
            labelRt.anchorMax = new Vector2(0.5f, 0.5f);
            labelRt.pivot = new Vector2(0f, 0.5f);
            labelRt.sizeDelta = new Vector2(textW, textH);
            labelRt.anchoredPosition = new Vector2(left + iconW + gap, 0f);
        }

        /// <summary>
        /// Sizes a shadow button to icon+caption + horizontal padding (Figma shrink-0).
        /// </summary>
        public static void FitIconCaptionButton(Button button, float horizontalPadFigma)
        {
            if (button == null)
                return;

            var le = button.GetComponent<LayoutElement>() ?? button.gameObject.AddComponent<LayoutElement>();
            le.flexibleWidth = 0f;
            le.flexibleHeight = 0f;

            var row = button.transform.Find("Face/Row") as RectTransform;
            if (row != null)
            {
                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate(row);
                var contentW = LayoutUtility.GetPreferredWidth(row);
                var pad = UiFactory.FigmaPx(horizontalPadFigma) * 2f;
                var width = Mathf.Ceil(contentW + pad);
                le.preferredWidth = width;
                le.minWidth = width;
            }
        }

        /// <summary>
        /// Equal-share footer actions (Figma 103:94 — Refresh/Create both ~158px).
        /// Clears content-fit widths so HLG <c>childForceExpandWidth</c> can split the row evenly.
        /// </summary>
        public static void EqualizeActionButton(Button button)
        {
            if (button == null)
                return;

            var le = button.GetComponent<LayoutElement>() ?? button.gameObject.AddComponent<LayoutElement>();
            le.flexibleWidth = 1f;
            le.flexibleHeight = 0f;
            le.preferredWidth = -1f;
            le.minWidth = -1f;
        }

        public static void ClearIconCache()
        {
            IconCache.Clear();
        }

        public static void ApplyRounded(GameObject go, float radiusFigma, int atlasW, int atlasH, bool pill = false)
        {
            var img = go.GetComponent<Image>() ?? go.AddComponent<Image>();
            img.sprite = UiFactory.SolidSprite;
            img.type = Image.Type.Sliced;
            UiFactory.EnsureRoundedImage(go).Configure(
                UiFactory.FigmaPx(radiusFigma),
                Mathf.Max(16, atlasW),
                Mathf.Max(16, atlasH),
                pill);
        }

        public static void AddHardDepth(Transform parent, Color color, float radiusFigma, int atlasW, int atlasH)
        {
            var existing = parent.Find("DepthLedge");
            var ledge = existing != null
                ? existing.gameObject
                : new GameObject("DepthLedge", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            ledge.layer = parent.gameObject.layer;
            if (existing == null)
                ledge.transform.SetParent(parent, false);
            ledge.transform.SetAsFirstSibling();
            var rt = ledge.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(0f, -UiFactory.FigmaPx(DepthPx));
            rt.offsetMax = Vector2.zero;
            var img = ledge.GetComponent<Image>() ?? ledge.AddComponent<Image>();
            img.sprite = UiFactory.SolidSprite;
            img.color = color;
            img.raycastTarget = false;
            var le = ledge.GetComponent<LayoutElement>() ?? ledge.AddComponent<LayoutElement>();
            le.ignoreLayout = true;
            ApplyRounded(ledge, radiusFigma, atlasW, atlasH);

            // Inputs keep an opaque Face above SoftDepth (Figma 103:173 white fill).
            var face = parent.Find("Face");
            if (face != null)
                face.SetSiblingIndex(1);
            var textArea = parent.Find("Text Area");
            if (textArea != null)
                textArea.SetSiblingIndex(face != null ? 2 : 1);
        }

        public enum ShadowKind
        {
            /// <summary>Blue CTA — Create / Join / Confirm.</summary>
            Primary,
            /// <summary>White — Refresh / Cancel.</summary>
            Neutral,
        }

        public static Button CreateShadowButton(
            Transform parent,
            string name,
            ShadowKind kind,
            float heightFigma,
            float radiusFigma,
            UnityAction onClick = null)
        {
            ResolveShadowColors(kind, out var face, out var depth);
            if (PreferPrefabs)
            {
                var prefab = ResolveLobbyShadowPrefab(kind);
                if (prefab != null)
                {
                    var go = UiFactory.InstantiateControl(prefab, parent, name);
                    var button = go.GetComponent<Button>() ?? go.AddComponent<Button>();
                    ClearFaceChrome(go.transform);
                    ApplyShadowButtonLayout(go, heightFigma, radiusFigma);
                    EnsureShadowVisual(go, face, depth).ApplyInteractable(true);
                    button.onClick.RemoveAllListeners();
                    if (onClick != null)
                        button.onClick.AddListener(onClick);
                    button.transition = Selectable.Transition.None;
                    UiButtonPressMotion.Ensure(button);
                    return button;
                }
            }

            return CreateShadowButtonProcedural(parent, name, kind, heightFigma, radiusFigma, onClick);
        }

        public static void SetShadowInteractable(Button button, bool interactable)
        {
            if (button == null)
                return;
            var visual = button.GetComponent<LobbyShadowButtonVisual>();
            if (visual != null)
            {
                visual.ApplyInteractable(interactable);
                return;
            }

            button.interactable = interactable;
        }

        private static GameObject ResolveLobbyShadowPrefab(ShadowKind kind)
        {
            var catalog = UiPrefabCatalog.Active;
            if (catalog == null)
                return null;
            return kind == ShadowKind.Primary ? catalog.btnLobbyPrimary : catalog.btnLobbyNeutral;
        }

        private static void ResolveShadowColors(ShadowKind kind, out Color face, out Color depth)
        {
            if (kind == ShadowKind.Primary)
            {
                face = AccentAlt;
                depth = AccentDepth;
                return;
            }

            face = White;
            depth = SoftDepthStrong;
        }

        public static Button CreateShadowButtonProcedural(
            Transform parent,
            string name,
            ShadowKind kind,
            float heightFigma,
            float radiusFigma,
            UnityAction onClick = null)
        {
            ResolveShadowColors(kind, out var face, out var depth);
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            if (parent != null)
            {
                go.layer = parent.gameObject.layer;
                go.transform.SetParent(parent, false);
            }

            var height = UiFactory.FigmaPx(heightFigma);
            var le = go.GetComponent<LayoutElement>();
            le.preferredWidth = -1f;
            le.minWidth = -1f;
            le.preferredHeight = height;
            le.minHeight = height;
            le.flexibleWidth = 1f;
            le.flexibleHeight = 0f;

            var hit = go.GetComponent<Image>();
            hit.sprite = UiFactory.SolidSprite;
            hit.color = new Color(1f, 1f, 1f, 0.001f);
            hit.raycastTarget = true;

            AddHardDepth(go.transform, depth, radiusFigma, 335, Mathf.RoundToInt(heightFigma));

            var faceGo = new GameObject("Face", typeof(RectTransform), typeof(Image));
            faceGo.layer = go.layer;
            faceGo.transform.SetParent(go.transform, false);
            UiFactory.Stretch(faceGo.GetComponent<RectTransform>());
            var faceImg = faceGo.GetComponent<Image>();
            faceImg.sprite = UiFactory.SolidSprite;
            faceImg.color = face;
            faceImg.raycastTarget = false;
            ApplyRounded(faceGo, radiusFigma, 335, Mathf.RoundToInt(heightFigma));

            EnsureShadowVisual(go, face, depth);

            var button = go.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            UiButtonPressMotion.Ensure(button);
            if (onClick != null)
                button.onClick.AddListener(onClick);
            return button;
        }

        private static LobbyShadowButtonVisual EnsureShadowVisual(GameObject go, Color face, Color depth)
        {
            var visual = go.GetComponent<LobbyShadowButtonVisual>() ?? go.AddComponent<LobbyShadowButtonVisual>();
            visual.CaptureFromHierarchy(face, depth);
            return visual;
        }

        private static void ApplyShadowButtonLayout(GameObject go, float heightFigma, float radiusFigma)
        {
            var height = UiFactory.FigmaPx(heightFigma);
            var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            // Prefab bake can leave huge preferredWidth (e.g. 818) — that starves sibling layout.
            le.preferredWidth = -1f;
            le.minWidth = -1f;
            le.preferredHeight = height;
            le.minHeight = height;
            le.flexibleWidth = 1f;
            le.flexibleHeight = 0f;

            var faceImg = go.transform.Find("Face")?.GetComponent<Image>();
            if (faceImg != null)
                ApplyRounded(faceImg.gameObject, radiusFigma, 335, Mathf.RoundToInt(heightFigma));

            var depthImg = go.transform.Find("DepthLedge")?.GetComponent<Image>();
            if (depthImg != null)
            {
                ApplyRounded(depthImg.gameObject, radiusFigma, 335, Mathf.RoundToInt(heightFigma));
                var depthLe = depthImg.GetComponent<LayoutElement>() ?? depthImg.gameObject.AddComponent<LayoutElement>();
                depthLe.ignoreLayout = true;
            }
        }

        public static Button CreateOutlineButton(
            Transform parent,
            string name,
            string label,
            float heightFigma,
            float radiusFigma,
            UnityAction onClick = null)
        {
            // Prefer Mode Hub Back chrome (radius/border/type) — Lobby outline was too sharp/thin.
            if (PreferPrefabs)
            {
                var catalog = UiPrefabCatalog.Active;
                var prefab = catalog?.btnModeBackOutline;
                if (prefab != null)
                {
                    var go = UiFactory.InstantiateControl(prefab, parent, name);
                    var height = UiFactory.FigmaPx(Mathf.Max(heightFigma, ModeHubFactory.BackHeight));
                    var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
                    le.preferredWidth = -1f;
                    le.minWidth = -1f;
                    le.preferredHeight = height;
                    le.minHeight = height;
                    le.flexibleWidth = 1f;
                    le.flexibleHeight = 0f;

                    // Match ModeHub back: 24 radius, FigmaPx(2) border, 17px ExtraBold.
                    var border = go.transform.Find("Border");
                    if (border != null)
                        ApplyRounded(border.gameObject, ModeHubFactory.BackRadius, 335, Mathf.RoundToInt(heightFigma));
                    var face = go.transform.Find("Face");
                    if (face != null)
                    {
                        var faceRt = face.GetComponent<RectTransform>();
                        var inset = UiFactory.FigmaPx(ModeHubFactory.BackBorder);
                        faceRt.anchorMin = Vector2.zero;
                        faceRt.anchorMax = Vector2.one;
                        faceRt.offsetMin = new Vector2(inset, inset);
                        faceRt.offsetMax = new Vector2(-inset, -inset);
                        ApplyRounded(
                            face.gameObject,
                            Mathf.Max(1f, ModeHubFactory.BackRadius - ModeHubFactory.BackBorder),
                            331,
                            Mathf.RoundToInt(heightFigma - ModeHubFactory.BackBorder * 2f));
                        var faceImg = face.GetComponent<Image>();
                        if (faceImg != null)
                            faceImg.color = PageBg;
                    }

                    var caption = go.transform.Find("Face/Label")?.GetComponent<TextMeshProUGUI>();
                    if (caption != null)
                    {
                        caption.text = label ?? string.Empty;
                        caption.fontSize = UiFactory.FigmaPx(17f);
                        caption.fontWeight = ExtraBold;
                        caption.color = Accent;
                        caption.enableWordWrapping = false;
                        caption.overflowMode = TextOverflowModes.Overflow;
                        caption.alignment = TextAlignmentOptions.Center;
                    }
                    else
                        SetNestedLabel(go.transform, label);

                    var button = go.GetComponent<Button>() ?? go.AddComponent<Button>();
                    button.onClick.RemoveAllListeners();
                    if (onClick != null)
                        button.onClick.AddListener(onClick);
                    button.transition = Selectable.Transition.None;
                    ModeCardChrome.ApplyBackOutline(button, PageBg);
                    return button;
                }
            }

            return CreateOutlineButtonProcedural(
                parent, name, label, Mathf.Max(heightFigma, ModeHubFactory.BackHeight), ModeHubFactory.BackRadius, onClick);
        }

        public static Button CreateOutlineButtonProcedural(
            Transform parent,
            string name,
            string label,
            float heightFigma,
            float radiusFigma,
            UnityAction onClick = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            if (parent != null)
            {
                go.layer = parent.gameObject.layer;
                go.transform.SetParent(parent, false);
            }

            var height = UiFactory.FigmaPx(heightFigma);
            var le = go.GetComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
            le.flexibleWidth = 1f;

            var borderGo = new GameObject("Border", typeof(RectTransform), typeof(Image));
            borderGo.layer = go.layer;
            borderGo.transform.SetParent(go.transform, false);
            UiFactory.Stretch(borderGo.GetComponent<RectTransform>());
            var border = borderGo.GetComponent<Image>();
            border.sprite = UiFactory.SolidSprite;
            border.color = Accent;
            border.raycastTarget = false;
            ApplyRounded(borderGo, radiusFigma, 335, Mathf.RoundToInt(heightFigma));

            var hit = go.GetComponent<Image>();
            hit.sprite = UiFactory.SolidSprite;
            hit.color = new Color(1f, 1f, 1f, 0.001f);
            hit.raycastTarget = true;

            var face = new GameObject("Face", typeof(RectTransform), typeof(Image));
            face.layer = go.layer;
            face.transform.SetParent(go.transform, false);
            var faceRt = face.GetComponent<RectTransform>();
            var inset = UiFactory.FigmaPx(ModeHubFactory.BackBorder);
            faceRt.anchorMin = Vector2.zero;
            faceRt.anchorMax = Vector2.one;
            faceRt.offsetMin = new Vector2(inset, inset);
            faceRt.offsetMax = new Vector2(-inset, -inset);
            var faceImg = face.GetComponent<Image>();
            faceImg.sprite = UiFactory.SolidSprite;
            faceImg.color = PageBg;
            faceImg.raycastTarget = false;
            ApplyRounded(
                face,
                Mathf.Max(1f, radiusFigma - ModeHubFactory.BackBorder),
                331,
                Mathf.RoundToInt(heightFigma - ModeHubFactory.BackBorder * 2f));

            var caption = UiFactory.CreateFigmaLabel(
                face.transform, "Label", label, 17f, ExtraBold, Accent, TextAlignmentOptions.Center, 0.0996f);
            caption.enableWordWrapping = false;
            caption.overflowMode = TextOverflowModes.Overflow;
            UiFactory.Stretch(caption.rectTransform);

            var button = go.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            ModeCardChrome.ApplyBackOutline(button, PageBg);
            if (onClick != null)
                button.onClick.AddListener(onClick);
            return button;
        }

        private static void SetNestedLabel(Transform root, string label)
        {
            if (root == null)
                return;
            var tmp = root.GetComponentInChildren<TextMeshProUGUI>(true);
            if (tmp != null)
                tmp.text = label ?? string.Empty;
        }

        public static void SetButtonCaption(Button button, string text, float size, FontWeight weight, Color color)
        {
            if (button == null)
                return;
            var face = button.transform.Find("Face") ?? button.transform;
            var existing = face.Find("Label")?.GetComponent<TextMeshProUGUI>();
            if (existing != null)
            {
                existing.text = text ?? string.Empty;
                existing.color = color;
                return;
            }

            UiFactory.CreateFigmaLabel(face, "Label", text ?? string.Empty, size, weight, color, TextAlignmentOptions.Center);
        }

        public static Button CreateLabeledChip(
            Transform parent,
            string name,
            string title,
            string subtitle,
            float heightFigma,
            bool selected,
            UnityAction onClick,
            float titleSizeFigma = 0f,
            float radiusFigma = 16f)
        {
            // Always Neutral shell — selection tint is applied via PaintChip / ApplySelectedChip
            // (Primary vs Neutral prefab shells fought UiButtonPressMotion rest-face cache).
            var button = CreateShadowButton(
                parent,
                name,
                ShadowKind.Neutral,
                heightFigma,
                radiusFigma,
                onClick);
            var le = button.GetComponent<LayoutElement>() ?? button.gameObject.AddComponent<LayoutElement>();
            le.flexibleWidth = 1f;
            le.preferredWidth = -1f;
            le.minWidth = -1f;
            var h = UiFactory.FigmaPx(heightFigma);
            le.preferredHeight = h;
            le.minHeight = h;
            le.flexibleHeight = 0f;
            EnsureChipCopy(button.transform.Find("Face"), title, subtitle, selected, titleSizeFigma);
            PaintChip(button, selected, !string.IsNullOrEmpty(subtitle));
            return button;
        }

        private static void EnsureChipCopy(
            Transform faceTf,
            string title,
            string subtitle,
            bool selected,
            float titleSizeFigma)
        {
            if (faceTf == null)
                return;

            var col = faceTf.Find("Copy");
            if (col == null)
            {
                var colGo = new GameObject("Copy", typeof(RectTransform), typeof(VerticalLayoutGroup));
                colGo.layer = faceTf.gameObject.layer;
                colGo.transform.SetParent(faceTf, false);
                UiFactory.Stretch(colGo.GetComponent<RectTransform>());
                var layout = colGo.GetComponent<VerticalLayoutGroup>();
                layout.padding = new RectOffset(4, 4, 4, 4);
                layout.spacing = string.IsNullOrEmpty(subtitle) ? 0f : UiFactory.FigmaPx(-4f);
                layout.childAlignment = TextAnchor.MiddleCenter;
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                layout.childForceExpandWidth = true;
                layout.childForceExpandHeight = false;
                col = colGo.transform;
            }

            var titleColor = selected ? White : TextDark;
            var subColor = selected ? new Color(1f, 1f, 1f, 0.70f) : TextHint;
            var size = titleSizeFigma > 0f
                ? titleSizeFigma
                : (string.IsNullOrEmpty(subtitle) ? 14f : 20f);

            var titleLabel = col.Find("Title")?.GetComponent<TextMeshProUGUI>();
            if (titleLabel == null)
                titleLabel = UiFactory.CreateFigmaLabel(col, "Title", title, size, FontWeight.Heavy, titleColor, TextAlignmentOptions.Center);
            else
            {
                titleLabel.text = title ?? string.Empty;
                titleLabel.color = titleColor;
                titleLabel.fontSize = UiFactory.FigmaPx(size);
            }

            var subTf = col.Find("Subtitle");
            if (string.IsNullOrEmpty(subtitle))
            {
                if (subTf != null)
                    subTf.gameObject.SetActive(false);
                return;
            }

            if (subTf == null)
            {
                var sub = UiFactory.CreateFigmaLabel(
                    col, "Subtitle", subtitle, 9f, FontWeight.Bold, subColor, TextAlignmentOptions.Center, 0.2f);
                sub.characterSpacing = 2f;
            }
            else
            {
                subTf.gameObject.SetActive(true);
                var sub = subTf.GetComponent<TextMeshProUGUI>();
                if (sub != null)
                {
                    sub.text = subtitle;
                    sub.color = subColor;
                }
            }
        }

        public static void PaintChip(Button button, bool selected, bool withSubtitle)
        {
            if (button == null)
                return;

            var visual = button.GetComponent<LobbyShadowButtonVisual>();
            if (visual != null)
                visual.ApplySelectedChip(selected);
            else
            {
                var face = button.transform.Find("Face")?.GetComponent<Image>();
                var depth = button.transform.Find("DepthLedge")?.GetComponent<Image>();
                if (face != null)
                    face.color = selected ? AccentAlt : White;
                if (depth != null)
                    depth.color = selected ? AccentDepth : SoftDepthStrong;
            }

            var title = button.transform.Find("Face/Copy/Title")?.GetComponent<TextMeshProUGUI>();
            var sub = button.transform.Find("Face/Copy/Subtitle")?.GetComponent<TextMeshProUGUI>();
            if (title != null)
                title.color = selected ? White : TextDark;
            if (sub != null)
                sub.color = selected ? new Color(1f, 1f, 1f, 0.70f) : TextHint;
            else if (withSubtitle)
            {
                // no-op
            }
        }

        public static TMP_InputField CreateField(
            Transform parent,
            string name,
            string placeholder,
            float heightFigma,
            Color faceColor,
            float leftPadFigma = 20f,
            float rightPadFigma = 20f)
        {
            if (PreferPrefabs)
            {
                var prefab = UiPrefabCatalog.Active?.lobbyInputField;
                if (prefab != null)
                {
                    var go = UiFactory.InstantiateControl(prefab, parent, name);
                    var field = go.GetComponent<TMP_InputField>();
                    if (field != null)
                    {
                        ApplyFieldStyle(go, heightFigma, faceColor, leftPadFigma, rightPadFigma, placeholder);
                        return field;
                    }
                }
            }

            return CreateFieldProcedural(parent, name, placeholder, heightFigma, faceColor, leftPadFigma, rightPadFigma);
        }

        public static TMP_InputField CreateFieldProcedural(
            Transform parent,
            string name,
            string placeholder,
            float heightFigma,
            Color faceColor,
            float leftPadFigma = 20f,
            float rightPadFigma = 20f)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(TMP_InputField), typeof(LayoutElement));
            if (parent != null)
            {
                root.layer = parent.gameObject.layer;
                root.transform.SetParent(parent, false);
            }
            var height = UiFactory.FigmaPx(heightFigma);
            var le = root.GetComponent<LayoutElement>();
            le.preferredWidth = -1f;
            le.minWidth = -1f;
            le.preferredHeight = height;
            le.minHeight = height;
            le.flexibleWidth = 1f;
            le.flexibleHeight = 0f;

            // Hit target stays nearly clear — opaque Face sits above SoftDepth (same stack as shadow buttons).
            // If SoftDepth is a child over the root Image, the fill reads as gray/cream instead of Figma white.
            var hit = root.GetComponent<Image>();
            hit.sprite = UiFactory.SolidSprite;
            hit.color = new Color(1f, 1f, 1f, 0.001f);
            hit.raycastTarget = true;

            var faceImg = EnsureFieldFace(root.transform, faceColor, heightFigma);
            var area = EnsureFieldTextArea(root.transform, leftPadFigma, rightPadFigma);

            var text = UiFactory.CreateFigmaLabel(
                area, "Text", string.Empty, 16f, FontWeight.Bold, TextDark, TextAlignmentOptions.MidlineLeft);
            text.raycastTarget = false;
            StretchFill(text.rectTransform);

            var hint = UiFactory.CreateFigmaLabel(
                area, "Placeholder", placeholder ?? string.Empty, 16f, FontWeight.Bold, TextPlaceholder,
                TextAlignmentOptions.MidlineLeft);
            hint.raycastTarget = false;
            StretchFill(hint.rectTransform);

            var field = root.GetComponent<TMP_InputField>();
            ApplyFieldFaceColors(field, faceImg, faceColor);
            ConfigureInputField(field, area.GetComponent<RectTransform>(), text, hint);
            return field;
        }

        private static void ApplyFieldStyle(
            GameObject root,
            float heightFigma,
            Color faceColor,
            float leftPadFigma,
            float rightPadFigma,
            string placeholder)
        {
            var height = UiFactory.FigmaPx(heightFigma);
            var le = root.GetComponent<LayoutElement>() ?? root.AddComponent<LayoutElement>();
            le.preferredWidth = -1f;
            le.minWidth = -1f;
            le.preferredHeight = height;
            le.minHeight = height;
            le.flexibleWidth = 1f;
            le.flexibleHeight = 0f;

            var hit = root.GetComponent<Image>();
            if (hit != null)
            {
                hit.sprite = UiFactory.SolidSprite;
                hit.color = new Color(1f, 1f, 1f, 0.001f);
                hit.raycastTarget = true;
            }

            var faceImg = EnsureFieldFace(root.transform, faceColor, heightFigma);

            // Prefab may have Text/Placeholder as direct children — move into a padded Text Area
            // so the caret lines up with the placeholder (viewport !== root).
            var text = root.transform.Find("Text Area/Text")?.GetComponent<TextMeshProUGUI>()
                ?? root.transform.Find("Face/Text Area/Text")?.GetComponent<TextMeshProUGUI>()
                ?? root.transform.Find("Text")?.GetComponent<TextMeshProUGUI>();
            var hint = root.transform.Find("Text Area/Placeholder")?.GetComponent<TextMeshProUGUI>()
                ?? root.transform.Find("Face/Text Area/Placeholder")?.GetComponent<TextMeshProUGUI>()
                ?? root.transform.Find("Placeholder")?.GetComponent<TextMeshProUGUI>();
            var area = EnsureFieldTextArea(root.transform, leftPadFigma, rightPadFigma);
            if (text != null && text.transform.parent != area)
                text.transform.SetParent(area, false);
            if (hint != null && hint.transform.parent != area)
                hint.transform.SetParent(area, false);

            if (text != null)
                StretchFill(text.rectTransform);
            if (hint != null)
            {
                hint.text = placeholder ?? string.Empty;
                StretchFill(hint.rectTransform);
            }

            var field = root.GetComponent<TMP_InputField>();
            if (field != null)
            {
                ApplyFieldFaceColors(field, faceImg, faceColor);
                ConfigureInputField(field, area.GetComponent<RectTransform>(), text, hint);
            }
        }

        /// <summary>
        /// Opaque fill above SoftDepth. Draw order: DepthLedge → Face → Text Area.
        /// </summary>
        private static Image EnsureFieldFace(Transform root, Color faceColor, float heightFigma)
        {
            var existing = root.Find("Face");
            var faceGo = existing != null
                ? existing.gameObject
                : new GameObject("Face", typeof(RectTransform), typeof(Image));
            faceGo.layer = root.gameObject.layer;
            if (existing == null)
                faceGo.transform.SetParent(root, false);

            UiFactory.Stretch(faceGo.GetComponent<RectTransform>());
            var faceImg = faceGo.GetComponent<Image>() ?? faceGo.AddComponent<Image>();
            faceImg.sprite = UiFactory.SolidSprite;
            faceImg.color = faceColor;
            faceImg.raycastTarget = false;
            ApplyRounded(faceGo, 16f, 335, Mathf.RoundToInt(heightFigma));

            var depth = root.Find("DepthLedge");
            if (depth != null)
                faceGo.transform.SetSiblingIndex(depth.GetSiblingIndex() + 1);
            else
                faceGo.transform.SetAsFirstSibling();

            return faceImg;
        }

        private static void ApplyFieldFaceColors(TMP_InputField field, Image face, Color faceColor)
        {
            if (face != null)
                face.color = faceColor;
            if (field == null)
                return;
            // ColorTint multiplies graphic color each frame — lock the face to the intended fill.
            field.transition = Selectable.Transition.None;
            field.targetGraphic = face;
            var colors = field.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.pressedColor = Color.white;
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(1f, 1f, 1f, 0.5f);
            field.colors = colors;
        }

        private static Transform EnsureFieldTextArea(Transform root, float leftPadFigma, float rightPadFigma)
        {
            var existing = root.Find("Text Area");
            var areaGo = existing != null
                ? existing.gameObject
                : new GameObject("Text Area", typeof(RectTransform));
            areaGo.layer = root.gameObject.layer;
            if (existing == null)
                areaGo.transform.SetParent(root, false);

            // DepthLedge → Face → Text Area (SoftDepth must stay behind the opaque white Face).
            var face = root.Find("Face");
            var depth = root.Find("DepthLedge");
            if (face != null)
                areaGo.transform.SetSiblingIndex(face.GetSiblingIndex() + 1);
            else if (depth != null)
                areaGo.transform.SetSiblingIndex(depth.GetSiblingIndex() + 1);

            var rt = areaGo.GetComponent<RectTransform>();
            UiFactory.Stretch(rt);
            rt.offsetMin = new Vector2(UiFactory.FigmaPx(leftPadFigma), UiFactory.FigmaPx(6f));
            rt.offsetMax = new Vector2(-UiFactory.FigmaPx(rightPadFigma), -UiFactory.FigmaPx(6f));
            return areaGo.transform;
        }

        private static void StretchFill(RectTransform rt)
        {
            if (rt == null)
                return;
            UiFactory.Stretch(rt);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = Vector2.zero;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void ConfigureInputField(
            TMP_InputField field,
            RectTransform viewport,
            TextMeshProUGUI text,
            TextMeshProUGUI placeholder)
        {
            if (field == null)
                return;
            field.textViewport = viewport;
            if (text != null)
            {
                field.textComponent = text;
                text.margin = Vector4.zero;
                text.enableWordWrapping = false;
                text.overflowMode = TextOverflowModes.Overflow;
                text.richText = false;
            }

            if (placeholder != null)
            {
                field.placeholder = placeholder;
                placeholder.margin = Vector4.zero;
                placeholder.enableWordWrapping = false;
                placeholder.overflowMode = TextOverflowModes.Overflow;
                placeholder.richText = false;
            }

            if (viewport != null && viewport.GetComponent<RectMask2D>() == null)
                viewport.gameObject.AddComponent<RectMask2D>();

            field.lineType = TMP_InputField.LineType.SingleLine;
            // TMP scales caretWidth by font lineHeight — keep 1 so the bar stays thin.
            field.caretWidth = 1;
            field.customCaretColor = true;
            field.caretColor = TextDark;
            WireInputFieldFocusChrome(field, text, placeholder);
        }

        /// <summary>
        /// TMP can shift the Text rect on focus while Placeholder stays put, so the caret
        /// visually sits on top of the placeholder. Hide placeholder while focused and
        /// reset text scroll offset so the caret stays at the padded start.
        /// </summary>
        private static void WireInputFieldFocusChrome(
            TMP_InputField field,
            TextMeshProUGUI text,
            TextMeshProUGUI placeholder)
        {
            if (field == null)
                return;

            if (field.GetComponent<LobbyInputFocusChrome>() != null)
                return;

            var chrome = field.gameObject.AddComponent<LobbyInputFocusChrome>();
            chrome.Bind(field, text, placeholder);
        }

        public static Toggle CreatePillToggle(Transform parent, string name, string caption, bool on)
        {
            if (PreferPrefabs)
            {
                var prefab = UiPrefabCatalog.Active?.lobbyPillToggle;
                if (prefab != null)
                {
                    var go = UiFactory.InstantiateControl(prefab, parent, name);
                    var fromPrefab = go.GetComponent<Toggle>();
                    if (fromPrefab != null)
                    {
                        var prefabCaption = go.transform.Find("Row/Caption")?.GetComponent<TextMeshProUGUI>();
                        if (prefabCaption != null)
                            prefabCaption.text = caption ?? string.Empty;
                        fromPrefab.onValueChanged.RemoveAllListeners();
                        var prefabBorder = go.transform.Find("Row/Box/Border")?.GetComponent<Image>();
                        var prefabMark = go.transform.Find("Row/Box/Check")?.gameObject;
                        fromPrefab.onValueChanged.AddListener(value => ApplyPillMark(prefabBorder, prefabMark, value));
                        fromPrefab.SetIsOnWithoutNotify(on);
                        ApplyPillMark(prefabBorder, prefabMark, on);
                        FitPillToggleInRow(fromPrefab);
                        return fromPrefab;
                    }
                }
            }

            var root = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Toggle), typeof(LayoutElement));
            if (parent != null)
            {
                root.layer = parent.gameObject.layer;
                root.transform.SetParent(parent, false);
            }
            var le = root.GetComponent<LayoutElement>();
            le.preferredHeight = UiFactory.FigmaPx(40f);
            le.minHeight = le.preferredHeight;
            le.flexibleWidth = 1f;

            var bg = root.GetComponent<Image>();
            bg.sprite = UiFactory.SolidSprite;
            bg.color = FieldBg;
            bg.raycastTarget = true;
            ApplyRounded(root, 999f, 280, 40, true);

            var row = new GameObject("Row", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.layer = root.layer;
            row.transform.SetParent(root.transform, false);
            UiFactory.Stretch(row.GetComponent<RectTransform>());
            var h = row.GetComponent<HorizontalLayoutGroup>();
            h.padding = new RectOffset(
                Mathf.RoundToInt(UiFactory.FigmaPx(12f)),
                Mathf.RoundToInt(UiFactory.FigmaPx(12f)),
                Mathf.RoundToInt(UiFactory.FigmaPx(10f)),
                Mathf.RoundToInt(UiFactory.FigmaPx(10f)));
            h.spacing = UiFactory.FigmaPx(8f);
            h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = false;

            var boxSize = UiFactory.FigmaPx(20f);
            var box = new GameObject("Box", typeof(RectTransform), typeof(LayoutElement));
            box.layer = root.layer;
            box.transform.SetParent(row.transform, false);
            var boxRt = box.GetComponent<RectTransform>();
            boxRt.sizeDelta = new Vector2(boxSize, boxSize);
            var boxLe = box.GetComponent<LayoutElement>();
            boxLe.preferredWidth = boxSize;
            boxLe.preferredHeight = boxSize;
            boxLe.minWidth = boxSize;
            boxLe.minHeight = boxSize;
            boxLe.flexibleWidth = 0f;
            boxLe.flexibleHeight = 0f;

            var border = new GameObject("Border", typeof(RectTransform), typeof(Image));
            border.layer = root.layer;
            border.transform.SetParent(box.transform, false);
            var borderRt = border.GetComponent<RectTransform>();
            borderRt.anchorMin = Vector2.zero;
            borderRt.anchorMax = Vector2.one;
            borderRt.offsetMin = Vector2.zero;
            borderRt.offsetMax = Vector2.zero;
            var borderImg = border.GetComponent<Image>();
            borderImg.sprite = UiFactory.SolidSprite;
            borderImg.raycastTarget = false;
            ApplyRounded(border, 4f, 20, 20);

            var face = new GameObject("Face", typeof(RectTransform), typeof(Image));
            face.layer = root.layer;
            face.transform.SetParent(box.transform, false);
            var faceRt = face.GetComponent<RectTransform>();
            var inset = UiFactory.FigmaPx(2f);
            faceRt.anchorMin = Vector2.zero;
            faceRt.anchorMax = Vector2.one;
            faceRt.offsetMin = new Vector2(inset, inset);
            faceRt.offsetMax = new Vector2(-inset, -inset);
            var faceImg = face.GetComponent<Image>();
            faceImg.sprite = UiFactory.SolidSprite;
            faceImg.color = White;
            faceImg.raycastTarget = false;
            ApplyRounded(face, 2f, 16, 16);

            var mark = new GameObject("Check", typeof(RectTransform), typeof(Image));
            mark.layer = root.layer;
            mark.transform.SetParent(box.transform, false);
            var markRt = mark.GetComponent<RectTransform>();
            markRt.anchorMin = new Vector2(0.5f, 0.5f);
            markRt.anchorMax = new Vector2(0.5f, 0.5f);
            markRt.sizeDelta = new Vector2(UiFactory.FigmaPx(12f), UiFactory.FigmaPx(12f));
            var markImg = mark.GetComponent<Image>();
            markImg.sprite = UiFactory.SolidSprite;
            markImg.color = AccentAlt;
            markImg.raycastTarget = false;
            ApplyRounded(mark, 1f, 12, 12);

            var captionLabel = UiFactory.CreateFigmaLabel(
                row.transform, "Caption", caption, 14f, FontWeight.Bold, TextDark, TextAlignmentOptions.MidlineLeft, 0.05f);
            captionLabel.enableWordWrapping = false;
            captionLabel.overflowMode = TextOverflowModes.Ellipsis;
            var captionLe = captionLabel.gameObject.AddComponent<LayoutElement>();
            captionLe.flexibleWidth = 1f;
            captionLe.minWidth = 0f;
            captionLe.preferredHeight = UiFactory.FigmaPx(20f);

            var toggle = root.GetComponent<Toggle>();
            toggle.targetGraphic = bg;
            toggle.graphic = null;
            toggle.toggleTransition = Toggle.ToggleTransition.None;
            toggle.onValueChanged.AddListener(value => ApplyPillMark(borderImg, mark, value));
            toggle.SetIsOnWithoutNotify(on);
            ApplyPillMark(borderImg, mark, on);
            return toggle;
        }

        /// <summary>Share width in a horizontal filter row; caption ellipsizes when tight.</summary>
        public static void FitPillToggleInRow(Toggle toggle)
        {
            if (toggle == null)
                return;
            var le = toggle.GetComponent<LayoutElement>() ?? toggle.gameObject.AddComponent<LayoutElement>();
            le.flexibleWidth = 1f;
            le.minWidth = UiFactory.FigmaPx(96f);
            le.preferredHeight = UiFactory.FigmaPx(40f);
            le.minHeight = le.preferredHeight;

            var row = toggle.transform.Find("Row")?.GetComponent<HorizontalLayoutGroup>();
            if (row != null)
            {
                row.childControlWidth = true;
                row.childControlHeight = true;
                row.childForceExpandWidth = false;
                row.childForceExpandHeight = false;
            }

            var caption = toggle.transform.Find("Row/Caption")?.GetComponent<TextMeshProUGUI>();
            if (caption == null)
                return;
            caption.enableWordWrapping = false;
            caption.overflowMode = TextOverflowModes.Ellipsis;
            var captionLe = caption.GetComponent<LayoutElement>() ?? caption.gameObject.AddComponent<LayoutElement>();
            captionLe.flexibleWidth = 1f;
            captionLe.minWidth = 0f;
            captionLe.preferredHeight = UiFactory.FigmaPx(20f);
        }

        private static void ApplyPillMark(Image border, GameObject mark, bool on)
        {
            if (border != null)
                border.color = on ? AccentAlt : BorderMuted;
            if (mark != null)
                mark.SetActive(on);
        }

        public static Image CreateProgressBar(Transform parent, float fill01)
        {
            var track = new GameObject("Progress", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            track.layer = parent.gameObject.layer;
            track.transform.SetParent(parent, false);
            var le = track.GetComponent<LayoutElement>();
            le.preferredWidth = UiFactory.FigmaPx(80f);
            le.preferredHeight = UiFactory.FigmaPx(6f);
            le.minWidth = le.preferredWidth;
            le.minHeight = le.preferredHeight;
            var trackImg = track.GetComponent<Image>();
            trackImg.sprite = UiFactory.SolidSprite;
            trackImg.color = ProgressTrack;
            trackImg.raycastTarget = false;
            ApplyRounded(track, 999f, 80, 6, true);

            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.layer = track.layer;
            fill.transform.SetParent(track.transform, false);
            var fillRt = fill.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = new Vector2(Mathf.Clamp01(fill01), 1f);
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            var fillImg = fill.GetComponent<Image>();
            fillImg.sprite = UiFactory.SolidSprite;
            fillImg.color = AccentAlt;
            fillImg.raycastTarget = false;
            return fillImg;
        }

        public static void SetProgress(Image fill, float fill01, bool fullDisabled)
        {
            if (fill == null)
                return;
            var rt = fill.rectTransform;
            rt.anchorMax = new Vector2(Mathf.Clamp01(fill01), 1f);
            fill.color = fullDisabled ? TextMuted : AccentAlt;
            var track = fill.transform.parent?.GetComponent<Image>();
            if (track != null)
                track.color = fullDisabled ? BorderMuted : ProgressTrack;
        }
    }

    /// <summary>
    /// Hides placeholder while focused and resets TMP text scroll so caret stays at the start.
    /// </summary>
    [DisallowMultipleComponent]
    internal sealed class LobbyInputFocusChrome : MonoBehaviour
    {
        private TMP_InputField _field;
        private TextMeshProUGUI _text;
        private TextMeshProUGUI _placeholder;
        private Color _placeholderRestColor;

        public void Bind(TMP_InputField field, TextMeshProUGUI text, TextMeshProUGUI placeholder)
        {
            _field = field;
            _text = text;
            _placeholder = placeholder;
            _placeholderRestColor = placeholder != null ? placeholder.color : default;
            if (_field == null)
                return;
            _field.onSelect.AddListener(OnSelect);
            _field.onDeselect.AddListener(OnDeselect);
        }

        private void OnDestroy()
        {
            if (_field == null)
                return;
            _field.onSelect.RemoveListener(OnSelect);
            _field.onDeselect.RemoveListener(OnDeselect);
        }

        private void OnSelect(string _)
        {
            if (_text != null)
                _text.rectTransform.anchoredPosition = Vector2.zero;
            SetPlaceholderVisible(false);
        }

        private void OnDeselect(string _)
        {
            if (_text != null)
                _text.rectTransform.anchoredPosition = Vector2.zero;
            SetPlaceholderVisible(_field == null || string.IsNullOrEmpty(_field.text));
        }

        private void SetPlaceholderVisible(bool visible)
        {
            if (_placeholder == null)
                return;
            var c = _placeholderRestColor;
            c.a = visible ? _placeholderRestColor.a : 0f;
            _placeholder.color = c;
        }
    }
}
