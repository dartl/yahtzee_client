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
            if (estimateText != null)
                estimateText.text = value ?? string.Empty;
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
            if (tipText != null)
                tipText.text = _serverTip;

            // Defer measure to LateUpdate — width is often 0 during Bind/Ensure.
            _tipFitted = false;
        }

        private void LateUpdate()
        {
            if (!_tipVisible || tipCard == null || !tipCard.activeInHierarchy || tipText == null)
                return;
            if (_tipFitted)
                return;

            Canvas.ForceUpdateCanvases();
            MatchmakingSearchViewBuilder.FitTipCardHeight(tipCard, tipText);
            var cardRt = tipCard.transform as RectTransform;
            _tipFitted = cardRt != null && cardRt.rect.width >= 200f;
        }

        private bool _tipFitted;
        private bool _tipVisible;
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
