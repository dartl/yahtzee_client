using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Yahtzee.Core;
using Yahtzee.Localization;

namespace Yahtzee.UI
{
    /// <summary>
    /// Figma Difficulty Modal (node 63:7) — bot icon, title, beginner/pro/back pills.
    /// Prefab path: Assets/Prefabs/UI/Overlays/BotDifficultyModal.prefab
    /// </summary>
    [ExecuteAlways]
    public sealed class BotDifficultyModal : MonoBehaviour
    {
        public static readonly Color CardFace = new Color(0.9608f, 0.9529f, 0.9373f, 1f);       // #F5F3EF
        public static readonly Color Accent = new Color(0.2000f, 0.3333f, 0.9608f, 1f);         // #3355F5
        public static readonly Color AccentDepth = new Color(0.1647f, 0.2667f, 0.8000f, 1f);    // #2A44CC
        public static readonly Color BackFace = new Color(1f, 0.9922f, 0.9686f, 1f);            // #FFFDF7
        public static readonly Color BackDepth = new Color(0.8980f, 0.8784f, 0.8392f, 1f);      // #E5E0D6
        public static readonly Color TitleColor = new Color(0.1216f, 0.1608f, 0.2157f, 1f);     // #1F2937
        public static readonly Color HintColor = new Color(0.4196f, 0.4471f, 0.5020f, 1f);      // #6B7280
        public static readonly Color ShadeColor = new Color(0.10f, 0.14f, 0.22f, 0.42f);

        // Figma 63:11 — badge 72, glyph 37.5×30.
        public const float IconBadgeSize = 72f;
        public const float IconGlyphWidth = 37.5f;
        public const float IconGlyphHeight = 30f;

        [SerializeField] private Image shade;
        [SerializeField] private RectTransform card;
        [SerializeField] private Image botIcon;
        [SerializeField] private TextMeshProUGUI title;
        [SerializeField] private TextMeshProUGUI hint;
        [SerializeField] private Button beginnerButton;
        [SerializeField] private Button professionalButton;
        [SerializeField] private Button backButton;

        public Button BeginnerButton => beginnerButton;
        public Button ProfessionalButton => professionalButton;
        public Button BackButton => backButton;

        public void Bind(UnityAction onBeginner, UnityAction onProfessional, UnityAction onBack)
        {
            Wire(beginnerButton, onBeginner);
            Wire(professionalButton, onProfessional);
            Wire(backButton, onBack);
        }

        public void ApplyFigmaChrome()
        {
            if (shade != null)
            {
                shade.sprite = UiFactory.SolidSprite;
                shade.color = ShadeColor;
                shade.raycastTarget = true;
            }

            if (card != null)
            {
                var cardImage = card.GetComponent<Image>() ?? card.gameObject.AddComponent<Image>();
                cardImage.color = CardFace;
                cardImage.raycastTarget = true;
                UiFactory.EnsureRoundedImage(card.gameObject).Configure(28f, 308, 490, fullPill: false);
                UiFactory.EnsureSoftShadow(card.gameObject);
                var shadows = card.GetComponents<Shadow>();
                if (shadows != null && shadows.Length > 0)
                {
                    shadows[0].effectColor = new Color(0f, 0f, 0f, 0.10f);
                    shadows[0].effectDistance = new Vector2(0f, -10f);
                    shadows[0].useGraphicAlpha = true;
                }
            }

            if (botIcon != null)
            {
                // bot.png = white robot head only; Unity draws #3355F5 circle + soft #BFDBFE under-glow.
                var badge = botIcon.transform.parent as RectTransform;
                if (badge != null)
                {
                    var badgeImage = badge.GetComponent<Image>() ?? badge.gameObject.AddComponent<Image>();
                    badgeImage.color = Accent;
                    badgeImage.raycastTarget = false;
                    // 8× supersampled pill — not the shared 32px CircleSprite (looks soft at 72).
                    UiFactory.EnsureRoundedImage(badge.gameObject).Configure(
                        IconBadgeSize * 0.5f,
                        Mathf.RoundToInt(IconBadgeSize),
                        Mathf.RoundToInt(IconBadgeSize),
                        fullPill: true);

                    var badgeLe = badge.GetComponent<LayoutElement>();
                    if (badgeLe != null)
                    {
                        badgeLe.minWidth = IconBadgeSize;
                        badgeLe.preferredWidth = IconBadgeSize;
                        badgeLe.minHeight = IconBadgeSize;
                        badgeLe.preferredHeight = IconBadgeSize;
                    }

                    badge.sizeDelta = new Vector2(IconBadgeSize, IconBadgeSize);
                    ClearIconUnderGlow(badge);
                }

                var glyphShadow = botIcon.GetComponent<Shadow>();
                if (glyphShadow != null)
                    glyphShadow.enabled = false;

                var iconRect = botIcon.rectTransform;
                iconRect.anchorMin = new Vector2(0.5f, 0.5f);
                iconRect.anchorMax = new Vector2(0.5f, 0.5f);
                iconRect.pivot = new Vector2(0.5f, 0.5f);
                iconRect.sizeDelta = new Vector2(IconGlyphWidth, IconGlyphHeight);
                // Figma container padding is slightly top-heavy (pt 0.75 / pb 5.25).
                iconRect.anchoredPosition = new Vector2(0f, 2f);

                botIcon.sprite = Resources.Load<Sprite>("UI/Game/Icons/bot") ?? botIcon.sprite;
                botIcon.type = Image.Type.Simple;
                botIcon.preserveAspect = true;
                botIcon.raycastTarget = false;
                botIcon.color = Color.white;
            }

            // Figma Nunito ExtraBold (800) → TMP FontWeight.Heavy.
            StyleTitle(title, GameText.Get("ui.bot.title"), 26f, FontWeight.Heavy, TitleColor, 0.076f);
            StyleTitle(hint, GameText.Get("ui.bot.subtitle"), 15f, FontWeight.SemiBold, HintColor, 0.029f);

            StylePillButton(beginnerButton, GameText.Get("ui.bot.beginner"), Accent, AccentDepth, Color.white, primary: true);
            StylePillButton(professionalButton, GameText.Get("ui.bot.pro"), Accent, AccentDepth, Color.white, primary: true);
            StylePillButton(backButton, GameText.Get("ui.common.back"), BackFace, BackDepth, TitleColor, primary: false);
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (!Application.isPlaying)
                ApplyFigmaChrome();
        }
#endif

        private static void Wire(Button button, UnityAction action)
        {
            if (button == null || action == null)
                return;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(action);
        }

        private static void ClearIconUnderGlow(RectTransform badge)
        {
            if (badge == null)
                return;

            var badgeShadow = badge.GetComponent<Shadow>();
            if (badgeShadow != null)
                badgeShadow.enabled = false;

            var parent = badge.parent;
            if (parent == null)
                return;

            var glow = parent.Find("IconGlow");
            if (glow == null)
                return;

            // Hide immediately; never DestroyImmediate from OnValidate / render callbacks.
            glow.gameObject.SetActive(false);
            if (Application.isPlaying)
            {
                Object.Destroy(glow.gameObject);
                return;
            }

#if UNITY_EDITOR
            var victim = glow.gameObject;
            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (victim != null)
                    Object.DestroyImmediate(victim);
            };
#endif
        }

        private static void StyleTitle(
            TextMeshProUGUI label,
            string text,
            float sizePx,
            FontWeight weight,
            Color color,
            float trackingPx)
        {
            if (label == null)
                return;

            UiFactory.StyleFigmaTmp(label, text, sizePx, weight, color, TextAlignmentOptions.Center, trackingPx);
            // Design px on Pilot 375 canvas — do not keep FigmaPx(1080) scaling.
            label.fontSize = sizePx;
            label.enableAutoSizing = false;
            label.fontWeight = weight;
            label.fontStyle = FontStyles.Normal;
            label.characterSpacing = UiFactory.FigmaTracking(trackingPx, sizePx);
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.raycastTarget = false;
        }

        private static void StylePillButton(
            Button button,
            string caption,
            Color face,
            Color depth,
            Color captionColor,
            bool primary)
        {
            if (button == null)
                return;

            var image = button.GetComponent<Image>() ?? button.gameObject.AddComponent<Image>();
            image.sprite = UiFactory.PillSprite;
            image.type = Image.Type.Sliced;
            image.color = Color.clear;
            image.raycastTarget = true;

            UiFactory.EnsureRoundedImage(button.gameObject).Configure(28f, 252, 56, fullPill: true);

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

            var faceRect = faceGo as RectTransform;
            faceRect.anchorMin = Vector2.zero;
            faceRect.anchorMax = Vector2.one;
            faceRect.offsetMin = Vector2.zero;
            faceRect.offsetMax = Vector2.zero;
            faceImage.sprite = UiFactory.PillSprite;
            faceImage.type = Image.Type.Sliced;
            faceImage.color = face;
            faceImage.raycastTarget = false;
            UiFactory.EnsureRoundedImage(faceGo.gameObject).Configure(28f, 252, 56, fullPill: true);

            var ledge = button.transform.Find("DepthLedge");
            if (ledge == null)
            {
                var go = new GameObject("DepthLedge", typeof(RectTransform), typeof(Image));
                go.layer = button.gameObject.layer;
                go.transform.SetParent(button.transform, false);
                go.transform.SetAsFirstSibling();
                ledge = go.transform;
            }

            var ledgeRect = ledge as RectTransform;
            ledgeRect.anchorMin = Vector2.zero;
            ledgeRect.anchorMax = Vector2.one;
            ledgeRect.offsetMin = new Vector2(0f, -4f);
            ledgeRect.offsetMax = new Vector2(0f, -1f);
            var ledgeImage = ledge.GetComponent<Image>() ?? ledge.gameObject.AddComponent<Image>();
            ledgeImage.sprite = UiFactory.PillSprite;
            ledgeImage.type = Image.Type.Sliced;
            ledgeImage.color = depth;
            ledgeImage.raycastTarget = false;
            UiFactory.EnsureRoundedImage(ledge.gameObject).Configure(28f, 252, 56, fullPill: true);
            ledge.gameObject.SetActive(true);
            // Ledge → face → caption (caption must stay on top for readable text).
            faceGo.SetAsFirstSibling();
            ledge.SetAsFirstSibling();

            var captionLabel = UiFactory.EnsureFigmaButtonCaption(
                button, caption, 17f, FontWeight.Bold, captionColor, TextAlignmentOptions.Center);
            if (captionLabel != null)
            {
                captionLabel.fontSize = 17f;
                captionLabel.fontWeight = FontWeight.Bold;
                captionLabel.fontStyle = FontStyles.Normal;
                captionLabel.characterSpacing = UiFactory.FigmaTracking(0.1f, 17f);
                captionLabel.alignment = TextAlignmentOptions.Center;
                captionLabel.textWrappingMode = TextWrappingModes.NoWrap;
            }

            var le = button.GetComponent<LayoutElement>() ?? button.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 56f;
            le.preferredHeight = 56f;
            le.flexibleWidth = 1f;

            UiButtonPressMotion.Ensure(button);
            var feedback = button.GetComponent<UiButtonPressMotion>();
            if (feedback != null)
                feedback.BindRestFace(face, 3f, primary ? 1.06f : 0.98f, 1.02f);
        }
    }
}
