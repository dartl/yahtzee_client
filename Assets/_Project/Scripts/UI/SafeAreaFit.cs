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
        private readonly Vector3[] _corners = new Vector3[4];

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

            if (_rect.localScale.sqrMagnitude < 0.001f)
            {
                ForceApply();
                return;
            }

            ResolveTargetSize(out var width, out var height);
            var safe = Screen.safeArea;
            if (_width == width
                && _height == height
                && ApproximatelyEqual(_applied, safe)
                && !NeedsOverlayRepair(width, height))
                return;

            ForceApply();
        }

        private static bool ApproximatelyEqual(Rect a, Rect b)
        {
            return Mathf.Abs(a.xMin - b.xMin) < 0.5f
                && Mathf.Abs(a.yMin - b.yMin) < 0.5f
                && Mathf.Abs(a.width - b.width) < 0.5f
                && Mathf.Abs(a.height - b.height) < 0.5f;
        }

        public void ForceApply()
        {
            if (_rect == null)
                _rect = transform as RectTransform;
            if (_canvas == null)
                _canvas = GetComponent<Canvas>();
            if (_rect == null)
                return;

            if (_rect.localScale.sqrMagnitude < 0.001f)
                _rect.localScale = Vector3.one;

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

            var renderWidth = Display.main.renderingWidth;
            var renderHeight = Display.main.renderingHeight;
            if (renderWidth > 0 && renderHeight > 0)
            {
                if (width < 1 || height < 1)
                {
                    width = renderWidth;
                    height = renderHeight;
                }
                else if (SameOrientation(width, height, renderWidth, renderHeight))
                {
                    if (renderWidth > width)
                        width = renderWidth;
                    if (renderHeight > height)
                        height = renderHeight;
                }
            }

            if (_canvas == null)
                return;

            var pixel = _canvas.pixelRect;
            var pixelWidth = Mathf.RoundToInt(pixel.width);
            var pixelHeight = Mathf.RoundToInt(pixel.height);
            if (pixelWidth < 1 || pixelHeight < 1)
                return;
            if (width < 1 || height < 1 || SameOrientation(width, height, pixelWidth, pixelHeight))
            {
                if (pixelWidth > width)
                    width = pixelWidth;
                if (pixelHeight > height)
                    height = pixelHeight;
            }
        }

        private static bool SameOrientation(int width, int height, int otherWidth, int otherHeight)
        {
            var portrait = height >= width;
            var otherPortrait = otherHeight >= otherWidth;
            return portrait == otherPortrait;
        }

        private void ApplyOverlayRoot(Rect safe, int width, int height)
        {
            // Overlay roots are sized by CanvasScaler with point anchors. Stretch
            // anchors against that root collapse the canvas to 0×0, zero out header
            // labels, and fight the scaler every frame.
            ResolveOverlayRect(safe, width, height, out var size, out var position);
            _rect.localScale = Vector3.one;
            _rect.anchorMin = Vector2.zero;
            _rect.anchorMax = Vector2.zero;
            _rect.pivot = new Vector2(0.5f, 0.5f);
            if ((_rect.sizeDelta - size).sqrMagnitude > 0.25f)
                _rect.sizeDelta = size;
            if ((_rect.anchoredPosition - position).sqrMagnitude > 0.25f)
                _rect.anchoredPosition = position;
        }

        private void ResolveOverlayRect(Rect safe, int width, int height, out Vector2 size, out Vector2 position)
        {
            var scale = Mathf.Max(0.01f, _canvas != null ? _canvas.scaleFactor : 1f);
            var consistent = IsSafeAreaConsistent(width, height, safe);
            var fullBleed = !consistent || IsFullBleed(width, height, safe);
            if (!fullBleed && consistent)
            {
                var x = safe.xMin / scale;
                var y = safe.yMin / scale;
                size = new Vector2(safe.width / scale, safe.height / scale);
                position = new Vector2(x + size.x * 0.5f, y + size.y * 0.5f);
                return;
            }

            size = new Vector2(width / scale, height / scale);
            position = size * 0.5f;
        }

        private bool NeedsOverlayRepair(int width, int height)
        {
            if (_canvas == null || _canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                return false;
            if (width < 1 || height < 1 || _canvas.scaleFactor < 0.01f)
                return false;

            ResolveOverlayRect(Screen.safeArea, width, height, out var size, out var position);
            if (_rect.anchorMin != Vector2.zero || _rect.anchorMax != Vector2.zero)
                return true;
            if (Mathf.Abs(_rect.pivot.x - 0.5f) > 0.01f || Mathf.Abs(_rect.pivot.y - 0.5f) > 0.01f)
                return true;
            return (_rect.sizeDelta - size).sqrMagnitude > 1f
                || (_rect.anchoredPosition - position).sqrMagnitude > 1f;
        }

        private bool OverlayCoversScreen(int width, int height)
        {
            if (_canvas == null || _canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                return true;
            if (_rect == null || width < 8 || height < 8 || _canvas.scaleFactor < 0.01f)
                return false;

            _rect.GetWorldCorners(_corners);
            var coverWidth = _corners[2].x - _corners[0].x;
            var coverHeight = _corners[2].y - _corners[0].y;
            // Notch / gesture bars can keep cover under 100%; do not ForceApply forever.
            if (coverWidth < width * 0.85f || coverHeight < height * 0.85f)
                return false;

            return _corners[0].x > -width * 0.12f
                && _corners[0].y > -height * 0.12f
                && _corners[2].x < width * 1.12f
                && _corners[2].y < height * 1.12f;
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
