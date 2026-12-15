#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using Yahtzee.Core;
using Yahtzee.UI;

namespace Yahtzee.Editor
{
    public static class StorePackagingSetup
    {
        private const string IconPath = "Assets/_Project/Art/AppIcon.png";
        private const string SplashPath = "Assets/_Project/Art/Splash.png";

        [MenuItem("YADZY/Apply Store Packaging")]
        private static void Apply()
        {
            PlayerSettings.companyName = "Gawk";
            PlayerSettings.productName = "YADZY";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Standalone, "com.gawk.yadzy");
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.gawk.yadzy");
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, "com.gawk.yadzy");

            if (File.Exists(IconPath))
            {
                var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
                if (icon != null)
                {
#pragma warning disable CS0618
                    PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new[] { icon });
                    PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Android, new[] { icon });
                    PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.iOS, new[] { icon });
#pragma warning restore CS0618
                }
            }

            if (File.Exists(SplashPath))
            {
                var splash = AssetDatabase.LoadAssetAtPath<Texture2D>(SplashPath);
                if (splash != null)
                    PlayerSettings.virtualRealitySplashScreen = splash;
            }

            ApplyBootSplash();
            AssetDatabase.SaveAssets();

            var config = Resources.Load<YahtzeeConfig>("YahtzeeConfig");
            var privacy = config != null ? config.PrivacyPolicyUrl : "(set YahtzeeConfig)";
            Debug.Log("YADZY store packaging applied. Privacy URL (current env): " + privacy
                + " | Production privacy: https://yadzy.app/privacy.html"
                + " | Open YADZY/Smoke Checklist before submit.");
        }

        private static void ApplyBootSplash()
        {
            var cream = new Color(0.9647059f, 0.95686275f, 0.93333334f, 1f);
            PlayerSettings.SplashScreen.show = true;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SplashScreen.backgroundColor = cream;
            PlayerSettings.SplashScreen.blurBackgroundImage = false;
            PlayerSettings.SplashScreen.animationMode = PlayerSettings.SplashScreen.AnimationMode.Static;
            PlayerSettings.SplashScreen.overlayOpacity = 0f;

            var portrait = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/SplashPortrait.png");
            var landscape = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/SplashLandscape.png");
            if (portrait != null)
                PlayerSettings.SplashScreen.backgroundPortrait = portrait;
            if (landscape != null)
                PlayerSettings.SplashScreen.background = landscape;

            var androidSplash = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/SplashPortrait.png");
            if (androidSplash != null)
            {
                var settings = new SerializedObject(Unsupported.GetSerializedAssetInterfaceSingleton("PlayerSettings"));
                var splash = settings.FindProperty("androidSplashScreen");
                if (splash != null)
                    splash.objectReferenceValue = androidSplash;

                PlayerSettings.Android.splashScreenScale = AndroidSplashScreenScale.ScaleToFill;
                ApplySplashAspect(settings, "m_SplashScreenBackgroundPortraitAspect", "m_SplashScreenBackgroundPortraitUvs", portrait);
                ApplySplashAspect(settings, "m_SplashScreenBackgroundLandscapeAspect", "m_SplashScreenBackgroundLandscapeUvs", landscape);
                settings.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void ApplySplashAspect(SerializedObject settings, string aspectName, string uvName, Sprite sprite)
        {
            if (sprite == null || sprite.rect.height < 1f)
                return;

            var aspect = settings.FindProperty(aspectName);
            if (aspect != null)
                aspect.floatValue = sprite.rect.width / sprite.rect.height;

            var uvs = settings.FindProperty(uvName);
            if (uvs != null)
                uvs.rectValue = new Rect(0f, 0f, 1f, 1f);
        }

        [MenuItem("YADZY/Use Production Endpoints In Editor")]
        private static void EnableProductionInEditor()
        {
            SetProductionInEditor(true);
        }

        [MenuItem("YADZY/Use Development Endpoints In Editor")]
        private static void EnableDevelopmentInEditor()
        {
            SetProductionInEditor(false);
        }

        private static void SetProductionInEditor(bool production)
        {
            var guids = AssetDatabase.FindAssets("t:YahtzeeConfig");
            if (guids.Length == 0)
            {
                Debug.LogError("YahtzeeConfig asset not found.");
                return;
            }

            var path = AssetDatabase.GUIDToAssetPath(guids[0]);
            var config = AssetDatabase.LoadAssetAtPath<YahtzeeConfig>(path);
            if (config == null)
                return;

            var so = new SerializedObject(config);
            var prop = so.FindProperty("useProductionInEditor");
            if (prop == null)
            {
                Debug.LogError("useProductionInEditor missing on YahtzeeConfig.");
                return;
            }

            prop.boolValue = production;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            Debug.Log(production
                ? "Editor now uses production API/Reverb/privacy URLs."
                : "Editor now uses development (yahtzee.local) endpoints.");
        }
    }

    /// <summary>
    /// Clears uGUI Selectable registry before Play Mode enter/exit to avoid OnDisable IndexOutOfRange.
    /// </summary>
    [InitializeOnLoad]
    internal static class SelectableRegistryGuard
    {
        static SelectableRegistryGuard()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode
                || state == PlayModeStateChange.ExitingPlayMode)
            {
                UiFactory.NeutralizeSelectableRegistry();
            }
        }
    }
}
#endif
