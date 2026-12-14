#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using Yahtzee.UI;

namespace Yahtzee.Editor
{
    /// <summary>Bakes the shared Settings volume slider into Assets/Prefabs/UI/Controls.</summary>
    public static class SettingsPrefabBuilder
    {
        private const string Controls = "Assets/Prefabs/UI/Controls";
        public const string SliderPath = Controls + "/SettingsVolumeSlider.prefab";

        [MenuItem("Yahtzee/Prefabs/Settings/Build Volume Slider")]
        public static void BuildVolumeSlider()
        {
            var previous = LobbyChrome.PreferPrefabs;
            LobbyChrome.PreferPrefabs = false;
            try
            {
                EnsureFolder();
                var host = new GameObject("_SettingsPrefabHost", typeof(RectTransform), typeof(Canvas));
                var slider = SettingsChrome.CreateFigmaSliderProcedural(host.transform, 0.7f);
                var rt = slider.transform as RectTransform;
                if (rt != null)
                    rt.sizeDelta = new Vector2(UiFactory.FigmaPx(220f), UiFactory.FigmaPx(SettingsVolumeSlider.HostHeight));
                PrefabUtility.SaveAsPrefabAsset(slider.gameObject, SliderPath);
                Object.DestroyImmediate(host);
                UiPrefabCatalogWire.WireIfNeeded();
                AssetDatabase.SaveAssets();
                Debug.Log("[SettingsPrefabBuilder] Saved " + SliderPath);
            }
            finally
            {
                LobbyChrome.PreferPrefabs = previous;
            }
        }

        private static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
                AssetDatabase.CreateFolder("Assets", "Prefabs");
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs/UI"))
                AssetDatabase.CreateFolder("Assets/Prefabs", "UI");
            if (!AssetDatabase.IsValidFolder(Controls))
                AssetDatabase.CreateFolder("Assets/Prefabs/UI", "Controls");
        }
    }
}
#endif
