using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Yahtzee.UI
{
    /// <summary>
    /// Builds Figma Turn Handoff Modal (95:120) for prefab baking and runtime fallback.
    /// </summary>
    public static class TurnHandoffModalBuilder
    {
        public const string PrefabPath = "Assets/Prefabs/UI/Overlays/TurnHandoffModal.prefab";

        public static GameObject BuildRuntime(Transform parent)
        {
            var root = BuildHierarchy();
            if (parent != null)
            {
                root.transform.SetParent(parent, false);
                root.layer = parent.gameObject.layer;
            }

            var modal = root.GetComponent<TurnHandoffModal>();
            modal.ApplyFigmaChrome();
            return root;
        }

        public static GameObject BuildHierarchy()
        {
            var root = new GameObject("TurnHandoffModal", typeof(RectTransform), typeof(Image), typeof(TurnHandoffModal));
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
            DialogModalLayout.ConfigureCardGroup(card, new RectOffset(28, 28, 40, 40), spacing: 32f);
            DialogModalLayout.ApplyFaceChrome(card, BotDifficultyModal.CardFace, 232f);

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

            var title = CreateLabel(titleBlock.transform, "Title", "Ход игрока 1.");
            var titleLe = title.gameObject.AddComponent<LayoutElement>();
            titleLe.minHeight = 32.5f;
            titleLe.preferredHeight = 32.5f;
            titleLe.flexibleHeight = 0f;

            var subtitle = CreateLabel(titleBlock.transform, "Subtitle", "Передайте устройство!");
            var subtitleLe = subtitle.gameObject.AddComponent<LayoutElement>();
            subtitleLe.minHeight = 22.5f;
            subtitleLe.preferredHeight = 22.5f;
            subtitleLe.flexibleHeight = 0f;

            var ready = CreateButton(card.transform, "BtnHandoffReady", "Я готов, поехали!");

            var modal = root.GetComponent<TurnHandoffModal>();
            AssignSerialized(modal, shade, card, title, subtitle, ready);
            modal.ApplyFigmaChrome(fit: false);
            // Prefab authoring size — runtime FitNow recalculates against the real host.
            card.sizeDelta = new Vector2(DialogModalLayout.DesignWidth, 234f);
            card.localScale = Vector3.one;
            DialogModalLayout.ApplyFaceChrome(card, BotDifficultyModal.CardFace, 234f);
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
            UiFactory.EnsureFigmaButtonCaption(button, caption, 17f, FontWeight.Bold, Color.white, TextAlignmentOptions.Center);
            return button;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
        }

        private static void AssignSerialized(
            TurnHandoffModal modal,
            Image shade,
            RectTransform card,
            TextMeshProUGUI title,
            TextMeshProUGUI subtitle,
            Button ready)
        {
            var type = typeof(TurnHandoffModal);
            Set(type, modal, "shade", shade);
            Set(type, modal, "card", card);
            Set(type, modal, "title", title);
            Set(type, modal, "subtitle", subtitle);
            Set(type, modal, "readyButton", ready);
        }

        private static void Set(System.Type type, object target, string field, object value)
        {
            var f = type.GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            if (f != null)
                f.SetValue(target, value);
        }
    }
}
