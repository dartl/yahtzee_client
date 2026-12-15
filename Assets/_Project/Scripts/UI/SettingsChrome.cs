using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Yahtzee.Localization;

namespace Yahtzee.UI
{
    /// <summary>
    /// Figma Settings 118:612 — cream page, white section cards, volume sliders, pill toggle.
    /// Sizes are Figma 375 px, scaled with <see cref="UiFactory.FigmaPx"/> on the 1080 menu canvas.
    /// </summary>
    public static class SettingsChrome
    {
        public static readonly Color PageBg = Hex(0xF5F3EE);
        public static readonly Color Accent = Hex(0x3B5AF5);
        public static readonly Color AccentSave = Hex(0x3B5AF5);
        public static readonly Color AccentSaveDepth = Hex(0x2E47C1);
        public static readonly Color BackAccent = Hex(0x3B59FF);
        public static readonly Color TextDark = Hex(0x2C2C2C);
        public static readonly Color TextMuted = Hex(0x8E8E93);
        public static readonly Color Track = Hex(0xE6E2D8);
        public static readonly Color Separator = Hex(0xF5F3EE);
        public static readonly Color CardShadow = new Color(0f, 0f, 0f, 0.05f);
        public static readonly Color DeleteFace = Hex(0xFFE5E5);
        public static readonly Color DeleteText = Hex(0xFF3B30);
        public static readonly Color DeleteDepth = Hex(0xE2E0D8);
        public static readonly Color White = Color.white;
        public static readonly Color SelectedRow = Hex(0xEEF2FF);
        public static readonly Color SelectedBorder = new Color(59f / 255f, 90f / 255f, 245f / 255f, 0.10f);
        public static readonly Color IdleRow = new Color(245f / 255f, 243f / 255f, 238f / 255f, 0.50f);
        public static readonly Color Overlay = new Color(0f, 0f, 0f, 0.40f);
        public static readonly Color CancelFace = Hex(0xFFFDF7);
        public static readonly Color CancelDepth = Hex(0xE5E0D6);
        public static readonly Color ApplyDepth = Hex(0x2A44CC);

        public const FontWeight ExtraBold = FontWeight.Heavy;
        public const float PagePadX = ModeHubFactory.PagePadX;
        public const float PagePadTop = ModeHubFactory.PagePadTop;
        public const float SectionInsetX = 12f;
        public const float PagePadBottom = 40f;
        public const float CardRadius = 20f;
        public const float CardPad = 20f;

        public const string IconSound = "UI/Game/Icons/settings_sound";
        public const string IconMusic = "UI/Game/Icons/settings_music";
        public const string IconGlobe = "UI/Game/Icons/settings_globe";
        public const string IconChevron = "UI/Game/Icons/settings_chevron";
        public const string IconEdit = "UI/Game/Icons/settings_edit";
        public const string IconCheck = "UI/Game/Icons/settings_check";

        public static Color Hex(int rgb)
        {
            return new Color(
                ((rgb >> 16) & 0xFF) / 255f,
                ((rgb >> 8) & 0xFF) / 255f,
                (rgb & 0xFF) / 255f,
                1f);
        }

        public static float Px(float figma) => UiFactory.FigmaPx(figma);

        public static void PaintPage(Transform screen)
        {
            var rect = screen as RectTransform;
            UiFactory.EnsureScreenFillsCanvas(rect);
            var image = screen.GetComponent<Image>() ?? screen.gameObject.AddComponent<Image>();
            image.sprite = UiFactory.SolidSprite;
            image.type = Image.Type.Simple;
            image.color = PageBg;
            image.raycastTarget = true;
        }

        public static Transform CreateScrollContent(Transform screen, out ScrollRect scroll)
        {
            var existing = screen.Find("SettingsScroll");
            if (existing != null)
            {
                if (Application.isPlaying)
                    Object.Destroy(existing.gameObject);
                else
                    Object.DestroyImmediate(existing.gameObject);
            }

            var scrollGo = new GameObject("SettingsScroll", typeof(RectTransform), typeof(ScrollRect));
            scrollGo.layer = screen.gameObject.layer;
            scrollGo.transform.SetParent(screen, false);
            UiFactory.Stretch(scrollGo.GetComponent<RectTransform>());

            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D), typeof(Image));
            viewport.layer = screen.gameObject.layer;
            viewport.transform.SetParent(scrollGo.transform, false);
            UiFactory.Stretch(viewport.GetComponent<RectTransform>());
            var vpImg = viewport.GetComponent<Image>();
            vpImg.sprite = UiFactory.SolidSprite;
            vpImg.color = new Color(1f, 1f, 1f, 0.001f);
            vpImg.raycastTarget = true;

            var content = new GameObject(
                "Content",
                typeof(RectTransform),
                typeof(VerticalLayoutGroup),
                typeof(ContentSizeFitter));
            content.layer = screen.gameObject.layer;
            content.transform.SetParent(viewport.transform, false);
            var contentRt = content.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = Vector2.zero;

            var layout = content.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(
                Mathf.RoundToInt(Px(PagePadX)),
                Mathf.RoundToInt(Px(PagePadX)),
                Mathf.RoundToInt(Px(PagePadTop)),
                Mathf.RoundToInt(Px(PagePadBottom)));
            layout.spacing = 0f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var fitter = content.GetComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll = scrollGo.GetComponent<ScrollRect>();
            scroll.viewport = viewport.GetComponent<RectTransform>();
            scroll.content = contentRt;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;
            return content.transform;
        }

        public static void AddHeader(Transform parent)
        {
            var wrap = new GameObject("Header", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            wrap.layer = parent.gameObject.layer;
            wrap.transform.SetParent(parent, false);
            var layout = wrap.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 0, Mathf.RoundToInt(Px(32f)));
            layout.spacing = 0f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            wrap.GetComponent<LayoutElement>().flexibleWidth = 1f;

            var title = UiFactory.CreateFigmaLabel(
                wrap.transform, "Title", GameText.Get("ui.settings.title"), ModeHubFactory.TitleSize, ExtraBold, Accent,
                TextAlignmentOptions.Center);
            ModeHubFactory.StyleMenuTitle(title, centered: true);
            var titleLe = title.gameObject.AddComponent<LayoutElement>();
            titleLe.preferredHeight = Px(ModeHubFactory.TitleLine);
            titleLe.minHeight = titleLe.preferredHeight;
            titleLe.flexibleWidth = 1f;
        }

        public static Transform AddSection(Transform parent, string captionKey, float bottomPadFigma)
        {
            var section = Block(parent, "Section_" + captionKey, Px(bottomPadFigma));
            var caption = UiFactory.CreateFigmaLabel(
                section, "Caption", GameText.Get(captionKey), 12f, FontWeight.Bold, TextMuted,
                TextAlignmentOptions.MidlineLeft, 1.2f);
            caption.text = caption.text != null ? caption.text.ToUpperInvariant() : string.Empty;
            ApplyLine(caption, 16f);
            var capLe = caption.gameObject.AddComponent<LayoutElement>();
            capLe.preferredHeight = Px(16f);
            capLe.minHeight = capLe.preferredHeight;
            var pad = caption.rectTransform;
            pad.offsetMin = new Vector2(Px(4f), 0f);

            var spacer = new GameObject("Gap", typeof(RectTransform), typeof(LayoutElement));
            spacer.layer = parent.gameObject.layer;
            spacer.transform.SetParent(section, false);
            spacer.GetComponent<LayoutElement>().preferredHeight = Px(8f);
            return section;
        }

        public static GameObject CreateCard(Transform parent, string name)
        {
            var card = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(LayoutElement), typeof(ContentSizeFitter));
            card.layer = parent.gameObject.layer;
            card.transform.SetParent(parent, false);
            var img = card.GetComponent<Image>();
            img.sprite = UiFactory.SolidSprite;
            img.color = White;
            img.raycastTarget = false;
            UiFactory.EnsureRoundedImage(card).Configure(Px(CardRadius), 311, 160, false);
            UiFactory.EnsureSoftShadow(card);
            var shadows = card.GetComponents<Shadow>();
            if (shadows != null && shadows.Length > 0)
            {
                shadows[0].effectColor = CardShadow;
                shadows[0].effectDistance = new Vector2(0f, -Px(2f));
                shadows[0].useGraphicAlpha = true;
            }

            var layout = card.GetComponent<VerticalLayoutGroup>();
            var pad = Mathf.RoundToInt(Px(CardPad));
            layout.padding = new RectOffset(pad, pad, pad, pad);
            layout.spacing = Px(20f);
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var fitter = card.GetComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            card.GetComponent<LayoutElement>().flexibleWidth = 1f;
            return card;
        }

        public static Slider CreateVolumeRow(
            Transform card,
            string name,
            string iconPath,
            float iconW,
            float iconH,
            string label,
            float value,
            out TextMeshProUGUI percent)
        {
            var row = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            row.layer = card.gameObject.layer;
            row.transform.SetParent(card, false);
            var rowLe = row.GetComponent<LayoutElement>();
            rowLe.preferredHeight = Px(44f);
            rowLe.minHeight = rowLe.preferredHeight;
            rowLe.flexibleWidth = 1f;
            var h = row.GetComponent<HorizontalLayoutGroup>();
            h.spacing = Px(16f);
            h.childAlignment = TextAnchor.MiddleCenter;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = false;

            var iconSlot = new GameObject("IconSlot", typeof(RectTransform), typeof(LayoutElement));
            iconSlot.layer = card.gameObject.layer;
            iconSlot.transform.SetParent(row.transform, false);
            var iconLe = iconSlot.GetComponent<LayoutElement>();
            iconLe.preferredWidth = Px(24f);
            iconLe.preferredHeight = Px(28f);
            iconLe.minWidth = iconLe.preferredWidth;
            iconLe.minHeight = iconLe.preferredHeight;
            LobbyChrome.AddIcon(iconSlot.transform, iconPath, iconW, iconH, Accent);

            var mid = new GameObject("Mid", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            mid.layer = card.gameObject.layer;
            mid.transform.SetParent(row.transform, false);
            var midLe = mid.GetComponent<LayoutElement>();
            midLe.flexibleWidth = 1f;
            midLe.minWidth = Px(80f);
            var midLayout = mid.GetComponent<VerticalLayoutGroup>();
            midLayout.spacing = Px(4f);
            midLayout.childAlignment = TextAnchor.UpperLeft;
            midLayout.childControlWidth = true;
            midLayout.childControlHeight = true;
            midLayout.childForceExpandWidth = true;
            midLayout.childForceExpandHeight = false;

            var caption = UiFactory.CreateFigmaLabel(
                mid.transform, "Label", label, 12f, FontWeight.Bold, TextMuted,
                TextAlignmentOptions.MidlineLeft, 0f);
            caption.text = caption.text != null ? caption.text.ToUpperInvariant() : string.Empty;
            ApplyLine(caption, 16f);
            caption.gameObject.AddComponent<LayoutElement>().preferredHeight = Px(16f);

            var slider = CreateFigmaSlider(mid.transform, value);

            percent = UiFactory.CreateFigmaLabel(
                row.transform, "Percent", FormatPercent(value), 14f, FontWeight.Bold, Accent,
                TextAlignmentOptions.MidlineRight, 0.4785f);
            var pctLe = percent.gameObject.AddComponent<LayoutElement>();
            pctLe.preferredWidth = Px(32f);
            pctLe.minWidth = pctLe.preferredWidth;
            pctLe.preferredHeight = Px(20f);
            return slider;
        }

        public static Toggle CreateNotifyToggle(Transform card, bool on)
        {
            var row = new GameObject("NotifyRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            row.layer = card.gameObject.layer;
            row.transform.SetParent(card, false);
            var rowLe = row.GetComponent<LayoutElement>();
            rowLe.minHeight = Px(50f);
            rowLe.flexibleWidth = 1f;
            var h = row.GetComponent<HorizontalLayoutGroup>();
            h.spacing = Px(16f);
            h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = false;

            var copy = new GameObject("Copy", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            copy.layer = card.gameObject.layer;
            copy.transform.SetParent(row.transform, false);
            copy.GetComponent<LayoutElement>().flexibleWidth = 1f;
            var copyLayout = copy.GetComponent<VerticalLayoutGroup>();
            copyLayout.spacing = Px(1.4f);
            copyLayout.childControlWidth = true;
            copyLayout.childControlHeight = true;
            copyLayout.childForceExpandWidth = true;
            copyLayout.childForceExpandHeight = false;

            var title = UiFactory.CreateFigmaLabel(
                copy.transform, "Title", GameText.Get("ui.settings.turn_notifications"),
                14f, FontWeight.Bold, TextDark, TextAlignmentOptions.MidlineLeft);
            ApplyLine(title, 20f);
            title.textWrappingMode = TextWrappingModes.Normal;
            title.overflowMode = TextOverflowModes.Overflow;

            var hint = UiFactory.CreateFigmaLabel(
                copy.transform, "Hint", GameText.Get("ui.settings.turn_notifications_hint"),
                11f, FontWeight.Regular, TextMuted, TextAlignmentOptions.MidlineLeft);
            ApplyLine(hint, 13.75f);
            hint.textWrappingMode = TextWrappingModes.Normal;
            hint.overflowMode = TextOverflowModes.Overflow;

            return CreatePillSwitch(row.transform, on);
        }

        public static void AddSeparator(Transform card)
        {
            var line = new GameObject("Separator", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            line.layer = card.gameObject.layer;
            line.transform.SetParent(card, false);
            var img = line.GetComponent<Image>();
            img.sprite = UiFactory.SolidSprite;
            img.color = Separator;
            img.raycastTarget = false;
            var le = line.GetComponent<LayoutElement>();
            le.preferredHeight = Mathf.Max(1f, Px(1f));
            le.minHeight = le.preferredHeight;
            le.flexibleWidth = 1f;
        }

        public static Button CreateLanguageRow(Transform parent, string nativeName)
        {
            var card = CreateHorizontalCard(parent, "LanguageRow", 68f);
            var cardImg = card.GetComponent<Image>();
            cardImg.raycastTarget = true;
            var button = card.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = cardImg;

            LobbyChrome.AddIcon(card.transform, IconGlobe, 20f, 20f, Accent);
            var name = UiFactory.CreateFigmaLabel(
                card.transform, "Name", nativeName, 18f, FontWeight.Bold, TextDark,
                TextAlignmentOptions.MidlineLeft, 0.0527f);
            ApplyLine(name, 28f);
            var nameLe = name.gameObject.AddComponent<LayoutElement>();
            nameLe.flexibleWidth = 1f;
            nameLe.preferredHeight = Px(28f);
            var chevron = LobbyChrome.AddIcon(card.transform, IconChevron, 14f, 14f, TextMuted);
            chevron.preserveAspect = true;
            chevron.type = Image.Type.Simple;
            return button;
        }

        public static TMP_InputField CreateNicknameCard(Transform parent, string value)
        {
            var card = CreateHorizontalCard(parent, "NicknameCard", 68f);
            var cardImg = card.GetComponent<Image>();
            cardImg.raycastTarget = true;

            // Inactive until the text is wired. TMP creates the caret in OnEnable only
            // when textComponent is already assigned, so an early OnEnable leaves the
            // field looking like a static label.
            var fieldGo = new GameObject("Nickname", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            fieldGo.layer = card.layer;
            fieldGo.SetActive(false);
            fieldGo.transform.SetParent(card.transform, false);
            var fieldLe = fieldGo.GetComponent<LayoutElement>();
            fieldLe.flexibleWidth = 1f;
            fieldLe.minWidth = Px(80f);
            fieldLe.preferredHeight = Px(28f);
            fieldLe.minHeight = fieldLe.preferredHeight;

            var hit = fieldGo.GetComponent<Image>();
            hit.sprite = UiFactory.SolidSprite;
            hit.color = new Color(1f, 1f, 1f, 0.001f);
            hit.raycastTarget = true;

            var text = UiFactory.CreateFigmaLabel(
                fieldGo.transform, "Text", value ?? string.Empty, 18f, FontWeight.Bold, TextDark,
                TextAlignmentOptions.MidlineLeft, 0.0352f);
            ApplyLine(text, 28f);
            UiFactory.Stretch(text.rectTransform);
            text.raycastTarget = false;

            var placeholder = UiFactory.CreateFigmaLabel(
                fieldGo.transform, "Placeholder", GameText.Get("ui.settings.nickname"), 18f, FontWeight.Bold, TextMuted,
                TextAlignmentOptions.MidlineLeft, 0.0352f);
            ApplyLine(placeholder, 28f);
            UiFactory.Stretch(placeholder.rectTransform);
            placeholder.raycastTarget = false;

            if (fieldGo.GetComponent<RectMask2D>() == null)
                fieldGo.AddComponent<RectMask2D>();

            var field = fieldGo.AddComponent<TMP_InputField>();
            field.targetGraphic = hit;
            field.transition = Selectable.Transition.None;
            field.textViewport = fieldGo.GetComponent<RectTransform>();
            field.textComponent = text;
            field.placeholder = placeholder;
            field.characterLimit = 24;
            field.lineType = TMP_InputField.LineType.SingleLine;
            field.contentType = TMP_InputField.ContentType.Standard;
            field.interactable = true;
            field.readOnly = false;
            field.shouldHideMobileInput = false;
            field.onFocusSelectAll = false;
            field.text = value ?? string.Empty;
            field.customCaretColor = true;
            field.caretColor = Accent;
            field.caretWidth = 1;
            field.selectionColor = new Color(Accent.r, Accent.g, Accent.b, 0.25f);
            fieldGo.AddComponent<SettingsNicknameCaret>().Bind(field, text);
            fieldGo.SetActive(true);

            var cardButton = card.AddComponent<Button>();
            cardButton.transition = Selectable.Transition.None;
            cardButton.targetGraphic = cardImg;
            cardButton.onClick.AddListener(() => FocusNickname(field));

            var edit = new GameObject("Edit", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            edit.layer = card.layer;
            edit.transform.SetParent(card.transform, false);
            var editLe = edit.GetComponent<LayoutElement>();
            editLe.preferredWidth = Px(18f);
            editLe.preferredHeight = Px(28f);
            editLe.minWidth = editLe.preferredWidth;
            var editHit = edit.GetComponent<Image>();
            editHit.sprite = UiFactory.SolidSprite;
            editHit.color = new Color(1f, 1f, 1f, 0.001f);
            editHit.raycastTarget = true;
            LobbyChrome.AddIcon(edit.transform, IconEdit, 18f, 18f, Accent);
            var editButton = edit.GetComponent<Button>();
            editButton.transition = Selectable.Transition.None;
            editButton.targetGraphic = editHit;
            editButton.onClick.AddListener(() => FocusNickname(field));
            return field;
        }

        private static void FocusNickname(TMP_InputField field)
        {
            if (field == null || !field.IsActive() || !field.interactable)
                return;
            field.Select();
            field.ActivateInputField();
        }

        public static Button CreateSaveButton(Transform parent)
        {
            return CreateDepthButton(
                parent,
                "SaveNickname",
                GameText.Get("ui.settings.save_nickname"),
                AccentSave,
                AccentSaveDepth,
                Color.white,
                ExtraBold,
                20f,
                68f,
                6f,
                20f);
        }

        public static Button CreateDeleteButton(Transform parent)
        {
            return CreateDepthButton(
                parent,
                "DeleteAccount",
                GameText.Get("ui.settings.delete_account"),
                DeleteFace,
                DeleteDepth,
                DeleteText,
                FontWeight.Bold,
                18f,
                68f,
                4f,
                20f);
        }

        public static Button CreateAboutChip(Transform parent, string caption)
        {
            var go = new GameObject(caption, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement), typeof(ContentSizeFitter), typeof(HorizontalLayoutGroup));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var le = go.GetComponent<LayoutElement>();
            le.flexibleWidth = 0f;
            le.preferredHeight = Px(47f);
            le.minHeight = le.preferredHeight;
            var pad = Mathf.RoundToInt(Px(16f));
            var chipLayout = go.GetComponent<HorizontalLayoutGroup>();
            chipLayout.padding = new RectOffset(pad, pad, pad, pad);
            chipLayout.childAlignment = TextAnchor.MiddleCenter;
            chipLayout.childControlWidth = true;
            chipLayout.childControlHeight = true;
            chipLayout.childForceExpandWidth = false;
            chipLayout.childForceExpandHeight = false;
            var chipFit = go.GetComponent<ContentSizeFitter>();
            chipFit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            chipFit.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
            var img = go.GetComponent<Image>();
            img.sprite = UiFactory.SolidSprite;
            img.color = White;
            img.raycastTarget = true;
            UiFactory.EnsureRoundedImage(go).Configure(Px(CardRadius), 160, 47, false);
            UiFactory.EnsureSoftShadow(go);
            var shadows = go.GetComponents<Shadow>();
            if (shadows != null && shadows.Length > 0)
            {
                shadows[0].effectColor = CardShadow;
                shadows[0].effectDistance = new Vector2(0f, -Px(1f));
            }

            var label = UiFactory.CreateFigmaLabel(
                go.transform, "Label", caption, 12f, FontWeight.Bold, TextDark,
                TextAlignmentOptions.Center, 0.0586f);
            ApplyLine(label, 15f);
            var labelLe = label.gameObject.AddComponent<LayoutElement>();
            labelLe.preferredHeight = Px(15f);
            var button = go.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = img;
            UiButtonPressMotion.Ensure(button);
            return button;
        }

        public static Button CreateBackButton(Transform parent)
        {
            var go = new GameObject("BtnBack", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var le = go.GetComponent<LayoutElement>();
            le.preferredHeight = Px(52f);
            le.minHeight = le.preferredHeight;
            le.flexibleWidth = 1f;

            var rootImg = go.GetComponent<Image>();
            rootImg.sprite = UiFactory.SolidSprite;
            rootImg.color = Color.clear;
            rootImg.raycastTarget = true;

            var border = new GameObject("Border", typeof(RectTransform), typeof(Image));
            border.layer = go.layer;
            border.transform.SetParent(go.transform, false);
            UiFactory.Stretch(border.GetComponent<RectTransform>());
            var borderImg = border.GetComponent<Image>();
            borderImg.sprite = UiFactory.SolidSprite;
            borderImg.color = BackAccent;
            borderImg.raycastTarget = false;
            UiFactory.EnsureRoundedImage(border).Configure(Px(12f), 311, 52, false);

            var face = new GameObject("Face", typeof(RectTransform), typeof(Image));
            face.layer = go.layer;
            face.transform.SetParent(go.transform, false);
            var faceRt = face.GetComponent<RectTransform>();
            faceRt.anchorMin = Vector2.zero;
            faceRt.anchorMax = Vector2.one;
            var inset = Px(2f);
            faceRt.offsetMin = new Vector2(inset, inset);
            faceRt.offsetMax = new Vector2(-inset, -inset);
            var faceImg = face.GetComponent<Image>();
            faceImg.sprite = UiFactory.SolidSprite;
            faceImg.color = PageBg;
            faceImg.raycastTarget = false;
            UiFactory.EnsureRoundedImage(face).Configure(Px(10f), 307, 48, false);

            var caption = UiFactory.CreateFigmaLabel(
                face.transform, "Label", GameText.Get("ui.common.back"), 17f, ExtraBold, BackAccent,
                TextAlignmentOptions.Center, 0.1f);
            ApplyLine(caption, 25.5f);
            UiFactory.Stretch(caption.rectTransform);

            var button = go.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = rootImg;
            UiButtonPressMotion.Ensure(button);
            var motion = button.GetComponent<UiButtonPressMotion>();
            if (motion != null)
                motion.BindRestFace(PageBg, 3f, 1f, 1f);
            return button;
        }

        public static string FormatPercent(float value)
        {
            return Mathf.RoundToInt(Mathf.Clamp01(value) * 100f) + "%";
        }

        public static void LockCardHeight(GameObject card)
        {
            if (card == null)
                return;
            var layout = card.GetComponent<VerticalLayoutGroup>();
            var le = card.GetComponent<LayoutElement>() ?? card.AddComponent<LayoutElement>();
            if (layout == null)
                return;
            LayoutRebuilder.ForceRebuildLayoutImmediate(card.GetComponent<RectTransform>());
            var height = layout.preferredHeight;
            le.minHeight = height;
            le.preferredHeight = height;
            le.flexibleHeight = 0f;
        }

        public static void AddFlexSpacer(Transform parent)
        {
            var spacer = new GameObject("FlexSpacer", typeof(RectTransform), typeof(LayoutElement));
            spacer.layer = parent.gameObject.layer;
            spacer.transform.SetParent(parent, false);
            var le = spacer.GetComponent<LayoutElement>();
            le.flexibleHeight = 1f;
            le.minHeight = 0f;
            le.preferredHeight = 0f;
        }

        public static void FitScrollToViewport(ScrollRect scroll)
        {
            if (scroll == null || scroll.viewport == null || scroll.content == null)
                return;
            var minH = scroll.viewport.rect.height;
            if (minH < 8f)
                return;
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            if (scroll.content.rect.height + 0.5f < minH)
                scroll.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, minH);
        }

        public static void ApplyToggleVisual(Toggle toggle, bool on)
        {
            if (toggle == null)
                return;
            var track = toggle.transform.Find("Track")?.GetComponent<Image>();
            if (track != null)
                track.color = on ? Accent : Track;
            var knob = toggle.transform.Find("Knob") as RectTransform;
            if (knob != null)
            {
                var x = on ? Px(12f) : -Px(12f);
                knob.anchoredPosition = new Vector2(x, 0f);
            }
        }

        private static void StyleTrackPill(Image image, int atlasWidth)
        {
            if (image == null)
                return;
            var radius = Px(6f);
            var atlasHeight = Mathf.Max(16, Mathf.CeilToInt(radius * 2f));
            UiFactory.EnsureRoundedImage(image.gameObject).Configure(radius, atlasWidth, atlasHeight, false);
            image.type = Image.Type.Sliced;
            image.preserveAspect = false;
        }

        public static Slider CreateFigmaSliderProcedural(Transform parent, float value)
        {
            var host = new GameObject("Slider", typeof(RectTransform), typeof(Slider), typeof(LayoutElement), typeof(SettingsVolumeSlider));
            host.layer = parent.gameObject.layer;
            host.transform.SetParent(parent, false);
            var hostLe = host.GetComponent<LayoutElement>();
            hostLe.preferredHeight = Px(SettingsVolumeSlider.HostHeight);
            hostLe.minHeight = hostLe.preferredHeight;
            hostLe.flexibleWidth = 1f;

            var track = new GameObject("Track", typeof(RectTransform), typeof(Image));
            track.layer = parent.gameObject.layer;
            track.transform.SetParent(host.transform, false);
            var trackRt = track.GetComponent<RectTransform>();
            trackRt.anchorMin = new Vector2(0f, 0.5f);
            trackRt.anchorMax = new Vector2(1f, 0.5f);
            trackRt.sizeDelta = new Vector2(0f, Px(12f));
            var trackImg = track.GetComponent<Image>();
            trackImg.sprite = UiFactory.SolidSprite;
            trackImg.color = Track;
            trackImg.raycastTarget = true;
            StyleTrackPill(trackImg, 200);

            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.layer = parent.gameObject.layer;
            fillArea.transform.SetParent(host.transform, false);
            var fillAreaRt = fillArea.GetComponent<RectTransform>();
            fillAreaRt.anchorMin = new Vector2(0f, 0.5f);
            fillAreaRt.anchorMax = new Vector2(1f, 0.5f);
            fillAreaRt.sizeDelta = new Vector2(0f, Px(12f));

            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.layer = parent.gameObject.layer;
            fill.transform.SetParent(fillArea.transform, false);
            var fillImg = fill.GetComponent<Image>();
            fillImg.sprite = UiFactory.SolidSprite;
            fillImg.color = Accent;
            fillImg.raycastTarget = false;
            UiFactory.Stretch(fill.GetComponent<RectTransform>());
            StyleTrackPill(fillImg, 180);

            var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.layer = parent.gameObject.layer;
            handleArea.transform.SetParent(host.transform, false);
            UiFactory.Stretch(handleArea.GetComponent<RectTransform>());

            var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handle.layer = parent.gameObject.layer;
            handle.transform.SetParent(handleArea.transform, false);
            var handleRt = handle.GetComponent<RectTransform>();
            handleRt.anchorMin = new Vector2(0f, 0.5f);
            handleRt.anchorMax = new Vector2(0f, 0.5f);
            handleRt.pivot = new Vector2(0.5f, 0.5f);
            handleRt.sizeDelta = new Vector2(Px(SettingsVolumeSlider.HandleSize), 0f);
            var handleImg = handle.GetComponent<Image>();
            handleImg.sprite = UiFactory.SolidSprite;
            handleImg.color = Accent;
            handleImg.raycastTarget = true;
            UiFactory.EnsureRoundedImage(handle).Configure(Px(SettingsVolumeSlider.HandleSize * 0.5f), 32, 32, true);

            var inner = new GameObject("Inner", typeof(RectTransform), typeof(Image));
            inner.layer = parent.gameObject.layer;
            inner.transform.SetParent(handle.transform, false);
            var innerRt = inner.GetComponent<RectTransform>();
            innerRt.anchorMin = Vector2.zero;
            innerRt.anchorMax = Vector2.one;
            var inset = Px(4f);
            innerRt.offsetMin = new Vector2(inset, inset);
            innerRt.offsetMax = new Vector2(-inset, -inset);
            var innerImg = inner.GetComponent<Image>();
            innerImg.sprite = UiFactory.SolidSprite;
            innerImg.color = White;
            innerImg.raycastTarget = false;
            UiFactory.EnsureRoundedImage(inner).Configure(
                Px(SettingsVolumeSlider.HandleSize * 0.5f - SettingsVolumeSlider.HandleBorder), 24, 24, true);

            var slider = host.GetComponent<Slider>();
            slider.targetGraphic = handleImg;
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = handleRt;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.SetValueWithoutNotify(Mathf.Clamp01(value));
            host.GetComponent<SettingsVolumeSlider>().ApplyChrome();
            return slider;
        }

        private static Slider CreateFigmaSlider(Transform parent, float value)
        {
            if (LobbyChrome.PreferPrefabs)
            {
                var prefab = UiPrefabCatalog.Active?.settingsVolumeSlider;
                if (prefab != null)
                {
                    var go = UiFactory.InstantiateControl(prefab, parent, "Slider");
                    var slider = go != null ? go.GetComponent<Slider>() : null;
                    if (slider != null)
                    {
                        var chrome = go.GetComponent<SettingsVolumeSlider>() ?? go.AddComponent<SettingsVolumeSlider>();
                        chrome.ApplyChrome();
                        slider.SetValueWithoutNotify(Mathf.Clamp01(value));
                        return slider;
                    }
                }
            }

            return CreateFigmaSliderProcedural(parent, value);
        }

        private static Toggle CreatePillSwitch(Transform parent, bool on)
        {
            var go = new GameObject("Toggle", typeof(RectTransform), typeof(Toggle), typeof(LayoutElement));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var le = go.GetComponent<LayoutElement>();
            le.preferredWidth = Px(56f);
            le.preferredHeight = Px(32f);
            le.minWidth = le.preferredWidth;
            le.minHeight = le.preferredHeight;
            le.flexibleWidth = 0f;

            var track = new GameObject("Track", typeof(RectTransform), typeof(Image));
            track.layer = go.layer;
            track.transform.SetParent(go.transform, false);
            UiFactory.Stretch(track.GetComponent<RectTransform>());
            var trackImg = track.GetComponent<Image>();
            trackImg.sprite = UiFactory.SolidSprite;
            trackImg.color = on ? Accent : Track;
            trackImg.raycastTarget = true;
            UiFactory.EnsureRoundedImage(track).Configure(Px(16f), 56, 32, true);

            var knob = new GameObject("Knob", typeof(RectTransform), typeof(Image));
            knob.layer = go.layer;
            knob.transform.SetParent(go.transform, false);
            var knobRt = knob.GetComponent<RectTransform>();
            knobRt.anchorMin = new Vector2(0.5f, 0.5f);
            knobRt.anchorMax = new Vector2(0.5f, 0.5f);
            knobRt.pivot = new Vector2(0.5f, 0.5f);
            knobRt.sizeDelta = new Vector2(Px(24f), Px(24f));
            var knobImg = knob.GetComponent<Image>();
            knobImg.sprite = UiFactory.SolidSprite;
            knobImg.color = White;
            knobImg.raycastTarget = false;
            UiFactory.EnsureRoundedImage(knob).Configure(Px(12f), 32, 32, true);

            var toggle = go.GetComponent<Toggle>();
            toggle.targetGraphic = trackImg;
            toggle.graphic = null;
            toggle.transition = Selectable.Transition.None;
            toggle.SetIsOnWithoutNotify(on);
            ApplyToggleVisual(toggle, on);
            return toggle;
        }

        private static Button CreateDepthButton(
            Transform parent,
            string name,
            string caption,
            Color face,
            Color depth,
            Color textColor,
            FontWeight weight,
            float fontFigma,
            float heightFigma,
            float depthFigma,
            float radiusFigma)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var le = go.GetComponent<LayoutElement>();
            le.preferredHeight = Px(heightFigma);
            le.minHeight = le.preferredHeight;
            le.flexibleWidth = 1f;

            var hit = go.GetComponent<Image>();
            hit.sprite = UiFactory.SolidSprite;
            hit.color = new Color(1f, 1f, 1f, 0.001f);
            hit.raycastTarget = true;

            var ledge = new GameObject("DepthLedge", typeof(RectTransform), typeof(Image));
            ledge.layer = go.layer;
            ledge.transform.SetParent(go.transform, false);
            var ledgeRt = ledge.GetComponent<RectTransform>();
            ledgeRt.anchorMin = Vector2.zero;
            ledgeRt.anchorMax = Vector2.one;
            ledgeRt.offsetMin = new Vector2(0f, -Px(depthFigma));
            ledgeRt.offsetMax = Vector2.zero;
            var ledgeImg = ledge.GetComponent<Image>();
            ledgeImg.sprite = UiFactory.SolidSprite;
            ledgeImg.color = depth;
            ledgeImg.raycastTarget = false;
            UiFactory.EnsureRoundedImage(ledge).Configure(Px(radiusFigma), 311, Mathf.RoundToInt(heightFigma), false);

            var faceGo = new GameObject("Face", typeof(RectTransform), typeof(Image));
            faceGo.layer = go.layer;
            faceGo.transform.SetParent(go.transform, false);
            UiFactory.Stretch(faceGo.GetComponent<RectTransform>());
            var faceImg = faceGo.GetComponent<Image>();
            faceImg.sprite = UiFactory.SolidSprite;
            faceImg.color = face;
            faceImg.raycastTarget = false;
            UiFactory.EnsureRoundedImage(faceGo).Configure(Px(radiusFigma), 311, Mathf.RoundToInt(heightFigma), false);

            var label = UiFactory.CreateFigmaLabel(
                faceGo.transform, "Label", caption, fontFigma, weight, textColor,
                TextAlignmentOptions.Center, 0.02f);
            ApplyLine(label, fontFigma + 8f);
            UiFactory.Stretch(label.rectTransform);

            var button = go.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = hit;
            UiButtonPressMotion.Ensure(button);
            return button;
        }

        public static GameObject CreateHorizontalCard(Transform parent, string name, float heightFigma)
        {
            var card = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            card.layer = parent.gameObject.layer;
            card.transform.SetParent(parent, false);
            var img = card.GetComponent<Image>();
            img.sprite = UiFactory.SolidSprite;
            img.color = White;
            img.raycastTarget = false;
            UiFactory.EnsureRoundedImage(card).Configure(Px(CardRadius), 311, Mathf.RoundToInt(heightFigma), false);
            UiFactory.EnsureSoftShadow(card);
            var shadows = card.GetComponents<Shadow>();
            if (shadows != null && shadows.Length > 0)
            {
                shadows[0].effectColor = CardShadow;
                shadows[0].effectDistance = new Vector2(0f, -Px(2f));
                shadows[0].useGraphicAlpha = true;
            }

            var pad = Mathf.RoundToInt(Px(CardPad));
            var layout = card.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(pad, pad, pad, pad);
            layout.spacing = Px(12f);
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            var le = card.GetComponent<LayoutElement>();
            le.preferredHeight = Px(heightFigma);
            le.minHeight = le.preferredHeight;
            le.flexibleWidth = 1f;
            return card;
        }

        private static Transform Block(Transform parent, string name, float bottomPad)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var layout = go.GetComponent<VerticalLayoutGroup>();
            var side = Mathf.RoundToInt(Px(SectionInsetX));
            layout.padding = new RectOffset(side, side, 0, Mathf.RoundToInt(bottomPad));
            layout.spacing = Px(4f);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            go.GetComponent<LayoutElement>().flexibleWidth = 1f;
            return go.transform;
        }

        private static void ApplyLine(TextMeshProUGUI label, float lineFigma)
        {
            if (label == null)
                return;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.lineSpacing = 0f;
        }
    }

    /// <summary>
    /// A click in the nickname places a collapsed caret under the pointer.
    /// TMP selects the whole string on first focus, and a small drag then leaves half of it selected.
    /// </summary>
    internal sealed class SettingsNicknameCaret : MonoBehaviour, UnityEngine.EventSystems.IPointerUpHandler
    {
        private TMP_InputField _field;
        private TextMeshProUGUI _text;

        public void Bind(TMP_InputField field, TextMeshProUGUI text)
        {
            _field = field;
            _text = text;
        }

        public void OnPointerUp(UnityEngine.EventSystems.PointerEventData eventData)
        {
            if (eventData == null || eventData.button != UnityEngine.EventSystems.PointerEventData.InputButton.Left)
                return;
            if (eventData.dragging || _field == null || _text == null || !_field.IsActive() || !_field.interactable)
                return;

            _text.ForceMeshUpdate();
            var side = TMPro.CaretPosition.Left;
            var charIndex = TMP_TextUtilities.GetCursorIndexFromPosition(
                _text, eventData.position, eventData.pressEventCamera, out side);
            _field.stringPosition = StringIndexAt(_text, charIndex, side);
            _field.ForceLabelUpdate();
        }

        private static int StringIndexAt(TextMeshProUGUI text, int charIndex, TMPro.CaretPosition side)
        {
            var info = text.textInfo;
            if (info == null || info.characterCount <= 0)
                return 0;

            charIndex = Mathf.Clamp(charIndex, 0, info.characterCount - 1);
            var character = info.characterInfo[charIndex];
            if (side == TMPro.CaretPosition.Left)
            {
                if (charIndex == 0)
                    return character.index;
                var previous = info.characterInfo[charIndex - 1];
                return previous.index + previous.stringLength;
            }

            return character.index + character.stringLength;
        }
    }
}
