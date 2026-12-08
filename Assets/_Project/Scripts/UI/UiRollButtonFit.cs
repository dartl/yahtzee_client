using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Yahtzee.UI
{
    /// <summary>
    /// Keeps BtnRoll at a fixed outer size. Only the caption font shrinks when
    /// [dice][text][badge] would overflow the button width.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class UiRollButtonFit : MonoBehaviour
    {
        // Figma 4:279 baseline (Pilot px).
        private const float CaptionMax = 17f;
        private const float CaptionMin = 10f;
        private const float BadgeFont = 14f;
        private const float DiceW = 21.25f;
        private const float DiceH = 25.5f;
        private const float BadgeW = 44f;
        private const float BadgeH = 24f;
        private const float Gap = 12f;
        private const float SidePad = 14f;

        [SerializeField] private RectTransform content;
        [SerializeField] private Image diceIcon;
        [SerializeField] private LayoutElement diceLayout;
        [SerializeField] private TextMeshProUGUI caption;
        [SerializeField] private LayoutElement captionLayout;
        [SerializeField] private RectTransform badge;
        [SerializeField] private LayoutElement badgeLayout;
        [SerializeField] private TextMeshProUGUI badgeLabel;
        [SerializeField] private HorizontalLayoutGroup contentLayout;

        private RectTransform _rect;
        private float _lastWidth = -1f;
        private string _lastCaption;
        private string _lastBadge;
        private bool _lastBadgeVisible;

        public void Bind(
            RectTransform contentRoot,
            Image dice,
            TextMeshProUGUI captionTmp,
            RectTransform badgeRoot,
            TextMeshProUGUI badgeTmp)
        {
            content = contentRoot;
            diceIcon = dice;
            diceLayout = dice != null ? dice.GetComponent<LayoutElement>() : null;
            caption = captionTmp;
            captionLayout = captionTmp != null ? captionTmp.GetComponent<LayoutElement>() : null;
            badge = badgeRoot;
            badgeLayout = badgeRoot != null ? badgeRoot.GetComponent<LayoutElement>() : null;
            badgeLabel = badgeTmp;
            contentLayout = contentRoot != null ? contentRoot.GetComponent<HorizontalLayoutGroup>() : null;
            Fit(true);
        }

        private void OnEnable()
        {
            _rect = transform as RectTransform;
            Fit(true);
        }

        private void OnRectTransformDimensionsChange()
        {
            Fit(false);
        }

        private void LateUpdate()
        {
            var badgeVisible = BadgeVisible;
            if (caption != null && caption.text != _lastCaption
                || badgeLabel != null && badgeLabel.text != _lastBadge
                || badgeVisible != _lastBadgeVisible)
                Fit(true);
        }

        private bool BadgeVisible =>
            badge != null && badge.gameObject.activeInHierarchy;

        public void Fit(bool force)
        {
            if (_rect == null)
                _rect = transform as RectTransform;
            if (_rect == null || content == null || caption == null)
                return;

            // Button outer size must stay layout-driven — never grow/shrink with caption.
            LockButtonOuterSize();

            var width = _rect.rect.width;
            var badgeVisible = BadgeVisible;
            if (!force && Mathf.Abs(width - _lastWidth) < 0.5f
                && caption.text == _lastCaption
                && (badgeLabel == null || badgeLabel.text == _lastBadge)
                && badgeVisible == _lastBadgeVisible)
                return;

            _lastWidth = width;
            _lastCaption = caption.text;
            _lastBadge = badgeLabel != null ? badgeLabel.text : null;
            _lastBadgeVisible = badgeVisible;

            ApplyFixedChrome(badgeVisible);

            var available = Mathf.Max(40f, width - SidePad * 2f);
            var chrome = FixedChromeWidth(badgeVisible);
            var textBudget = Mathf.Max(24f, available - chrome);

            // Start at full caption size, then shrink only the text until it fits.
            var fontSize = CaptionMax;
            ApplyCaptionSize(fontSize);
            if (captionLayout != null && captionLayout.preferredWidth > textBudget)
            {
                var lo = CaptionMin;
                var hi = CaptionMax;
                for (var i = 0; i < 12; i++)
                {
                    var mid = (lo + hi) * 0.5f;
                    ApplyCaptionSize(mid);
                    if (captionLayout.preferredWidth <= textBudget)
                        lo = mid;
                    else
                        hi = mid;
                }

                fontSize = lo;
                ApplyCaptionSize(fontSize);
            }

            if (contentLayout != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        }

        private void LockButtonOuterSize()
        {
            var le = GetComponent<LayoutElement>();
            if (le == null)
                return;

            // Width follows the footer; height stays the Pilot footer control size.
            le.minWidth = 0f;
            le.preferredWidth = -1f;
            le.flexibleWidth = 1f;
            le.minHeight = Mathf.Max(le.minHeight, UiFactory.PilotPx(60f));
            le.preferredHeight = UiFactory.PilotPx(60f);
        }

        private float FixedChromeWidth(bool badgeVisible)
        {
            // dice + gap before text (+ gap + badge when visible)
            var width = DiceW + Gap;
            if (badgeVisible)
                width += Gap + BadgeW;
            return width;
        }

        private void ApplyFixedChrome(bool badgeVisible)
        {
            if (contentLayout != null)
                contentLayout.spacing = Gap;

            if (diceLayout != null)
            {
                diceLayout.preferredWidth = DiceW;
                diceLayout.preferredHeight = DiceH;
                diceLayout.minWidth = DiceW;
                diceLayout.minHeight = DiceH;
                diceLayout.flexibleWidth = 0f;
            }

            if (diceIcon != null)
                diceIcon.rectTransform.sizeDelta = new Vector2(DiceW, DiceH);

            if (badgeLayout != null)
            {
                badgeLayout.minWidth = BadgeW;
                badgeLayout.preferredWidth = BadgeW;
                badgeLayout.minHeight = BadgeH;
                badgeLayout.preferredHeight = BadgeH;
                badgeLayout.flexibleWidth = 0f;
                badgeLayout.ignoreLayout = !badgeVisible;
            }

            if (badge != null)
                badge.sizeDelta = new Vector2(BadgeW, BadgeH);

            if (badgeLabel != null)
            {
                badgeLabel.enableAutoSizing = false;
                badgeLabel.fontSize = BadgeFont;
                badgeLabel.fontSizeMin = BadgeFont;
                badgeLabel.fontSizeMax = BadgeFont;
                badgeLabel.enableWordWrapping = false;
                badgeLabel.ForceMeshUpdate();
            }
        }

        private void ApplyCaptionSize(float fontSize)
        {
            fontSize = Mathf.Clamp(fontSize, CaptionMin, CaptionMax);
            caption.enableAutoSizing = false;
            caption.fontSize = fontSize;
            caption.fontSizeMin = CaptionMin;
            caption.fontSizeMax = CaptionMax;
            caption.enableWordWrapping = false;
            caption.overflowMode = TextOverflowModes.Overflow;
            caption.ForceMeshUpdate();

            if (captionLayout == null)
                return;

            captionLayout.preferredWidth = Mathf.Max(8f, caption.preferredWidth + 2f);
            captionLayout.preferredHeight = Mathf.Max(18f, fontSize + 8f);
            captionLayout.flexibleWidth = 0f;
            captionLayout.minWidth = 0f;
            var capRect = caption.rectTransform;
            capRect.sizeDelta = new Vector2(captionLayout.preferredWidth, captionLayout.preferredHeight);
        }
    }
}
