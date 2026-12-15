using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Yahtzee.Core;
using Yahtzee.Localization;

namespace Yahtzee.UI
{
    /// <summary>
    /// Boot screen shown while screens are created and prewarmed.
    /// Uses the main-menu dice, title and Classic Clean colors.
    /// </summary>
    public sealed class LoadingScreen : UIScreen
    {
        private const float FrameW = 442f;
        private const float FrameH = 889f;

        public override ScreenType Type => ScreenType.Loading;

        private RectTransform _fill;
        private RectTransform _track;
        private float _barRadius = -1f;
        private Image[] _dots;
        private TextMeshProUGUI _caption;
        private float _progress;
        private float _shownProgress;
        private bool _built;

        public override void Show()
        {
            base.Show();
            transform.SetAsLastSibling();
            Build();
            RefreshCaption();
            MarkBuiltLocale();
        }

        public void SetProgress(float value)
        {
            _progress = Mathf.Clamp01(value);
        }

        public void RefreshCaption()
        {
            if (_caption == null)
                return;

            _caption.text = GameText.Get("ui.menu.loading");
            _caption.isRightToLeftText = GameLocale.IsRightToLeft;
        }

        private void Update()
        {
            if (!_built)
                return;

            _shownProgress = Mathf.MoveTowards(_shownProgress, _progress, Time.unscaledDeltaTime * 1.6f);
            ApplyBarRounding();
            if (_fill != null)
            {
                var width = Mathf.Max(0.06f, _shownProgress);
                if (Mathf.Abs(_fill.anchorMax.x - width) > 0.001f)
                    _fill.anchorMax = new Vector2(width, 1f);
            }

            if (_dots == null)
                return;

            var time = Time.unscaledTime;
            for (var i = 0; i < _dots.Length; i++)
            {
                var dot = _dots[i];
                if (dot == null)
                    continue;

                var wave = 0.35f + 0.65f * (0.5f + 0.5f * Mathf.Sin(time * 4.4f - i * 0.85f));
                var color = UIThemeConfig.ButtonAccent;
                color.a = wave;
                dot.color = color;
            }
        }

        private void Build()
        {
            if (_built)
                return;

            _built = true;
            UiFactory.PrepareScreen((RectTransform)transform, true);
            UiFactory.ApplyMenuBackdrop((RectTransform)transform, null);

            var cluster = new GameObject("HeroDice", typeof(RectTransform)).GetComponent<RectTransform>();
            cluster.gameObject.layer = gameObject.layer;
            cluster.SetParent(transform, false);
            Place(cluster, 116f, 292f, 326f, 422f);
            PlaceDie(cluster, "HeroDieThree", "die_three", 2f, 8f, 100f);
            PlaceDie(cluster, "HeroDieFive", "die_five", 92f, 0f, 112f);

            var title = UiFactory.CreateFigmaLabel(
                transform,
                "Title",
                YahtzeeConfig.Current.GameName,
                57f,
                FontWeight.Heavy,
                UIThemeConfig.TextPrimary,
                TextAlignmentOptions.Center,
                -3f);
            title.enableAutoSizing = false;
            title.fontSize = UiFactory.FigmaPx(57f);
            title.raycastTarget = false;
            Place(title.rectTransform, 70f, 438f, 372f, 502f);

            _caption = UiFactory.CreateFigmaLabel(
                transform,
                "LoadingCaption",
                GameText.Get("ui.menu.loading"),
                15f,
                FontWeight.Medium,
                UIThemeConfig.TextMuted,
                TextAlignmentOptions.Center);
            _caption.enableAutoSizing = false;
            _caption.fontSize = UiFactory.FigmaPx(15f);
            _caption.raycastTarget = false;
            Place(_caption.rectTransform, 48f, 528f, 394f, 556f);

            _track = CreateBar("LoadingTrack", UIThemeConfig.BorderSubtle);
            Place(_track, 137f, 572f, 305f, 580f);

            _fill = CreateBar("LoadingFill", UIThemeConfig.ButtonAccent);
            _fill.SetParent(_track, false);
            _fill.anchorMin = Vector2.zero;
            _fill.anchorMax = new Vector2(0.06f, 1f);
            _fill.offsetMin = Vector2.zero;
            _fill.offsetMax = Vector2.zero;
            _fill.pivot = new Vector2(0f, 0.5f);
            ApplyBarRounding();

            _dots = new Image[3];
            for (var i = 0; i < _dots.Length; i++)
            {
                var dot = new GameObject("LoadDot" + i, typeof(RectTransform), typeof(Image));
                dot.layer = gameObject.layer;
                dot.transform.SetParent(transform, false);
                var image = dot.GetComponent<Image>();
                image.sprite = UiFactory.CircleSprite;
                image.color = UIThemeConfig.ButtonAccent;
                image.raycastTarget = false;
                _dots[i] = image;
                var left = 193f + i * 22f;
                Place(image.rectTransform, left, 596f, left + 10f, 606f);
            }
        }

        private RectTransform CreateBar(string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = gameObject.layer;
            go.transform.SetParent(transform, false);
            var image = go.GetComponent<Image>();
            image.sprite = UiFactory.SolidSprite;
            image.type = Image.Type.Simple;
            image.color = color;
            image.raycastTarget = false;
            UiFactory.EnsureRoundedImage(go);
            return go.GetComponent<RectTransform>();
        }

        private void ApplyBarRounding()
        {
            if (_track == null || _fill == null)
                return;

            var height = _track.rect.height;
            if (height < 2f)
                return;

            // Even corner radius, a little rounder than a light bevel and still short of a full pill.
            var radius = height * 0.48f;
            if (Mathf.Abs(radius - _barRadius) >= 0.05f)
            {
                _barRadius = radius;
                var atlasH = Mathf.Max(16, Mathf.CeilToInt(height));
                var trackW = Mathf.Max(32, Mathf.CeilToInt(_track.rect.width));
                UiFactory.EnsureRoundedImage(_track.gameObject).Configure(radius, trackW, atlasH, false);
                UiFactory.EnsureRoundedImage(_fill.gameObject).Configure(radius, trackW, atlasH, false);
            }

            // UiRoundedImage's default multiplier draws the slice corner smaller than the radius.
            // Supersample 8 keeps the visible corner equal to the configured radius.
            ApplyBarSliceScale(_track);
            ApplyBarSliceScale(_fill);
        }

        private static void ApplyBarSliceScale(RectTransform bar)
        {
            var image = bar != null ? bar.GetComponent<Image>() : null;
            if (image == null)
                return;

            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 8f;
        }

        private void PlaceDie(RectTransform parent, string name, string iconKey, float left, float top, float size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = gameObject.layer;
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.sprite = UiFactory.FigmaMenuIcon(iconKey);
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.color = Color.white;
            image.enabled = image.sprite != null;

            var rect = image.rectTransform;
            rect.anchorMin = new Vector2(left / 210f, 1f - (top + size) / 130f);
            rect.anchorMax = new Vector2((left + size) / 210f, 1f - top / 130f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void Place(RectTransform rect, float left, float top, float right, float bottom)
        {
            UiFactory.PlaceExact(rect, left / FrameW, 1f - bottom / FrameH, right / FrameW, 1f - top / FrameH);
        }
    }
}
