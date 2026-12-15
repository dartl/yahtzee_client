#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Yahtzee.Editor
{
    /// <summary>
    /// Rebuilds UI font atlases from localization character sets.
    /// Keeps existing font asset GUIDs so prefabs stay wired.
    /// </summary>
    public static class RebuildLocalizedFonts
    {
        private const string CharsetFolder = "Assets/_Project/Editor/FontCharsets";

        private static readonly NunitoFace[] NunitoFaces =
        {
            new NunitoFace("Assets/_Project/Resources/fonts/Nunito/Nunito-Light SDF.asset", "Assets/_Project/Resources/fonts/Nunito/Nunito-Light.ttf"),
            new NunitoFace("Assets/_Project/Resources/fonts/Nunito/Nunito-Regular SDF.asset", "Assets/_Project/Resources/fonts/Nunito/Nunito-Regular.ttf"),
            new NunitoFace("Assets/_Project/Resources/fonts/Nunito/Nunito-Medium SDF.asset", "Assets/_Project/Resources/fonts/Nunito/Nunito-Medium.ttf"),
            new NunitoFace("Assets/_Project/Resources/fonts/Nunito/Nunito-SemiBold SDF.asset", "Assets/_Project/Resources/fonts/Nunito/Nunito-SemiBold.ttf"),
            new NunitoFace("Assets/_Project/Resources/fonts/Nunito/Nunito-Bold SDF.asset", "Assets/_Project/Resources/fonts/Nunito/Nunito-Bold.ttf"),
            new NunitoFace("Assets/_Project/Resources/fonts/Nunito/Nunito-ExtraBold SDF.asset", "Assets/_Project/Resources/fonts/Nunito/Nunito-ExtraBold.ttf")
        };

        private static readonly StaticFace[] StaticFaces =
        {
            new StaticFace("Assets/_Project/Resources/fonts/Noto/NotoSansArabic-Regular SDF.asset", "Assets/_Project/Resources/fonts/Noto/NotoSansArabic-Regular.ttf", "ar", 72),
            new StaticFace("Assets/_Project/Resources/fonts/Noto/NotoSansArabic-Bold SDF.asset", "Assets/_Project/Resources/fonts/Noto/NotoSansArabic-Bold.ttf", "ar", 72),
            new StaticFace("Assets/_Project/Resources/fonts/Noto/NotoSansDevanagari-Regular SDF.asset", "Assets/_Project/Resources/fonts/Noto/NotoSansDevanagari-Regular.ttf", "hi", 72),
            new StaticFace("Assets/_Project/Resources/fonts/Noto/NotoSansDevanagari-Bold SDF.asset", "Assets/_Project/Resources/fonts/Noto/NotoSansDevanagari-Bold.ttf", "hi", 103),
            new StaticFace("Assets/_Project/Resources/fonts/Noto/NotoSansThai-Regular SDF.asset", "Assets/_Project/Resources/fonts/Noto/NotoSansThai-Regular.ttf", "th", 72),
            new StaticFace("Assets/_Project/Resources/fonts/Noto/NotoSansThai-Bold SDF.asset", "Assets/_Project/Resources/fonts/Noto/NotoSansThai-Bold.ttf", "th", 72)
        };

        private static readonly DynamicFace[] DynamicFaces =
        {
            new DynamicFace("Assets/_Project/Resources/fonts/Noto/NotoSansJP-Regular SDF.asset", "Assets/_Project/Resources/fonts/Noto/NotoSansJP-Regular.ttf", "ja"),
            new DynamicFace("Assets/_Project/Resources/fonts/Noto/NotoSansJP-Bold SDF.asset", "Assets/_Project/Resources/fonts/Noto/NotoSansJP-Bold.ttf", "ja"),
            new DynamicFace("Assets/_Project/Resources/fonts/Noto/NotoSansKR-Regular SDF.asset", "Assets/_Project/Resources/fonts/Noto/NotoSansKR-Regular.ttf", "ko"),
            new DynamicFace("Assets/_Project/Resources/fonts/Noto/NotoSansKR-Bold SDF.asset", "Assets/_Project/Resources/fonts/Noto/NotoSansKR-Bold.ttf", "ko"),
            // SC atlas also absorbs zh-tw glyphs where the SC source covers them.
            new DynamicFace("Assets/_Project/Resources/fonts/Noto/NotoSansSC-Regular SDF.asset", "Assets/_Project/Resources/fonts/Noto/NotoSansSC-Regular.ttf", "zh-cn"),
            new DynamicFace("Assets/_Project/Resources/fonts/Noto/NotoSansSC-Bold SDF.asset", "Assets/_Project/Resources/fonts/Noto/NotoSansSC-Bold.ttf", "zh-cn")
        };

        [MenuItem("Yahtzee/Fonts/Rebuild Localized Fonts")]
        public static void Rebuild()
        {
            AssetDatabase.Refresh();
            var nunitoChars = ReadCharset("nunito");
            for (var i = 0; i < NunitoFaces.Length; i++)
                RebuildStatic(NunitoFaces[i].AssetPath, NunitoFaces[i].SourcePath, nunitoChars, 0, false);

            for (var i = 0; i < StaticFaces.Length; i++)
            {
                var face = StaticFaces[i];
                RebuildStatic(face.AssetPath, face.SourcePath, ReadCharset(face.Charset), face.PointSize, true);
            }

            var zhChars = MergeCharsets("zh-cn", "zh-tw");
            for (var i = 0; i < DynamicFaces.Length; i++)
            {
                var face = DynamicFaces[i];
                var characters = face.Charset.StartsWith("zh", System.StringComparison.Ordinal)
                    ? zhChars
                    : ReadCharset(face.Charset);
                RebuildDynamic(face.AssetPath, face.SourcePath, characters);
            }

            WireNunitoNotoFonts.Wire();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[RebuildLocalizedFonts] Rebuilt Nunito and Noto atlases from localization characters.");
        }

        private static void RebuildStatic(string assetPath, string sourcePath, string characters, int pointSize, bool includeFeatures)
        {
            var fontAsset = LoadFontAsset(assetPath);
            var source = LoadSource(sourcePath);
            var sampling = pointSize > 0 ? pointSize : Mathf.RoundToInt(fontAsset.faceInfo.pointSize);
            if (sampling <= 0)
                sampling = 72;

            AssignSource(fontAsset, source, sourcePath);
            SetAtlas(fontAsset, sampling, 9, 1024);
            fontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            fontAsset.isMultiAtlasTexturesEnabled = true;
            fontAsset.ClearFontAssetData(true);

            if (!fontAsset.TryAddCharacters(characters, out var missing, includeFeatures))
            {
                SetAtlas(fontAsset, sampling, 9, 2048);
                fontAsset.ClearFontAssetData(true);
                fontAsset.TryAddCharacters(characters, out missing, includeFeatures);
            }

            if (!string.IsNullOrEmpty(missing))
                Debug.LogWarning("[RebuildLocalizedFonts] " + assetPath + " missing " + missing.Length + " chars.");

            fontAsset.atlasPopulationMode = AtlasPopulationMode.Static;
            SetClearDynamicData(fontAsset, false);
            EditorUtility.SetDirty(fontAsset);
            Debug.Log("[RebuildLocalizedFonts] static " + Path.GetFileName(assetPath) + " atlas=" + fontAsset.atlasWidth + " glyphs=" + fontAsset.characterTable.Count);
        }

        private static void RebuildDynamic(string assetPath, string sourcePath, string characters)
        {
            var fontAsset = LoadFontAsset(assetPath);
            var source = LoadSource(sourcePath);
            AssignSource(fontAsset, source, sourcePath);
            SetAtlas(fontAsset, 48, 6, 1024);
            fontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            fontAsset.isMultiAtlasTexturesEnabled = true;
            fontAsset.ClearFontAssetData(true);
            fontAsset.TryAddCharacters(characters, out var missing, true);
            if (!string.IsNullOrEmpty(missing))
                Debug.LogWarning("[RebuildLocalizedFonts] " + assetPath + " missing " + missing.Length + " chars.");

            SetClearDynamicData(fontAsset, true);
            EditorUtility.SetDirty(fontAsset);
            Debug.Log("[RebuildLocalizedFonts] dynamic " + Path.GetFileName(assetPath) + " glyphs=" + fontAsset.characterTable.Count);
        }

        private static void AssignSource(TMP_FontAsset fontAsset, Font source, string sourcePath)
        {
            var so = new SerializedObject(fontAsset);
            so.FindProperty("m_SourceFontFile").objectReferenceValue = source;
            var guid = so.FindProperty("m_SourceFontFileGUID");
            if (guid != null)
                guid.stringValue = AssetDatabase.AssetPathToGUID(sourcePath);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetAtlas(TMP_FontAsset fontAsset, int pointSize, int padding, int atlasSize)
        {
            var so = new SerializedObject(fontAsset);
            SetInt(so, "m_AtlasWidth", atlasSize);
            SetInt(so, "m_AtlasHeight", atlasSize);
            SetInt(so, "m_AtlasPadding", padding);
            var face = so.FindProperty("m_FaceInfo");
            if (face != null)
            {
                var point = face.FindPropertyRelative("m_PointSize");
                if (point != null)
                    point.floatValue = pointSize;
            }

            var creation = so.FindProperty("m_CreationSettings");
            if (creation != null)
            {
                SetRelativeInt(creation, "pointSize", pointSize);
                SetRelativeInt(creation, "padding", padding);
                SetRelativeInt(creation, "atlasWidth", atlasSize);
                SetRelativeInt(creation, "atlasHeight", atlasSize);
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            fontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
        }

        private static void SetClearDynamicData(TMP_FontAsset fontAsset, bool clear)
        {
            var so = new SerializedObject(fontAsset);
            var property = so.FindProperty("m_ClearDynamicDataOnBuild");
            if (property != null)
            {
                property.boolValue = clear;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetInt(SerializedObject so, string name, int value)
        {
            var property = so.FindProperty(name);
            if (property != null)
                property.intValue = value;
        }

        private static void SetRelativeInt(SerializedProperty parent, string name, int value)
        {
            var property = parent.FindPropertyRelative(name);
            if (property != null)
                property.intValue = value;
        }

        private static TMP_FontAsset LoadFontAsset(string path)
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (font != null)
                return font;

            // First-time create (e.g. Thai) from the paired source TTF.
            var sourcePath = path
                .Replace(" SDF.asset", ".ttf")
                .Replace(" SDF.Asset", ".ttf");
            var source = AssetDatabase.LoadAssetAtPath<Font>(sourcePath);
            if (source == null)
                throw new FileNotFoundException(path + " (and source " + sourcePath + ")");

            font = TMP_FontAsset.CreateFontAsset(
                source,
                72,
                9,
                GlyphRenderMode.SDFAA,
                1024,
                1024,
                AtlasPopulationMode.Dynamic);
            font.name = Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(font, path);
            AssetDatabase.SaveAssets();
            return font;
        }

        private static Font LoadSource(string path)
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(path);
            if (font == null)
                throw new FileNotFoundException(path);
            return font;
        }

        private static string MergeCharsets(params string[] names)
        {
            var set = new System.Collections.Generic.HashSet<char>();
            for (var i = 0; i < names.Length; i++)
            {
                var text = ReadCharset(names[i]);
                for (var c = 0; c < text.Length; c++)
                    set.Add(text[c]);
            }

            var chars = new char[set.Count];
            set.CopyTo(chars);
            System.Array.Sort(chars);
            return new string(chars);
        }

        private static string ReadCharset(string name)
        {
            var path = CharsetFolder + "/" + name + ".txt";
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
            if (asset == null || string.IsNullOrEmpty(asset.text))
                throw new FileNotFoundException(path);
            return asset.text;
        }

        private readonly struct NunitoFace
        {
            public readonly string AssetPath;
            public readonly string SourcePath;

            public NunitoFace(string assetPath, string sourcePath)
            {
                AssetPath = assetPath;
                SourcePath = sourcePath;
            }
        }

        private readonly struct StaticFace
        {
            public readonly string AssetPath;
            public readonly string SourcePath;
            public readonly string Charset;
            public readonly int PointSize;

            public StaticFace(string assetPath, string sourcePath, string charset, int pointSize)
            {
                AssetPath = assetPath;
                SourcePath = sourcePath;
                Charset = charset;
                PointSize = pointSize;
            }
        }

        private readonly struct DynamicFace
        {
            public readonly string AssetPath;
            public readonly string SourcePath;
            public readonly string Charset;

            public DynamicFace(string assetPath, string sourcePath, string charset)
            {
                AssetPath = assetPath;
                SourcePath = sourcePath;
                Charset = charset;
            }
        }
    }
}
#endif
