using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Yahtzee.Localization;

namespace Yahtzee.UI
{
    /// <summary>
    /// Figma «Button / Записать» (71:5) — orange vertical gradient, terracotta depth, soft orange glow.
    /// Width is applied separately via <see cref="ApplySheetWidthLayout"/> so the bloom can sit outside the face.
    /// </summary>
    public static class CommitButtonChrome
    {
        // Figma Background: gradient-to-b from #FFA94D → #F57C1F
        public static readonly Color FaceTop = new Color(1.0000f, 0.6627f, 0.3020f, 1f);      // #FFA94D
        public static readonly Color FaceBottom = new Color(0.9608f, 0.4863f, 0.1216f, 1f);   // #F57C1F
        public static readonly Color Depth = new Color(0.7608f, 0.3412f, 0.0588f, 1f);         // #C2570F
        // Soft orange bloom — alpha kept moderate; falloff lives in the sprite, not a hard pill.
        public static readonly Color SoftGlowTint = new Color(1.0000f, 0.6627f, 0.3020f, 0.55f);
        public static readonly Color LabelColor = Color.white;

        public const float CornerRadius = 16f;
        public const float DepthPx = 4f;
        public const float LabelSizePx = 20f;
        public const float ButtonHeightPx = 56f;
        public const float BottomPadPx = 8f;
        // Total horizontal bloom beyond the face; half is reserved as side inset so glow stays on-screen.
        public static readonly Vector2 SoftGlowPad = new Vector2(64f, 64f);
        public static readonly Vector2 SoftGlowOffset = new Vector2(0f, -10f);

        public static float SideInsetForGlow => SoftGlowPad.x * 0.5f;

        private static Sprite _softGlowSprite;

        /// <summary>
        /// Stretch to parent width minus glow gutters so the soft bloom stays visible on both sides.
        /// </summary>
        public static void ApplySheetWidthLayout(RectTransform commitRect, float bottomPadPx = BottomPadPx, float heightPx = ButtonHeightPx)
        {
            if (commitRect == null)
                return;

            var side = SideInsetForGlow;
            commitRect.anchorMin = new Vector2(0f, 0f);
            commitRect.anchorMax = new Vector2(1f, 0f);
            commitRect.pivot = new Vector2(0.5f, 0f);
            // Negative sizeDelta.x with stretch-X = parent width minus side gutters for the bloom.
            commitRect.sizeDelta = new Vector2(-(side * 2f), UiFactory.PilotPx(heightPx));
            commitRect.anchoredPosition = new Vector2(0f, UiFactory.PilotPx(bottomPadPx));
        }

        public static void Apply(Button button, string caption = null)
        {
            if (button == null)
                return;

            var image = button.GetComponent<Image>() ?? button.gameObject.AddComponent<Image>();
            image.sprite = UiFactory.SolidSprite;
            image.type = Image.Type.Simple;
            image.color = Color.clear;
            image.raycastTarget = true;

            EnsureSoftGlow(button);

            var faceGo = button.transform.Find("Face");
            Image faceImage;
            if (faceGo == null)
            {
                var go = new GameObject("Face", typeof(RectTransform), typeof(Image));
                go.layer = button.gameObject.layer;
                go.transform.SetParent(button.transform, false);
                faceGo = go.transform;
                faceImage = go.GetComponent<Image>();
            }
            else
            {
                faceImage = faceGo.GetComponent<Image>() ?? faceGo.gameObject.AddComponent<Image>();
            }

            var faceRect = (RectTransform)faceGo;
            faceRect.anchorMin = Vector2.zero;
            faceRect.anchorMax = Vector2.one;
            faceRect.offsetMin = Vector2.zero;
            faceRect.offsetMax = Vector2.zero;
            // Must stay white — UiVerticalGradient multiplies vertex color by Image.color.
            faceImage.color = Color.white;
            faceImage.raycastTarget = false;
            UiFactory.EnsureRoundedImage(faceGo.gameObject).Configure(CornerRadius, 343, 56, fullPill: false);

            var gradient = faceGo.GetComponent<UiVerticalGradient>() ?? faceGo.gameObject.AddComponent<UiVerticalGradient>();
            gradient.Configure(FaceTop, FaceBottom);

            var ledge = button.transform.Find("DepthLedge");
            if (ledge == null)
            {
                var go = new GameObject("DepthLedge", typeof(RectTransform), typeof(Image));
                go.layer = button.gameObject.layer;
                go.transform.SetParent(button.transform, false);
                go.transform.SetAsFirstSibling();
                ledge = go.transform;
            }

            var ledgeRect = (RectTransform)ledge;
            ledgeRect.anchorMin = Vector2.zero;
            ledgeRect.anchorMax = Vector2.one;
            ledgeRect.offsetMin = new Vector2(0f, -DepthPx);
            ledgeRect.offsetMax = new Vector2(0f, -1f);
            var ledgeImage = ledge.GetComponent<Image>() ?? ledge.gameObject.AddComponent<Image>();
            ledgeImage.color = Depth;
            ledgeImage.raycastTarget = false;
            UiFactory.EnsureRoundedImage(ledge.gameObject).Configure(CornerRadius, 343, 56, fullPill: false);
            ledge.gameObject.SetActive(true);

            faceGo.SetAsFirstSibling();
            ledge.SetAsFirstSibling();

            var captionLabel = UiFactory.GetButtonCaptionTmp(button);
            var seed = string.IsNullOrWhiteSpace(caption)
                ? (captionLabel != null ? captionLabel.text : GameText.Get("ui.gameplay.commit"))
                : caption;
            if (captionLabel == null)
            {
                captionLabel = UiFactory.EnsureFigmaButtonCaption(
                    button,
                    seed,
                    LabelSizePx,
                    FontWeight.Bold,
                    LabelColor,
                    TextAlignmentOptions.Center);
            }

            if (captionLabel != null)
            {
                captionLabel.color = LabelColor;
                captionLabel.fontWeight = FontWeight.Bold;
                captionLabel.fontStyle = FontStyles.Normal;
                captionLabel.enableAutoSizing = false;
                captionLabel.alignment = TextAlignmentOptions.Center;
                captionLabel.textWrappingMode = TextWrappingModes.NoWrap;
                var canvas = button.GetComponentInParent<Canvas>();
                captionLabel.fontSize = UiFactory.CaptionSizeForCanvas(canvas, LabelSizePx);
            }

            UiButtonPressMotion.Ensure(button);
            var feedback = button.GetComponent<UiButtonPressMotion>();
            if (feedback != null)
                feedback.BindRestFace(Color.white, DepthPx, 1.06f, 1.02f);

            faceImage.color = Color.white;
            button.transition = Selectable.Transition.None;

            // Face/Depth SetAsFirstSibling above — keep SoftGlow behind them when it is a child.
            var softChild = button.transform.Find("SoftGlow");
            if (softChild != null)
                softChild.SetAsFirstSibling();
        }

        private static void EnsureSoftGlow(Button button)
        {
            var buttonRect = button.transform as RectTransform;
            if (buttonRect == null)
                return;

            var parent = button.transform.parent;

            // Always strip the old hard child glow (rounded pill under Face looked "clipped").
            var nested = button.transform.Find("SoftGlow");
            if (nested != null && parent != null)
            {
                if (Application.isPlaying)
                    Object.Destroy(nested.gameObject);
                else
                    Object.DestroyImmediate(nested.gameObject);
                nested = null;
            }

            GameObject glowGo;
            if (parent != null)
            {
                var glowTf = parent.Find("BtnCommitSoftGlow");
                if (glowTf == null)
                {
                    glowGo = new GameObject("BtnCommitSoftGlow", typeof(RectTransform), typeof(Image), typeof(LayoutElement), typeof(UiFollowSoftGlow));
                    glowGo.layer = button.gameObject.layer;
                    glowGo.transform.SetParent(parent, false);
                }
                else
                {
                    glowGo = glowTf.gameObject;
                }

                // Sit directly behind the commit button in the hierarchy.
                glowGo.transform.SetSiblingIndex(Mathf.Max(0, button.transform.GetSiblingIndex()));
            }
            else
            {
                // Prefab root has no parent — keep SoftGlow as an oversized child behind Face.
                // Runtime Bind/Apply under Scorecard promotes to sibling via the branch above.
                if (nested == null)
                {
                    glowGo = new GameObject("SoftGlow", typeof(RectTransform), typeof(Image), typeof(UiFollowSoftGlow));
                    glowGo.layer = button.gameObject.layer;
                    glowGo.transform.SetParent(button.transform, false);
                    glowGo.transform.SetAsFirstSibling();
                }
                else
                {
                    glowGo = nested.gameObject;
                }
            }

            var ignore = glowGo.GetComponent<LayoutElement>();
            if (ignore == null && parent != null)
                ignore = glowGo.AddComponent<LayoutElement>();
            if (ignore != null)
                ignore.ignoreLayout = true;

            var rounded = glowGo.GetComponents<UiRoundedImage>();
            for (var i = 0; i < rounded.Length; i++)
            {
                if (Application.isPlaying)
                    Object.Destroy(rounded[i]);
                else
                    Object.DestroyImmediate(rounded[i]);
            }

            var image = glowGo.GetComponent<Image>() ?? glowGo.AddComponent<Image>();
            image.sprite = SoftGlowSprite;
            image.type = Image.Type.Simple;
            image.preserveAspect = false;
            image.color = SoftGlowTint;
            image.raycastTarget = false;
            image.maskable = false;

            var follow = glowGo.GetComponent<UiFollowSoftGlow>() ?? glowGo.AddComponent<UiFollowSoftGlow>();
            follow.Configure(buttonRect, SoftGlowPad, SoftGlowOffset);
            follow.Sync();

            glowGo.SetActive(button.gameObject.activeSelf);
        }

        /// <summary>
        /// Soft bloom atlas — solid core is small; most of the texture is long falloff
        /// so when the rect is larger than the button it reads as glow, not a cut pill.
        /// </summary>
        private static Sprite SoftGlowSprite
        {
            get
            {
                if (_softGlowSprite != null)
                    return _softGlowSprite;

                const int w = 512;
                const int h = 256;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
                {
                    name = "CommitSoftGlow",
                    hideFlags = HideFlags.HideAndDontSave,
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };

                // Keep the bright core compact so the oversized rect is mostly soft haze.
                var radius = h * 0.16f;
                var insetX = w * 0.22f;
                var insetY = h * 0.36f;
                var left = insetX + radius;
                var right = w - 1 - insetX - radius;
                var bottom = insetY + radius;
                var top = h - 1 - insetY - radius;
                var feather = Mathf.Max(radius * 3.4f, h * 0.55f);

                var pixels = new Color32[w * h];
                for (var y = 0; y < h; y++)
                {
                    for (var x = 0; x < w; x++)
                    {
                        var cx = Mathf.Clamp(x, left, right);
                        var cy = Mathf.Clamp(y, bottom, top);
                        var dx = x - cx;
                        var dy = y - cy;
                        var dist = Mathf.Sqrt(dx * dx + dy * dy) - radius;
                        var t = 1f - Mathf.Clamp01(dist / feather);
                        // Smoothstep-ish falloff — soft edge, no hard rim.
                        var a = t * t * (3f - 2f * t);
                        a = Mathf.Pow(Mathf.Clamp01(a), 1.35f);
                        pixels[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                    }
                }

                tex.SetPixels32(pixels);
                tex.Apply(false, true);
                _softGlowSprite = Sprite.Create(
                    tex,
                    new Rect(0f, 0f, w, h),
                    new Vector2(0.5f, 0.5f),
                    100f,
                    0u,
                    SpriteMeshType.FullRect);
                _softGlowSprite.name = "CommitSoftGlow";
                return _softGlowSprite;
            }
        }
    }
}
