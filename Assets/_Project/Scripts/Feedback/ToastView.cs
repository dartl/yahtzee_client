using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Yahtzee.UI;

namespace Yahtzee.Feedback
{
    /// <summary>
    /// Figma Toast (343 wide, r16 scaled). Height follows text (max 30% screen).
    /// Uses Unity UI.Text — TMP weight/fallback SubMeshUI stays inactive under the
    /// nested overlay Canvas, which made toast copy invisible.
    /// </summary>
    public sealed class ToastView : MonoBehaviour
    {
        public const float AutoHideSeconds = 3f;

        private const float DesignWidth = 343f;
        private const float MinDesignHeight = 58f;
        private const float CornerRadius = 16f;
        private const float IconSize = 24f;
        private const float BottomLift = 112f;
        private const float PadX = 16f;
        private const float PadY = 16f;
        private const float Gap = 12f;
        private const float FontDesignPx = 15f;
        private const float FontMinDesignPx = 12f;
        private const float MaxScreenFraction = 0.3f;
        private const float HaloExpandDesign = 14f;
        private const int HaloBuildVersion = 5;

        private static readonly Color Face = Hex(0xFDFDF9);
        private static readonly Color Border = Hex(0xEBE8E0);
        private static readonly Color TextColor = Hex(0x1A1A1A);

        private static Sprite _featheredHaloSprite;
        private static int _featheredHaloVersion;

        [SerializeField] private int buildVersion;
        [SerializeField] private Image faceImage;
        [SerializeField] private Image haloImage;
        [SerializeField] private Image iconImage;
        [SerializeField] private RectTransform iconRect;
        [SerializeField] private Text messageLabel;
        [SerializeField] private RectTransform messageRect;
        [SerializeField] private Button dismissButton;
        private float _dismissibleAt;

        public void Bind(string message, ToastKind kind, UnityAction onDismiss)
        {
            EnsureBuilt(force: false);
            ApplyKind(kind);
            ApplyMessage(message ?? string.Empty);
            _dismissibleAt = Time.unscaledTime + 0.45f;

            if (dismissButton == null)
                return;

            dismissButton.onClick.RemoveAllListeners();
            if (onDismiss != null)
            {
                dismissButton.onClick.AddListener(() =>
                {
                    if (Time.unscaledTime < _dismissibleAt)
                        return;

                    onDismiss();
                });
            }
        }

        public static ToastView Create(Transform parent)
        {
            var root = new GameObject("Toast", typeof(RectTransform), typeof(ToastView), typeof(Button));
            root.layer = parent != null ? parent.gameObject.layer : 5;
            root.transform.SetParent(parent, false);

            var view = root.GetComponent<ToastView>();
            view.EnsureBuilt(force: true);
            EnsureOverlayCanvas(root);
            return view;
        }

        public static void EnsureOverlayCanvas(GameObject toastRoot)
        {
            if (toastRoot == null)
                return;

            var canvas = toastRoot.GetComponent<Canvas>();
            if (canvas == null)
                canvas = toastRoot.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 5000;
            if (toastRoot.GetComponent<GraphicRaycaster>() == null)
                toastRoot.AddComponent<GraphicRaycaster>();
        }

        private void EnsureBuilt(bool force)
        {
            var needsRebuild = force
                || buildVersion != HaloBuildVersion
                || faceImage == null
                || haloImage == null
                || messageLabel == null
                || messageRect == null
                || iconRect == null
                || iconImage == null;

            if (needsRebuild)
                RebuildChrome();

            ApplyRootFrame(UiFactory.FigmaPx(MinDesignHeight));
        }

        private void RebuildChrome()
        {
            for (var i = transform.childCount - 1; i >= 0; i--)
                DestroyImmediate(transform.GetChild(i).gameObject);

            faceImage = null;
            haloImage = null;
            iconImage = null;
            iconRect = null;
            messageLabel = null;
            messageRect = null;

            var expand = UiFactory.FigmaPx(HaloExpandDesign);
            haloImage = CreateImage("Halo", Color.white);
            haloImage.sprite = CreateFeatheredHaloSprite();
            haloImage.type = Image.Type.Sliced;
            haloImage.pixelsPerUnitMultiplier = 1f;
            haloImage.color = new Color(0.12f, 0.1f, 0.08f, 0.18f);
            haloImage.raycastTarget = false;
            var haloRect = haloImage.rectTransform;
            haloRect.anchorMin = Vector2.zero;
            haloRect.anchorMax = Vector2.one;
            haloRect.offsetMin = new Vector2(-expand, -expand);
            haloRect.offsetMax = new Vector2(expand, expand);

            faceImage = CreateImage("Face", Face);
            Stretch(faceImage.rectTransform);
            ApplyFaceRound(MinDesignHeight);
            var outline = faceImage.gameObject.AddComponent<Outline>();
            outline.effectColor = Border;
            outline.effectDistance = new Vector2(1f, -1f);
            outline.useGraphicAlpha = true;

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.layer = gameObject.layer;
            iconGo.transform.SetParent(faceImage.transform, false);
            iconRect = (RectTransform)iconGo.transform;
            iconImage = iconGo.GetComponent<Image>();
            iconImage.color = Color.white;
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;

            messageLabel = CreateToastLabel(faceImage.transform);
            messageRect = messageLabel.rectTransform;
            messageLabel.transform.SetAsLastSibling();

            dismissButton = GetComponent<Button>();
            if (dismissButton == null)
                dismissButton = gameObject.AddComponent<Button>();
            dismissButton.transition = Selectable.Transition.None;
            dismissButton.targetGraphic = faceImage;
            var colors = dismissButton.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.96f, 0.95f, 0.92f, 1f);
            colors.selectedColor = Color.white;
            dismissButton.colors = colors;

            buildVersion = HaloBuildVersion;
            ApplyKind(ToastKind.Info);
        }

        private void ApplyRootFrame(float heightPx)
        {
            var root = (RectTransform)transform;
            root.anchorMin = new Vector2(0.5f, 0f);
            root.anchorMax = new Vector2(0.5f, 0f);
            root.pivot = new Vector2(0.5f, 0f);
            root.anchoredPosition = new Vector2(0f, UiFactory.FigmaPx(BottomLift));
            root.sizeDelta = new Vector2(UiFactory.FigmaPx(DesignWidth), heightPx);
            root.localScale = Vector3.one;
        }

        private void ApplyMessage(string message)
        {
            if (messageLabel == null || messageRect == null)
                return;

            message = SanitizeMessage(message);

            var width = UiFactory.FigmaPx(DesignWidth);
            var padX = UiFactory.FigmaPx(PadX);
            var padY = UiFactory.FigmaPx(PadY);
            var gap = UiFactory.FigmaPx(Gap);
            var icon = UiFactory.FigmaPx(IconSize);
            var textWidth = Mathf.Max(48f, width - padX * 2f - icon - gap);
            var minH = UiFactory.FigmaPx(MinDesignHeight);
            var maxH = ResolveMaxHeight();
            var maxTextH = Mathf.Max(icon, maxH - padY * 2f);

            var fontMax = Mathf.RoundToInt(UiFactory.FigmaPx(FontDesignPx));
            var fontMin = Mathf.RoundToInt(UiFactory.FigmaPx(FontMinDesignPx));
            var fontSize = fontMax;
            StyleToastLabel(messageLabel, message, fontSize);

            var textH = MeasureTextHeight(messageLabel, textWidth, fontSize);
            if (textH > maxTextH + 0.5f)
            {
                var lo = fontMin;
                var hi = fontMax;
                fontSize = fontMin;
                for (var i = 0; i < 10; i++)
                {
                    var mid = (lo + hi) / 2;
                    StyleToastLabel(messageLabel, message, mid);
                    var h = MeasureTextHeight(messageLabel, textWidth, mid);
                    if (h <= maxTextH)
                    {
                        fontSize = mid;
                        textH = h;
                        lo = mid + 1;
                    }
                    else
                    {
                        hi = mid - 1;
                    }
                }

                StyleToastLabel(messageLabel, message, fontSize);
                textH = MeasureTextHeight(messageLabel, textWidth, fontSize);
                if (textH > maxTextH)
                    textH = maxTextH;
            }

            var contentH = Mathf.Max(icon, textH);
            var toastH = Mathf.Clamp(contentH + padY * 2f, minH, maxH);
            ApplyRootFrame(toastH);
            LayoutChrome(toastH);
            PlaceChildren(padX, padY, gap, icon, textWidth, Mathf.Min(textH, toastH - padY * 2f), toastH);
            messageLabel.transform.SetAsLastSibling();
        }

        private static Text CreateToastLabel(Transform parent)
        {
            var go = new GameObject("Message", typeof(RectTransform), typeof(Text));
            go.layer = parent != null ? parent.gameObject.layer : 5;
            go.transform.SetParent(parent, false);
            var label = go.GetComponent<Text>();
            StyleToastLabel(label, string.Empty, Mathf.RoundToInt(UiFactory.FigmaPx(FontDesignPx)));
            return label;
        }

        private static void StyleToastLabel(Text label, string message, int fontSize)
        {
            if (label == null)
                return;

            label.font = UiFactory.Font;
            label.text = message ?? string.Empty;
            label.color = TextColor;
            label.fontSize = Mathf.Max(8, fontSize);
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleLeft;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.resizeTextForBestFit = false;
            label.supportRichText = false;
            label.raycastTarget = false;
            label.lineSpacing = 1f;
        }

        private static float MeasureTextHeight(Text label, float textWidth, int fontSize)
        {
            if (label == null)
                return fontSize * 1.3f;

            var settings = label.GetGenerationSettings(new Vector2(textWidth, 0f));
            settings.fontSize = fontSize;
            settings.generateOutOfBounds = true;
            settings.horizontalOverflow = HorizontalWrapMode.Wrap;
            settings.verticalOverflow = VerticalWrapMode.Overflow;
            settings.scaleFactor = 1f;
            var height = label.cachedTextGeneratorForLayout.GetPreferredHeight(label.text, settings);
            // Generator returns size in local units already for UI Text.
            return Mathf.Max(fontSize * 1.25f, height);
        }

        private static string SanitizeMessage(string message)
        {
            if (string.IsNullOrEmpty(message))
                return string.Empty;

            var cleaned = message.Replace("\0", string.Empty).Trim();
            if (cleaned.Length > 280)
                cleaned = cleaned.Substring(0, 277) + "...";
            return cleaned;
        }

        private void PlaceChildren(
            float padX,
            float padY,
            float gap,
            float icon,
            float textWidth,
            float textH,
            float toastH)
        {
            if (iconRect != null)
            {
                iconRect.anchorMin = new Vector2(0f, 0.5f);
                iconRect.anchorMax = new Vector2(0f, 0.5f);
                iconRect.pivot = new Vector2(0f, 0.5f);
                iconRect.sizeDelta = new Vector2(icon, icon);
                iconRect.anchoredPosition = new Vector2(padX, 0f);
            }

            if (messageRect == null)
                return;

            var available = toastH - padY * 2f;
            var y = padY;
            if (textH < available - 1f)
                y = padY + (available - textH) * 0.5f;

            messageRect.anchorMin = new Vector2(0f, 0f);
            messageRect.anchorMax = new Vector2(0f, 0f);
            messageRect.pivot = new Vector2(0f, 0f);
            messageRect.sizeDelta = new Vector2(textWidth, Mathf.Max(textH, icon));
            messageRect.anchoredPosition = new Vector2(padX + icon + gap, y);
            messageRect.SetAsLastSibling();
        }

        private void LayoutChrome(float heightPx)
        {
            var designH = Mathf.Max(MinDesignHeight, heightPx / UiFactory.FigmaPx(1f));
            ApplyFaceRound(designH);
        }

        private void ApplyFaceRound(float designHeight)
        {
            if (faceImage == null)
                return;

            // Scale radius into canvas units — raw 16px looks square after FigmaPx layout scale.
            var radiusCanvas = UiFactory.FigmaPx(CornerRadius);
            var atlasW = Mathf.Max(64, Mathf.RoundToInt(UiFactory.FigmaPx(DesignWidth)));
            var atlasH = Mathf.Max(64, Mathf.RoundToInt(UiFactory.FigmaPx(Mathf.Max(MinDesignHeight, designHeight))));
            UiFactory.EnsureRoundedImage(faceImage.gameObject).Configure(radiusCanvas, atlasW, atlasH, false);
        }

        private float ResolveMaxHeight()
        {
            var parent = transform.parent as RectTransform;
            if (parent != null && parent.rect.height > 1f)
                return parent.rect.height * MaxScreenFraction;

            var canvas = GetComponentInParent<Canvas>();
            if (canvas != null)
            {
                var rootCanvas = canvas.rootCanvas != null ? canvas.rootCanvas : canvas;
                if (rootCanvas == canvas && transform.parent != null)
                {
                    var parentCanvas = transform.parent.GetComponentInParent<Canvas>();
                    if (parentCanvas != null)
                        rootCanvas = parentCanvas.rootCanvas != null ? parentCanvas.rootCanvas : parentCanvas;
                }

                var rootRect = rootCanvas.transform as RectTransform;
                if (rootRect != null && rootRect.rect.height > 1f)
                    return rootRect.rect.height * MaxScreenFraction;
            }

            return Mathf.Max(200f, Screen.height * MaxScreenFraction);
        }

        private void ApplyKind(ToastKind kind)
        {
            if (iconImage == null)
                return;

            string path;
            switch (kind)
            {
                case ToastKind.Warning:
                    path = "UI/Game/Icons/toast_warning";
                    break;
                case ToastKind.Error:
                    path = "UI/Game/Icons/toast_error";
                    break;
                default:
                    path = "UI/Game/Icons/toast_info";
                    break;
            }

            iconImage.sprite = LoadSprite(path);
            iconImage.color = Color.white;
            iconImage.enabled = iconImage.sprite != null;
        }

        private static Sprite LoadSprite(string resourcePath)
        {
            var sprites = Resources.LoadAll<Sprite>(resourcePath);
            if (sprites != null && sprites.Length > 0 && sprites[0] != null)
                return sprites[0];

            return Resources.Load<Sprite>(resourcePath);
        }

        private Image CreateImage(string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = gameObject.layer;
            go.transform.SetParent(transform, false);
            var image = go.GetComponent<Image>();
            image.sprite = UiFactory.SolidSprite;
            image.type = Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = name == "Face";
            return image;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static Sprite CreateFeatheredHaloSprite()
        {
            if (_featheredHaloSprite != null && _featheredHaloVersion == HaloBuildVersion)
                return _featheredHaloSprite;

            _featheredHaloSprite = null;
            _featheredHaloVersion = HaloBuildVersion;

            const int width = 160;
            const int height = 80;
            const int radius = 20;
            const int feather = 34;
            const float ppu = 100f;
            const float peakAlpha = 0.4f;

            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[width * height];

            var innerW = width - feather * 2;
            var innerH = height - feather * 2;
            var ox = feather;
            var oy = feather;

            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var dist = DistanceOutsideRoundRect(x + 0.5f, y + 0.5f, ox, oy, innerW, innerH, radius);
                    float alpha;
                    if (dist <= 0f)
                        alpha = peakAlpha * 0.3f;
                    else if (dist >= feather)
                        alpha = 0f;
                    else
                    {
                        var t = 1f - dist / feather;
                        alpha = peakAlpha * (t * t * t * t);
                    }

                    var a = (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255f);
                    pixels[y * width + x] = new Color32(255, 255, 255, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            var border = new Vector4(feather + radius, feather + radius, feather + radius, feather + radius);
            _featheredHaloSprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, width, height),
                new Vector2(0.5f, 0.5f),
                ppu,
                0,
                SpriteMeshType.FullRect,
                border);
            return _featheredHaloSprite;
        }

        private static float DistanceOutsideRoundRect(
            float px,
            float py,
            float ox,
            float oy,
            float w,
            float h,
            float radius)
        {
            if (px >= ox + radius && px <= ox + w - radius && py >= oy && py <= oy + h)
                return -1f;
            if (py >= oy + radius && py <= oy + h - radius && px >= ox && px <= ox + w)
                return -1f;

            float dx;
            float dy;
            if (px < ox + radius && py < oy + radius)
            {
                dx = px - (ox + radius);
                dy = py - (oy + radius);
                return Mathf.Sqrt(dx * dx + dy * dy) - radius;
            }

            if (px > ox + w - radius && py < oy + radius)
            {
                dx = px - (ox + w - radius);
                dy = py - (oy + radius);
                return Mathf.Sqrt(dx * dx + dy * dy) - radius;
            }

            if (px < ox + radius && py > oy + h - radius)
            {
                dx = px - (ox + radius);
                dy = py - (oy + h - radius);
                return Mathf.Sqrt(dx * dx + dy * dy) - radius;
            }

            if (px > ox + w - radius && py > oy + h - radius)
            {
                dx = px - (ox + w - radius);
                dy = py - (oy + h - radius);
                return Mathf.Sqrt(dx * dx + dy * dy) - radius;
            }

            if (px < ox)
                return ox - px;
            if (px > ox + w)
                return px - (ox + w);
            if (py < oy)
                return oy - py;
            if (py > oy + h)
                return py - (oy + h);

            return -1f;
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
