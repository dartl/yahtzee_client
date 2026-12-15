using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Yahtzee.UI
{
    /// <summary>
    /// Figma Leaders (112:250 / 112:418) — cream page, blue tabs, white list card, self place card.
    /// Reuses LobbyChrome / ModeHub back outline; row + self card are dedicated prefabs.
    /// </summary>
    public static class LeaderboardChrome
    {
        public static readonly Color PageBg = Hex(0xF8F7F2);
        public static readonly Color Title = LobbyChrome.Accent;
        public static readonly Color RankGold = Hex(0xD4AF37);
        public static readonly Color RankSilver = Hex(0xA9A9A9);
        public static readonly Color RankBronze = Hex(0xCD7F32);
        public static readonly Color RankMuted = Hex(0x4A4A4A);
        public static readonly Color Nickname = Hex(0x2D2D2D);
        public static readonly Color Country = Hex(0x9CA3AF);
        public static readonly Color ScoreMuted = Hex(0x4A4A4A);
        public static readonly Color RowDivider = Hex(0xF3F4F6);
        public static readonly Color RowTintGold = new Color(254f / 255f, 252f / 255f, 232f / 255f, 0.30f);
        public static readonly Color RowTintSilver = new Color(248f / 255f, 250f / 255f, 252f / 255f, 0.30f);
        public static readonly Color RowTintBronze = new Color(255f / 255f, 247f / 255f, 237f / 255f, 0.20f);
        public static readonly Color SelfCardBg = Hex(0xEFF6FF);
        public static readonly Color SelfCardBorder = Hex(0xBFDBFE);
        public static readonly Color SelfCaption = Hex(0x7A7F8C);
        public static readonly Color ListCardShadow = new Color(0f, 0f, 0f, 0.06f);

        public const float TabHeight = 56f;
        public const float TabRadius = 12f;
        public const float RowHeight = 52f;
        public const float ListRadius = 16f;
        public const float SelfMinHeight = 76f;
        /// <summary>Figma 114:586 — TL/BR 28, TR/BL 14.</summary>
        public const float SelfRadiusLarge = 28f;
        public const float SelfRadiusSmall = 14f;
        public const float BadgeSize = 52f;
        public const int BadgeAtlas = 160;

        public static void PaintPage(Transform screen)
        {
            var rect = screen as RectTransform;
            UiFactory.EnsureScreenFillsCanvas(rect);
            UiFactory.PaintMenuBackdrop(rect, PageBg);
            var image = screen.GetComponent<Image>() ?? screen.gameObject.AddComponent<Image>();
            image.sprite = UiFactory.SolidSprite;
            image.type = Image.Type.Simple;
            image.color = PageBg;
            image.raycastTarget = true;
        }

        public static GameObject CreateEntryRow(Transform parent)
        {
            if (LobbyChrome.PreferPrefabs)
            {
                var prefab = UiPrefabCatalog.Active?.leaderboardEntryRow;
                if (prefab != null)
                    return UiFactory.InstantiateControl(prefab, parent, "EntryRow");
            }

            return CreateEntryRowProcedural(parent);
        }

        public static GameObject CreateEntryRowProcedural(Transform parent)
        {
            var row = new GameObject("EntryRow", typeof(RectTransform), typeof(Image), typeof(LayoutElement), typeof(HorizontalLayoutGroup));
            if (parent != null)
            {
                row.layer = parent.gameObject.layer;
                row.transform.SetParent(parent, false);
            }

            var bg = row.GetComponent<Image>();
            bg.sprite = UiFactory.SolidSprite;
            bg.color = Color.clear;
            bg.raycastTarget = false;

            var le = row.GetComponent<LayoutElement>();
            le.preferredHeight = UiFactory.FigmaPx(RowHeight);
            le.minHeight = le.preferredHeight;
            le.flexibleWidth = 1f;
            le.flexibleHeight = 0f;

            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(
                Mathf.RoundToInt(UiFactory.FigmaPx(20f)),
                Mathf.RoundToInt(UiFactory.FigmaPx(20f)),
                0,
                0);
            layout.spacing = 0f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;

            var rank = UiFactory.CreateFigmaLabel(
                row.transform, "rankText", "1", 18f, LobbyChrome.ExtraBold, RankMuted, TextAlignmentOptions.MidlineLeft);
            var rankLe = rank.gameObject.AddComponent<LayoutElement>();
            rankLe.preferredWidth = UiFactory.FigmaPx(32f);
            rankLe.minWidth = rankLe.preferredWidth;
            rankLe.flexibleWidth = 0f;

            var country = UiFactory.CreateFigmaLabel(
                row.transform, "countryText", "[--]", 14f, FontWeight.SemiBold, Country, TextAlignmentOptions.MidlineLeft, 0.2598f);
            var countryLe = country.gameObject.AddComponent<LayoutElement>();
            countryLe.preferredWidth = UiFactory.FigmaPx(48f);
            countryLe.minWidth = UiFactory.FigmaPx(40f);
            countryLe.flexibleWidth = 0f;
            country.margin = new Vector4(UiFactory.FigmaPx(8f), 0f, 0f, 0f);

            var nickname = UiFactory.CreateFigmaLabel(
                row.transform, "nicknameText", "Player", 16f, FontWeight.Bold, Nickname, TextAlignmentOptions.MidlineLeft);
            nickname.enableWordWrapping = false;
            nickname.overflowMode = TextOverflowModes.Ellipsis;
            var nickLe = nickname.gameObject.AddComponent<LayoutElement>();
            nickLe.flexibleWidth = 1f;
            nickLe.minWidth = UiFactory.FigmaPx(80f);
            nickname.margin = new Vector4(UiFactory.FigmaPx(16f), 0f, UiFactory.FigmaPx(8f), 0f);

            var value = UiFactory.CreateFigmaLabel(
                row.transform, "valueText", "0", 16f, FontWeight.Bold, ScoreMuted, TextAlignmentOptions.MidlineRight, 0.2031f);
            var valueLe = value.gameObject.AddComponent<LayoutElement>();
            valueLe.preferredWidth = UiFactory.FigmaPx(64f);
            valueLe.minWidth = UiFactory.FigmaPx(48f);
            valueLe.flexibleWidth = 0f;

            var divider = new GameObject("Divider", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            divider.layer = row.layer;
            divider.transform.SetParent(row.transform, false);
            var divRt = divider.GetComponent<RectTransform>();
            divRt.anchorMin = new Vector2(0f, 0f);
            divRt.anchorMax = new Vector2(1f, 0f);
            divRt.pivot = new Vector2(0.5f, 0f);
            divRt.sizeDelta = new Vector2(0f, 1f);
            divRt.anchoredPosition = Vector2.zero;
            var divLe = divider.GetComponent<LayoutElement>();
            divLe.ignoreLayout = true;
            var divImg = divider.GetComponent<Image>();
            divImg.sprite = UiFactory.SolidSprite;
            divImg.color = RowDivider;
            divImg.raycastTarget = false;

            return row;
        }

        public static GameObject CreateSelfCard(Transform parent)
        {
            if (LobbyChrome.PreferPrefabs)
            {
                var prefab = UiPrefabCatalog.Active?.leaderboardSelfCard;
                if (prefab != null)
                {
                    var go = UiFactory.InstantiateControl(prefab, parent, "SelfCard");
                    RefreshSelfCardCorners(go);
                    return go;
                }
            }

            return CreateSelfCardProcedural(parent);
        }

        /// <summary>
        /// Re-bake Figma TL/BR large + TR/BL small. Safe to call on prewarmed/prefab instances
        /// whose short atlas previously clamped both radii to the same value.
        /// </summary>
        public static void RefreshSelfCardCorners(GameObject card)
        {
            if (card == null)
                return;

            ApplySelfCardCorners(card, SelfRadiusLarge, SelfRadiusSmall, 335, Mathf.RoundToInt(SelfMinHeight));
            var face = card.transform.Find("Face");
            if (face != null)
            {
                ApplySelfCardCorners(
                    face.gameObject,
                    Mathf.Max(1f, SelfRadiusLarge - 2f),
                    Mathf.Max(1f, SelfRadiusSmall - 2f),
                    331,
                    Mathf.RoundToInt(SelfMinHeight - 4f));
            }
        }

        public static GameObject CreateSelfCardProcedural(Transform parent)
        {
            var card = new GameObject(
                "SelfCard",
                typeof(RectTransform),
                typeof(Image),
                typeof(LayoutElement),
                typeof(RectMask2D));
            if (parent != null)
            {
                card.layer = parent.gameObject.layer;
                card.transform.SetParent(parent, false);
            }

            var le = card.GetComponent<LayoutElement>();
            le.preferredHeight = UiFactory.FigmaPx(SelfMinHeight);
            le.minHeight = le.preferredHeight;
            le.flexibleWidth = 1f;
            le.flexibleHeight = 0f;

            var border = card.GetComponent<Image>();
            border.sprite = UiFactory.SolidSprite;
            border.color = SelfCardBorder;
            border.raycastTarget = false;
            ApplySelfCardCorners(card, SelfRadiusLarge, SelfRadiusSmall, 335, Mathf.RoundToInt(SelfMinHeight));

            var face = new GameObject(
                "Face",
                typeof(RectTransform),
                typeof(Image),
                typeof(HorizontalLayoutGroup),
                typeof(RectMask2D));
            face.layer = card.layer;
            face.transform.SetParent(card.transform, false);
            var inset = UiFactory.FigmaPx(2f);
            var faceRt = face.GetComponent<RectTransform>();
            faceRt.anchorMin = Vector2.zero;
            faceRt.anchorMax = Vector2.one;
            faceRt.offsetMin = new Vector2(inset, inset);
            faceRt.offsetMax = new Vector2(-inset, -inset);
            var faceImg = face.GetComponent<Image>();
            faceImg.sprite = UiFactory.SolidSprite;
            faceImg.color = SelfCardBg;
            faceImg.raycastTarget = false;
            ApplySelfCardCorners(
                face,
                Mathf.Max(1f, SelfRadiusLarge - 2f),
                Mathf.Max(1f, SelfRadiusSmall - 2f),
                331,
                Mathf.RoundToInt(SelfMinHeight - 4f));

            var layout = face.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(
                Mathf.RoundToInt(UiFactory.FigmaPx(16f)),
                Mathf.RoundToInt(UiFactory.FigmaPx(16f)),
                Mathf.RoundToInt(UiFactory.FigmaPx(10f)),
                Mathf.RoundToInt(UiFactory.FigmaPx(10f)));
            layout.spacing = UiFactory.FigmaPx(12f);
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            // Slot keeps layout size; rotate only the inner badge so it cannot blow the card bounds.
            var badgeSlot = new GameObject("BadgeSlot", typeof(RectTransform), typeof(LayoutElement));
            badgeSlot.layer = card.layer;
            badgeSlot.transform.SetParent(face.transform, false);
            var badgeSize = UiFactory.FigmaPx(BadgeSize);
            var badgeLe = badgeSlot.GetComponent<LayoutElement>();
            badgeLe.preferredWidth = badgeSize;
            badgeLe.preferredHeight = badgeSize;
            badgeLe.minWidth = badgeSize;
            badgeLe.minHeight = badgeSize;
            badgeLe.flexibleWidth = 0f;
            badgeLe.flexibleHeight = 0f;

            var badge = new GameObject("Badge", typeof(RectTransform), typeof(Image));
            badge.layer = card.layer;
            badge.transform.SetParent(badgeSlot.transform, false);
            var badgeRt = badge.GetComponent<RectTransform>();
            badgeRt.anchorMin = new Vector2(0.5f, 0.5f);
            badgeRt.anchorMax = new Vector2(0.5f, 0.5f);
            badgeRt.pivot = new Vector2(0.5f, 0.5f);
            badgeRt.sizeDelta = new Vector2(badgeSize, badgeSize);
            badgeRt.anchoredPosition = Vector2.zero;
            badgeRt.localRotation = Quaternion.Euler(0f, 0f, 8f);
            var badgeImg = badge.GetComponent<Image>();
            badgeImg.sprite = UiFactory.SolidSprite;
            badgeImg.color = LobbyChrome.Accent;
            badgeImg.raycastTarget = false;
            // High-res Simple circle (not 9-sliced) — stays crisp when rotated 8°.
            UiFactory.EnsureRoundedImage(badge).Configure(
                UiFactory.FigmaPx(BadgeSize * 0.5f),
                BadgeAtlas,
                BadgeAtlas,
                true);

            var rank = UiFactory.CreateFigmaLabel(
                badge.transform, "myRankText", "—", 20f, LobbyChrome.ExtraBold, Color.white, TextAlignmentOptions.Center);
            UiFactory.Stretch(rank.rectTransform);
            rank.raycastTarget = false;

            var info = new GameObject("Info", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            info.layer = card.layer;
            info.transform.SetParent(face.transform, false);
            var infoLe = info.GetComponent<LayoutElement>();
            infoLe.flexibleWidth = 1f;
            infoLe.minWidth = UiFactory.FigmaPx(80f);
            infoLe.preferredHeight = UiFactory.FigmaPx(44f);
            infoLe.flexibleHeight = 0f;
            var infoLayout = info.GetComponent<VerticalLayoutGroup>();
            infoLayout.spacing = UiFactory.FigmaPx(2f);
            infoLayout.childAlignment = TextAnchor.MiddleLeft;
            infoLayout.childControlWidth = true;
            infoLayout.childControlHeight = true;
            infoLayout.childForceExpandWidth = true;
            infoLayout.childForceExpandHeight = false;

            var caption = UiFactory.CreateFigmaLabel(
                info.transform, "Caption", string.Empty, 13f, FontWeight.SemiBold, SelfCaption, TextAlignmentOptions.MidlineLeft);
            caption.name = "myPlaceCaption";
            caption.enableWordWrapping = false;
            caption.overflowMode = TextOverflowModes.Ellipsis;
            var captionLe = caption.gameObject.AddComponent<LayoutElement>();
            captionLe.preferredHeight = UiFactory.FigmaPx(18f);
            captionLe.flexibleWidth = 1f;

            var nick = UiFactory.CreateFigmaLabel(
                info.transform, "myNicknameText", string.Empty, 17f, LobbyChrome.ExtraBold, Nickname, TextAlignmentOptions.MidlineLeft);
            nick.enableWordWrapping = false;
            nick.overflowMode = TextOverflowModes.Ellipsis;
            var nickLe = nick.gameObject.AddComponent<LayoutElement>();
            nickLe.preferredHeight = UiFactory.FigmaPx(24f);
            nickLe.flexibleWidth = 1f;

            var score = UiFactory.CreateFigmaLabel(
                face.transform, "myValueText", "—", 24f, LobbyChrome.ExtraBold, LobbyChrome.Accent, TextAlignmentOptions.MidlineRight);
            score.enableWordWrapping = false;
            score.overflowMode = TextOverflowModes.Overflow;
            var scoreLe = score.gameObject.AddComponent<LayoutElement>();
            scoreLe.preferredWidth = UiFactory.FigmaPx(72f);
            scoreLe.minWidth = UiFactory.FigmaPx(56f);
            scoreLe.preferredHeight = UiFactory.FigmaPx(32f);
            scoreLe.flexibleWidth = 0f;
            scoreLe.flexibleHeight = 0f;

            return card;
        }

        public static void PaintEntryRow(GameObject row, int rank, bool isTopScore)
        {
            if (row == null)
                return;

            var bg = row.GetComponent<Image>();
            if (bg != null)
            {
                if (rank == 1)
                    bg.color = RowTintGold;
                else if (rank == 2)
                    bg.color = RowTintSilver;
                else if (rank == 3)
                    bg.color = RowTintBronze;
                else
                    bg.color = Color.clear;
            }

            var rankLabel = FindLabel(row.transform, "rankText");
            if (rankLabel != null)
            {
                rankLabel.fontWeight = rank <= 3 ? LobbyChrome.ExtraBold : FontWeight.Bold;
                rankLabel.fontSize = UiFactory.FigmaPx(rank <= 3 ? 18f : 16f);
                rankLabel.color = RankColor(rank);
            }

            var valueLabel = FindLabel(row.transform, "valueText");
            if (valueLabel != null)
            {
                valueLabel.fontWeight = isTopScore ? LobbyChrome.ExtraBold : FontWeight.Bold;
                valueLabel.color = isTopScore ? LobbyChrome.Accent : ScoreMuted;
            }
        }

        public static Color RankColor(int rank)
        {
            switch (rank)
            {
                case 1: return RankGold;
                case 2: return RankSilver;
                case 3: return RankBronze;
                default: return RankMuted;
            }
        }

        /// <summary>Figma organic card: large TL+BR, small TR+BL.</summary>
        private static void ApplySelfCardCorners(
            GameObject go,
            float largeRadiusFigma,
            float smallRadiusFigma,
            int atlasW,
            int atlasH)
        {
            var img = go.GetComponent<Image>() ?? go.AddComponent<Image>();
            img.sprite = UiFactory.SolidSprite;
            img.type = Image.Type.Sliced;
            // Radii are already in canvas units after FigmaPx. Atlas must be tall/wide enough
            // that maxR = min(w,h)/2 does not clamp the large corner down to the small one
            // (old 76px atlas forced both ~38 and looked uniform).
            var large = UiFactory.FigmaPx(largeRadiusFigma);
            var small = UiFactory.FigmaPx(smallRadiusFigma);
            var minAtlas = Mathf.CeilToInt(large * 2f + 16f);
            var w = Mathf.Max(minAtlas * 2, Mathf.Max(16, atlasW), 256);
            var h = Mathf.Max(minAtlas, Mathf.Max(16, atlasH), 160);
            UiFactory.EnsureRoundedImage(go).ConfigureCorners(
                large,
                small,
                large,
                small,
                w,
                h);
        }

        public static TextMeshProUGUI FindLabel(Transform root, string childName)
        {
            if (root == null)
                return null;
            var nested = root.GetComponentsInChildren<TextMeshProUGUI>(true);
            for (var i = 0; i < nested.Length; i++)
            {
                if (nested[i] != null && nested[i].name == childName)
                    return nested[i];
            }

            return null;
        }

        private static Color Hex(int rgb)
        {
            return LobbyChrome.Hex(rgb);
        }
    }
}
