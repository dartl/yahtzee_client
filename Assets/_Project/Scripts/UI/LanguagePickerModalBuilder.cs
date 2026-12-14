using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Yahtzee.UI
{
    /// <summary>Runtime builder for Figma language picker 118:711.</summary>
    public static class LanguagePickerModalBuilder
    {
        public static GameObject BuildRuntime(Transform parent)
        {
            var root = BuildHierarchy();
            if (parent != null)
            {
                root.transform.SetParent(parent, false);
                root.layer = parent.gameObject.layer;
                SetLayerRecursive(root.transform, parent.gameObject.layer);
            }

            var modal = root.GetComponent<LanguagePickerModal>();
            modal.ApplyChrome(fit: false);
            return root;
        }

        public static GameObject BuildHierarchy()
        {
            var root = new GameObject("LanguagePickerModal", typeof(RectTransform), typeof(Image), typeof(LanguagePickerModal));
            Stretch(root.GetComponent<RectTransform>());

            var shade = root.GetComponent<Image>();
            shade.sprite = UiFactory.SolidSprite;
            shade.color = SettingsChrome.Overlay;
            shade.raycastTarget = true;

            var cardGo = new GameObject(
                "Card",
                typeof(RectTransform),
                typeof(Image),
                typeof(VerticalLayoutGroup));
            cardGo.transform.SetParent(root.transform, false);
            var card = cardGo.GetComponent<RectTransform>();
            card.anchorMin = new Vector2(0.5f, 0.5f);
            card.anchorMax = new Vector2(0.5f, 0.5f);
            card.pivot = new Vector2(0.5f, 0.5f);
            card.anchoredPosition = Vector2.zero;
            card.sizeDelta = new Vector2(SettingsChrome.Px(342f), SettingsChrome.Px(560f));

            var titleWrap = new GameObject("TitleWrap", typeof(RectTransform), typeof(LayoutElement), typeof(VerticalLayoutGroup));
            titleWrap.transform.SetParent(card, false);
            var titleLe = titleWrap.GetComponent<LayoutElement>();
            titleLe.preferredHeight = SettingsChrome.Px(84f);
            titleLe.minHeight = titleLe.preferredHeight;
            var titleLayout = titleWrap.GetComponent<VerticalLayoutGroup>();
            titleLayout.padding = new RectOffset(0, 0, Mathf.RoundToInt(SettingsChrome.Px(32f)), Mathf.RoundToInt(SettingsChrome.Px(16f)));
            titleLayout.childAlignment = TextAnchor.MiddleCenter;
            titleLayout.childControlWidth = true;
            titleLayout.childControlHeight = true;
            titleLayout.childForceExpandWidth = true;
            titleLayout.childForceExpandHeight = false;

            var title = CreateLabel(titleWrap.transform, "Title", "Language");
            var titleTextLe = title.gameObject.AddComponent<LayoutElement>();
            titleTextLe.preferredHeight = SettingsChrome.Px(36f);
            titleTextLe.minHeight = titleTextLe.preferredHeight;

            var scrollGo = new GameObject(
                "Scroll",
                typeof(RectTransform),
                typeof(Image),
                typeof(ScrollRect),
                typeof(LayoutElement));
            scrollGo.transform.SetParent(card, false);
            var scrollLe = scrollGo.GetComponent<LayoutElement>();
            scrollLe.minHeight = SettingsChrome.Px(324f);
            scrollLe.preferredHeight = SettingsChrome.Px(324f);
            scrollLe.flexibleWidth = 1f;
            var scrollImg = scrollGo.GetComponent<Image>();
            scrollImg.color = new Color(1f, 1f, 1f, 0.001f);
            scrollImg.raycastTarget = true;

            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
            viewport.transform.SetParent(scrollGo.transform, false);
            var viewportRt = viewport.GetComponent<RectTransform>();
            Stretch(viewportRt);
            var padX = SettingsChrome.Px(24f);
            var padY = SettingsChrome.Px(16f);
            viewportRt.offsetMin = new Vector2(padX, padY);
            viewportRt.offsetMax = new Vector2(-padX, -padY);

            var content = new GameObject(
                "Content",
                typeof(RectTransform),
                typeof(VerticalLayoutGroup),
                typeof(ContentSizeFitter));
            content.transform.SetParent(viewport.transform, false);
            var contentRt = content.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = Vector2.zero;
            var vlg = content.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = SettingsChrome.Px(12f);
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            var fitter = content.GetComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = scrollGo.GetComponent<ScrollRect>();
            scroll.viewport = viewportRt;
            scroll.content = contentRt;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;

            var actions = new GameObject("Actions", typeof(RectTransform), typeof(LayoutElement), typeof(VerticalLayoutGroup));
            actions.transform.SetParent(card, false);
            var actionsLe = actions.GetComponent<LayoutElement>();
            actionsLe.preferredHeight = SettingsChrome.Px(160f);
            actionsLe.minHeight = actionsLe.preferredHeight;
            var actionsLayout = actions.GetComponent<VerticalLayoutGroup>();
            actionsLayout.padding = new RectOffset(
                Mathf.RoundToInt(SettingsChrome.Px(24f)),
                Mathf.RoundToInt(SettingsChrome.Px(24f)),
                Mathf.RoundToInt(SettingsChrome.Px(8f)),
                Mathf.RoundToInt(SettingsChrome.Px(24f)));
            actionsLayout.spacing = SettingsChrome.Px(16f);
            actionsLayout.childAlignment = TextAnchor.UpperCenter;
            actionsLayout.childControlWidth = true;
            actionsLayout.childControlHeight = true;
            actionsLayout.childForceExpandWidth = true;
            actionsLayout.childForceExpandHeight = false;

            var apply = CreateButton(actions.transform, "BtnApply", "Apply");
            var close = CreateButton(actions.transform, "BtnClose", "Cancel");

            var modal = root.GetComponent<LanguagePickerModal>();
            Assign(modal, shade, card, title, contentRt, apply, close);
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
            le.minHeight = SettingsChrome.Px(56f);
            le.preferredHeight = SettingsChrome.Px(56f);
            le.flexibleWidth = 1f;
            var button = go.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            return button;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void SetLayerRecursive(Transform root, int layer)
        {
            root.gameObject.layer = layer;
            for (var i = 0; i < root.childCount; i++)
                SetLayerRecursive(root.GetChild(i), layer);
        }

        private static void Assign(
            LanguagePickerModal modal,
            Image shade,
            RectTransform card,
            TextMeshProUGUI title,
            RectTransform listContent,
            Button apply,
            Button close)
        {
            var type = typeof(LanguagePickerModal);
            Set(type, modal, "shade", shade);
            Set(type, modal, "card", card);
            Set(type, modal, "title", title);
            Set(type, modal, "listContent", listContent);
            Set(type, modal, "applyButton", apply);
            Set(type, modal, "closeButton", close);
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
