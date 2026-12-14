using UnityEngine;
using UnityEngine.UI;

namespace Yahtzee.UI
{
    /// <summary>
    /// Shared Settings volume slider (Figma 118:632 / 118:646).
    /// One chrome for sound and music: 12 px track, 24 px ring handle that stays inside the track.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class SettingsVolumeSlider : MonoBehaviour
    {
        public const float TrackHeight = 12f;
        public const float HandleSize = 24f;
        public const float HandleBorder = 4f;
        public const float HostHeight = 24f;

        private void OnEnable()
        {
            ApplyChrome();
        }

        public void ApplyChrome()
        {
            var host = transform as RectTransform;
            if (host == null)
                return;

            var hostH = SettingsChrome.Px(HostHeight);
            var le = GetComponent<LayoutElement>() ?? gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = hostH;
            le.minHeight = hostH;
            le.flexibleWidth = 1f;

            var track = transform.Find("Track") as RectTransform;
            if (track != null)
            {
                track.anchorMin = new Vector2(0f, 0.5f);
                track.anchorMax = new Vector2(1f, 0.5f);
                track.pivot = new Vector2(0.5f, 0.5f);
                track.anchoredPosition = Vector2.zero;
                track.sizeDelta = new Vector2(0f, SettingsChrome.Px(TrackHeight));
                var trackImg = track.GetComponent<Image>();
                if (trackImg != null)
                {
                    trackImg.sprite = UiFactory.SolidSprite;
                    trackImg.color = SettingsChrome.Track;
                    trackImg.raycastTarget = true;
                }

                StyleStretchPill(trackImg, 200);
            }

            var fillArea = transform.Find("Fill Area") as RectTransform;
            if (fillArea != null)
            {
                fillArea.anchorMin = new Vector2(0f, 0.5f);
                fillArea.anchorMax = new Vector2(1f, 0.5f);
                fillArea.pivot = new Vector2(0.5f, 0.5f);
                fillArea.anchoredPosition = Vector2.zero;
                fillArea.sizeDelta = new Vector2(0f, SettingsChrome.Px(TrackHeight));
                var fill = fillArea.Find("Fill") as RectTransform;
                if (fill != null)
                {
                    var fillImg = fill.GetComponent<Image>();
                    if (fillImg != null)
                    {
                        fillImg.sprite = UiFactory.SolidSprite;
                        fillImg.color = SettingsChrome.Accent;
                        fillImg.raycastTarget = false;
                    }

                    StyleStretchPill(fillImg, 180);
                }
            }

            var handleArea = transform.Find("Handle Slide Area") as RectTransform;
            var handle = handleArea != null ? handleArea.Find("Handle") as RectTransform : null;
            if (handleArea != null)
            {
                var inset = SettingsChrome.Px(HandleSize) * 0.5f;
                handleArea.anchorMin = Vector2.zero;
                handleArea.anchorMax = Vector2.one;
                handleArea.pivot = new Vector2(0.5f, 0.5f);
                handleArea.offsetMin = new Vector2(inset, 0f);
                handleArea.offsetMax = new Vector2(-inset, 0f);
            }

            if (handle != null)
            {
                handle.anchorMin = new Vector2(0f, 0.5f);
                handle.anchorMax = new Vector2(0f, 0.5f);
                handle.pivot = new Vector2(0.5f, 0.5f);
                // Unity Slider stretches the handle on Y. sizeDelta.y must stay 0 so the
                // ring keeps the Figma 24 px height instead of doubling.
                handle.sizeDelta = new Vector2(SettingsChrome.Px(HandleSize), 0f);
                var handleImg = handle.GetComponent<Image>();
                if (handleImg != null)
                {
                    handleImg.sprite = UiFactory.SolidSprite;
                    handleImg.color = SettingsChrome.Accent;
                    handleImg.raycastTarget = true;
                }

                UiFactory.EnsureRoundedImage(handle.gameObject).Configure(SettingsChrome.Px(HandleSize * 0.5f), 32, 32, true);

                var inner = handle.Find("Inner") as RectTransform;
                if (inner != null)
                {
                    inner.anchorMin = Vector2.zero;
                    inner.anchorMax = Vector2.one;
                    var border = SettingsChrome.Px(HandleBorder);
                    inner.offsetMin = new Vector2(border, border);
                    inner.offsetMax = new Vector2(-border, -border);
                    var innerImg = inner.GetComponent<Image>();
                    if (innerImg != null)
                    {
                        innerImg.sprite = UiFactory.SolidSprite;
                        innerImg.color = SettingsChrome.White;
                        innerImg.raycastTarget = false;
                    }

                    UiFactory.EnsureRoundedImage(inner.gameObject).Configure(
                        SettingsChrome.Px(HandleSize * 0.5f - HandleBorder), 24, 24, true);
                }
            }

            StretchHost(host);

            var slider = GetComponent<Slider>();
            if (slider != null)
            {
                slider.direction = Slider.Direction.LeftToRight;
                slider.minValue = 0f;
                slider.maxValue = 1f;
                slider.wholeNumbers = false;
                if (fillArea != null)
                    slider.fillRect = fillArea.Find("Fill") as RectTransform;
                if (handle != null)
                {
                    slider.handleRect = handle;
                    slider.targetGraphic = handle.GetComponent<Image>();
                }

                if (slider.fillRect != null)
                    DriveFill(slider);
            }
        }

        private static void DriveFill(Slider slider)
        {
            var fill = slider.fillRect;
            if (fill == null)
                return;
            var value = Mathf.Clamp01(slider.normalizedValue);
            fill.anchorMin = new Vector2(0f, 0f);
            fill.anchorMax = new Vector2(value, 1f);
            fill.pivot = new Vector2(0.5f, 0.5f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
        }

        private static void StretchHost(RectTransform host)
        {
            host.anchorMin = new Vector2(0f, 1f);
            host.anchorMax = new Vector2(1f, 1f);
            host.pivot = new Vector2(0.5f, 1f);
            host.sizeDelta = new Vector2(0f, SettingsChrome.Px(HostHeight));
        }

        private static void StyleStretchPill(Image image, int atlasWidth)
        {
            if (image == null)
                return;
            var radius = SettingsChrome.Px(TrackHeight * 0.5f);
            var atlasHeight = Mathf.Max(16, Mathf.CeilToInt(radius * 2f));
            UiFactory.EnsureRoundedImage(image.gameObject).Configure(radius, atlasWidth, atlasHeight, false);
            image.type = Image.Type.Sliced;
            image.preserveAspect = false;
            image.pixelsPerUnitMultiplier = 100f / 8f;
        }
    }
}
