using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Yahtzee.Core;
using Yahtzee.Localization;

namespace Yahtzee.UI
{
    public struct PlayerScoreSlot
    {
        public string Name;
        public int Score;
        public bool Visible;
        public bool Active;
        public bool Local;
        public bool Bot;
        /// <summary>Optional turn clock seconds; negative hides the timer.</summary>
        public int ClockSeconds;
    }

    /// <summary>
    /// Figma Header chips (Page 2 / 25:5):
    /// active — #E6EBFE pill, 1px blue ring, turn dot, optional clock, blue score badge;
    /// idle — #EFEDE8 pill, name + white score badge only.
    /// </summary>
    public sealed class PlayerScoreStrip : MonoBehaviour
    {
        public const int Capacity = 4;

        private static readonly Color ActiveChip = new Color(0.902f, 0.922f, 0.996f, 1f);   // #E6EBFE
        private static readonly Color IdleChip = new Color(0.937f, 0.929f, 0.910f, 1f);     // #EFEDE8
        private static readonly Color ActiveText = new Color(0.153f, 0.267f, 0.788f, 1f);   // #2744C9
        private static readonly Color IdleText = new Color(0.420f, 0.431f, 0.408f, 1f);     // #6B6E68
        private static readonly Color TurnAccent = new Color(0.208f, 0.341f, 0.949f, 1f);   // #3557F2
        private static readonly Color ActiveRing = new Color(0.208f, 0.341f, 0.949f, 0.25f);
        private static readonly Color TimerText = new Color(0.153f, 0.267f, 0.788f, 0.80f);
        private static readonly Color BadgeIdleFace = Color.white;
        private static readonly Color BadgeIdleText = new Color(0.290f, 0.306f, 0.282f, 1f); // #4A4E48

        private readonly Card[] _cards = new Card[Capacity];
        private bool _built;
        private int _visibleCount;

        public void Show(PlayerScoreSlot[] slots)
        {
            Ensure();
            PlaceLocalFirst(slots);
            _visibleCount = 0;
            for (var index = 0; index < Capacity; index++)
            {
                var slot = slots != null && index < slots.Length ? slots[index] : default;
                var card = _cards[index];
                if (card == null || card.Root == null)
                    continue;
                card.Root.SetActive(slot.Visible);
                if (!slot.Visible)
                    continue;

                _visibleCount++;
                // Figma: only the seat whose turn it is uses the active chrome (not merely Local).
                var isTurn = slot.Active;
                ApplyChipChrome(card, isTurn);

                var name = string.IsNullOrWhiteSpace(slot.Name) ? GameText.Get("ui.gameplay.player_default") : slot.Name;
                card.Name.enableAutoSizing = false;
                card.Name.fontSize = 13f;
                card.Name.fontStyle = FontStyles.Normal;
                card.Name.fontWeight = FontWeight.Regular;
                card.Name.color = isTurn ? ActiveText : IdleText;
                card.Name.text = name;
                card.Name.overflowMode = TextOverflowModes.Truncate;
                card.Name.textWrappingMode = TextWrappingModes.NoWrap;
                card.Name.alignment = TextAlignmentOptions.Left;

                if (card.Dot != null)
                {
                    card.Dot.sprite = UiFactory.CircleSprite;
                    card.Dot.type = Image.Type.Simple;
                    card.Dot.color = TurnAccent;
                    card.Dot.gameObject.SetActive(isTurn);
                }

                var showClock = isTurn && !slot.Bot && slot.ClockSeconds >= 0;
                if (card.ClockIcon != null)
                {
                    card.ClockIcon.gameObject.SetActive(showClock);
                    if (showClock)
                    {
                        card.ClockIcon.sprite = UiFactory.FigmaMenuIcon("timer") ?? UiFactory.FigmaMenuIcon("game_clock") ?? card.ClockIcon.sprite;
                        card.ClockIcon.color = Color.white;
                        card.ClockIcon.preserveAspect = true;
                    }
                }

                if (card.Timer != null)
                {
                    card.Timer.gameObject.SetActive(showClock);
                    if (showClock)
                    {
                        var minutes = slot.ClockSeconds / 60;
                        var seconds = slot.ClockSeconds % 60;
                        card.Timer.text = minutes.ToString() + ":" + seconds.ToString("00");
                        card.Timer.color = TimerText;
                        card.Timer.fontStyle = FontStyles.Normal;
                        card.Timer.fontWeight = FontWeight.Regular;
                        card.Timer.enableAutoSizing = false;
                        card.Timer.fontSize = 11f;
                        card.Timer.alignment = TextAlignmentOptions.Left;
                    }
                }

                if (card.Badge != null)
                {
                    card.Badge.sprite = UiFactory.PillSprite;
                    card.Badge.type = Image.Type.Sliced;
                    card.Badge.color = isTurn ? TurnAccent : BadgeIdleFace;
                    UiFactory.EnsureRoundedImage(card.Badge.gameObject).Configure(12f, 48, 24, fullPill: true);
                }

                card.Score.text = slot.Score.ToString();
                card.Score.color = isTurn ? Color.white : BadgeIdleText;
                card.Score.fontStyle = FontStyles.Normal;
                card.Score.fontWeight = FontWeight.Regular;
                card.Score.enableAutoSizing = false;
                card.Score.fontSize = 13f;

                if (card.Element != null)
                {
                    card.Element.minWidth = 0f;
                    card.Element.preferredWidth = -1f;
                    if (_visibleCount <= 2)
                        card.Element.flexibleWidth = index == 0 ? 1.5f : 1f;
                    else
                        card.Element.flexibleWidth = 1f;
                }
            }

            if (_visibleCount == 2)
            {
                var order = 0;
                for (var index = 0; index < Capacity; index++)
                {
                    if (!_cards[index].Root.activeSelf || _cards[index].Element == null)
                        continue;
                    _cards[index].Element.minWidth = 0f;
                    _cards[index].Element.preferredWidth = -1f;
                    _cards[index].Element.flexibleWidth = order == 0 ? 1.5f : 1f;
                    order++;
                }
            }
        }

        private static void ApplyChipChrome(Card card, bool isTurn)
        {
            if (card.Background != null)
            {
                card.Background.sprite = UiFactory.PillSprite;
                card.Background.type = Image.Type.Sliced;
                card.Background.color = isTurn ? ActiveChip : IdleChip;
                UiFactory.EnsureRoundedImage(card.Background.gameObject).Configure(18f, 160, 36, fullPill: true);
            }

            if (card.Ring == null && card.Background != null)
                card.Ring = card.Background.GetComponent<Outline>() ?? card.Background.gameObject.AddComponent<Outline>();

            if (card.Ring != null)
            {
                // Figma active: shadow-[0_0_0_1px_rgba(53,87,242,0.25)] — idle has no ring.
                card.Ring.effectColor = ActiveRing;
                card.Ring.effectDistance = new Vector2(1f, -1f);
                card.Ring.useGraphicAlpha = true;
                card.Ring.enabled = isTurn;
            }
        }

        private static void PlaceLocalFirst(PlayerScoreSlot[] slots)
        {
            if (slots == null)
                return;

            var local = -1;
            for (var index = 0; index < slots.Length; index++)
            {
                if (!slots[index].Visible || !slots[index].Local)
                    continue;

                local = index;
                break;
            }

            if (local <= 0)
                return;

            var mine = slots[local];
            for (var index = local; index > 0; index--)
                slots[index] = slots[index - 1];

            slots[0] = mine;
        }

        public void FitText()
        {
            // Fixed Nunito sizes match Figma chips — no auto-fit.
        }

        private void Ensure()
        {
            var needsBuild = !_built;
            if (!needsBuild)
            {
                for (var index = 0; index < Capacity; index++)
                {
                    if (_cards[index] == null
                        || _cards[index].Root == null
                        || _cards[index].Dot == null
                        || _cards[index].ClockIcon == null
                        || _cards[index].Badge == null
                        || _cards[index].Ring == null)
                    {
                        needsBuild = true;
                        break;
                    }
                }
            }

            if (!needsBuild)
                return;

            for (var index = transform.childCount - 1; index >= 0; index--)
            {
                var child = transform.GetChild(index);
                if (child != null && child.name.StartsWith("Seat", System.StringComparison.Ordinal))
                    DestroyImmediate(child.gameObject);
            }

            var tray = gameObject.GetComponent<Image>();
            if (tray == null)
                tray = gameObject.AddComponent<Image>();
            tray.sprite = UiFactory.SolidSprite;
            tray.type = Image.Type.Simple;
            tray.color = new Color(1f, 1f, 1f, 0f);
            tray.raycastTarget = false;

            var layout = gameObject.GetComponent<HorizontalLayoutGroup>();
            if (layout == null)
                layout = gameObject.AddComponent<HorizontalLayoutGroup>();

            layout.spacing = 8f;
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            for (var index = 0; index < Capacity; index++)
                _cards[index] = CreateCard(index);

            _built = true;
        }

        private Card CreateCard(int index)
        {
            var root = new GameObject(
                "Seat" + (index + 1),
                typeof(RectTransform),
                typeof(Image),
                typeof(HorizontalLayoutGroup),
                typeof(LayoutElement),
                typeof(Outline));
            root.layer = gameObject.layer;
            root.transform.SetParent(transform, false);

            var background = root.GetComponent<Image>();
            background.sprite = UiFactory.PillSprite;
            background.type = Image.Type.Sliced;
            background.color = IdleChip;
            background.raycastTarget = false;
            UiFactory.EnsureRoundedImage(root).Configure(18f, 160, 36, fullPill: true);

            var ring = root.GetComponent<Outline>();
            ring.effectColor = ActiveRing;
            ring.effectDistance = new Vector2(1f, -1f);
            ring.enabled = false;

            var row = root.GetComponent<HorizontalLayoutGroup>();
            // Figma: pl-12 pr-6, items centered in 36px pill, gap 8.
            row.padding = new RectOffset(12, 6, 0, 0);
            row.spacing = 8f;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;

            var element = root.GetComponent<LayoutElement>();
            // Width follows the header strip; only height stays fixed to the Figma chip.
            element.minWidth = 0f;
            element.preferredWidth = -1f;
            element.flexibleWidth = 1f;
            element.minHeight = 36f;
            element.preferredHeight = 36f;
            element.flexibleHeight = 0f;

            var dotGo = new GameObject("Dot", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            dotGo.layer = gameObject.layer;
            dotGo.transform.SetParent(root.transform, false);
            var dot = dotGo.GetComponent<Image>();
            dot.sprite = UiFactory.CircleSprite;
            dot.type = Image.Type.Simple;
            dot.color = TurnAccent;
            dot.raycastTarget = false;
            var dotLe = dotGo.GetComponent<LayoutElement>();
            dotLe.minWidth = 8f;
            dotLe.preferredWidth = 8f;
            dotLe.minHeight = 8f;
            dotLe.preferredHeight = 8f;
            dotLe.flexibleWidth = 0f;
            dotLe.flexibleHeight = 0f;
            dotGo.SetActive(false);

            var name = UiFactory.CreateFigmaLabel(
                root.transform,
                "Name",
                GameText.Get("ui.gameplay.player_default"),
                13f,
                FontWeight.Regular,
                IdleText,
                TextAlignmentOptions.Left);
            var nameLe = name.gameObject.AddComponent<LayoutElement>();
            nameLe.flexibleWidth = 1f;
            nameLe.minWidth = 0f;
            nameLe.preferredWidth = -1f;
            name.overflowMode = TextOverflowModes.Truncate;
            name.textWrappingMode = TextWrappingModes.NoWrap;

            var clockGo = new GameObject("Clock", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            clockGo.layer = gameObject.layer;
            clockGo.transform.SetParent(root.transform, false);
            var clockIcon = clockGo.GetComponent<Image>();
            clockIcon.sprite = UiFactory.FigmaMenuIcon("timer") ?? UiFactory.FigmaMenuIcon("game_clock");
            clockIcon.preserveAspect = true;
            clockIcon.raycastTarget = false;
            clockIcon.color = Color.white;
            var clockLe = clockGo.GetComponent<LayoutElement>();
            clockLe.minWidth = 11f;
            clockLe.preferredWidth = 11f;
            clockLe.minHeight = 11f;
            clockLe.preferredHeight = 11f;
            clockLe.flexibleWidth = 0f;
            clockGo.SetActive(false);

            var timer = UiFactory.CreateFigmaLabel(
                root.transform,
                "Timer",
                "0:30",
                11f,
                FontWeight.Regular,
                TimerText,
                TextAlignmentOptions.Left);
            var timerLe = timer.gameObject.AddComponent<LayoutElement>();
            timerLe.flexibleWidth = 0f;
            timerLe.minWidth = 28f;
            timerLe.preferredWidth = 30f;
            timer.gameObject.SetActive(false);

            var badgeGo = new GameObject("Badge", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            badgeGo.layer = gameObject.layer;
            badgeGo.transform.SetParent(root.transform, false);
            var badge = badgeGo.GetComponent<Image>();
            badge.sprite = UiFactory.PillSprite;
            badge.type = Image.Type.Sliced;
            badge.color = BadgeIdleFace;
            badge.raycastTarget = false;
            UiFactory.EnsureRoundedImage(badgeGo).Configure(12f, 48, 24, fullPill: true);
            var badgeLe = badgeGo.GetComponent<LayoutElement>();
            badgeLe.minWidth = 28f;
            badgeLe.preferredWidth = 32f;
            badgeLe.minHeight = 24f;
            badgeLe.preferredHeight = 24f;
            badgeLe.flexibleWidth = 0f;

            var score = UiFactory.CreateFigmaLabel(
                badgeGo.transform,
                "Score",
                "0",
                13f,
                FontWeight.Regular,
                BadgeIdleText,
                TextAlignmentOptions.Center);
            var scoreRect = score.rectTransform;
            scoreRect.anchorMin = Vector2.zero;
            scoreRect.anchorMax = Vector2.one;
            scoreRect.offsetMin = Vector2.zero;
            scoreRect.offsetMax = Vector2.zero;

            return new Card
            {
                Root = root,
                Background = background,
                Ring = ring,
                Dot = dot,
                Name = name,
                ClockIcon = clockIcon,
                Timer = timer,
                Badge = badge,
                Score = score,
                Element = element
            };
        }

        private sealed class Card
        {
            public GameObject Root;
            public Image Background;
            public Outline Ring;
            public Image Dot;
            public TextMeshProUGUI Name;
            public Image ClockIcon;
            public TextMeshProUGUI Timer;
            public Image Badge;
            public TextMeshProUGUI Score;
            public LayoutElement Element;
        }
    }
}
