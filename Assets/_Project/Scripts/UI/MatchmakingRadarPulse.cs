using UnityEngine;
using UnityEngine.UI;

namespace Yahtzee.UI
{
    /// <summary>
    /// Soft blue outline rings that expand from the search core (Figma 97:183 radar waves).
    /// Runtime ring sprites are regenerated in OnEnable (they do not serialize into prefabs).
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class MatchmakingRadarPulse : MonoBehaviour
    {
        [SerializeField] private RectTransform[] rings;
        [SerializeField] private Image[] ringImages;
        [SerializeField] private Image coreImage;
        [SerializeField] private float coreDiameter = 80f;
        [SerializeField] private float maxDiameter = 216f;
        [SerializeField] private float cycleSeconds = 2.6f;
        [SerializeField] private Color ringColor = new Color(51f / 255f, 85f / 255f, 245f / 255f, 0.22f);
        [SerializeField] private bool animate = true;

        private float _baseCore;
        private float _baseMax;
        private static Sprite _ringSprite;

        public void Bind(RectTransform[] ringRects, Image[] images, float coreSize, float maxSize, Color color, bool play)
        {
            rings = ringRects;
            ringImages = images;
            coreDiameter = coreSize;
            maxDiameter = maxSize;
            ringColor = color;
            animate = play;
            _baseCore = coreSize;
            _baseMax = maxSize;
            if (coreImage == null)
                coreImage = transform.Find("Core")?.GetComponent<Image>();
            EnsureCoreCircle();
            EnsureRingSprites();
            ApplyFrame(0f);
        }

        public void SetAnimating(bool play)
        {
            animate = play;
            if (!play)
                ApplyFrame(0f);
        }

        public static Sprite SharedRingSprite => GetOrCreateRingSprite();

        private void OnEnable()
        {
            if (_baseCore <= 0f)
                _baseCore = coreDiameter;
            if (_baseMax <= 0f)
                _baseMax = maxDiameter;
            AutoWireIfNeeded();
            EnsureCoreCircle();
            EnsureRingSprites();
            ApplyFrame(animate && Application.isPlaying ? Time.unscaledTime / Mathf.Max(0.35f, cycleSeconds) : 0f);
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying)
                return;
            if (!animate || rings == null || rings.Length == 0)
                return;

            var duration = Mathf.Max(0.35f, cycleSeconds);
            ApplyFrame(Time.unscaledTime / duration);
        }

        private void AutoWireIfNeeded()
        {
            if (coreImage == null)
                coreImage = transform.Find("Core")?.GetComponent<Image>();

            if (ringImages != null && ringImages.Length > 0)
                return;

            var foundRt = new System.Collections.Generic.List<RectTransform>(3);
            var foundImg = new System.Collections.Generic.List<Image>(3);
            for (var i = 0; i < transform.childCount; i++)
            {
                var child = transform.GetChild(i);
                if (child == null || !child.name.StartsWith("Ring", System.StringComparison.Ordinal))
                    continue;
                var img = child.GetComponent<Image>();
                if (img == null)
                    continue;
                foundRt.Add(child as RectTransform);
                foundImg.Add(img);
            }

            if (foundImg.Count == 0)
                return;
            rings = foundRt.ToArray();
            ringImages = foundImg.ToArray();
        }

        private void EnsureCoreCircle()
        {
            if (coreImage == null)
                return;

            var rounded = coreImage.GetComponent<UiRoundedImage>();
            if (rounded != null)
            {
                if (Application.isPlaying)
                    Destroy(rounded);
                else
                    DestroyImmediate(rounded);
            }

            var shadow = coreImage.GetComponent<Shadow>();
            if (shadow != null)
            {
                if (Application.isPlaying)
                    Destroy(shadow);
                else
                    DestroyImmediate(shadow);
            }

            var onScreen = Mathf.Max(24f, _baseCore > 0f ? _baseCore : coreDiameter);
            var atlas = Mathf.Clamp(Mathf.RoundToInt(onScreen * 8f), 128, 1024);
            coreImage.sprite = UiFactory.CreateRoundedSprite(atlas, atlas, atlas / 2);
            coreImage.type = Image.Type.Simple;
            coreImage.preserveAspect = true;
            coreImage.pixelsPerUnitMultiplier = 1f;
            coreImage.raycastTarget = false;

            var rt = coreImage.rectTransform;
            rt.sizeDelta = new Vector2(onScreen, onScreen);
        }

        private void EnsureRingSprites()
        {
            var sprite = GetOrCreateRingSprite();
            if (ringImages == null)
                return;
            for (var i = 0; i < ringImages.Length; i++)
            {
                var img = ringImages[i];
                if (img == null)
                    continue;
                img.sprite = sprite;
                img.type = Image.Type.Simple;
                img.preserveAspect = true;
                img.raycastTarget = false;
            }
        }

        private void ApplyFrame(float timeUnit)
        {
            if (rings == null)
                return;

            var count = rings.Length;
            for (var i = 0; i < count; i++)
            {
                var rt = rings[i];
                if (rt == null)
                    continue;

                float t;
                if (animate && Application.isPlaying)
                {
                    var phase = (timeUnit + (float)i / count) % 1f;
                    if (phase < 0f)
                        phase += 1f;
                    // Ease out so rings linger near the edge a bit.
                    t = 1f - (1f - phase) * (1f - phase);
                }
                else
                {
                    // Static Figma-like spacings: inner / mid / outer.
                    t = count <= 1 ? 0.55f : (i + 1f) / (count + 1f);
                }

                var diameter = Mathf.Lerp(_baseCore * 1.05f, _baseMax, t);
                rt.sizeDelta = new Vector2(diameter, diameter);

                if (ringImages == null || i >= ringImages.Length || ringImages[i] == null)
                    continue;

                var fade = animate && Application.isPlaying
                    ? Mathf.Clamp01(1f - t) * Mathf.Clamp01(t * 3.5f)
                    : Mathf.Lerp(0.55f, 0.2f, t);
                var c = ringColor;
                c.a = ringColor.a * fade;
                ringImages[i].color = c;
            }
        }

        private static Sprite GetOrCreateRingSprite()
        {
            if (_ringSprite != null)
                return _ringSprite;

            const int size = 128;
            const float stroke = 3.25f;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "MatchmakingRadarRingTex"
            };
            var pixels = new Color32[size * size];
            var center = (size - 1) * 0.5f;
            var outer = size * 0.5f - 1.25f;
            var inner = outer - stroke;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var d = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    var outerAlpha = Mathf.Clamp01(outer - d + 0.75f);
                    var innerAlpha = Mathf.Clamp01(d - inner + 0.75f);
                    var a = outerAlpha * innerAlpha;
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, !Application.isEditor);
            tex.hideFlags = HideFlags.HideAndDontSave;
            _ringSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
            _ringSprite.name = "MatchmakingRadarRing";
            _ringSprite.hideFlags = HideFlags.HideAndDontSave;
            return _ringSprite;
        }
    }
}
