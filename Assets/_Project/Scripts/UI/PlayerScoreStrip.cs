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
    /// 3+ seats: horizontal scroll, full nicknames, auto-scroll to the active seat.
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
        private ScrollRect _scroll;
        private RectTransform _viewport;
        private RectTransform _content;
        private HorizontalLayoutGroup _contentLayout;

        /// <param name="placeLocalFirst">
        /// When true (online / LAN), move the local seat chip to the left.
        /// Pass &amp; Play should pass false so seat order stays stable across turns.
        /// </param>
        public void Show(PlayerScoreSlot[] slots, bool placeLocalFirst = true)
        {
            Ensure();
            if (placeLocalFirst)
                PlaceLocalFirst(slots);

            _visibleCount = 0;
            var activeIndex = -1;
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
                if (slot.Active)
                    activeIndex = index;

                var isTurn = slot.Active;
                ApplyChipChrome(card, isTurn);

                var name = string.IsNullOrWhiteSpace(slot.Name) ? GameText.Get("ui.gameplay.player_default") : slot.Name;
                card.Name.enableAutoSizing = false;
                card.Name.fontSize = 13f;
                card.Name.fontStyle = FontStyles.Normal;
                card.Name.fontWeight = FontWeight.Regular;
                card.Name.color = isTurn ? ActiveText : IdleText;
                card.Name.text = name;
                card.Name.overflowMode = TextOverflowModes.Overflow;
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

                card.Score.text = slot.Score.ToString();
                card.Score.color = isTurn ? Color.white : BadgeIdleText;
                card.Score.fontStyle = FontStyles.Normal;
                card.Score.fontWeight = FontWeight.Regular;
                card.Score.enableAutoSizing = false;
                card.Score.fontSize = 13f;
                card.Score.alignment = TextAlignmentOptions.Center;
                StyleScoreBadge(card, isTurn);
            }

            var scrollMode = _visibleCount > 2;
            var visibleOrder = 0;
            for (var index = 0; index < Capacity; index++)
            {
                var card = _cards[index];
                if (card == null || card.Root == null || !card.Root.activeSelf)
                    continue;
                ApplySeatWidth(card, visibleOrder, scrollMode);
                visibleOrder++;
            }

            ConfigureScroll(scrollMode);
            Canvas.ForceUpdateCanvases();
            if (_content != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(_content);

            if (scrollMode && activeIndex >= 0)
                ScrollToSeat(activeIndex);
            else if (_content != null)
                _content.anchoredPosition = Vector2.zero;
        }

        private void ApplySeatWidth(Card card, int visibleOrder, bool scrollMode)
        {
            if (card?.Element == null || card.Name == null)
                return;

            if (scrollMode)
            {
                card.Name.ForceMeshUpdate();
                var nameW = Mathf.Max(24f, card.Name.preferredWidth);
                // padding 12+6 + optional dot 8+gap + name + optional clock + badge 32 + gaps
                var extras = 12f + 6f + 8f + 32f;
                if (card.Dot != null && card.Dot.gameObject.activeSelf)
                    extras += 8f + 8f;
                if (card.ClockIcon != null && card.ClockIcon.gameObject.activeSelf)
                    extras += 11f + 8f;
                if (card.Timer != null && card.Timer.gameObject.activeSelf)
                    extras += 30f + 8f;

                var width = Mathf.Clamp(nameW + extras, 96f, 280f);
                card.Element.minWidth = width;
                card.Element.preferredWidth = width;
                card.Element.flexibleWidth = 0f;
                if (card.NameLe != null)
                {
                    card.NameLe.minWidth = nameW;
                    card.NameLe.preferredWidth = nameW;
                    card.NameLe.flexibleWidth = 0f;
                }
            }
            else
            {
                card.Element.minWidth = 0f;
                card.Element.preferredWidth = -1f;
                // Figma Header 25:5 is two equal columns, gap 8. A wider first seat
                // made the active chip a long slab and the idle one a stub.
                card.Element.flexibleWidth = 1f;
                if (card.NameLe != null)
                {
                    card.NameLe.minWidth = 0f;
                    card.NameLe.preferredWidth = -1f;
                    card.NameLe.flexibleWidth = 1f;
                }
            }
        }

        private void ConfigureScroll(bool scrollMode)
        {
            if (_scroll == null || _contentLayout == null)
                return;

            _scroll.enabled = scrollMode;
            _scroll.horizontal = scrollMode;
            _scroll.vertical = false;
            _scroll.movementType = scrollMode
                ? ScrollRect.MovementType.Elastic
                : ScrollRect.MovementType.Clamped;
            _contentLayout.childForceExpandWidth = !scrollMode;
            _contentLayout.childControlWidth = true;

            if (_content != null)
            {
                var fitter = _content.GetComponent<ContentSizeFitter>()
                             ?? _content.gameObject.AddComponent<ContentSizeFitter>();
                fitter.horizontalFit = scrollMode
                    ? ContentSizeFitter.FitMode.PreferredSize
                    : ContentSizeFitter.FitMode.Unconstrained;
                fitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

                if (!scrollMode)
                {
                    _content.anchorMin = Vector2.zero;
                    _content.anchorMax = Vector2.one;
                    _content.offsetMin = Vector2.zero;
                    _content.offsetMax = Vector2.zero;
                    _content.anchoredPosition = Vector2.zero;
                    _content.sizeDelta = Vector2.zero;
                }
                else
                {
                    _content.anchorMin = new Vector2(0f, 0f);
                    _content.anchorMax = new Vector2(0f, 1f);
                    _content.pivot = new Vector2(0f, 0.5f);
                    _content.offsetMin = new Vector2(0f, 0f);
                    _content.offsetMax = new Vector2(0f, 0f);
                    _content.sizeDelta = new Vector2(_content.sizeDelta.x, 0f);
                }
            }
        }

        private void ScrollToSeat(int seatIndex)
        {
            if (_scroll == null || _content == null || _viewport == null)
                return;
            if (seatIndex < 0 || seatIndex >= Capacity)
                return;

            var card = _cards[seatIndex];
            if (card?.Root == null || !card.Root.activeSelf)
                return;

            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(_content);

            var seat = card.Root.GetComponent<RectTransform>();
            var viewW = _viewport.rect.width;
            var contentW = _content.rect.width;
            if (contentW <= viewW + 0.5f)
            {
                _content.anchoredPosition = Vector2.zero;
                return;
            }

            // Seat center relative to content left.
            var seatCenter = seat.anchoredPosition.x + seat.rect.width * 0.5f;
            var target = seatCenter - viewW * 0.5f;
            var max = contentW - viewW;
            target = Mathf.Clamp(target, 0f, Mathf.Max(0f, max));
            _content.anchoredPosition = new Vector2(-target, 0f);
        }

        private static void ApplyChipChrome(Card card, bool isTurn)
        {
            // Figma 25:7 is a 1px pill ring (shadow 0 0 0 1px #3557F240), not a
            // rectangular Outline. The root shows that ring; the face is the fill.
            if (card.Background != null)
            {
                StyleChipPlate(card.Background, 36f);
                card.Background.color = isTurn ? ActiveRing : IdleChip;
            }

            if (card.Face != null)
            {
                var inset = isTurn ? 1f : 0f;
                var faceRect = card.Face.rectTransform;
                faceRect.offsetMin = new Vector2(inset, inset);
                faceRect.offsetMax = new Vector2(-inset, -inset);
                StyleChipPlate(card.Face, 36f - inset * 2f);
                card.Face.color = isTurn ? ActiveChip : IdleChip;
            }

            if (card.Ring != null)
                card.Ring.enabled = false;
        }

        private static void StyleScoreBadge(Card card, bool isTurn)
        {
            if (card?.Badge == null)
                return;

            card.Badge.color = isTurn ? TurnAccent : BadgeIdleFace;
            var plate = UiFactory.EnsureRoundedImage(card.Badge.gameObject);
            // 9-slice keeps a true semicircle on each end. Stretching a pill sprite
            // flattens those caps into a cut oval.
            plate.Configure(12f, 48, 24, fullPill: false);
            plate.SetStretchToRect(false);

            var element = card.Badge.GetComponent<LayoutElement>();
            if (element == null)
                return;

            var textWidth = 10f;
            if (card.Score != null)
            {
                card.Score.ForceMeshUpdate();
                textWidth = Mathf.Max(10f, card.Score.preferredWidth);
            }

            var width = Mathf.Max(26f, textWidth + 16f);
            element.minWidth = width;
            element.preferredWidth = width;
            element.minHeight = 24f;
            element.preferredHeight = 24f;
            element.flexibleWidth = 0f;
            element.flexibleHeight = 0f;
        }

        private static void StyleChipPlate(Image image, float height)
        {
            var radius = Mathf.Max(1f, height * 0.5f);
            var plate = UiFactory.EnsureRoundedImage(image.gameObject);
            plate.Configure(radius, Mathf.CeilToInt(height * 2f), Mathf.CeilToInt(height), fullPill: false);
            plate.SetStretchToRect(false);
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
            var needsBuild = !_built || _content == null || _scroll == null;
            if (!needsBuild
                && _cards[0] != null
                && _cards[0].Root != null
                && _content != null
                && _cards[0].Root.transform.parent != _content)
            {
                needsBuild = true;
            }

            if (!needsBuild)
            {
                for (var index = 0; index < Capacity; index++)
                {
                    if (_cards[index] == null
                        || _cards[index].Root == null
                        || _cards[index].Dot == null
                        || _cards[index].ClockIcon == null
                        || _cards[index].Badge == null
                        || _cards[index].Face == null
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
                if (child != null)
                    DestroyImmediate(child.gameObject);
            }

            var tray = gameObject.GetComponent<Image>();
            if (tray == null)
                tray = gameObject.AddComponent<Image>();
            tray.sprite = UiFactory.SolidSprite;
            tray.type = Image.Type.Simple;
            tray.color = new Color(1f, 1f, 1f, 0f);
            tray.raycastTarget = false;

            // Strip root keeps a transparent Image for raycasts into the scroll area.
            var oldLayout = gameObject.GetComponent<HorizontalLayoutGroup>();
            if (oldLayout != null)
                DestroyImmediate(oldLayout);

            var scrollGo = new GameObject("BadgeScroll", typeof(RectTransform), typeof(ScrollRect));
            scrollGo.layer = gameObject.layer;
            scrollGo.transform.SetParent(transform, false);
            _scroll = scrollGo.GetComponent<ScrollRect>();
            var scrollRt = scrollGo.GetComponent<RectTransform>();
            Stretch(scrollRt);

            var viewportGo = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            viewportGo.layer = gameObject.layer;
            viewportGo.transform.SetParent(scrollGo.transform, false);
            _viewport = viewportGo.GetComponent<RectTransform>();
            Stretch(_viewport);
            var vpImage = viewportGo.GetComponent<Image>();
            vpImage.sprite = UiFactory.SolidSprite;
            vpImage.color = new Color(1f, 1f, 1f, 0.01f);
            vpImage.raycastTarget = true;

            var contentGo = new GameObject(
                "Content",
                typeof(RectTransform),
                typeof(HorizontalLayoutGroup),
                typeof(ContentSizeFitter));
            contentGo.layer = gameObject.layer;
            contentGo.transform.SetParent(viewportGo.transform, false);
            _content = contentGo.GetComponent<RectTransform>();
            _content.anchorMin = Vector2.zero;
            _content.anchorMax = Vector2.one;
            _content.offsetMin = Vector2.zero;
            _content.offsetMax = Vector2.zero;
            _contentLayout = contentGo.GetComponent<HorizontalLayoutGroup>();
            _contentLayout.spacing = 8f;
            _contentLayout.padding = new RectOffset(0, 0, 0, 0);
            _contentLayout.childAlignment = TextAnchor.MiddleLeft;
            _contentLayout.childControlWidth = true;
            _contentLayout.childControlHeight = true;
            _contentLayout.childForceExpandWidth = true;
            _contentLayout.childForceExpandHeight = false;

            _scroll.content = _content;
            _scroll.viewport = _viewport;
            _scroll.horizontal = false;
            _scroll.vertical = false;
            _scroll.scrollSensitivity = 24f;
            _scroll.inertia = true;
            _scroll.decelerationRate = 0.135f;
            _scroll.movementType = ScrollRect.MovementType.Clamped;

            for (var index = 0; index < Capacity; index++)
                _cards[index] = CreateCard(index, _content);

            _built = true;
        }

        private Card CreateCard(int index, Transform parent)
        {
            var root = new GameObject(
                "Seat" + (index + 1),
                typeof(RectTransform),
                typeof(Image),
                typeof(HorizontalLayoutGroup),
                typeof(LayoutElement),
                typeof(Outline));
            root.layer = gameObject.layer;
            root.transform.SetParent(parent, false);

            var background = root.GetComponent<Image>();
            background.color = IdleChip;
            background.raycastTarget = false;
            UiFactory.EnsureRoundedImage(root).Configure(18f, 72, 36, fullPill: false);

            var ring = root.GetComponent<Outline>();
            ring.enabled = false;

            var faceGo = new GameObject("Face", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            faceGo.layer = gameObject.layer;
            faceGo.transform.SetParent(root.transform, false);
            var face = faceGo.GetComponent<Image>();
            face.raycastTarget = false;
            face.color = IdleChip;
            StyleChipPlate(face, 36f);
            var faceLe = faceGo.GetComponent<LayoutElement>();
            faceLe.ignoreLayout = true;
            var faceRect = face.rectTransform;
            faceRect.anchorMin = Vector2.zero;
            faceRect.anchorMax = Vector2.one;
            faceRect.offsetMin = Vector2.zero;
            faceRect.offsetMax = Vector2.zero;
            faceRect.pivot = new Vector2(0.5f, 0.5f);

            var row = root.GetComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(12, 6, 0, 0);
            row.spacing = 8f;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;

            var element = root.GetComponent<LayoutElement>();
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
            name.overflowMode = TextOverflowModes.Overflow;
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
            badge.color = BadgeIdleFace;
            badge.raycastTarget = false;
            UiFactory.EnsureRoundedImage(badgeGo).Configure(12f, 48, 24, fullPill: false);
            var badgeLe = badgeGo.GetComponent<LayoutElement>();
            // Figma 128:274 — 24px pill inside the 36px chip, not stretched to the chip.
            badgeLe.minWidth = 26f;
            badgeLe.preferredWidth = 26f;
            badgeLe.minHeight = 24f;
            badgeLe.preferredHeight = 24f;
            badgeLe.flexibleWidth = 0f;
            badgeLe.flexibleHeight = 0f;

            var score = UiFactory.CreateFigmaLabel(
                badgeGo.transform,
                "Score",
                "0",
                13f,
                FontWeight.Regular,
                BadgeIdleText,
                TextAlignmentOptions.Center);
            score.fontSize = 13f;
            score.alignment = TextAlignmentOptions.Center;
            var scoreRect = score.rectTransform;
            scoreRect.anchorMin = Vector2.zero;
            scoreRect.anchorMax = Vector2.one;
            // px 8, pt 1.25, pb 2.75 — digits sit inside the pill, not on its caps.
            scoreRect.offsetMin = new Vector2(8f, 2.75f);
            scoreRect.offsetMax = new Vector2(-8f, -1.25f);

            return new Card
            {
                Root = root,
                Background = background,
                Face = face,
                Ring = ring,
                Dot = dot,
                Name = name,
                NameLe = nameLe,
                ClockIcon = clockIcon,
                Timer = timer,
                Badge = badge,
                Score = score,
                Element = element
            };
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

        private sealed class Card
        {
            public GameObject Root;
            public Image Background;
            public Image Face;
            public Outline Ring;
            public Image Dot;
            public TextMeshProUGUI Name;
            public LayoutElement NameLe;
            public Image ClockIcon;
            public TextMeshProUGUI Timer;
            public Image Badge;
            public TextMeshProUGUI Score;
            public LayoutElement Element;
        }
    }
}
