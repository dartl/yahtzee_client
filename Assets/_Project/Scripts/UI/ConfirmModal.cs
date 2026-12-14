using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Yahtzee.Localization;

namespace Yahtzee.UI
{
    /// <summary>
    /// Two-button confirm dialog (title / body / confirm / cancel) using DialogModalLayout chrome.
    /// </summary>
    [ExecuteAlways]
    public sealed class ConfirmModal : MonoBehaviour
    {
        public static readonly Color DangerFace = new Color(0.937f, 0.267f, 0.267f, 1f);   // #EF4444
        public static readonly Color DangerDepth = new Color(0.722f, 0.149f, 0.149f, 1f);  // #B82626

        [SerializeField] private Image shade;
        [SerializeField] private RectTransform card;
        [SerializeField] private TextMeshProUGUI title;
        [SerializeField] private TextMeshProUGUI body;
        [SerializeField] private Button confirmButton;
        [SerializeField] private Button cancelButton;

        private int _fitFrame = -1;

        public Button ConfirmButton => confirmButton;
        public Button CancelButton => cancelButton;

        public void Bind(UnityAction onConfirm, UnityAction onCancel)
        {
            Wire(confirmButton, onConfirm);
            Wire(cancelButton, onCancel);
        }

        public void SetContent(
            string titleText,
            string bodyText,
            string confirmCaption,
            string cancelCaption,
            bool destructiveConfirm = true)
        {
            if (title != null)
                title.text = titleText ?? string.Empty;
            if (body != null)
            {
                body.text = bodyText ?? string.Empty;
                body.textWrappingMode = string.IsNullOrEmpty(bodyText)
                    ? TextWrappingModes.NoWrap
                    : TextWrappingModes.Normal;
                body.overflowMode = TextOverflowModes.Overflow;
            }

            var confirmFace = destructiveConfirm ? DangerFace : BotDifficultyModal.Accent;
            var confirmDepth = destructiveConfirm ? DangerDepth : BotDifficultyModal.AccentDepth;
            BotDifficultyModal.StylePillButton(
                confirmButton,
                string.IsNullOrEmpty(confirmCaption) ? GameText.Get("ui.common.confirm") : confirmCaption,
                confirmFace,
                confirmDepth,
                Color.white,
                primary: true);
            BotDifficultyModal.StylePillButton(
                cancelButton,
                string.IsNullOrEmpty(cancelCaption) ? GameText.Get("ui.common.cancel") : cancelCaption,
                BotDifficultyModal.BackFace,
                BotDifficultyModal.BackDepth,
                BotDifficultyModal.TitleColor,
                primary: false);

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
                DialogModalLayout.ConfigureCardGroup(card, new RectOffset(28, 28, 40, 40), spacing: 24f);
                DialogModalLayout.ApplyFaceChrome(card, BotDifficultyModal.CardFace, 280f);
            }

            BotDifficultyModal.StyleTitle(
                title,
                title != null ? title.text : string.Empty,
                26f,
                FontWeight.Heavy,
                BotDifficultyModal.TitleColor,
                0.076f);
            if (title != null)
            {
                title.textWrappingMode = TextWrappingModes.Normal;
                title.overflowMode = TextOverflowModes.Overflow;
            }

            BotDifficultyModal.StyleTitle(
                body,
                body != null ? body.text : string.Empty,
                15f,
                FontWeight.SemiBold,
                BotDifficultyModal.HintColor,
                0.029f);
            if (body != null)
            {
                body.textWrappingMode = TextWrappingModes.Normal;
                body.overflowMode = TextOverflowModes.Overflow;
            }

            if (fit)
                FitNow();
        }

        public void FitNow()
        {
            if (card == null)
                return;
            var host = transform as RectTransform;
            DialogModalLayout.RebuildAndFit(card, host);
            _fitFrame = Time.frameCount;
        }

        private void LateUpdate()
        {
            if (!isActiveAndEnabled || card == null)
                return;
            if (_fitFrame == Time.frameCount)
                return;
            FitNow();
        }

        private static void Wire(Button button, UnityAction action)
        {
            if (button == null || action == null)
                return;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(action);
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (Application.isPlaying)
                return;
            ApplyFigmaChrome(fit: false);
        }
#endif
    }
}
