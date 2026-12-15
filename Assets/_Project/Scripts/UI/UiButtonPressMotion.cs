using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Yahtzee.UI
{
    /// <summary>
    /// Hover / press motion for flat 2.5D buttons (scale, optional sink, face brighten).
    /// Not a design/chrome class — face color here is only the rest tint for motion.
    /// Mode hub visuals live in <see cref="ModeCardChrome"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UiButtonPressMotion : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private float hoverLiftPx = 1.5f;
        [SerializeField] private float pressSinkPx = 3f;
        [SerializeField] private float hoverScale = 1.02f;
        [SerializeField] private float pressScale = 0.97f;
        [SerializeField] private float lerpSpeed = 18f;
        [SerializeField] private float hoverBrighten = 1.06f;

        private RectTransform _rect;
        private Image _face;
        private Image _ledge;
        private Color _faceBase = Color.white;
        private Vector3 _restScale = Vector3.one;
        private float _posOffset;
        private float _targetOffset;
        private float _targetScale = 1f;
        private bool _hovered;
        private bool _pressed;
        private bool _layoutDriven;
        private bool _scaleCaptured;
        private Button _button;

        public static void Ensure(Button button)
        {
            if (button == null)
                return;

            var legacy = button.GetComponent<NeonButtonMotion>();
            if (legacy != null)
                legacy.enabled = false;

            if (button.GetComponent<UiButtonPressMotion>() == null)
                button.gameObject.AddComponent<UiButtonPressMotion>();
        }

        /// <summary>Rest face tint used while hovering / pressing. Does not own chrome layout.</summary>
        public void BindRestFace(Color faceColor, float pressSinkPx = -1f, float hoverBrightenMul = -1f, float hoverScaleMul = -1f)
        {
            if (pressSinkPx > 0f)
                this.pressSinkPx = Mathf.Max(2f, pressSinkPx);
            if (hoverBrightenMul > 0f)
                hoverBrighten = hoverBrightenMul;
            if (hoverScaleMul > 0f)
                hoverScale = hoverScaleMul;
            _faceBase = faceColor;
            if (_face != null)
                _face.color = faceColor;
        }

        private void Awake()
        {
            Cache();
        }

        private void OnEnable()
        {
            Cache();
            _hovered = false;
            _pressed = false;
            _targetOffset = 0f;
            _targetScale = 1f;
            _posOffset = 0f;
            ApplyImmediate();
        }

        private void OnDisable()
        {
            if (_rect != null && _scaleCaptured)
                _rect.localScale = _restScale;
            if (_face != null)
                _face.color = _faceBase;
            if (_ledge != null)
                _ledge.enabled = true;
            _posOffset = 0f;
        }

        private bool IsInteractive
        {
            get
            {
                if (_button == null)
                    _button = GetComponent<Button>();
                return _button == null || _button.IsInteractable();
            }
        }

        private void Cache()
        {
            _rect = transform as RectTransform;
            _button = GetComponent<Button>();
            var parentLayout = GetComponentInParent<LayoutGroup>();
            _layoutDriven = parentLayout != null && parentLayout.transform != transform;
            if (_rect != null
                && (Mathf.Abs(_rect.anchorMax.x - _rect.anchorMin.x) > 0.001f
                    || Mathf.Abs(_rect.anchorMax.y - _rect.anchorMin.y) > 0.001f))
                _layoutDriven = true;

            if (_rect != null && !_scaleCaptured)
            {
                _restScale = _rect.localScale;
                if (_restScale.sqrMagnitude < 0.0001f)
                    _restScale = Vector3.one;
                _scaleCaptured = true;
            }

            var faceTransform = transform.Find("Face");
            _face = faceTransform != null
                ? faceTransform.GetComponent<Image>()
                : GetComponent<Image>();
            if (_face != null && _face.color.a > 0.01f)
                _faceBase = _face.color;

            var ledge = transform.Find("DepthLedge");
            if (ledge != null)
            {
                _ledge = ledge.GetComponent<Image>();
                var ignore = ledge.GetComponent<LayoutElement>();
                if (ignore == null)
                    ignore = ledge.gameObject.AddComponent<LayoutElement>();
                ignore.ignoreLayout = true;
            }
        }

        private void LateUpdate()
        {
            if (_rect == null)
                return;

            if (!IsInteractive)
            {
                if (_hovered || _pressed || !Mathf.Approximately(_targetScale, 1f) || !Mathf.Approximately(_targetOffset, 0f))
                {
                    _hovered = false;
                    _pressed = false;
                    _targetOffset = 0f;
                    _targetScale = 1f;
                }
            }

            var currentScale = _rect.localScale.x / Mathf.Max(0.0001f, _restScale.x);
            var atRest = !_hovered
                && !_pressed
                && Mathf.Abs(currentScale - 1f) < 0.001f
                && Mathf.Abs(_targetScale - 1f) < 0.001f
                && Mathf.Abs(_posOffset) < 0.01f
                && Mathf.Abs(_targetOffset) < 0.01f;
            if (atRest)
            {
                if (_face != null)
                {
                    var c = _face.color;
                    if (Mathf.Abs(c.r - _faceBase.r) > 0.002f
                        || Mathf.Abs(c.g - _faceBase.g) > 0.002f
                        || Mathf.Abs(c.b - _faceBase.b) > 0.002f
                        || Mathf.Abs(c.a - _faceBase.a) > 0.002f)
                        _face.color = _faceBase;
                }
                return;
            }

            var nextScale = Mathf.Lerp(
                currentScale,
                _targetScale,
                1f - Mathf.Exp(-lerpSpeed * Time.unscaledDeltaTime));
            _rect.localScale = _restScale * nextScale;

            if (!_layoutDriven)
            {
                var nextOffset = Mathf.Lerp(
                    _posOffset,
                    _targetOffset,
                    1f - Mathf.Exp(-lerpSpeed * Time.unscaledDeltaTime));
                var delta = nextOffset - _posOffset;
                if (Mathf.Abs(delta) > 0.001f)
                    _rect.anchoredPosition += new Vector2(0f, delta);
                _posOffset = nextOffset;
            }

            if (_face != null)
            {
                var lit = _hovered && !_pressed ? hoverBrighten : 1f;
                var target = new Color(
                    Mathf.Clamp01(_faceBase.r * lit),
                    Mathf.Clamp01(_faceBase.g * lit),
                    Mathf.Clamp01(_faceBase.b * lit),
                    _faceBase.a);
                _face.color = Color.Lerp(_face.color, target, 1f - Mathf.Exp(-lerpSpeed * Time.unscaledDeltaTime));
            }

            if (_ledge != null)
                _ledge.enabled = !_pressed;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!IsInteractive)
                return;

            _hovered = true;
            RefreshTarget();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
            _pressed = false;
            RefreshTarget();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!IsInteractive)
                return;

            _pressed = true;
            RefreshTarget();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _pressed = false;
            RefreshTarget();
        }

        private void RefreshTarget()
        {
            if (_pressed)
            {
                _targetOffset = _layoutDriven ? 0f : -pressSinkPx;
                _targetScale = pressScale;
            }
            else if (_hovered)
            {
                _targetOffset = _layoutDriven ? 0f : hoverLiftPx;
                _targetScale = hoverScale;
            }
            else
            {
                _targetOffset = 0f;
                _targetScale = 1f;
            }
        }

        private void ApplyImmediate()
        {
            if (_rect == null)
                return;

            _rect.localScale = _restScale * _targetScale;
            _posOffset = _targetOffset;
            if (_face != null)
                _face.color = _faceBase;
            if (_ledge != null)
                _ledge.enabled = !_pressed;
        }
    }
}
