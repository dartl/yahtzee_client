#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Yahtzee.Localization;
using Yahtzee.UI;

namespace Yahtzee.Editor
{
    /// <summary>
    /// Bakes Quick Search (Figma 97:155 / 97:206) control + screen prefabs.
    /// </summary>
    public static class MatchmakingPrefabBuilder
    {
        private const string Controls = "Assets/Prefabs/UI/Controls";
        private const string Screens = "Assets/Prefabs/UI/Screens";

        [MenuItem("Yahtzee/Prefabs/Matchmaking/Build All Quick Search Prefabs")]
        public static void BuildAll()
        {
            EnsureFolders();
            BuildBackButton();
            BuildContinueButton();
            BuildSearchViewPrefab();
            BuildScreenPrefab();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MatchmakingPrefabBuilder] Quick Search prefabs rebuilt to Figma 97:155 / 97:206.");
        }

        [MenuItem("Yahtzee/Prefabs/Matchmaking/Build Back Button")]
        public static void BuildBackButton()
        {
            EnsureFolders();
            var path = Controls + "/BtnMatchmakingBack.prefab";
            var root = BuildBackRuntime(null);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        [MenuItem("Yahtzee/Prefabs/Matchmaking/Build Continue Button")]
        public static void BuildContinueButton()
        {
            EnsureFolders();
            var path = Controls + "/BtnMatchmakingContinue.prefab";
            var root = BuildContinueRuntime(null);
            root.SetActive(true);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        [MenuItem("Yahtzee/Prefabs/Matchmaking/Build Search View")]
        public static void BuildSearchViewPrefab()
        {
            EnsureFolders();
            var path = MatchmakingSearchViewBuilder.PrefabPath;
            var host = new GameObject("__BakeHost", typeof(RectTransform));
            var built = MatchmakingSearchViewBuilder.Build(host.transform);
            PrefabUtility.SaveAsPrefabAsset(built, path);

            // Runtime Resources fallback (Ensure loads this when Screen prefab is empty).
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Resources/UI/Matchmaking"))
                AssetDatabase.CreateFolder("Assets/_Project/Resources/UI", "Matchmaking");
            var resourcesPath = "Assets/_Project/Resources/UI/Matchmaking/MatchmakingSearchView.prefab";
            PrefabUtility.SaveAsPrefabAsset(built, resourcesPath);

            Object.DestroyImmediate(host);
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        [MenuItem("Yahtzee/Prefabs/Matchmaking/Build Screen_Matchmaking")]
        public static void BuildScreenPrefab()
        {
            EnsureFolders();
            var path = Screens + "/Screen_Matchmaking.prefab";

            var screen = new GameObject("Screen_Matchmaking", typeof(RectTransform), typeof(MatchmakingScreen), typeof(MatchmakingControllerUI));
            var rt = screen.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            UiFactory.ApplyOpaqueMenuBackground(rt);
            var backdrop = screen.transform.Find("MenuBackdrop");
            if (backdrop != null)
            {
                var img = backdrop.GetComponent<Image>();
                if (img != null)
                    img.color = MatchmakingSearchViewBuilder.PageBg;
            }

            var viewGo = MatchmakingSearchViewBuilder.Build(screen.transform);
            var view = viewGo.GetComponent<MatchmakingSearchView>();

            var controller = screen.GetComponent<MatchmakingControllerUI>();
            var field = typeof(MatchmakingControllerUI).GetField(
                "searchView",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            field?.SetValue(controller, view);

            PrefabUtility.SaveAsPrefabAsset(screen, path);
            Object.DestroyImmediate(screen);

            // Keep catalog pointer fresh.
            UiPrefabCatalogWire.WireIfNeeded();
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        public static GameObject BuildBackRuntime(Transform parent)
        {
            const float height = 64f;
            const float radius = 12f;
            const float border = 2f;
            var h = P(height);
            var r = P(radius);
            var b = P(border);

            var go = new GameObject("BtnMatchmakingBack", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            if (parent != null)
            {
                go.layer = parent.gameObject.layer;
                go.transform.SetParent(parent, false);
            }

            var le = go.GetComponent<LayoutElement>();
            le.preferredHeight = h;
            le.minHeight = h;
            le.flexibleWidth = 1f;

            var rootImg = go.GetComponent<Image>();
            rootImg.sprite = UiFactory.SolidSprite;
            rootImg.color = Color.clear;
            rootImg.raycastTarget = true;

            var borderGo = new GameObject("Border", typeof(RectTransform), typeof(Image));
            borderGo.transform.SetParent(go.transform, false);
            Stretch(borderGo.GetComponent<RectTransform>());
            var borderImg = borderGo.GetComponent<Image>();
            borderImg.sprite = UiFactory.SolidSprite;
            borderImg.color = ModeHubFactory.Accent;
            borderImg.raycastTarget = false;
            UiFactory.EnsureRoundedImage(borderGo).Configure(r, 400, Mathf.Max(80, Mathf.RoundToInt(h)), false);

            var face = new GameObject("Face", typeof(RectTransform), typeof(Image));
            face.transform.SetParent(go.transform, false);
            var faceRt = face.GetComponent<RectTransform>();
            faceRt.anchorMin = Vector2.zero;
            faceRt.anchorMax = Vector2.one;
            faceRt.offsetMin = new Vector2(b, b);
            faceRt.offsetMax = new Vector2(-b, -b);
            var faceImg = face.GetComponent<Image>();
            faceImg.sprite = UiFactory.SolidSprite;
            faceImg.color = MatchmakingSearchViewBuilder.PageBg;
            faceImg.raycastTarget = false;
            UiFactory.EnsureRoundedImage(face).Configure(
                Mathf.Max(1f, r - b),
                400,
                Mathf.Max(80, Mathf.RoundToInt(h - b * 2f)),
                false);

            var caption = UiFactory.CreateFigmaLabel(
                face.transform,
                "Label",
                GameText.Get("ui.common.back"),
                17f,
                ModeHubFactory.ExtraBold,
                ModeHubFactory.Accent,
                TextAlignmentOptions.Center,
                0.0996f);
            StretchLabel(caption);

            var button = go.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            ModeCardChrome.ApplyBackOutline(button, MatchmakingSearchViewBuilder.PageBg);
            return go;
        }

        public static GameObject BuildContinueRuntime(Transform parent)
        {
            const float height = 64f;
            const float radius = 16f;
            var h = P(height);
            var r = P(radius);

            var go = new GameObject("BtnMatchmakingContinue", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            if (parent != null)
            {
                go.layer = parent.gameObject.layer;
                go.transform.SetParent(parent, false);
            }

            var le = go.GetComponent<LayoutElement>();
            le.preferredHeight = h;
            le.minHeight = h;
            le.flexibleWidth = 1f;

            var rootImg = go.GetComponent<Image>();
            rootImg.sprite = UiFactory.SolidSprite;
            rootImg.color = Color.clear;
            rootImg.raycastTarget = true;

            var ledge = new GameObject("DepthLedge", typeof(RectTransform), typeof(Image));
            ledge.transform.SetParent(go.transform, false);
            var ledgeRt = ledge.GetComponent<RectTransform>();
            ledgeRt.anchorMin = Vector2.zero;
            ledgeRt.anchorMax = Vector2.one;
            ledgeRt.offsetMin = new Vector2(0f, -P(4f));
            ledgeRt.offsetMax = new Vector2(0f, -1f);
            var ledgeImg = ledge.GetComponent<Image>();
            ledgeImg.sprite = UiFactory.SolidSprite;
            ledgeImg.color = MatchmakingSearchViewBuilder.AccentDepth;
            ledgeImg.raycastTarget = false;
            UiFactory.EnsureRoundedImage(ledge).Configure(r, 400, Mathf.Max(80, Mathf.RoundToInt(h)), false);

            var face = new GameObject("Face", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup));
            face.transform.SetParent(go.transform, false);
            Stretch(face.GetComponent<RectTransform>());
            var faceImg = face.GetComponent<Image>();
            faceImg.sprite = UiFactory.SolidSprite;
            faceImg.color = MatchmakingSearchViewBuilder.AccentBlue;
            faceImg.raycastTarget = false;
            UiFactory.EnsureRoundedImage(face).Configure(r, 400, Mathf.Max(80, Mathf.RoundToInt(h)), false);

            var faceLayout = face.GetComponent<HorizontalLayoutGroup>();
            faceLayout.spacing = P(12f);
            faceLayout.childAlignment = TextAnchor.MiddleCenter;
            faceLayout.childControlWidth = true;
            faceLayout.childControlHeight = true;
            faceLayout.childForceExpandWidth = false;
            faceLayout.childForceExpandHeight = false;
            faceLayout.padding = new RectOffset(Mathf.RoundToInt(P(16f)), Mathf.RoundToInt(P(16f)), 0, 0);

            var icon = new GameObject("Retry", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            icon.transform.SetParent(face.transform, false);
            var iconLe = icon.GetComponent<LayoutElement>();
            iconLe.preferredWidth = P(18f);
            iconLe.preferredHeight = P(18f);
            var iconImg = icon.GetComponent<Image>();
            var sprites = Resources.LoadAll<Sprite>("UI/Matchmaking/icon_retry");
            iconImg.sprite = sprites != null && sprites.Length > 0 ? sprites[0] : Resources.Load<Sprite>("UI/Matchmaking/icon_retry");
            iconImg.preserveAspect = true;
            iconImg.color = Color.white;
            iconImg.raycastTarget = false;

            var caption = UiFactory.CreateFigmaLabel(
                face.transform,
                "Label",
                GameText.Get("ui.matchmaking.continue_search"),
                18f,
                ModeHubFactory.ExtraBold,
                Color.white,
                TextAlignmentOptions.Center,
                0.45f);
            caption.enableWordWrapping = false;
            var captionLe = caption.gameObject.AddComponent<LayoutElement>();
            captionLe.preferredHeight = P(27f);

            var button = go.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            UiButtonPressMotion.Ensure(button);
            var motion = button.GetComponent<UiButtonPressMotion>();
            if (motion != null)
                motion.BindRestFace(MatchmakingSearchViewBuilder.AccentBlue, 4f, 1.04f, 1.01f);
            return go;
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
                AssetDatabase.CreateFolder("Assets", "Prefabs");
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs/UI"))
                AssetDatabase.CreateFolder("Assets/Prefabs", "UI");
            if (!AssetDatabase.IsValidFolder(Controls))
                AssetDatabase.CreateFolder("Assets/Prefabs/UI", "Controls");
            if (!AssetDatabase.IsValidFolder(Screens))
                AssetDatabase.CreateFolder("Assets/Prefabs/UI", "Screens");
        }

        private static float P(float designPx) => UiFactory.FigmaPx(designPx);

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void StretchLabel(TextMeshProUGUI label)
        {
            if (label == null)
                return;
            var rt = label.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
#endif
