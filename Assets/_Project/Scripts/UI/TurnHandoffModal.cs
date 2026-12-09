using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Yahtzee.Localization;

namespace Yahtzee.UI
{
    /// <summary>
    /// Figma Turn Handoff Modal (node 95:120) — Pass &amp; Play device pass dialog.
    /// Prefab path: Assets/Prefabs/UI/Overlays/TurnHandoffModal.prefab
    /// Height hugs content; uniform scale keeps the card on short phones.
    /// </summary>
    [ExecuteAlways]
    public sealed class TurnHandoffModal : MonoBehaviour
    {
        [SerializeField] private Image shade;
        [SerializeField] private RectTransform card;
        [SerializeField] private TextMeshProUGUI title;
        [SerializeField] private TextMeshProUGUI subtitle;
        [SerializeField] private Button readyButton;

        private int _fitFrame = -1;

        public Button ReadyButton => readyButton;

        public void Bind(UnityAction onReady)
        {
            if (readyButton == null || onReady == null)
                return;

            readyButton.onClick.RemoveAllListeners();
            readyButton.onClick.AddListener(onReady);
        }

        public void SetContent(string titleText, string subtitleText, string buttonCaption)
        {
            if (title != null)
                title.text = titleText ?? string.Empty;
            if (subtitle != null)
            {
                subtitle.text = subtitleText ?? string.Empty;
                subtitle.textWrappingMode = string.IsNullOrEmpty(subtitleText)
                    ? TextWrappingModes.NoWrap
                    : TextWrappingModes.Normal;
                subtitle.overflowMode = TextOverflowModes.Overflow;
            }

            if (readyButton != null)
            {
                BotDifficultyModal.StylePillButton(
                    readyButton,
                    string.IsNullOrEmpty(buttonCaption) ? GameText.Get("ui.pass_play.ready") : buttonCaption,
                    BotDifficultyModal.Accent,
                    BotDifficultyModal.AccentDepth,
                    Color.white,
                    primary: true);
            }

            ApplyFigmaChrome(fit: true);
        }

        public void ApplyFigmaChrome(bool fit = true)
        {
            if (shade != null)
            {
                shade.sprite = UiFactory.SolidSprite;
                shade.color = BotDifficultyModal.ShadeColor;
                shade.raycastTarget = true;
            }

            if (card != null)
            {
                DialogModalLayout.ConfigureCardGroup(
                    card,
                    new RectOffset(28, 28, 40, 40),
                    spacing: 32f);
                DialogModalLayout.ApplyFaceChrome(card, BotDifficultyModal.CardFace, 232f);
            }

            RefreshTitleBlockPreferredHeight();

            BotDifficultyModal.StyleTitle(
                title,
                title != null ? title.text : string.Empty,
                26f,
                FontWeight.Heavy,
                BotDifficultyModal.TitleColor,
                0.0762f);
            if (title != null)
            {
                // Figma title is a single line; wrapping with width=0 inflates preferred height.
                title.textWrappingMode = TextWrappingModes.NoWrap;
                title.overflowMode = TextOverflowModes.Overflow;
            }

            BotDifficultyModal.StyleTitle(
                subtitle,
                subtitle != null ? subtitle.text : string.Empty,
                15f,
                FontWeight.SemiBold,
                BotDifficultyModal.HintColor,
                0.0293f);
            if (subtitle != null)
            {
                subtitle.textWrappingMode = TextWrappingModes.Normal;
                subtitle.overflowMode = TextOverflowModes.Overflow;
            }

            if (readyButton != null)
            {
                var caption = UiFactory.GetButtonCaptionTmp(readyButton);
                var text = caption != null && !string.IsNullOrEmpty(caption.text)
                    ? caption.text
                    : GameText.Get("ui.pass_play.ready");
                BotDifficultyModal.StylePillButton(
                    readyButton,
                    text,
                    BotDifficultyModal.Accent,
                    BotDifficultyModal.AccentDepth,
                    Color.white,
                    primary: true);
            }

            if (fit && Application.isPlaying && isActiveAndEnabled)
                FitNow();
        }

        private void OnEnable()
        {
            if (Application.isPlaying)
                FitNow();
        }

        private void OnRectTransformDimensionsChange()
        {
            if (!isActiveAndEnabled || !Application.isPlaying || card == null)
                return;
            if (_fitFrame == Time.frameCount)
                return;
            FitNow();
        }

        private void FitNow()
        {
            if (card == null)
                return;

            _fitFrame = Time.frameCount;
            card.localScale = Vector3.one;
            RefreshTitleBlockPreferredHeight();
            DialogModalLayout.RebuildAndFit(card, transform as RectTransform);
        }

        private void RefreshTitleBlockPreferredHeight()
        {
            SyncLabelHeight(title, 32.5f);
            SyncLabelHeight(subtitle, 22.5f);

            if (card == null)
                return;

            var titleBlock = card.Find("TitleBlock") as RectTransform;
            if (titleBlock == null)
                return;

            var le = titleBlock.GetComponent<LayoutElement>() ?? titleBlock.gameObject.AddComponent<LayoutElement>();
            // Clear stale LE height so LayoutUtility does not keep returning the previous inflated value.
            le.minHeight = -1f;
            le.preferredHeight = -1f;
            le.flexibleHeight = 0f;
            le.flexibleWidth = 1f;

            LayoutRebuilder.ForceRebuildLayoutImmediate(titleBlock);
            var preferred = DialogModalLayout.MeasureVerticalContent(titleBlock);
            le.minHeight = preferred;
            le.preferredHeight = preferred;
        }

        private static void SyncLabelHeight(TextMeshProUGUI label, float minHeight)
        {
            if (label == null)
                return;

            // Measure against the real content column (card 308 − padding 28×2).
            const float contentWidth = DialogModalLayout.DesignWidth - 56f;
            var rt = label.rectTransform;
            rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, contentWidth);
            label.ForceMeshUpdate();

            var le = label.GetComponent<LayoutElement>() ?? label.gameObject.AddComponent<LayoutElement>();
            var height = Mathf.Max(minHeight, label.preferredHeight);
            le.minHeight = height;
            le.preferredHeight = height;
            le.flexibleHeight = 0f;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            // Prefab save triggers OnValidate with a detached/zero host — never fit here.
        }
#endif
    }
}
