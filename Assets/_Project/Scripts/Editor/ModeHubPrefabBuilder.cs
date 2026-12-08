#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Yahtzee.UI;

namespace Yahtzee.Editor
{
    /// <summary>
    /// Builds Mode Hub control prefabs one-by-one to match Figma 375 artboard
    /// scaled with <see cref="UiFactory.FigmaPx"/> for the 1080 canvas.
    /// </summary>
    public static class ModeHubPrefabBuilder
    {
        private const string Controls = "Assets/Prefabs/UI/Controls";

        private static float P(float designPx) => UiFactory.FigmaPx(designPx);

        [MenuItem("Yahtzee/Prefabs/Mode Hub/Build Primary Card")]
        public static void BuildPrimaryCard()
        {
            EnsureControlsFolder();
            var path = Controls + "/BtnModeCardPrimary.prefab";
            var accent = new Color(0x3B / 255f, 0x59 / 255f, 1f);
            var depth = new Color(40f / 255f, 60f / 255f, 180f / 255f, 0.55f);

            var root = new GameObject("BtnModeCardPrimary", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            var w = P(335f);
            var h = P(119f);
            var pad = P(16f);
            var gap = P(16f);
            var badge = P(64f);

            var rt = root.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(w, h);
            var le = root.GetComponent<LayoutElement>();
            le.preferredHeight = h;
            le.minHeight = h;
            le.flexibleWidth = 1f;
            le.preferredWidth = -1f;

            var rootImg = root.GetComponent<Image>();
            rootImg.sprite = UiFactory.SolidSprite;
            rootImg.color = Color.clear;
            rootImg.raycastTarget = true;

            AddDepth(root.transform, depth, 16f, h);
            var face = AddFace(root.transform, accent, 16f, 335, 119);
            var content = AddPaddedContent(face.transform, pad);

            AddIconBadge(content, "UI/ModeHub/icon_bolt", new Color(1f, 1f, 1f, 0.2f), badge, 12f, P(26.25f), P(30f));

            var text = new GameObject("Text", typeof(RectTransform));
            text.transform.SetParent(content, false);
            var textRt = text.GetComponent<RectTransform>();
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = new Vector2(badge + gap, 0f);
            textRt.offsetMax = Vector2.zero;

            var title = UiFactory.CreateFigmaLabel(
                text.transform, "Title", "Быстрая игра", 20f, FontWeight.Bold, Color.white,
                TextAlignmentOptions.TopLeft, 0.1758f);
            PlaceTopLabel(title, P(30f));
            title.enableWordWrapping = false;
            title.overflowMode = TextOverflowModes.Ellipsis;
            title.lineSpacing = LineSpacing(20f, 30f);

            var desc = UiFactory.CreateFigmaLabel(
                text.transform, "Desc",
                "Подберём соперника вашего уровня по всему миру и сразу запустим партию.",
                14f, FontWeight.Regular, new Color(1f, 1f, 1f, 0.85f),
                TextAlignmentOptions.TopLeft, 0.0137f);
            var descRt = desc.rectTransform;
            descRt.anchorMin = Vector2.zero;
            descRt.anchorMax = Vector2.one;
            descRt.offsetMin = Vector2.zero;
            descRt.offsetMax = new Vector2(-P(16f), -P(34f));
            desc.enableWordWrapping = true;
            desc.textWrappingMode = TextWrappingModes.Normal;
            desc.overflowMode = TextOverflowModes.Ellipsis;
            desc.lineSpacing = LineSpacing(14f, 17.5f);

            var button = root.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            ModeCardChrome.ApplyPrimary(button);

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ModeHubPrefabBuilder] Saved " + path);
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        [MenuItem("Yahtzee/Prefabs/Mode Hub/Preview Primary Card")]
        public static void PreviewPrimaryCard()
        {
            var old = GameObject.Find("__ModeCardPreview");
            if (old != null)
                Object.DestroyImmediate(old);

            var canvasGo = new GameObject("__ModeCardPreview", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 2172f);
            scaler.matchWidthOrHeight = 0.5f;

            var bg = new GameObject("Bg", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(canvasGo.transform, false);
            Stretch(bg.GetComponent<RectTransform>());
            var bgImg = bg.GetComponent<Image>();
            bgImg.sprite = UiFactory.SolidSprite;
            bgImg.color = new Color(0xFD / 255f, 0xFC / 255f, 0xF7 / 255f);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Controls + "/BtnModeCardPrimary.prefab");
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, canvasGo.transform);
            var irt = inst.GetComponent<RectTransform>();
            irt.anchorMin = irt.anchorMax = irt.pivot = new Vector2(0.5f, 0.5f);
            irt.sizeDelta = new Vector2(P(335f), P(119f));
            irt.anchoredPosition = Vector2.zero;
            Selection.activeGameObject = inst;
        }

        private static void EnsureControlsFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
                AssetDatabase.CreateFolder("Assets", "Prefabs");
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs/UI"))
                AssetDatabase.CreateFolder("Assets/Prefabs", "UI");
            if (!AssetDatabase.IsValidFolder(Controls))
                AssetDatabase.CreateFolder("Assets/Prefabs/UI", "Controls");
        }

        private static void AddDepth(Transform parent, Color color, float radius, float faceHeight)
        {
            var go = new GameObject("DepthLedge", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.transform.SetAsFirstSibling();
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(0f, P(4f));
            rt.anchoredPosition = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.sprite = UiFactory.SolidSprite;
            img.color = color;
            img.raycastTarget = false;
            UiFactory.EnsureRoundedImage(go).Configure(radius, 335, 24, false);
        }

        private static Transform AddFace(Transform parent, Color color, float radius, int atlasW, int atlasH)
        {
            var go = new GameObject("Face", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Stretch(go.GetComponent<RectTransform>());
            var img = go.GetComponent<Image>();
            img.sprite = UiFactory.SolidSprite;
            img.color = color;
            img.raycastTarget = false;
            UiFactory.EnsureRoundedImage(go).Configure(radius, atlasW, atlasH, false);
            return go.transform;
        }

        private static Transform AddPaddedContent(Transform face, float pad)
        {
            var go = new GameObject("Content", typeof(RectTransform));
            go.transform.SetParent(face, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(pad, pad);
            rt.offsetMax = new Vector2(-pad, -pad);
            return go.transform;
        }

        private static void AddIconBadge(
            Transform parent,
            string iconResource,
            Color bg,
            float badgeSize,
            float badgeRadius,
            float iconW,
            float iconH)
        {
            var badge = new GameObject("IconBadge", typeof(RectTransform), typeof(Image));
            badge.transform.SetParent(parent, false);
            var rt = badge.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.sizeDelta = new Vector2(badgeSize, badgeSize);
            rt.anchoredPosition = Vector2.zero;
            var img = badge.GetComponent<Image>();
            img.sprite = UiFactory.SolidSprite;
            img.color = bg;
            img.raycastTarget = false;
            UiFactory.EnsureRoundedImage(badge).Configure(badgeRadius, 64, 64, false);

            var icon = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            icon.transform.SetParent(badge.transform, false);
            var iRt = icon.GetComponent<RectTransform>();
            iRt.anchorMin = iRt.anchorMax = iRt.pivot = new Vector2(0.5f, 0.5f);
            iRt.sizeDelta = new Vector2(iconW, iconH);
            var iImg = icon.GetComponent<Image>();
            var sprites = Resources.LoadAll<Sprite>(iconResource);
            iImg.sprite = sprites != null && sprites.Length > 0 ? sprites[0] : Resources.Load<Sprite>(iconResource);
            iImg.preserveAspect = true;
            iImg.raycastTarget = false;
            iImg.color = Color.white;
        }

        private static void PlaceTopLabel(TextMeshProUGUI label, float height)
        {
            var rt = label.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(0f, height);
            rt.anchoredPosition = Vector2.zero;
        }

        private static float LineSpacing(float fontPx, float leadingPx)
        {
            return (leadingPx / fontPx - 1.15f) * 100f;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
#endif
