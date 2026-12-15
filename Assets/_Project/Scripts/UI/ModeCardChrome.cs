using UnityEngine;
using UnityEngine.UI;

namespace Yahtzee.UI
{
    /// <summary>
    /// Visual chrome for Online/Offline mode cards (Figma 75:102 / 75:118).
    /// Owns face / depth colors and wires <see cref="UiButtonPressMotion"/> for press feel.
    /// </summary>
    public static class ModeCardChrome
    {
        public static readonly Color PrimaryFace = ModeHubFactory.Accent;
        public static readonly Color PrimaryDepth = ModeHubFactory.AccentDepth;
        public static readonly Color SecondaryFace = Color.white;
        public static readonly Color SecondaryDepth = ModeHubFactory.CardDepth;
        public static readonly Color NeutralFace = ModeHubFactory.NeutralFace;
        public static readonly Color NeutralDepth = ModeHubFactory.NeutralDepth;

        public const float PressSinkPx = ModeHubFactory.DepthPx;
        public const float NeutralPressSinkPx = ModeHubFactory.NeutralDepthPx;
        public const float HoverBrighten = 1.03f;
        public const float HoverScale = 1.01f;

        /// <summary>Primary blue mode card — face tint + press motion.</summary>
        public static void ApplyPrimary(Button button)
        {
            ApplyFaceColor(button, PrimaryFace);
            BindPressMotion(button, PrimaryFace);
        }

        /// <summary>Secondary white mode card — face tint + press motion.</summary>
        public static void ApplySecondary(Button button)
        {
            ApplyFaceColor(button, SecondaryFace);
            BindPressMotion(button, SecondaryFace);
        }

        /// <summary>White surface controls (tutorial chip, leaders row).</summary>
        public static void ApplyWhiteSurface(Button button)
        {
            ApplyFaceColor(button, SecondaryFace);
            BindPressMotion(button, SecondaryFace);
        }

        /// <summary>Neutral option pill (Pass &amp; Play player count) — cream face + 5px ledge.</summary>
        public static void ApplyNeutral(Button button)
        {
            ApplyFaceColor(button, NeutralFace);
            BindPressMotion(button, NeutralFace, NeutralPressSinkPx);
        }

        /// <summary>
        /// Outline Back — accent Border only. Face matches page cream so the fill
        /// reads as transparent (Figma has no white fill on 75:162).
        /// </summary>
        public static void ApplyBackOutline(Button button, Color pageBg)
        {
            ApplyFaceColor(button, pageBg);
            UiButtonPressMotion.Ensure(button);
            var motion = button != null ? button.GetComponent<UiButtonPressMotion>() : null;
            if (motion != null)
                motion.BindRestFace(pageBg, PressSinkPx, 1f, 1f);
        }

        /// <summary>Prefab/default: Online page cream.</summary>
        public static void ApplyBackOutline(Button button)
        {
            ApplyBackOutline(button, ModeHubFactory.PageBgOnline);
        }

        public static void BindPressMotion(Button button, Color restFaceColor)
        {
            BindPressMotion(button, restFaceColor, PressSinkPx);
        }

        public static void BindPressMotion(Button button, Color restFaceColor, float pressSinkPx)
        {
            if (button == null)
                return;

            UiButtonPressMotion.Ensure(button);
            var motion = button.GetComponent<UiButtonPressMotion>();
            if (motion != null)
                motion.BindRestFace(restFaceColor, pressSinkPx, HoverBrighten, HoverScale);
        }

        private static void ApplyFaceColor(Button button, Color faceColor)
        {
            if (button == null)
                return;

            var face = button.transform.Find("Face");
            var image = face != null ? face.GetComponent<Image>() : null;
            if (image != null)
                image.color = faceColor;
        }
    }
}
