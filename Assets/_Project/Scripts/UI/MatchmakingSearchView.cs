using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Yahtzee.Localization;

namespace Yahtzee.UI
{
    /// <summary>
    /// Figma Online Quick Search (97:155 searching / 97:206 empty).
    /// </summary>
    public sealed class MatchmakingSearchView : MonoBehaviour
    {
        public enum ViewState
        {
            Searching,
            Empty
        }

        [SerializeField] private GameObject queueRow;
        [SerializeField] private TextMeshProUGUI queueBadgeText;
        [SerializeField] private Image queueDot;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI subtitleText;
        [SerializeField] private GameObject radarSearching;
        [SerializeField] private GameObject radarEmpty;
        [SerializeField] private GameObject searchingBlock;
        [SerializeField] private GameObject emptyBlock;
        [SerializeField] private TextMeshProUGUI timerText;
        [SerializeField] private TextMeshProUGUI estimateText;
        [SerializeField] private TextMeshProUGUI emptyBodyText;
        [SerializeField] private GameObject tipCard;
        [SerializeField] private TextMeshProUGUI tipText;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button backButton;

        private ViewState _state = ViewState.Searching;
        private int _queueMode;

        public TextMeshProUGUI TimerText => timerText;
        public TextMeshProUGUI EstimateText => estimateText;
        public Button ContinueButton => continueButton;
        public Button BackButton => backButton;
        public ViewState State => _state;

        public void Bind(
            GameObject queueRowGo,
            TextMeshProUGUI queueBadge,
            Image dot,
            TextMeshProUGUI title,
            TextMeshProUGUI subtitle,
            GameObject radarSearch,
            GameObject radarIdle,
            GameObject searching,
            GameObject empty,
            TextMeshProUGUI timer,
            TextMeshProUGUI estimate,
            TextMeshProUGUI emptyBody,
            GameObject tip,
            TextMeshProUGUI tipLabel,
            Button continueBtn,
            Button backBtn)
        {
            queueRow = queueRowGo;
            queueBadgeText = queueBadge;
            queueDot = dot;
            titleText = title;
            subtitleText = subtitle;
            radarSearching = radarSearch;
            radarEmpty = radarIdle;
            searchingBlock = searching;
            emptyBlock = empty;
            timerText = timer;
            estimateText = estimate;
            emptyBodyText = emptyBody;
            tipCard = tip;
            tipText = tipLabel;
            continueButton = continueBtn;
            backButton = backBtn;
            EnsureTipInfoCircle();
        }

        private void OnEnable()
        {
            EnsureTipInfoCircle();
        }

        public void SetQueueMode(int queueMode)
        {
            _queueMode = queueMode;
            if (_state == ViewState.Searching)
                ApplySearchingCopy();
        }

        public void SetState(ViewState state)
        {
            _state = state;
            var searching = state == ViewState.Searching;

            // Figma 97:206 — queue pill only while actively searching.
            if (queueRow != null)
                queueRow.SetActive(searching);
            if (radarSearching != null)
                radarSearching.SetActive(searching);
            if (radarEmpty != null)
                radarEmpty.SetActive(!searching);
            if (searchingBlock != null)
                searchingBlock.SetActive(searching);
            if (emptyBlock != null)
                emptyBlock.SetActive(!searching);
            if (tipCard != null)
                tipCard.SetActive(searching);
            if (continueButton != null)
                continueButton.gameObject.SetActive(!searching);

            PlaceEstimate(searching);
            FitEstimateBadge();
            _columnFitted = false;

            if (queueDot != null)
                queueDot.color = searching
                    ? MatchmakingSearchViewBuilder.DotActive
                    : MatchmakingSearchViewBuilder.DotIdle;

            if (searching)
                ApplySearchingCopy();
            else
                ApplyEmptyCopy();

            _tipFitted = false;
            RefreshTip();
        }

        public void SetTimer(string value)
        {
            if (timerText != null)
                timerText.text = value ?? "00:00";
        }

        public void SetEstimate(string value)
        {
            if (estimateText == null)
                return;

            estimateText.text = value ?? string.Empty;
            FitEstimateBadge();
        }

        public void SetQueueCount(int count)
        {
            if (queueBadgeText == null)
                return;

            count = Mathf.Max(0, count);
            if (count == 0)
                queueBadgeText.text = GameText.Get("ui.matchmaking.queue_now_zero");
            else if (count == 1)
                queueBadgeText.text = GameText.Get("ui.matchmaking.queue_now_one");
            else
                queueBadgeText.text = GameText.Format("ui.matchmaking.queue_now_many", count.ToString());

            MatchmakingSearchViewBuilder.FitQueueBadge(queueBadgeText.transform.parent);
        }

        public void SetTip(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                HideTip();
                return;
            }

            _serverTip = message.Trim();
            _tipVisible = true;
            RefreshTip();
        }

        public void HideTip()
        {
            _serverTip = null;
            _tipVisible = false;
            if (tipCard != null)
                tipCard.SetActive(false);
            _tipFitted = false;
        }

        public void RefreshLocalizedCopy()
        {
            if (_state == ViewState.Searching)
                ApplySearchingCopy();
            else
                ApplyEmptyCopy();

            RefreshTip();
            if (emptyBodyText != null)
                emptyBodyText.text = GameText.Get("ui.matchmaking.patience_body");

            StyleContinueCaption();
            StyleBackCaption();
        }

        private void ApplySearchingCopy()
        {
            if (titleText != null)
            {
                if (_queueMode == 1)
                    titleText.text = GameText.Get("ui.matchmaking.title_ranked");
                else if (_queueMode == 2)
                    titleText.text = GameText.Get("ui.matchmaking.title_tournament");
                else
                    titleText.text = GameText.Get("ui.matchmaking.title_quick");
            }

            if (subtitleText != null)
                subtitleText.text = GameText.Get("ui.matchmaking.subtitle_searching");
        }

        private void ApplyEmptyCopy()
        {
            if (titleText != null)
                titleText.text = GameText.Get("ui.matchmaking.title_empty");
            if (subtitleText != null)
                subtitleText.text = GameText.Get("ui.matchmaking.subtitle_empty");
            if (emptyBodyText != null)
                emptyBodyText.text = GameText.Get("ui.matchmaking.patience_body");
            StyleContinueCaption();
        }

        private void RefreshTip()
        {
            if (!_tipVisible || string.IsNullOrEmpty(_serverTip))
            {
                if (tipCard != null)
                    tipCard.SetActive(false);
                return;
            }

            if (tipCard != null)
                tipCard.SetActive(true);
            EnsureTipInfoCircle();
            if (tipText != null)
                tipText.text = _serverTip;

            // Defer measure to LateUpdate — width is often 0 during Bind/Ensure.
            _tipFitted = false;
        }

        private void LateUpdate()
        {
            FitColumnToCanvas();

            if (!_tipVisible || tipCard == null || !tipCard.activeInHierarchy || tipText == null)
                return;
            if (_tipFitted)
                return;

            Canvas.ForceUpdateCanvases();
            MatchmakingSearchViewBuilder.FitTipCardHeight(tipCard, tipText);
            var cardRt = tipCard.transform as RectTransform;
            _tipFitted = cardRt != null && cardRt.rect.width >= 200f;
            _columnFitted = false;
        }

        /// <summary>
        /// The wait pill belongs to the searching block. The patience screen is a failed
        /// search, so that block stays hidden and the estimate goes with it.
        /// </summary>
        /// <summary>
        /// Prefab reload drops the runtime circle sprite, so the info badge is rebuilt as a disc.
        /// </summary>
        private void EnsureTipInfoCircle()
        {
            if (tipCard == null)
                return;

            var info = tipCard.transform.Find("Margin/Info");
            var img = info != null ? info.GetComponent<Image>() : null;
            if (img == null)
                return;

            var rounded = info.GetComponent<UiRoundedImage>();
            if (rounded != null)
            {
                if (Application.isPlaying)
                    Destroy(rounded);
                else
                    DestroyImmediate(rounded);
            }

            var diameter = 59f;
            var le = info.GetComponent<LayoutElement>();
            if (le != null && le.preferredWidth > 0f)
                diameter = le.preferredWidth;
            var atlas = Mathf.Clamp(Mathf.RoundToInt(Mathf.Max(24f, diameter) * 8f), 128, 1024);
            img.sprite = UiFactory.CreateRoundedSprite(atlas, atlas, atlas / 2);
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.pixelsPerUnitMultiplier = 1f;
            img.raycastTarget = false;
        }

        private void PlaceEstimate(bool searching)
        {
            if (estimateText == null)
                return;

            var badge = estimateText.transform.parent as RectTransform;
            if (badge == null)
                return;

            if (searchingBlock != null && badge.parent != searchingBlock.transform)
                badge.SetParent(searchingBlock.transform, false);

            badge.SetAsLastSibling();
            badge.gameObject.SetActive(searching);
        }

        /// <summary>
        /// Hug the clock and the estimate. A full-pill sprite with preserveAspect draws
        /// shorter than the label, so the capsule is sliced and the width follows the text.
        /// </summary>
        private void FitEstimateBadge()
        {
            if (estimateText == null)
                return;

            var badge = estimateText.transform.parent as RectTransform;
            if (badge == null)
                return;

            var rounded = badge.GetComponent<UiRoundedImage>();
            if (rounded != null)
                rounded.ForceFullPill = false;

            var image = badge.GetComponent<Image>();
            if (image != null)
            {
                image.type = Image.Type.Sliced;
                image.preserveAspect = false;
            }

            estimateText.enableWordWrapping = false;
            estimateText.overflowMode = TextOverflowModes.Overflow;
            var textWidth = Mathf.Ceil(estimateText.GetPreferredValues(estimateText.text ?? string.Empty).x);
            var textLe = estimateText.GetComponent<LayoutElement>();
            if (textLe != null)
            {
                textLe.preferredWidth = textWidth;
                textLe.minWidth = textWidth;
                textLe.flexibleWidth = 0f;
            }

            var layout = badge.GetComponent<HorizontalLayoutGroup>();
            var pad = layout != null ? layout.padding.left + layout.padding.right : 0;
            var gap = layout != null ? layout.spacing : 0f;
            var clock = badge.Find("Clock") as RectTransform;
            var clockWidth = 0f;
            if (clock != null)
            {
                var clockLe = clock.GetComponent<LayoutElement>();
                clockWidth = clockLe != null && clockLe.preferredWidth > 0f
                    ? clockLe.preferredWidth
                    : clock.rect.width;
            }

            var badgeWidth = pad + gap + clockWidth + textWidth;
            var badgeLe = badge.GetComponent<LayoutElement>();
            if (badgeLe != null)
            {
                badgeLe.preferredWidth = badgeWidth;
                badgeLe.minWidth = badgeWidth;
                badgeLe.flexibleWidth = 0f;
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(badge);
        }

        /// <summary>
        /// Width-scaled Figma chrome is taller than a 1080x1920 canvas, which pushes
        /// Back below the screen and clips the title into a few dots. Scale the column
        /// down just enough to keep the title and the bottom actions inside the canvas.
        /// </summary>
        private void FitColumnToCanvas()
        {
            var column = transform.Find("Column") as RectTransform;
            var canvas = GetComponentInParent<Canvas>();
            var canvasRt = canvas != null ? canvas.transform as RectTransform : null;
            if (column == null || canvasRt == null)
                return;

            var canvasSize = canvasRt.rect.size;
            // CanvasScaler can report a taller rect than the Game view actually shows.
            if (canvas.scaleFactor > 0.01f && Screen.height > 8)
            {
                var visibleHeight = Screen.height / canvas.scaleFactor;
                if (visibleHeight > 8f)
                    canvasSize.y = Mathf.Min(canvasSize.y, visibleHeight);
            }
            if (canvas.scaleFactor > 0.01f && Screen.width > 8)
            {
                var visibleWidth = Screen.width / canvas.scaleFactor;
                if (visibleWidth > 8f)
                    canvasSize.x = Mathf.Min(canvasSize.x, visibleWidth);
            }
            if (canvasSize.x < 8f || canvasSize.y < 8f)
                return;
            if (_columnFitted
                && Mathf.Abs(_fittedCanvas.x - canvasSize.x) < 8f
                && Mathf.Abs(_fittedCanvas.y - canvasSize.y) < 8f
                && !ColumnEscapesCanvas(column, canvasRt))
                return;

            column.localScale = Vector3.one;
            column.anchorMin = Vector2.zero;
            column.anchorMax = Vector2.one;
            column.pivot = new Vector2(0.5f, 0.5f);
            column.offsetMin = Vector2.zero;
            column.offsetMax = Vector2.zero;
            column.anchoredPosition = Vector2.zero;

            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(column);

            var needed = ColumnContentHeight(column);
            if (needed > canvasSize.y + 1f)
            {
                var scale = canvasSize.y / needed;
                column.pivot = new Vector2(0.5f, 1f);
                column.anchorMin = new Vector2(0.5f, 1f);
                column.anchorMax = new Vector2(0.5f, 1f);
                column.sizeDelta = new Vector2(canvasSize.x / scale, canvasSize.y / scale);
                column.anchoredPosition = Vector2.zero;
                column.localScale = new Vector3(scale, scale, 1f);
                LayoutRebuilder.ForceRebuildLayoutImmediate(column);
            }

            _fittedCanvas = canvasSize;
            _columnFitted = true;
        }

        private static readonly Vector3[] CanvasCorners = new Vector3[4];
        private static readonly Vector3[] ChildCorners = new Vector3[4];

        private static bool ColumnEscapesCanvas(RectTransform column, RectTransform canvasRt)
        {
            canvasRt.GetWorldCorners(CanvasCorners);
            var canvasBottom = Mathf.Min(CanvasCorners[0].y, CanvasCorners[1].y);
            var canvasTop = Mathf.Max(CanvasCorners[0].y, CanvasCorners[1].y);

            for (var i = 0; i < column.childCount; i++)
            {
                var child = column.GetChild(i) as RectTransform;
                if (child == null || !child.gameObject.activeSelf)
                    continue;

                child.GetWorldCorners(ChildCorners);
                var bottom = Mathf.Min(ChildCorners[0].y, ChildCorners[1].y);
                var top = Mathf.Max(ChildCorners[0].y, ChildCorners[1].y);
                if (bottom < canvasBottom - 1f || top > canvasTop + 1f)
                    return true;
            }

            return false;
        }

        private static float ColumnContentHeight(RectTransform column)
        {
            var minY = float.PositiveInfinity;
            var maxY = float.NegativeInfinity;
            for (var i = 0; i < column.childCount; i++)
            {
                var child = column.GetChild(i) as RectTransform;
                if (child == null || !child.gameObject.activeSelf)
                    continue;

                child.GetWorldCorners(ChildCorners);
                minY = Mathf.Min(minY, ChildCorners[0].y, ChildCorners[1].y);
                maxY = Mathf.Max(maxY, ChildCorners[0].y, ChildCorners[1].y);
            }

            if (float.IsInfinity(minY) || float.IsInfinity(maxY))
                return column.rect.height;

            var scale = Mathf.Abs(column.lossyScale.y);
            if (scale < 0.0001f)
                scale = 1f;
            return (maxY - minY) / scale;
        }

        private bool _tipFitted;
        private bool _columnFitted;
        private bool _tipVisible;
        private Vector2 _fittedCanvas;
        private string _serverTip;

        private void StyleContinueCaption()
        {
            if (continueButton == null)
                return;

            var label = continueButton.transform.Find("Face/Label")?.GetComponent<TextMeshProUGUI>()
                ?? UiFactory.GetButtonCaptionTmp(continueButton);
            if (label == null)
                return;

            var caption = GameText.Get("ui.matchmaking.continue_search");
            UiFactory.StyleFigmaTmp(
                label,
                caption,
                18f,
                ModeHubFactory.ExtraBold,
                Color.white,
                TextAlignmentOptions.Center,
                0.45f);
            label.enableWordWrapping = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
        }

        private void StyleBackCaption()
        {
            if (backButton == null)
                return;

            var label = backButton.transform.Find("Face/Label")?.GetComponent<TextMeshProUGUI>()
                ?? UiFactory.GetButtonCaptionTmp(backButton);
            if (label == null)
                return;

            label.text = GameText.Get("ui.common.back");
        }
    }
}
