#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Yahtzee.Editor
{
    /// <summary>
    /// Keeps language font bundles out of the Android base module and writes Play asset packs.
    /// </summary>
    public sealed class LanguageFontPackGradle : IPreprocessBuildWithReport, IPostprocessBuildWithReport, IPostGenerateGradleAndroidProject
    {
        private const string StreamingFolder = "Assets/StreamingAssets/fontpacks";
        private const string HoldFolder = "Library/FontPackHold";

        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.Android || !EditorUserBuildSettings.buildAppBundle)
                return;
            if (!Directory.Exists(StreamingFolder))
                return;

            if (Directory.Exists(HoldFolder))
                Directory.Delete(HoldFolder, true);
            Directory.CreateDirectory("Library");
            Directory.Move(StreamingFolder, HoldFolder);
        }

        public void OnPostprocessBuild(BuildReport report)
        {
            RestoreStreamingPacks();
        }

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            if (!EditorUserBuildSettings.buildAppBundle)
                return;

            var projectRoot = Directory.GetParent(path)?.FullName;
            if (string.IsNullOrEmpty(projectRoot))
                return;

            var names = LanguageFontPackBuilder.PackNames;
            for (var i = 0; i < names.Length; i++)
                WritePack(projectRoot, names[i]);

            IncludePacks(Path.Combine(projectRoot, "settings.gradle"), names);
            AttachPacksToLauncher(Path.Combine(projectRoot, "launcher", "build.gradle"), names);
        }

        private static void AttachPacksToLauncher(string launcherGradle, string[] names)
        {
            if (!File.Exists(launcherGradle))
                return;

            var text = File.ReadAllText(launcherGradle);
            if (text.Contains("fonts_ja"))
                return;

            var packs = "assetPacks = [";
            for (var i = 0; i < names.Length; i++)
            {
                if (i > 0)
                    packs += ", ";
                packs += "\":" + names[i] + "\"";
            }

            packs += "]";
            var marker = "android {";
            var index = text.IndexOf(marker, System.StringComparison.Ordinal);
            if (index < 0)
                return;

            text = text.Insert(index + marker.Length, "\n    " + packs + "\n");
            File.WriteAllText(launcherGradle, text);
        }

        private static void WritePack(string projectRoot, string packName)
        {
            var bundle = Path.Combine(HoldFolder, packName);
            if (!File.Exists(bundle))
                bundle = Path.Combine(LanguageFontPackBuilder.StagingFolder, packName);
            if (!File.Exists(bundle))
            {
                Debug.LogError("[LanguageFontPackGradle] Missing bundle " + packName);
                return;
            }

            var packRoot = Path.Combine(projectRoot, packName);
            // This Unity Gradle plugin rejects language targeting inside asset packs.
            // On-demand delivery keeps unused language fonts out of the Play download.
            var assets = Path.Combine(packRoot, "src", "main", "assets");
            Directory.CreateDirectory(assets);
            File.Copy(bundle, Path.Combine(assets, packName), true);

            var gradle =
                "plugins {\n    id 'com.android.asset-pack'\n}\n\n" +
                "assetPack {\n" +
                "    packName = \"" + packName + "\"\n" +
                "    dynamicDelivery {\n" +
                "        deliveryType = \"on-demand\"\n" +
                "    }\n" +
                "}\n";
            File.WriteAllText(Path.Combine(packRoot, "build.gradle"), gradle);
        }

        private static void IncludePacks(string settingsPath, string[] names)
        {
            if (!File.Exists(settingsPath))
                return;

            var text = File.ReadAllText(settingsPath);
            for (var i = 0; i < names.Length; i++)
            {
                var include = "include ':" + names[i] + "'";
                if (!text.Contains(include))
                    text += "\n" + include + "\nproject(':" + names[i] + "').projectDir = new File(settingsDir, '" + names[i] + "')\n";
            }

            File.WriteAllText(settingsPath, text);
        }

        private static void RestoreStreamingPacks()
        {
            if (!Directory.Exists(HoldFolder) || Directory.Exists(StreamingFolder))
                return;
            Directory.CreateDirectory("Assets/StreamingAssets");
            Directory.Move(HoldFolder, StreamingFolder);
        }
    }
}
#endif
