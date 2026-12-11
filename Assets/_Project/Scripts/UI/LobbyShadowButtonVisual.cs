using UnityEngine;
using UnityEngine.UI;

namespace Yahtzee.UI
{
    /// <summary>
    /// Face + DepthLedge colors for a lobby hard-depth button.
    /// Disabled ("Мест нет") is an interactable state — not a separate prefab.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LobbyShadowButtonVisual : MonoBehaviour
    {
        [SerializeField] private Image face;
        [SerializeField] private Image depth;
        [SerializeField] private Color normalFace = Color.white;
        [SerializeField] private Color normalDepth = new Color(0f, 0f, 0f, 0.10f);
        [SerializeField] private Color disabledFace = new Color(0.82f, 0.82f, 0.82f, 1f);
        [SerializeField] private Color disabledDepth = new Color(0f, 0f, 0f, 0.10f);

        private Button _button;

        public Color NormalFace => normalFace;
        public Color NormalDepth => normalDepth;

        public void CaptureFromHierarchy(Color faceColor, Color depthColor)
        {
            if (face == null)
                face = transform.Find("Face")?.GetComponent<Image>();
            if (depth == null)
                depth = transform.Find("DepthLedge")?.GetComponent<Image>();
            normalFace = faceColor;
            normalDepth = depthColor;
            disabledFace = LobbyChrome.BorderMuted;
            disabledDepth = LobbyChrome.SoftDepthStrong;
            if (face != null)
                face.color = normalFace;
            if (depth != null)
                depth.color = normalDepth;
        }

        public void ApplyInteractable(bool interactable)
        {
            if (_button == null)
                _button = GetComponent<Button>();
            if (_button != null)
                _button.interactable = interactable;

            if (face == null)
                face = transform.Find("Face")?.GetComponent<Image>();
            if (depth == null)
                depth = transform.Find("DepthLedge")?.GetComponent<Image>();

            if (face != null)
                face.color = interactable ? normalFace : disabledFace;
            if (depth != null)
                depth.color = interactable ? normalDepth : disabledDepth;
        }

        public void ApplySelectedChip(bool selected)
        {
            // Chip toggle: selected = primary blue, unselected = white (same as Neutral shell).
            if (face == null)
                face = transform.Find("Face")?.GetComponent<Image>();
            if (depth == null)
                depth = transform.Find("DepthLedge")?.GetComponent<Image>();

            var faceColor = selected ? LobbyChrome.AccentAlt : LobbyChrome.White;
            var depthColor = selected ? LobbyChrome.AccentDepth : LobbyChrome.SoftDepthStrong;
            if (face != null)
                face.color = faceColor;
            if (depth != null)
                depth.color = depthColor;
            normalFace = faceColor;
            normalDepth = depthColor;

            // UiButtonPressMotion LateUpdate lerps Face back to its cached rest tint —
            // without rebinding, the default Primary chip stayed blue forever.
            var motion = GetComponent<UiButtonPressMotion>();
            if (motion != null)
                motion.BindRestFace(faceColor);
        }
    }
}
