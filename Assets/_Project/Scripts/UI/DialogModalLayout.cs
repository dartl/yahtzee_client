using UnityEngine;
using UnityEngine.UI;

namespace Yahtzee.UI
{
    /// <summary>
    /// Shared dialog-card sizing: height follows content, uniform scale keeps the card
    /// on-screen for short / narrow phones without non-uniform stretch.
    /// </summary>
    public static class DialogModalLayout
    {
        public const float DesignWidth = 308f;
        public const float CornerRadius = 28f;
        public const float EdgePad = 16f;
        public const float MinUniformScale = 0.55f;
        /// <summary>Host must be at least this tall before we allow down-scaling (avoids collapsed prefab bakes).</summary>
        public const float MinHostHeightForScale = 200f;

        public static void ConfigureCardGroup(RectTransform card, RectOffset padding, float spacing)
        {
            if (card == null)
                return;

            var layout = card.GetComponent<VerticalLayoutGroup>() ?? card.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = padding ?? new RectOffset(28, 28, 40, 40);
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var fitter = card.GetComponent<ContentSizeFitter>();
            if (fitter != null)
            {
                fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                fitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
            }

            card.anchorMin = new Vector2(0.5f, 0.5f);
            card.anchorMax = new Vector2(0.5f, 0.5f);
            card.pivot = new Vector2(0.5f, 0.5f);
            card.anchoredPosition = Vector2.zero;
            card.localScale = Vector3.one;
            card.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, DesignWidth);
        }

        public static void ApplyFaceChrome(RectTransform card, Color faceColor, float contentHeightHint = 200f)
        {
            if (card == null)
                return;

            var cardImage = card.GetComponent<Image>() ?? card.gameObject.AddComponent<Image>();
            cardImage.color = faceColor;
            cardImage.raycastTarget = true;
            cardImage.type = Image.Type.Sliced;

            var atlasH = Mathf.Max(64, Mathf.RoundToInt(contentHeightHint));
            UiFactory.EnsureRoundedImage(card.gameObject).Configure(
                CornerRadius,
                Mathf.RoundToInt(DesignWidth),
                atlasH,
                fullPill: false);
            UiFactory.EnsureSoftShadow(card.gameObject);
            var shadows = card.GetComponents<Shadow>();
            if (shadows != null && shadows.Length > 0)
            {
                shadows[0].effectColor = new Color(0f, 0f, 0f, 0.10f);
                shadows[0].effectDistance = new Vector2(0f, -10f);
                shadows[0].useGraphicAlpha = true;
            }
        }

        /// <summary>
        /// Measure VLG children, lock card height to that content, then uniform-scale
        /// so the card fits inside <paramref name="host"/> with <see cref="EdgePad"/>.
        /// </summary>
        public static void RebuildAndFit(RectTransform card, RectTransform host)
        {
            if (card == null)
                return;

            card.localScale = Vector3.one;
            card.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, DesignWidth);

            var le = card.GetComponent<LayoutElement>() ?? card.gameObject.AddComponent<LayoutElement>();
            le.minWidth = DesignWidth;
            le.preferredWidth = DesignWidth;
            le.flexibleWidth = 0f;
            le.minHeight = -1f;
            le.preferredHeight = -1f;
            le.flexibleHeight = 0f;
            le.ignoreLayout = false;

            for (var i = 0; i < card.childCount; i++)
            {
                if (card.GetChild(i) is RectTransform child && child.gameObject.activeSelf)
                    LayoutRebuilder.ForceRebuildLayoutImmediate(child);
            }

            var contentH = MeasureVerticalContent(card);
            // Never persist a collapsed "padding-only" height into runtime/prefab.
            if (contentH <= (card.GetComponent<VerticalLayoutGroup>()?.padding.vertical ?? 80) + 8f)
                contentH = Mathf.Max(contentH, 232f);

            card.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, contentH);
            le.minHeight = contentH;
            le.preferredHeight = contentH;

            var image = card.GetComponent<Image>();
            ApplyFaceChrome(card, image != null ? image.color : BotDifficultyModal.CardFace, contentH);

            if (host == null)
                host = card.parent as RectTransform;
            FitUniform(card, host);
        }

        public static float MeasureVerticalContent(RectTransform card)
        {
            if (card == null)
                return 0f;

            var vlg = card.GetComponent<VerticalLayoutGroup>();
            if (vlg == null)
                return Mathf.Max(0f, card.rect.height);

            var height = (float)vlg.padding.top + vlg.padding.bottom;
            var counted = 0;
            for (var i = 0; i < card.childCount; i++)
            {
                var child = card.GetChild(i) as RectTransform;
                if (child == null || !child.gameObject.activeSelf)
                    continue;

                var childLe = child.GetComponent<LayoutElement>();
                if (childLe != null && childLe.ignoreLayout)
                    continue;

                if (counted > 0)
                    height += vlg.spacing;

                var childH = LayoutUtility.GetPreferredHeight(child);
                if (childH < 1f && childLe != null && childLe.preferredHeight > 0f)
                    childH = childLe.preferredHeight;
                if (childH < 1f)
                    childH = Mathf.Max(child.rect.height, LayoutUtility.GetMinHeight(child));

                height += Mathf.Max(0f, childH);
                counted++;
            }

            return Mathf.Max(64f, height);
        }

        public static void FitUniform(RectTransform card, RectTransform host)
        {
            if (card == null)
                return;

            card.localScale = Vector3.one;
            if (host == null)
                return;

            // Prefab bake / first OnEnable often run with a zero-size host — never collapse there.
            if (host.rect.width < DesignWidth * 0.5f || host.rect.height < MinHostHeightForScale)
                return;

            var designScale = ResolveDesignScale(host);
            var availW = Mathf.Max(1f, host.rect.width - EdgePad * designScale * 2f);
            var availH = Mathf.Max(1f, host.rect.height - EdgePad * designScale * 2f);
            var w = Mathf.Max(1f, card.rect.width);
            var h = Mathf.Max(1f, card.rect.height);
            var scale = designScale;
            if (w * scale > availW)
                scale = availW / w;
            if (h * scale > availH)
                scale = Mathf.Min(scale, availH / h);

            // Gameplay Pilot 375: never shrink below MinUniformScale.
            // Menu 1080: designScale (~2.44) already enlarges the 375 card; only shrink to fit.
            var minScale = designScale <= 1.01f ? MinUniformScale : MinUniformScale * designScale;
            scale = Mathf.Clamp(scale, minScale, designScale);
            card.localScale = new Vector3(scale, scale, 1f);
        }

        /// <summary>
        /// Dialog cards are authored in Figma 375 px. Gameplay uses a 375 Pilot canvas
        /// (scale 1). Menu screens use 1080 — without FigmaPx the 308-wide card is tiny.
        /// </summary>
        public static float ResolveDesignScale(RectTransform host)
        {
            var canvas = host != null ? host.GetComponentInParent<Canvas>() : null;
            var scaler = canvas != null ? canvas.GetComponent<CanvasScaler>() : null;
            if (scaler == null)
                return UiFactory.FigmaPx(1f);

            var x = scaler.referenceResolution.x;
            if (Mathf.Abs(x - 375f) < 1f || Mathf.Abs(x - 840f) < 1f)
                return 1f;

            return UiFactory.FigmaPx(1f);
        }
    }
}
