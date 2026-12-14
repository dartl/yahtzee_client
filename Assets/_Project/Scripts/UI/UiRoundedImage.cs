using UnityEngine;
using UnityEngine.UI;

namespace Yahtzee.UI
{
    /// <summary>
    /// Applies a supersampled sliced round-rect so Prefab Mode keeps editable corners.
    /// Runtime sprites from UiFactory do not serialize — this regenerates them in OnEnable.
    /// Supports uniform or per-corner radii (Figma TL/TR/BR/BL).
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Image))]
    public sealed class UiRoundedImage : MonoBehaviour
    {
        private const int Supersample = 8;

        [SerializeField] private Image target;
        [SerializeField, Min(0f)] private float cornerRadius = 20f;
        [SerializeField, Min(0f)] private float radiusTopLeft = -1f;
        [SerializeField, Min(0f)] private float radiusTopRight = -1f;
        [SerializeField, Min(0f)] private float radiusBottomRight = -1f;
        [SerializeField, Min(0f)] private float radiusBottomLeft = -1f;
        [SerializeField, Min(16)] private int atlasWidth = 120;
        [SerializeField, Min(16)] private int atlasHeight = 60;
        [SerializeField] private bool forceFullPill;
        [SerializeField] private bool usePerCorner;
        [SerializeField] private bool stretchToRect;

        private float _appliedRadius = -1f;
        private float _appliedTl = -1f;
        private float _appliedTr = -1f;
        private float _appliedBr = -1f;
        private float _appliedBl = -1f;
        private int _appliedW = -1;
        private int _appliedH = -1;
        private bool _appliedPill;
        private bool _appliedPerCorner;
        private bool _appliedStretch;
        private Sprite _owned;

        public float CornerRadius
        {
            get => cornerRadius;
            set
            {
                cornerRadius = Mathf.Max(0f, value);
                usePerCorner = false;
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
            usePerCorner = false;
            Apply(true);
        }

        /// <summary>
        /// Stretch the pill to the rect. Off by default so small badges keep their aspect.
        /// </summary>
        public void SetStretchToRect(bool stretch)
        {
            stretchToRect = stretch;
            Apply(true);
        }

        /// <summary>Figma-style corners: topLeft, topRight, bottomRight, bottomLeft.</summary>
        public void ConfigureCorners(
            float topLeft,
            float topRight,
            float bottomRight,
            float bottomLeft,
            int width = 120,
            int height = 60)
        {
            radiusTopLeft = Mathf.Max(0f, topLeft);
            radiusTopRight = Mathf.Max(0f, topRight);
            radiusBottomRight = Mathf.Max(0f, bottomRight);
            radiusBottomLeft = Mathf.Max(0f, bottomLeft);
            cornerRadius = Mathf.Max(radiusTopLeft, radiusTopRight, radiusBottomRight, radiusBottomLeft);
            atlasWidth = Mathf.Max(16, width);
            atlasHeight = Mathf.Max(16, height);
            forceFullPill = false;
            usePerCorner = true;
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

            float tl;
            float tr;
            float br;
            float bl;
            if (forceFullPill)
            {
                tl = tr = br = bl = maxR;
            }
            else if (usePerCorner)
            {
                tl = Mathf.Clamp(radiusTopLeft, 0f, maxR);
                tr = Mathf.Clamp(radiusTopRight, 0f, maxR);
                br = Mathf.Clamp(radiusBottomRight, 0f, maxR);
                bl = Mathf.Clamp(radiusBottomLeft, 0f, maxR);
            }
            else
            {
                var radius = Mathf.Clamp(cornerRadius, 0f, maxR);
                tl = tr = br = bl = radius;
            }

            // Sprite.Create uses PPU=100; border is radius*Supersample texels.
            // mul = 100/Supersample → 1 Configure(radius) unit ≈ 1 canvas unit (matches Figma px).
            const float ppuMul = 100f / Supersample;
            // Full pills/circles look jagged when 9-sliced + rotated — use Simple.
            target.type = forceFullPill ? Image.Type.Simple : Image.Type.Sliced;
            target.pixelsPerUnitMultiplier = forceFullPill ? 1f : ppuMul;
            // Chips stretch across the column. preserveAspect letterboxes a 160×36
            // sprite inside a wider rect and leaves the name sitting on the page.
            target.preserveAspect = forceFullPill && !stretchToRect;

            if (!force
                && Mathf.Abs(_appliedTl - tl) < 0.01f
                && Mathf.Abs(_appliedTr - tr) < 0.01f
                && Mathf.Abs(_appliedBr - br) < 0.01f
                && Mathf.Abs(_appliedBl - bl) < 0.01f
                && _appliedW == w
                && _appliedH == h
                && _appliedPill == forceFullPill
                && _appliedPerCorner == usePerCorner
                && _appliedStretch == stretchToRect
                && target.sprite != null)
                return;

            var texW = w * Supersample;
            var texH = h * Supersample;
            var texTl = Mathf.RoundToInt(tl * Supersample);
            var texTr = Mathf.RoundToInt(tr * Supersample);
            var texBr = Mathf.RoundToInt(br * Supersample);
            var texBl = Mathf.RoundToInt(bl * Supersample);

            ReleaseOwned();
            _owned = UiFactory.CreateRoundedSprite(texW, texH, texTl, texTr, texBr, texBl);
            target.sprite = _owned;
            _appliedRadius = Mathf.Max(tl, tr, br, bl);
            _appliedTl = tl;
            _appliedTr = tr;
            _appliedBr = br;
            _appliedBl = bl;
            _appliedW = w;
            _appliedH = h;
            _appliedPill = forceFullPill;
            _appliedPerCorner = usePerCorner;
            _appliedStretch = stretchToRect;
        }

        /// <summary>Scale authored corner radius when lifting a 375-design prefab onto a 1080 canvas.</summary>
        public void ScaleCornerRadius(float scale)
        {
            if (Mathf.Approximately(scale, 1f) || scale <= 0f)
                return;
            if (usePerCorner)
            {
                ConfigureCorners(
                    radiusTopLeft * scale,
                    radiusTopRight * scale,
                    radiusBottomRight * scale,
                    radiusBottomLeft * scale,
                    atlasWidth,
                    atlasHeight);
                return;
            }

            Configure(cornerRadius * scale, atlasWidth, atlasHeight, forceFullPill);
        }

        private void ReleaseOwned()
        {
            // Sprites come from UiFactory's shared cache — never destroy them here.
            _owned = null;
        }
    }
}
