using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Yahtzee.UI
{
    /// <summary>Runtime builder for <see cref="ConfirmModal"/> (DialogModalLayout chrome).</summary>
    public static class ConfirmModalBuilder
    {
        public static GameObject BuildRuntime(Transform parent)
        {
            var root = BuildHierarchy();
            if (parent != null)
            {
                root.transform.SetParent(parent, false);
                root.layer = parent.gameObject.layer;
            }

            var modal = root.GetComponent<ConfirmModal>();
            modal.ApplyFigmaChrome();
            return root;
        }

        public static GameObject BuildHierarchy()
        {
            var root = new GameObject("ConfirmModal", typeof(RectTransform), typeof(Image), typeof(ConfirmModal));
            var rootRect = root.GetComponent<RectTransform>();
            Stretch(rootRect);

            var shade = root.GetComponent<Image>();
            shade.sprite = UiFactory.SolidSprite;
            shade.color = BotDifficultyModal.ShadeColor;
            shade.raycastTarget = true;

            var cardGo = new GameObject(
                "Card",
                typeof(RectTransform),
                typeof(Image),
                typeof(VerticalLayoutGroup),
                typeof(LayoutElement));
            cardGo.transform.SetParent(root.transform, false);
            var card = cardGo.GetComponent<RectTransform>();
            DialogModalLayout.ConfigureCardGroup(card, new RectOffset(28, 28, 40, 40), spacing: 24f);
            DialogModalLayout.ApplyFaceChrome(card, BotDifficultyModal.CardFace, 280f);

            var titleBlock = new GameObject(
                "TitleBlock",
                typeof(RectTransform),
                typeof(VerticalLayoutGroup),
                typeof(LayoutElement));
            titleBlock.transform.SetParent(card, false);
            var titleBlockLe = titleBlock.GetComponent<LayoutElement>();
            titleBlockLe.flexibleWidth = 1f;
            titleBlockLe.flexibleHeight = 0f;
            var titleBlockLayout = titleBlock.GetComponent<VerticalLayoutGroup>();
            titleBlockLayout.spacing = 8f;
            titleBlockLayout.childAlignment = TextAnchor.UpperCenter;
            titleBlockLayout.childControlWidth = true;
            titleBlockLayout.childControlHeight = true;
            titleBlockLayout.childForceExpandWidth = true;
            titleBlockLayout.childForceExpandHeight = false;

            var title = CreateLabel(titleBlock.transform, "Title", "Confirm");
            var titleLe = title.gameObject.AddComponent<LayoutElement>();
            titleLe.minHeight = 32.5f;
            titleLe.preferredHeight = 32.5f;

            var body = CreateLabel(titleBlock.transform, "Body", "Are you sure?");
            var bodyLe = body.gameObject.AddComponent<LayoutElement>();
            bodyLe.minHeight = 44f;
            bodyLe.preferredHeight = 44f;

            var buttons = new GameObject(
                "Buttons",
                typeof(RectTransform),
                typeof(VerticalLayoutGroup),
                typeof(LayoutElement));
            buttons.transform.SetParent(card, false);
            var buttonsLe = buttons.GetComponent<LayoutElement>();
            buttonsLe.flexibleWidth = 1f;
            buttonsLe.flexibleHeight = 0f;
            var buttonsLayout = buttons.GetComponent<VerticalLayoutGroup>();
            buttonsLayout.spacing = 14f;
            buttonsLayout.childAlignment = TextAnchor.UpperCenter;
            buttonsLayout.childControlWidth = true;
            buttonsLayout.childControlHeight = true;
            buttonsLayout.childForceExpandWidth = true;
            buttonsLayout.childForceExpandHeight = false;

            var confirm = CreateButton(buttons.transform, "BtnConfirm", "Confirm");
            var cancel = CreateButton(buttons.transform, "BtnCancel", "Cancel");

            var modal = root.GetComponent<ConfirmModal>();
            AssignSerialized(modal, shade, card, title, body, confirm, cancel);
            modal.ApplyFigmaChrome(fit: false);
            card.sizeDelta = new Vector2(DialogModalLayout.DesignWidth, 300f);
            card.localScale = Vector3.one;
            DialogModalLayout.ApplyFaceChrome(card, BotDifficultyModal.CardFace, 300f);
            return root;
        }

        private static TextMeshProUGUI CreateLabel(Transform parent, string name, string text)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Button CreateButton(Transform parent, string name, string caption)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var le = go.GetComponent<LayoutElement>();
            le.minHeight = 56f;
            le.preferredHeight = 56f;
            le.flexibleWidth = 1f;
            var button = go.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            UiFactory.EnsureFigmaButtonCaption(
                button, caption, 17f, FontWeight.Bold, Color.white, TextAlignmentOptions.Center);
            return button;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void AssignSerialized(
            ConfirmModal modal,
            Image shade,
            RectTransform card,
            TextMeshProUGUI title,
            TextMeshProUGUI body,
            Button confirm,
            Button cancel)
        {
            var type = typeof(ConfirmModal);
            Set(type, modal, "shade", shade);
            Set(type, modal, "card", card);
            Set(type, modal, "title", title);
            Set(type, modal, "body", body);
            Set(type, modal, "confirmButton", confirm);
            Set(type, modal, "cancelButton", cancel);
        }

        private static void Set(System.Type type, object target, string fieldName, object value)
        {
            var field = type.GetField(
                fieldName,
                System.Reflection.BindingFlags.Instance
                | System.Reflection.BindingFlags.NonPublic
                | System.Reflection.BindingFlags.Public);
            field?.SetValue(target, value);
        }
    }
}
