using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Yahtzee.UI
{
    /// <summary>
    /// Builds the Figma Difficulty Modal (63:7) hierarchy for prefab baking and runtime fallback.
    /// </summary>
    public static class BotDifficultyModalBuilder
    {
        public const string PrefabPath = "Assets/Prefabs/UI/Overlays/BotDifficultyModal.prefab";

        public static GameObject BuildRuntime(Transform parent)
        {
            var root = BuildHierarchy();
            if (parent != null)
            {
                root.transform.SetParent(parent, false);
                root.layer = parent.gameObject.layer;
            }

            var modal = root.GetComponent<BotDifficultyModal>();
            modal.ApplyFigmaChrome();
            return root;
        }

        public static GameObject BuildHierarchy()
        {
            var root = new GameObject("BotDifficultyModal", typeof(RectTransform), typeof(Image), typeof(BotDifficultyModal));
            var rootRect = root.GetComponent<RectTransform>();
            Stretch(rootRect);

            var shade = root.GetComponent<Image>();
            shade.sprite = UiFactory.SolidSprite;
            shade.color = BotDifficultyModal.ShadeColor;
            shade.raycastTarget = true;

            var cardGo = new GameObject("Card", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            cardGo.transform.SetParent(root.transform, false);
            var card = cardGo.GetComponent<RectTransform>();
            card.anchorMin = new Vector2(0.5f, 0.5f);
            card.anchorMax = new Vector2(0.5f, 0.5f);
            card.pivot = new Vector2(0.5f, 0.5f);
            card.sizeDelta = new Vector2(308f, 490f);
            card.anchoredPosition = Vector2.zero;

            var cardImage = cardGo.GetComponent<Image>();
            cardImage.color = BotDifficultyModal.CardFace;
            cardImage.raycastTarget = true;

            var cardLayout = cardGo.GetComponent<VerticalLayoutGroup>();
            cardLayout.padding = new RectOffset(28, 28, 40, 40);
            cardLayout.spacing = 0f;
            cardLayout.childAlignment = TextAnchor.UpperCenter;
            cardLayout.childControlWidth = true;
            cardLayout.childControlHeight = true;
            cardLayout.childForceExpandWidth = true;
            cardLayout.childForceExpandHeight = false;

            var iconMargin = new GameObject("IconMargin", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            iconMargin.transform.SetParent(card, false);
            var iconMarginLe = iconMargin.GetComponent<LayoutElement>();
            iconMarginLe.minHeight = 96f;
            iconMarginLe.preferredHeight = 96f;
            iconMarginLe.flexibleHeight = 0f;
            var iconMarginLayout = iconMargin.GetComponent<VerticalLayoutGroup>();
            iconMarginLayout.padding = new RectOffset(0, 0, 0, 24);
            iconMarginLayout.childAlignment = TextAnchor.UpperCenter;
            iconMarginLayout.childControlWidth = false;
            iconMarginLayout.childControlHeight = false;
            iconMarginLayout.childForceExpandWidth = false;
            iconMarginLayout.childForceExpandHeight = false;

            // Blue circular badge; bot.png is the white robot head only.
            var iconCircle = new GameObject("IconCircle", typeof(RectTransform), typeof(Image), typeof(Shadow), typeof(LayoutElement));
            iconCircle.transform.SetParent(iconMargin.transform, false);
            var iconCircleLe = iconCircle.GetComponent<LayoutElement>();
            iconCircleLe.minWidth = BotDifficultyModal.IconBadgeSize;
            iconCircleLe.preferredWidth = BotDifficultyModal.IconBadgeSize;
            iconCircleLe.minHeight = BotDifficultyModal.IconBadgeSize;
            iconCircleLe.preferredHeight = BotDifficultyModal.IconBadgeSize;
            var iconCircleRect = iconCircle.GetComponent<RectTransform>();
            iconCircleRect.sizeDelta = new Vector2(BotDifficultyModal.IconBadgeSize, BotDifficultyModal.IconBadgeSize);
            var iconCircleImage = iconCircle.GetComponent<Image>();
            iconCircleImage.color = BotDifficultyModal.Accent;
            iconCircleImage.raycastTarget = false;
            UiFactory.EnsureRoundedImage(iconCircle).Configure(
                BotDifficultyModal.IconBadgeSize * 0.5f,
                Mathf.RoundToInt(BotDifficultyModal.IconBadgeSize),
                Mathf.RoundToInt(BotDifficultyModal.IconBadgeSize),
                fullPill: true);

            var botIconGo = new GameObject("BotIcon", typeof(RectTransform), typeof(Image));
            botIconGo.transform.SetParent(iconCircle.transform, false);
            var botIconRect = botIconGo.GetComponent<RectTransform>();
            botIconRect.anchorMin = new Vector2(0.5f, 0.5f);
            botIconRect.anchorMax = new Vector2(0.5f, 0.5f);
            botIconRect.pivot = new Vector2(0.5f, 0.5f);
            botIconRect.sizeDelta = new Vector2(BotDifficultyModal.IconGlyphWidth, BotDifficultyModal.IconGlyphHeight);
            botIconRect.anchoredPosition = new Vector2(0f, 2f);
            var botIcon = botIconGo.GetComponent<Image>();
            botIcon.sprite = Resources.Load<Sprite>("UI/Game/Icons/bot");
            botIcon.preserveAspect = true;
            botIcon.raycastTarget = false;
            botIcon.color = Color.white;

            var titleBlock = new GameObject("TitleBlock", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            titleBlock.transform.SetParent(card, false);
            var titleBlockLe = titleBlock.GetComponent<LayoutElement>();
            titleBlockLe.minHeight = 91f;
            titleBlockLe.preferredHeight = 91f;
            var titleBlockLayout = titleBlock.GetComponent<VerticalLayoutGroup>();
            titleBlockLayout.spacing = 4f;
            titleBlockLayout.childAlignment = TextAnchor.UpperCenter;
            titleBlockLayout.childControlWidth = true;
            titleBlockLayout.childControlHeight = true;
            titleBlockLayout.childForceExpandWidth = true;
            titleBlockLayout.childForceExpandHeight = false;

            // Figma leading: title 32.5 / hint 22.5 inside 91px title margin.
            var title = CreateLabel(titleBlock.transform, "Title", "Сложность бота");
            var titleLe = title.gameObject.AddComponent<LayoutElement>();
            titleLe.minHeight = 32.5f;
            titleLe.preferredHeight = 32.5f;

            var hint = CreateLabel(titleBlock.transform, "Hint", "Выберите, с кем играть");
            var hintLe = hint.gameObject.AddComponent<LayoutElement>();
            hintLe.minHeight = 22.5f;
            hintLe.preferredHeight = 22.5f;

            var buttons = new GameObject("Buttons", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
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

            var beginner = CreateButton(buttons.transform, "BtnBotBeginner", "Новичок");
            var professional = CreateButton(buttons.transform, "BtnBotPro", "Профессионал");

            var backMargin = new GameObject("BackMargin", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            backMargin.transform.SetParent(buttons.transform, false);
            var backMarginLe = backMargin.GetComponent<LayoutElement>();
            backMarginLe.minHeight = 64f;
            backMarginLe.preferredHeight = 64f;
            var backMarginLayout = backMargin.GetComponent<VerticalLayoutGroup>();
            backMarginLayout.padding = new RectOffset(0, 0, 8, 0);
            backMarginLayout.childControlWidth = true;
            backMarginLayout.childControlHeight = true;
            backMarginLayout.childForceExpandWidth = true;
            backMarginLayout.childForceExpandHeight = false;
            var back = CreateButton(backMargin.transform, "BtnBotBack", "Назад");

            var modal = root.GetComponent<BotDifficultyModal>();
            AssignSerialized(modal, shade, card, botIcon, title, hint, beginner, professional, back);
            modal.ApplyFigmaChrome();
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
            BotDifficultyModal modal,
            Image shade,
            RectTransform card,
            Image botIcon,
            TextMeshProUGUI title,
            TextMeshProUGUI hint,
            Button beginner,
            Button professional,
            Button back)
        {
            var soType = typeof(BotDifficultyModal);
            Set(soType, modal, "shade", shade);
            Set(soType, modal, "card", card);
            Set(soType, modal, "botIcon", botIcon);
            Set(soType, modal, "title", title);
            Set(soType, modal, "hint", hint);
            Set(soType, modal, "beginnerButton", beginner);
            Set(soType, modal, "professionalButton", professional);
            Set(soType, modal, "backButton", back);
        }

        private static void Set(System.Type type, object target, string field, object value)
        {
            var f = type.GetField(field, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (f != null)
                f.SetValue(target, value);
        }
    }
}
