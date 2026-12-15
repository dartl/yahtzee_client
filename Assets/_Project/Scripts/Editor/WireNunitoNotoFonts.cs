#if UNITY_EDITOR
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Yahtzee.Editor
{
    /// <summary>
    /// One-shot: attach Noto fallbacks to all Nunito SDF weights and wire Noto Bold slots.
    /// </summary>
    public static class WireNunitoNotoFonts
    {
        private static readonly string[] NunitoPaths =
        {
            "Assets/_Project/Resources/fonts/Nunito/Nunito-Light SDF.asset",
            "Assets/_Project/Resources/fonts/Nunito/Nunito-Regular SDF.asset",
            "Assets/_Project/Resources/fonts/Nunito/Nunito-Medium SDF.asset",
            "Assets/_Project/Resources/fonts/Nunito/Nunito-SemiBold SDF.asset",
            "Assets/_Project/Resources/fonts/Nunito/Nunito-Bold SDF.asset",
            "Assets/_Project/Resources/fonts/Nunito/Nunito-ExtraBold SDF.asset"
        };

        private static readonly string[] FallbackPaths =
        {
            "Assets/_Project/Resources/fonts/Noto/NotoSansArabic-Regular SDF.asset",
            "Assets/_Project/Resources/fonts/Noto/NotoSansJP-Regular SDF.asset",
            "Assets/_Project/Resources/fonts/Noto/NotoSansKR-Regular SDF.asset",
            "Assets/_Project/Resources/fonts/Noto/NotoSansSC-Regular SDF.asset",
            "Assets/_Project/Resources/fonts/Noto/NotoSansDevanagari-Regular SDF.asset",
            "Assets/_Project/Resources/fonts/Noto/NotoSansThai-Regular SDF.asset"
        };

        private static readonly string[] CjkPaths =
        {
            "Assets/_Project/Resources/fonts/Noto/NotoSansJP-Regular SDF.asset",
            "Assets/_Project/Resources/fonts/Noto/NotoSansJP-Bold SDF.asset",
            "Assets/_Project/Resources/fonts/Noto/NotoSansKR-Regular SDF.asset",
            "Assets/_Project/Resources/fonts/Noto/NotoSansKR-Bold SDF.asset",
            "Assets/_Project/Resources/fonts/Noto/NotoSansSC-Regular SDF.asset",
            "Assets/_Project/Resources/fonts/Noto/NotoSansSC-Bold SDF.asset"
        };

        private static readonly string[][] NotoWeightPairs =
        {
            new[]
            {
                "Assets/_Project/Resources/fonts/Noto/NotoSansArabic-Regular SDF.asset",
                "Assets/_Project/Resources/fonts/Noto/NotoSansArabic-Bold SDF.asset"
            },
            new[]
            {
                "Assets/_Project/Resources/fonts/Noto/NotoSansJP-Regular SDF.asset",
                "Assets/_Project/Resources/fonts/Noto/NotoSansJP-Bold SDF.asset"
            },
            new[]
            {
                "Assets/_Project/Resources/fonts/Noto/NotoSansKR-Regular SDF.asset",
                "Assets/_Project/Resources/fonts/Noto/NotoSansKR-Bold SDF.asset"
            },
            new[]
            {
                "Assets/_Project/Resources/fonts/Noto/NotoSansSC-Regular SDF.asset",
                "Assets/_Project/Resources/fonts/Noto/NotoSansSC-Bold SDF.asset"
            },
            new[]
            {
                "Assets/_Project/Resources/fonts/Noto/NotoSansDevanagari-Regular SDF.asset",
                "Assets/_Project/Resources/fonts/Noto/NotoSansDevanagari-Bold SDF.asset"
            },
            new[]
            {
                "Assets/_Project/Resources/fonts/Noto/NotoSansThai-Regular SDF.asset",
                "Assets/_Project/Resources/fonts/Noto/NotoSansThai-Bold SDF.asset"
            }
        };

        [MenuItem("Yahtzee/Fonts/Wire Nunito + Noto Fallbacks")]
        public static void Wire()
        {
            var fallbacks = new List<TMP_FontAsset>();
            for (var i = 0; i < FallbackPaths.Length; i++)
            {
                var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FallbackPaths[i]);
                if (font == null)
                {
                    Debug.LogError("[WireNunitoNotoFonts] Missing: " + FallbackPaths[i]);
                    return;
                }

                fallbacks.Add(font);
            }

            var dynFixed = 0;
            for (var i = 0; i < CjkPaths.Length; i++)
            {
                var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(CjkPaths[i]);
                if (font == null)
                    continue;
                if (font.atlasPopulationMode == AtlasPopulationMode.Dynamic)
                    continue;
                font.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                EditorUtility.SetDirty(font);
                dynFixed++;
            }

            var weightsWired = 0;
            for (var i = 0; i < NotoWeightPairs.Length; i++)
            {
                var regular = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(NotoWeightPairs[i][0]);
                var bold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(NotoWeightPairs[i][1]);
                if (regular == null || bold == null)
                    continue;

                var so = new SerializedObject(regular);
                var weightsProp = so.FindProperty("m_FontWeightTable");
                if (weightsProp == null || weightsProp.arraySize <= 7)
                    continue;

                var slot = weightsProp.GetArrayElementAtIndex(7);
                var regFace = slot.FindPropertyRelative("regularTypeface");
                if (regFace == null)
                    continue;

                regFace.objectReferenceValue = bold;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(regular);
                weightsWired++;
            }

            var nunitoWired = 0;
            for (var i = 0; i < NunitoPaths.Length; i++)
            {
                var nunito = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(NunitoPaths[i]);
                if (nunito == null)
                {
                    Debug.LogError("[WireNunitoNotoFonts] Missing: " + NunitoPaths[i]);
                    continue;
                }

                nunito.fallbackFontAssetTable = new List<TMP_FontAsset>(fallbacks);
                EditorUtility.SetDirty(nunito);
                nunitoWired++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(
                "[WireNunitoNotoFonts] nunito=" + nunitoWired +
                " notoBoldSlots=" + weightsWired +
                " cjkDynamicFixed=" + dynFixed);
        }
    }
}
#endif
