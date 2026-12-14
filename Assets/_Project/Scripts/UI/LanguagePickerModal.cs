using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Yahtzee.Audio;
using Yahtzee.Localization;

namespace Yahtzee.UI
{
    /// <summary>
    /// Figma language picker 118:711 — overlay card, selected row with check, Apply / Cancel.
    /// List scrolls when more than four locales are shown.
    /// </summary>
    [ExecuteAlways]
    public sealed class LanguagePickerModal : MonoBehaviour
    {
        [SerializeField] private Image shade;
        [SerializeField] private RectTransform card;
        [SerializeField] private TextMeshProUGUI title;
        [SerializeField] private RectTransform listContent;
        [SerializeField] private Button applyButton;
        [SerializeField] private Button closeButton;

        private readonly List<Button> _optionButtons = new List<Button>(16);
        private UnityAction<string> _onPicked;
        private UnityAction _onClosed;
        private string _pendingCode;
        private int _fitFrame = -1;

        public void Bind(UnityAction<string> onPicked, UnityAction onClosed)
        {
            _onPicked = onPicked;
            _onClosed = onClosed;
            if (applyButton != null)
            {
                applyButton.onClick.RemoveAllListeners();
                applyButton.onClick.AddListener(() =>
                {
                    GameAudio.PlayUiClick();
                    _onPicked?.Invoke(_pendingCode);
                });
            }

            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(() =>
                {
                    GameAudio.PlayUiClick();
                    _onClosed?.Invoke();
                });
            }
        }

        public void RefreshOptions()
        {
            _pendingCode = GameLocale.Current;
            EnsureOptionButtons();
            PaintOptions();
            ApplyChrome(fit: true);
            ScrollListToTop();
        }

        public void ApplyChrome(bool fit = true)
        {
            if (shade != null)
            {
                shade.sprite = UiFactory.SolidSprite;
                shade.color = SettingsChrome.Overlay;
                shade.raycastTarget = true;
            }

            if (card != null)
            {
                var image = card.GetComponent<Image>() ?? card.gameObject.AddComponent<Image>();
                image.sprite = UiFactory.SolidSprite;
                image.color = SettingsChrome.White;
                image.raycastTarget = true;
                UiFactory.EnsureRoundedImage(card.gameObject).Configure(SettingsChrome.Px(24f), 342, 520, false);
                UiFactory.EnsureSoftShadow(card.gameObject);
                var shadows = card.GetComponents<Shadow>();
                if (shadows != null && shadows.Length > 0)
                {
                    shadows[0].effectColor = new Color(0f, 0f, 0f, 0.10f);
                    shadows[0].effectDistance = new Vector2(0f, -SettingsChrome.Px(8f));
                    shadows[0].useGraphicAlpha = true;
                }

                var layout = card.GetComponent<VerticalLayoutGroup>() ?? card.gameObject.AddComponent<VerticalLayoutGroup>();
                layout.padding = new RectOffset(0, 0, 0, 0);
                layout.spacing = 0f;
                layout.childAlignment = TextAnchor.UpperCenter;
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                layout.childForceExpandWidth = true;
                layout.childForceExpandHeight = false;
            }

            if (title != null)
            {
                title.text = GameText.Get("ui.settings.language_picker_title");
                title.fontSize = SettingsChrome.Px(30f);
                title.fontWeight = SettingsChrome.ExtraBold;
                title.color = SettingsChrome.Accent;
                title.alignment = TextAlignmentOptions.Center;
                title.characterSpacing = UiFactory.FigmaTracking(-0.75f, 30f);
                title.raycastTarget = false;
            }

            StylePill(applyButton, GameText.Get("ui.settings.language_apply"), SettingsChrome.Hex(0x3355F5), SettingsChrome.ApplyDepth, Color.white);
            StylePill(closeButton, GameText.Get("ui.common.cancel"), SettingsChrome.CancelFace, SettingsChrome.CancelDepth, SettingsChrome.Hex(0x1F2937));
            PaintOptions();

            if (fit)
                FitNow();
        }

        public void FitNow()
        {
            if (card == null)
                return;

            var host = transform as RectTransform;
            card.localScale = Vector3.one;
            var designScale = DialogModalLayout.ResolveDesignScale(host);
            var cardW = SettingsChrome.Px(342f);
            if (host != null && host.rect.width > 8f)
                cardW = Mathf.Min(cardW, Mathf.Max(SettingsChrome.Px(280f), host.rect.width - SettingsChrome.Px(24f) * 2f));

            card.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, cardW);

            var listLe = listContent != null ? listContent.parent != null ? listContent.parent.parent?.GetComponent<LayoutElement>() : null : null;
            if (listLe == null && card != null)
            {
                var scroll = card.Find("Scroll");
                listLe = scroll != null ? scroll.GetComponent<LayoutElement>() : null;
            }

            if (listLe != null)
            {
                var rowH = SettingsChrome.Px(72f);
                var gap = SettingsChrome.Px(12f);
                var visible = Mathf.Min(GameLocale.Supported.Length, 4);
                var listH = visible * rowH + Mathf.Max(0, visible - 1) * gap;
                if (host != null && host.rect.height > 8f)
                {
                    var chromeH = SettingsChrome.Px(32f + 36f + 16f + 16f + 8f + 56f + 16f + 56f + 24f);
                    var maxList = Mathf.Max(rowH, host.rect.height - SettingsChrome.Px(42f) * 2f - chromeH);
                    listH = Mathf.Min(listH, maxList);
                }

                listLe.minHeight = listH;
                listLe.preferredHeight = listH;
                listLe.flexibleHeight = 0f;
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(card);
            var contentH = 0f;
            var layout = card.GetComponent<VerticalLayoutGroup>();
            if (layout != null)
                contentH += layout.padding.vertical;
            for (var i = 0; i < card.childCount; i++)
            {
                if (card.GetChild(i) is not RectTransform child || !child.gameObject.activeSelf)
                    continue;
                var le = child.GetComponent<LayoutElement>();
                contentH += le != null && le.preferredHeight > 0f ? le.preferredHeight : child.rect.height;
                if (i < card.childCount - 1 && layout != null)
                    contentH += layout.spacing;
            }

            card.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, contentH);

            var scale = designScale <= 1.01f ? 1f : 1f;
            if (host != null && host.rect.width > 8f && host.rect.height > 8f)
            {
                var availW = Mathf.Max(1f, host.rect.width - SettingsChrome.Px(24f) * 2f);
                var availH = Mathf.Max(1f, host.rect.height - SettingsChrome.Px(42f) * 2f);
                if (cardW > availW)
                    scale = availW / cardW;
                if (contentH * scale > availH)
                    scale = Mathf.Min(scale, availH / contentH);
            }

            card.localScale = new Vector3(scale, scale, 1f);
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

        private void EnsureOptionButtons()
        {
            if (listContent == null)
                return;

            if (_optionButtons.Count == GameLocale.Supported.Length)
                return;

            for (var i = listContent.childCount - 1; i >= 0; i--)
            {
                var child = listContent.GetChild(i);
                if (Application.isPlaying)
                    Destroy(child.gameObject);
                else
                    DestroyImmediate(child.gameObject);
            }

            _optionButtons.Clear();
            for (var i = 0; i < GameLocale.Supported.Length; i++)
            {
                var option = GameLocale.Supported[i];
                var code = option.Code;
                var button = CreateOptionButton(listContent, "Lang_" + code, option.PickerLabel);
                button.onClick.AddListener(() =>
                {
                    GameAudio.PlayUiClick();
                    _pendingCode = code;
                    PaintOptions();
                    ScrollListToTop();
                });
                _optionButtons.Add(button);
            }
        }

        private void PaintOptions()
        {
            if (string.IsNullOrEmpty(_pendingCode))
                _pendingCode = GameLocale.Current;

            var order = OrderedOptions(_pendingCode);
            for (var i = 0; i < order.Length; i++)
            {
                var option = order[i];
                var button = FindOptionButton(option.Code);
                if (button == null)
                    continue;
                button.transform.SetSiblingIndex(i);
                var selected = string.Equals(option.Code, _pendingCode, System.StringComparison.Ordinal);
                StyleOption(button, option.PickerLabel, selected);
            }
        }

        private Button FindOptionButton(string code)
        {
            var name = "Lang_" + code;
            for (var i = 0; i < _optionButtons.Count; i++)
            {
                var button = _optionButtons[i];
                if (button != null && string.Equals(button.name, name, System.StringComparison.Ordinal))
                    return button;
            }

            return null;
        }

        private static GameLocale.Option[] OrderedOptions(string selectedCode)
        {
            var source = GameLocale.Supported;
            var order = new GameLocale.Option[source.Length];
            for (var i = 0; i < source.Length; i++)
                order[i] = source[i];

            System.Array.Sort(order, (a, b) =>
            {
                var aSelected = string.Equals(a.Code, selectedCode, System.StringComparison.Ordinal);
                var bSelected = string.Equals(b.Code, selectedCode, System.StringComparison.Ordinal);
                if (aSelected != bSelected)
                    return aSelected ? -1 : 1;
                return string.Compare(a.EnglishName, b.EnglishName, System.StringComparison.OrdinalIgnoreCase);
            });
            return order;
        }

        private void ScrollListToTop()
        {
            if (listContent == null)
                return;
            var scroll = listContent.GetComponentInParent<ScrollRect>();
            if (scroll == null)
                return;
            Canvas.ForceUpdateCanvases();
            scroll.verticalNormalizedPosition = 1f;
        }

        public static Button CreateOptionButton(Transform parent, string name, string caption)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement), typeof(HorizontalLayoutGroup));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var le = go.GetComponent<LayoutElement>();
            le.minHeight = SettingsChrome.Px(72f);
            le.preferredHeight = SettingsChrome.Px(72f);
            le.flexibleWidth = 1f;

            var pad = Mathf.RoundToInt(SettingsChrome.Px(20f));
            var layout = go.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(pad, pad, pad, pad);
            layout.spacing = SettingsChrome.Px(12f);
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            var img = go.GetComponent<Image>();
            img.sprite = UiFactory.SolidSprite;
            img.raycastTarget = true;
            UiFactory.EnsureRoundedImage(go).Configure(SettingsChrome.Px(20f), 294, 72, false);

            var label = UiFactory.CreateFigmaLabel(
                go.transform, "Label", caption, 18f, FontWeight.Bold, SettingsChrome.TextDark,
                TextAlignmentOptions.MidlineLeft, 0.0527f);
            var labelLe = label.gameObject.AddComponent<LayoutElement>();
            labelLe.flexibleWidth = 1f;
            labelLe.preferredHeight = SettingsChrome.Px(28f);
            label.enableWordWrapping = false;
            // Ellipsis treats a taller fallback face (Arabic, CJK, Devanagari) as vertical
            // overflow and replaces the native name with "…", leaving the parentheses empty.
            label.overflowMode = TextOverflowModes.Overflow;

            var check = LobbyChrome.AddIcon(go.transform, SettingsChrome.IconCheck, 17.5f, 20f, SettingsChrome.Accent);
            check.gameObject.name = "Check";

            var button = go.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = img;
            return button;
        }

        private static void StyleOption(Button button, string caption, bool selected)
        {
            if (button == null)
                return;

            var img = button.GetComponent<Image>();
            if (img != null)
                img.color = selected ? SettingsChrome.SelectedRow : SettingsChrome.IdleRow;

            var border = button.transform.Find("SelectedBorder") as RectTransform;
            if (selected)
            {
                if (border == null)
                {
                    var go = new GameObject("SelectedBorder", typeof(RectTransform), typeof(Image));
                    go.layer = button.gameObject.layer;
                    go.transform.SetParent(button.transform, false);
                    go.transform.SetAsFirstSibling();
                    var ignore = go.AddComponent<LayoutElement>();
                    ignore.ignoreLayout = true;
                    border = go.GetComponent<RectTransform>();
                    UiFactory.Stretch(border);
                    var borderImg = go.GetComponent<Image>();
                    borderImg.sprite = UiFactory.SolidSprite;
                    borderImg.color = SettingsChrome.SelectedBorder;
                    borderImg.raycastTarget = false;
                    UiFactory.EnsureRoundedImage(go).Configure(SettingsChrome.Px(20f), 294, 72, false);
                    var inset = SettingsChrome.Px(2f);
                    var face = new GameObject("Face", typeof(RectTransform), typeof(Image));
                    face.layer = go.layer;
                    face.transform.SetParent(go.transform, false);
                    var faceRt = face.GetComponent<RectTransform>();
                    faceRt.anchorMin = Vector2.zero;
                    faceRt.anchorMax = Vector2.one;
                    faceRt.offsetMin = new Vector2(inset, inset);
                    faceRt.offsetMax = new Vector2(-inset, -inset);
                    var faceImg = face.GetComponent<Image>();
                    faceImg.sprite = UiFactory.SolidSprite;
                    faceImg.color = SettingsChrome.SelectedRow;
                    faceImg.raycastTarget = false;
                    UiFactory.EnsureRoundedImage(face).Configure(SettingsChrome.Px(18f), 290, 68, false);
                }

                border.gameObject.SetActive(true);
            }
            else if (border != null)
            {
                border.gameObject.SetActive(false);
            }

            var label = button.transform.Find("Label")?.GetComponent<TextMeshProUGUI>();
            if (label != null)
            {
                label.text = caption;
                label.fontSize = SettingsChrome.Px(18f);
                label.fontWeight = FontWeight.Bold;
                label.color = selected ? SettingsChrome.Accent : SettingsChrome.TextDark;
                label.alignment = TextAlignmentOptions.MidlineLeft;
                label.enableWordWrapping = false;
                label.overflowMode = TextOverflowModes.Overflow;
            }

            var check = button.transform.Find("Check");
            if (check != null)
                check.gameObject.SetActive(selected);
        }

        private static void StylePill(Button button, string caption, Color face, Color depth, Color textColor)
        {
            if (button == null)
                return;

            var le = button.GetComponent<LayoutElement>() ?? button.gameObject.AddComponent<LayoutElement>();
            le.minHeight = SettingsChrome.Px(56f);
            le.preferredHeight = SettingsChrome.Px(56f);
            le.flexibleWidth = 1f;

            var hit = button.GetComponent<Image>() ?? button.gameObject.AddComponent<Image>();
            hit.sprite = UiFactory.SolidSprite;
            hit.color = new Color(1f, 1f, 1f, 0.001f);
            hit.raycastTarget = true;

            var ledge = EnsureChild(button.transform, "DepthLedge");
            var ledgeRt = ledge.GetComponent<RectTransform>();
            ledgeRt.anchorMin = Vector2.zero;
            ledgeRt.anchorMax = Vector2.one;
            ledgeRt.offsetMin = new Vector2(0f, -SettingsChrome.Px(4f));
            ledgeRt.offsetMax = Vector2.zero;
            var ledgeImg = ledge.GetComponent<Image>();
            ledgeImg.sprite = UiFactory.SolidSprite;
            ledgeImg.color = depth;
            ledgeImg.raycastTarget = false;
            UiFactory.EnsureRoundedImage(ledge).Configure(SettingsChrome.Px(28f), 294, 56, true);

            var faceGo = EnsureChild(button.transform, "Face");
            UiFactory.Stretch(faceGo.GetComponent<RectTransform>());
            var faceImg = faceGo.GetComponent<Image>();
            faceImg.sprite = UiFactory.SolidSprite;
            faceImg.color = face;
            faceImg.raycastTarget = false;
            UiFactory.EnsureRoundedImage(faceGo).Configure(SettingsChrome.Px(28f), 294, 56, true);

            var label = faceGo.transform.Find("Label")?.GetComponent<TextMeshProUGUI>();
            if (label == null)
            {
                label = UiFactory.CreateFigmaLabel(
                    faceGo.transform, "Label", caption, 17f, FontWeight.Bold, textColor,
                    TextAlignmentOptions.Center, 0.05f);
            }
            else
            {
                label.text = caption;
                label.fontSize = SettingsChrome.Px(17f);
                label.fontWeight = FontWeight.Bold;
                label.color = textColor;
                label.alignment = TextAlignmentOptions.Center;
            }

            UiFactory.Stretch(label.rectTransform);
            button.transition = Selectable.Transition.None;
            button.targetGraphic = hit;
            UiButtonPressMotion.Ensure(button);
        }

        private static GameObject EnsureChild(Transform parent, string name)
        {
            var existing = parent.Find(name);
            if (existing != null)
                return existing.gameObject;
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            return go;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (Application.isPlaying)
                return;
            ApplyChrome(fit: false);
        }
#endif
    }
}
