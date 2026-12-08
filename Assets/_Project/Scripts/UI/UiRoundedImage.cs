using UnityEngine;
using UnityEngine.UI;

namespace Yahtzee.UI
{
    /// <summary>
    /// Applies a supersampled sliced round-rect so Prefab Mode keeps editable corners.
    /// Runtime sprites from UiFactory do not serialize — this regenerates them in OnEnable.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Image))]
    public sealed class UiRoundedImage : MonoBehaviour
    {
        private const int Supersample = 8;

        [SerializeField] private Image target;
        [SerializeField, Min(0f)] private float cornerRadius = 20f;
        [SerializeField, Min(16)] private int atlasWidth = 120;
        [SerializeField, Min(16)] private int atlasHeight = 60;
        [SerializeField] private bool forceFullPill;

        private float _appliedRadius = -1f;
        private int _appliedW = -1;
        private int _appliedH = -1;
        private bool _appliedPill;
        private Sprite _owned;

        public float CornerRadius
        {
            get => cornerRadius;
            set
            {
                cornerRadius = Mathf.Max(0f, value);
                Apply(true);
            }
        }

        public bool ForceFullPill
        {
            get => forceFullPill;
            set
            {
                forceFullPill = value;
                Apply(true);
            }
        }

        private void Reset()
        {
            target = GetComponent<Image>();
        }

        private void OnEnable()
        {
            Apply(false);
        }

        private void OnValidate()
        {
            if (target == null)
                target = GetComponent<Image>();
            Apply(true);
        }

        private void OnDestroy()
        {
            ReleaseOwned();
        }

        public void Configure(float radius, int width = 120, int height = 60, bool fullPill = false)
        {
            cornerRadius = Mathf.Max(0f, radius);
            atlasWidth = Mathf.Max(16, width);
            atlasHeight = Mathf.Max(16, height);
            forceFullPill = fullPill;
            Apply(true);
        }

        public void Apply(bool force)
        {
            if (target == null)
                target = GetComponent<Image>();
            if (target == null)
                return;

            var w = Mathf.Max(16, atlasWidth);
            var h = Mathf.Max(16, atlasHeight);
            var maxR = Mathf.Min(w, h) * 0.5f;
            var radius = forceFullPill ? maxR : Mathf.Clamp(cornerRadius, 0f, maxR);
            // Sprite.Create uses PPU=100; border is radius*Supersample texels.
            // mul = 100/Supersample → 1 Configure(radius) unit ≈ 1 canvas unit (matches Figma px).
            const float ppuMul = 100f / Supersample;
            target.type = Image.Type.Sliced;
            target.pixelsPerUnitMultiplier = ppuMul;

            if (!force
                && Mathf.Abs(_appliedRadius - radius) < 0.01f
                && _appliedW == w
                && _appliedH == h
                && _appliedPill == forceFullPill
                && target.sprite != null)
                return;

            // 8× supersample + shared cache → smooth corners without per-instance jagged AA.
            var texW = w * Supersample;
            var texH = h * Supersample;
            var texR = Mathf.RoundToInt(radius * Supersample);

            ReleaseOwned();
            _owned = UiFactory.CreateRoundedSprite(texW, texH, texR);
            target.sprite = _owned;
            _appliedRadius = radius;
            _appliedW = w;
            _appliedH = h;
            _appliedPill = forceFullPill;
        }

        /// <summary>Scale authored corner radius when lifting a 375-design prefab onto a 1080 canvas.</summary>
        public void ScaleCornerRadius(float scale)
        {
            if (Mathf.Approximately(scale, 1f) || scale <= 0f)
                return;
            Configure(cornerRadius * scale, atlasWidth, atlasHeight, forceFullPill);
        }

        private void ReleaseOwned()
        {
            // Sprites come from UiFactory's shared cache — never destroy them here.
            _owned = null;
        }
    }
}
