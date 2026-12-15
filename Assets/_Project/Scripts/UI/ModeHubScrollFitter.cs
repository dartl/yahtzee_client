using UnityEngine;
using UnityEngine.UI;

namespace Yahtzee.UI
{
    /// <summary>
    /// ModeHub card list: scroll only when content overflows; otherwise center the
    /// cards vertically in the space between Header and Back.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ModeHubScrollFitter : MonoBehaviour
    {
        private ScrollRect _scroll;
        private ContentSizeFitter _fitter;
        private VerticalLayoutGroup _layout;
        private int _attempts;
        private float _fittedViewHeight = -1f;

        public static void Bind(ScrollRect scroll)
        {
            if (scroll == null)
                return;

            var fitter = scroll.GetComponent<ModeHubScrollFitter>() ?? scroll.gameObject.AddComponent<ModeHubScrollFitter>();
            fitter._scroll = scroll;
            fitter._fitter = scroll.content != null ? scroll.content.GetComponent<ContentSizeFitter>() : null;
            fitter._layout = scroll.content != null ? scroll.content.GetComponent<VerticalLayoutGroup>() : null;
            fitter._attempts = 0;
            fitter._fittedViewHeight = -1f;
            fitter.enabled = true;
        }

        private void LateUpdate()
        {
            if (_scroll == null || _scroll.content == null || _scroll.viewport == null)
            {
                enabled = false;
                return;
            }

            // Measure preferred height while top-anchored / PreferredSize so tall
            // layouts aren't under-reported after a previous centered stretch.
            ApplyTopAnchoredMeasureMode();
            LayoutRebuilder.ForceRebuildLayoutImmediate(_scroll.content);

            var viewH = _scroll.viewport.rect.height;
            if (viewH < 8f)
            {
                _attempts++;
                if (_attempts > 16)
                    enabled = false;
                return;
            }

            var contentH = LayoutUtility.GetPreferredHeight(_scroll.content);
            if (contentH < 1f)
                contentH = _scroll.content.rect.height;

            var needsScroll = contentH > viewH + 1f;
            _scroll.vertical = needsScroll;

            if (needsScroll)
            {
                ApplyScrollingLayout(contentH);
                _scroll.verticalNormalizedPosition = 1f;
            }
            else
            {
                ApplyCenteredLayout();
                _scroll.verticalNormalizedPosition = 1f;
            }

            // Lock size after the first successful fit so PreferredSize doesn't thrash.
            if (_fitter != null && needsScroll)
            {
                _fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                _fitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
            }

            _fittedViewHeight = viewH;
            enabled = false;
        }

        private void OnRectTransformDimensionsChange()
        {
            if (_scroll == null || _scroll.viewport == null)
                return;
            var viewH = _scroll.viewport.rect.height;
            // Ignore 1px safe-area jitter that re-armed fitters every frame on phones.
            if (_fittedViewHeight > 0f && Mathf.Abs(viewH - _fittedViewHeight) < 8f)
                return;
            _attempts = 0;
            enabled = true;
        }

        private void ApplyTopAnchoredMeasureMode()
        {
            var content = _scroll.content;
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, content.sizeDelta.y);

            if (_fitter != null)
            {
                _fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                _fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }

            if (_layout != null)
                _layout.childAlignment = TextAnchor.UpperCenter;
        }

        private void ApplyScrollingLayout(float contentH)
        {
            var content = _scroll.content;
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, contentH);

            if (_fitter != null)
            {
                _fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                _fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }

            if (_layout != null)
                _layout.childAlignment = TextAnchor.UpperCenter;
        }

        private void ApplyCenteredLayout()
        {
            var content = _scroll.content;
            content.anchorMin = Vector2.zero;
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 0.5f);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;

            if (_fitter != null)
            {
                _fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                _fitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
            }

            if (_layout != null)
                _layout.childAlignment = TextAnchor.MiddleCenter;
        }
    }
}
