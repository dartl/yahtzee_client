using UnityEngine;

namespace Yahtzee.UI
{
    /// <summary>
    /// Keeps the Overlay canvas root matched to the largest reported view size.
    /// Device Simulator + Game view can disagree (Screen 2280 vs framebuffer 1920, or the
    /// reverse). Using only one source letterboxes cream clear inside the phone chrome.
    /// Always size to max(Screen, Display.rendering, canvas.pixelRect).
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class SafeAreaFit : MonoBehaviour
    {
        private RectTransform _rect;
        private Canvas _canvas;
        private Rect _applied;
        private int _width = -1;
        private int _height = -1;

        private void OnEnable()
        {
            _rect = transform as RectTransform;
            _canvas = GetComponent<Canvas>();
            ForceApply();
        }

        private void Update()
        {
            if (_rect == null)
                return;

            ResolveTargetSize(out var width, out var height);
            var safe = Screen.safeArea;
            if (_width == width
                && _height == height
                && _applied == safe
                && !NeedsOverlayRepair(width, height))
                return;

            ForceApply();
        }

        public void ForceApply()
        {
            if (_rect == null)
                _rect = transform as RectTransform;
            if (_canvas == null)
                _canvas = GetComponent<Canvas>();
            if (_rect == null)
                return;

            ResolveTargetSize(out var width, out var height);
            if (width <= 0 || height <= 0)
                return;

            var safe = Screen.safeArea;
            _width = width;
            _height = height;
            _applied = safe;

            if (_canvas != null && _canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                ApplyOverlayRoot(safe, width, height);
                return;
            }

            if (!IsSafeAreaConsistent(width, height, safe))
                safe = new Rect(0f, 0f, width, height);

            _rect.anchorMin = new Vector2(safe.xMin / width, safe.yMin / height);
            _rect.anchorMax = new Vector2(safe.xMax / width, safe.yMax / height);
            _rect.offsetMin = Vector2.zero;
            _rect.offsetMax = Vector2.zero;
            _rect.pivot = new Vector2(0.5f, 0.5f);
        }

        private void ResolveTargetSize(out int width, out int height)
        {
            width = Mathf.Max(Screen.width, 0);
            height = Mathf.Max(Screen.height, 0);

            if (Display.main.renderingWidth > width)
                width = Display.main.renderingWidth;
            if (Display.main.renderingHeight > height)
                height = Display.main.renderingHeight;

            if (_canvas != null)
            {
                var pixel = _canvas.pixelRect;
                if (pixel.width > width)
                    width = Mathf.RoundToInt(pixel.width);
                if (pixel.height > height)
                    height = Mathf.RoundToInt(pixel.height);
            }
        }

        private void ApplyOverlayRoot(Rect safe, int width, int height)
        {
            if (_rect.anchorMin != Vector2.zero || _rect.anchorMax != Vector2.zero)
            {
                _rect.anchorMin = Vector2.zero;
                _rect.anchorMax = Vector2.zero;
            }

            var scale = Mathf.Max(0.01f, _canvas != null ? _canvas.scaleFactor : 1f);
            var size = new Vector2(width / scale, height / scale);

            var consistent = IsSafeAreaConsistent(width, height, safe);
            var fullBleed = !consistent || IsFullBleed(width, height, safe);
            if (!fullBleed && consistent)
            {
                var xMin = safe.xMin / scale;
                var yMin = safe.yMin / scale;
                var xMax = Mathf.Min(safe.xMax, width) / scale;
                var yMax = Mathf.Min(safe.yMax, height) / scale;
                _rect.pivot = Vector2.zero;
                _rect.anchoredPosition = new Vector2(xMin, yMin);
                _rect.sizeDelta = new Vector2(Mathf.Max(1f, xMax - xMin), Mathf.Max(1f, yMax - yMin));
                return;
            }

            _rect.pivot = new Vector2(0.5f, 0.5f);
            if (Mathf.Abs(_rect.sizeDelta.x - size.x) > 0.5f
                || Mathf.Abs(_rect.sizeDelta.y - size.y) > 0.5f)
                _rect.sizeDelta = size;

            var center = size * 0.5f;
            if (_rect.anchoredPosition != center)
                _rect.anchoredPosition = center;
        }

        private bool NeedsOverlayRepair(int width, int height)
        {
            if (_canvas == null || _canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                return false;
            if (_rect.anchorMin != Vector2.zero || _rect.anchorMax != Vector2.zero)
                return true;
            if (width < 1 || height < 1 || _canvas.scaleFactor < 0.01f)
                return false;

            var expected = new Vector2(width / _canvas.scaleFactor, height / _canvas.scaleFactor);
            return Mathf.Abs(_rect.sizeDelta.x - expected.x) > 1f
                || Mathf.Abs(_rect.sizeDelta.y - expected.y) > 1f;
        }

        private static bool IsFullBleed(int width, int height, Rect safe)
        {
            return safe.xMin <= 0.5f
                && safe.yMin <= 0.5f
                && safe.xMax >= width - 0.5f
                && safe.yMax >= height - 0.5f;
        }

        private static bool IsSafeAreaConsistent(int width, int height, Rect safe)
        {
            if (safe.xMin < -0.5f || safe.yMin < -0.5f)
                return false;
            if (safe.xMax > width + 0.5f || safe.yMax > height + 0.5f)
                return false;

            var topInset = height - safe.yMax;
            var bottomInset = safe.yMin;
            var leftInset = safe.xMin;
            var rightInset = width - safe.xMax;
            if (topInset > height * 0.25f || bottomInset > height * 0.25f)
                return false;
            if (leftInset > width * 0.25f || rightInset > width * 0.25f)
                return false;

            return true;
        }
    }
}
