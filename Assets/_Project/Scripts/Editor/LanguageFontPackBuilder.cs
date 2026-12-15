#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Yahtzee.Editor
{
    /// <summary>
    /// Builds full language font bundles. Android App Bundles move these bundles into Play asset packs.
    /// </summary>
    public static class LanguageFontPackBuilder
    {
        public const string StagingFolder = "Library/FontPackStaging";
        public const string StreamingFolder = "Assets/StreamingAssets/fontpacks";

        private static readonly PackSpec[] Packs =
        {
            new PackSpec("fonts_ja", "ja", "Assets/_Project/FontSources/Noto/NotoSansJP-Regular.ttf", "Assets/_Project/FontSources/Noto/NotoSansJP-Bold.ttf", "NotoSansJP-Regular SDF", "NotoSansJP-Bold SDF", 48),
            new PackSpec("fonts_ko", "ko", "Assets/_Project/FontSources/Noto/NotoSansKR-Regular.ttf", "Assets/_Project/FontSources/Noto/NotoSansKR-Bold.ttf", "NotoSansKR-Regular SDF", "NotoSansKR-Bold SDF", 48),
            new PackSpec("fonts_zh", "zh-cn", "Assets/_Project/FontSources/Noto/NotoSansSC-Regular.ttf", "Assets/_Project/FontSources/Noto/NotoSansSC-Bold.ttf", "NotoSansSC-Regular SDF", "NotoSansSC-Bold SDF", 48),
            new PackSpec("fonts_ar", "ar", "Assets/_Project/FontSources/Noto/NotoSansArabic-Regular.ttf", "Assets/_Project/FontSources/Noto/NotoSansArabic-Bold.ttf", "NotoSansArabic-Regular SDF", "NotoSansArabic-Bold SDF", 72),
            new PackSpec("fonts_hi", "hi", "Assets/_Project/FontSources/Noto/NotoSansDevanagari-Regular.ttf", "Assets/_Project/FontSources/Noto/NotoSansDevanagari-Bold.ttf", "NotoSansDevanagari-Regular SDF", "NotoSansDevanagari-Bold SDF", 72),
            new PackSpec("fonts_th", "th", "Assets/_Project/FontSources/Noto/NotoSansThai-Regular.ttf", "Assets/_Project/FontSources/Noto/NotoSansThai-Bold.ttf", "NotoSansThai-Regular SDF", "NotoSansThai-Bold SDF", 72)
        };

        [MenuItem("Yahtzee/Fonts/Build Language Font Packs")]
        public static void BuildPacks()
        {
            Directory.CreateDirectory(StreamingFolder);
            for (var i = 0; i < Packs.Length; i++)
                BuildPackAssets(Packs[i]);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var output = Path.GetFullPath(StagingFolder);
            if (Directory.Exists(output))
                Directory.Delete(output, true);
            Directory.CreateDirectory(output);

            var builds = new AssetBundleBuild[Packs.Length];
            for (var i = 0; i < Packs.Length; i++)
            {
                builds[i] = new AssetBundleBuild
                {
                    assetBundleName = Packs[i].PackName,
                    assetNames = new[]
                    {
                        AssetPath(Packs[i], Packs[i].RegularAsset),
                        AssetPath(Packs[i], Packs[i].BoldAsset)
                    }
                };
            }

            var manifest = BuildPipeline.BuildAssetBundles(
                output,
                builds,
                BuildAssetBundleOptions.ChunkBasedCompression,
                BuildTarget.Android);
            if (manifest == null)
                throw new IOException("Language font asset bundles failed to build.");

            for (var i = 0; i < Packs.Length; i++)
            {
                var source = Path.Combine(output, Packs[i].PackName);
                var destination = Path.Combine(StreamingFolder, Packs[i].PackName);
                File.Copy(source, destination, true);
            }

            AssetDatabase.Refresh();
            Debug.Log("[LanguageFontPackBuilder] Built " + Packs.Length + " language font packs.");
        }

        public static string[] PackNames
        {
            get
            {
                var names = new string[Packs.Length];
                for (var i = 0; i < Packs.Length; i++)
                    names[i] = Packs[i].PackName;
                return names;
            }
        }

        public static string LanguageTag(string packName)
        {
            for (var i = 0; i < Packs.Length; i++)
            {
                if (Packs[i].PackName == packName)
                    return Packs[i].Locale == "zh-cn" ? "zh" : Packs[i].Locale;
            }

            return packName;
        }

        private static void BuildPackAssets(PackSpec pack)
        {
            var folder = "Assets/_Project/FontPacks/" + pack.PackName;
            Directory.CreateDirectory(folder);
            CreatePackFont(pack.RegularSource, Path.Combine(folder, pack.RegularAsset + ".asset").Replace('\\', '/'), pack.PointSize);
            CreatePackFont(pack.BoldSource, Path.Combine(folder, pack.BoldAsset + ".asset").Replace('\\', '/'), pack.PointSize);
        }

        private static void CreatePackFont(string sourcePath, string assetPath, int pointSize)
        {
            var source = AssetDatabase.LoadAssetAtPath<Font>(sourcePath);
            if (source == null)
                throw new FileNotFoundException(sourcePath);

            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null)
                AssetDatabase.DeleteAsset(assetPath);

            var fontAsset = TMP_FontAsset.CreateFontAsset(
                source,
                pointSize,
                6,
                GlyphRenderMode.SDFAA,
                1024,
                1024,
                AtlasPopulationMode.Dynamic,
                true);
            fontAsset.name = Path.GetFileNameWithoutExtension(assetPath);
            AssetDatabase.CreateAsset(fontAsset, assetPath);
            if (fontAsset.material != null)
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            if (fontAsset.atlasTextures != null)
            {
                for (var i = 0; i < fontAsset.atlasTextures.Length; i++)
                {
                    if (fontAsset.atlasTextures[i] != null)
                        AssetDatabase.AddObjectToAsset(fontAsset.atlasTextures[i], fontAsset);
                }
            }

            var so = new SerializedObject(fontAsset);
            var clear = so.FindProperty("m_ClearDynamicDataOnBuild");
            if (clear != null)
                clear.boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(fontAsset);
        }

        private static string AssetPath(PackSpec pack, string assetName)
        {
            return "Assets/_Project/FontPacks/" + pack.PackName + "/" + assetName + ".asset";
        }

        private readonly struct PackSpec
        {
            public readonly string PackName;
            public readonly string Locale;
            public readonly string RegularSource;
            public readonly string BoldSource;
            public readonly string RegularAsset;
            public readonly string BoldAsset;
            public readonly int PointSize;

            public PackSpec(string packName, string locale, string regularSource, string boldSource, string regularAsset, string boldAsset, int pointSize)
            {
                PackName = packName;
                Locale = locale;
                RegularSource = regularSource;
                BoldSource = boldSource;
                RegularAsset = regularAsset;
                BoldAsset = boldAsset;
                PointSize = pointSize;
            }
        }
    }
}
#endif
