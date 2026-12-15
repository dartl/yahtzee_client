using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using Yahtzee.Localization;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace Yahtzee.Core
{
    /// <summary>
    /// Loads full language fonts before UI text is shown.
    /// Google Play keeps ja, ko, zh, ar and hi packs out of the base download and the client fetches the pack for the current language.
    /// </summary>
    public static class LanguageFontPacks
    {
        private static readonly string[] NunitoPaths =
        {
            "fonts/Nunito/Nunito-Light SDF",
            "fonts/Nunito/Nunito-Regular SDF",
            "fonts/Nunito/Nunito-Medium SDF",
            "fonts/Nunito/Nunito-SemiBold SDF",
            "fonts/Nunito/Nunito-Bold SDF",
            "fonts/Nunito/Nunito-ExtraBold SDF"
        };

        private static readonly PackFont[] SubsetFallbacks =
        {
            new PackFont("ar", "fonts/Noto/NotoSansArabic-Regular SDF", "fonts/Noto/NotoSansArabic-Bold SDF"),
            new PackFont("ja", "fonts/Noto/NotoSansJP-Regular SDF", "fonts/Noto/NotoSansJP-Bold SDF"),
            new PackFont("ko", "fonts/Noto/NotoSansKR-Regular SDF", "fonts/Noto/NotoSansKR-Bold SDF"),
            new PackFont("zh-cn", "fonts/Noto/NotoSansSC-Regular SDF", "fonts/Noto/NotoSansSC-Bold SDF"),
            // Traditional Chinese reuses SC glyphs in-editor until a dedicated TC pack ships.
            new PackFont("zh-tw", "fonts/Noto/NotoSansSC-Regular SDF", "fonts/Noto/NotoSansSC-Bold SDF"),
            new PackFont("hi", "fonts/Noto/NotoSansDevanagari-Regular SDF", "fonts/Noto/NotoSansDevanagari-Bold SDF"),
            new PackFont("th", "fonts/Noto/NotoSansThai-Regular SDF", "fonts/Noto/NotoSansThai-Bold SDF")
        };

        private static AssetBundle _bundle;
        private static string _loadedLocale;
        private static bool _bootstrapped;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            EnsureInstalled(GameLocale.Current);
        }

        public static bool IsReady(string locale)
        {
            var normalized = GameLocale.Normalize(locale);
            return _bootstrapped && string.Equals(_loadedLocale, normalized, StringComparison.Ordinal);
        }

        public static bool EnsureInstalled(string locale)
        {
            var normalized = GameLocale.Normalize(locale);
            if (IsReady(normalized))
                return true;

            if (!TryPackName(normalized, out var packName))
            {
                ApplySubsetFallbacks();
                _loadedLocale = normalized;
                _bootstrapped = true;
                return true;
            }

            if (TryLoadBundle(packName) && ApplyPackFallbacks(normalized))
            {
                _loadedLocale = normalized;
                _bootstrapped = true;
                UIThemeConfig.InvalidateFontCache();
                return true;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            return false;
#else
            ApplySubsetFallbacks();
            _loadedLocale = normalized;
            _bootstrapped = true;
            return true;
#endif
        }

        public static async Task EnsureAsync(string locale)
        {
            var normalized = GameLocale.Normalize(locale);
            if (!TryPackName(normalized, out var packName))
            {
                EnsureInstalled(normalized);
                return;
            }

            if (TryLoadBundle(packName) && ApplyPackFallbacks(normalized))
            {
                _loadedLocale = normalized;
                _bootstrapped = true;
                UIThemeConfig.InvalidateFontCache();
                RefreshLabels();
                return;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            await DownloadPackAsync(packName);
            if (TryLoadBundle(packName) && ApplyPackFallbacks(normalized))
            {
                _loadedLocale = normalized;
                _bootstrapped = true;
                UIThemeConfig.InvalidateFontCache();
                RefreshLabels();
                return;
            }
#endif
            ApplySubsetFallbacks();
            _loadedLocale = normalized;
            _bootstrapped = true;
            UIThemeConfig.InvalidateFontCache();
            RefreshLabels();
        }

        private static bool TryLoadBundle(string packName)
        {
            if (_bundle != null && string.Equals(_bundle.name, packName, StringComparison.Ordinal))
                return true;

            var path = ResolveBundlePath(packName);
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return false;

            if (_bundle != null)
            {
                _bundle.Unload(false);
                _bundle = null;
            }

            _bundle = AssetBundle.LoadFromFile(path);
            return _bundle != null;
        }

        private static string ResolveBundlePath(string packName)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            var packPath = AndroidAssetPacks.GetAssetPackPath(packName);
            if (!string.IsNullOrEmpty(packPath))
            {
                var packed = Path.Combine(packPath, packName);
                if (File.Exists(packed))
                    return packed;

                var nested = Path.Combine(packPath, "assets", "fonts", packName);
                if (File.Exists(nested))
                    return nested;
            }

            var extracted = ExtractInstallTimePack(packName);
            if (!string.IsNullOrEmpty(extracted))
                return extracted;
#endif
            var streaming = Path.Combine(Application.streamingAssetsPath, "fontpacks", packName);
            if (File.Exists(streaming))
                return streaming;

            return null;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static string ExtractInstallTimePack(string packName)
        {
            var destination = Path.Combine(Application.persistentDataPath, "fontpacks", packName);
            if (File.Exists(destination))
                return destination;

            var assetPath = ReadInstallTimeAsset(packName);
            if (assetPath == null || assetPath.Length == 0)
                return null;

            Directory.CreateDirectory(Path.GetDirectoryName(destination));
            File.WriteAllBytes(destination, assetPath);
            return destination;
        }

        private static byte[] ReadInstallTimeAsset(string packName)
        {
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var assets = activity.Call<AndroidJavaObject>("getAssets"))
                {
                    var bytes = ReadAsset(assets, "fonts/" + packName);
                    if (bytes != null)
                        return bytes;
                    return ReadAsset(assets, packName);
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Language font pack is not on this install: " + exception.Message);
                return null;
            }
        }

        private static byte[] ReadAsset(AndroidJavaObject assets, string assetPath)
        {
            AndroidJavaObject stream = null;
            try
            {
                stream = assets.Call<AndroidJavaObject>("open", assetPath);
                using (var memory = new MemoryStream())
                {
                    var buffer = new byte[8192];
                    while (true)
                    {
                        var read = stream.Call<int>("read", buffer);
                        if (read <= 0)
                            break;
                        memory.Write(buffer, 0, read);
                    }

                    return memory.ToArray();
                }
            }
            catch (Exception)
            {
                return null;
            }
            finally
            {
                if (stream != null)
                {
                    stream.Call("close");
                    stream.Dispose();
                }
            }
        }
#endif

        private static bool ApplyPackFallbacks(string locale)
        {
            if (_bundle == null || !TryPackFontNames(locale, out var regularName, out var boldName))
                return false;

            var regular = _bundle.LoadAsset<TMP_FontAsset>(regularName);
            var bold = _bundle.LoadAsset<TMP_FontAsset>(boldName);
            if (regular == null)
                return false;

            if (bold != null)
                WireBold(regular, bold);

            var fallbacks = BuildFallbackList(locale, regular);
            ApplyFallbacks(fallbacks);
            return true;
        }

        private static void ApplySubsetFallbacks()
        {
            var fallbacks = new List<TMP_FontAsset>(SubsetFallbacks.Length);
            for (var i = 0; i < SubsetFallbacks.Length; i++)
            {
                var font = Resources.Load<TMP_FontAsset>(SubsetFallbacks[i].RegularResource);
                if (font != null)
                    fallbacks.Add(font);
            }

            ApplyFallbacks(fallbacks);
        }

        private static List<TMP_FontAsset> BuildFallbackList(string locale, TMP_FontAsset packRegular)
        {
            var fallbacks = new List<TMP_FontAsset>(SubsetFallbacks.Length);
            for (var i = 0; i < SubsetFallbacks.Length; i++)
            {
                if (string.Equals(SubsetFallbacks[i].Locale, locale, StringComparison.Ordinal))
                {
                    fallbacks.Add(packRegular);
                    continue;
                }

                var font = Resources.Load<TMP_FontAsset>(SubsetFallbacks[i].RegularResource);
                if (font != null)
                    fallbacks.Add(font);
            }

            return fallbacks;
        }

        private static void ApplyFallbacks(List<TMP_FontAsset> fallbacks)
        {
            for (var i = 0; i < NunitoPaths.Length; i++)
            {
                var nunito = Resources.Load<TMP_FontAsset>(NunitoPaths[i]);
                if (nunito == null)
                    continue;
                nunito.fallbackFontAssetTable = fallbacks;
            }
        }

        private static void WireBold(TMP_FontAsset regular, TMP_FontAsset bold)
        {
            var weights = regular.fontWeightTable;
            if (weights == null || weights.Length <= 7)
                return;

            var slot = weights[7];
            slot.regularTypeface = bold;
            weights[7] = slot;
        }

        private static void RefreshLabels()
        {
            var labels = UnityEngine.Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include);
            for (var i = 0; i < labels.Length; i++)
            {
                if (labels[i] != null)
                    labels[i].SetAllDirty();
            }
        }

        private static bool TryPackName(string locale, out string packName)
        {
            switch (locale)
            {
                case GameLocale.Japanese:
                    packName = "fonts_ja";
                    return true;
                case GameLocale.Korean:
                    packName = "fonts_ko";
                    return true;
                case GameLocale.ChineseSimplified:
                case GameLocale.ChineseTraditional:
                    packName = "fonts_zh";
                    return true;
                case GameLocale.Arabic:
                    packName = "fonts_ar";
                    return true;
                case GameLocale.Hindi:
                    packName = "fonts_hi";
                    return true;
                case GameLocale.Thai:
                    packName = "fonts_th";
                    return true;
                default:
                    packName = null;
                    return false;
            }
        }

        private static bool TryPackFontNames(string locale, out string regularName, out string boldName)
        {
            switch (locale)
            {
                case GameLocale.Japanese:
                    regularName = "NotoSansJP-Regular SDF";
                    boldName = "NotoSansJP-Bold SDF";
                    return true;
                case GameLocale.Korean:
                    regularName = "NotoSansKR-Regular SDF";
                    boldName = "NotoSansKR-Bold SDF";
                    return true;
                case GameLocale.ChineseSimplified:
                case GameLocale.ChineseTraditional:
                    regularName = "NotoSansSC-Regular SDF";
                    boldName = "NotoSansSC-Bold SDF";
                    return true;
                case GameLocale.Arabic:
                    regularName = "NotoSansArabic-Regular SDF";
                    boldName = "NotoSansArabic-Bold SDF";
                    return true;
                case GameLocale.Hindi:
                    regularName = "NotoSansDevanagari-Regular SDF";
                    boldName = "NotoSansDevanagari-Bold SDF";
                    return true;
                case GameLocale.Thai:
                    regularName = "NotoSansThai-Regular SDF";
                    boldName = "NotoSansThai-Bold SDF";
                    return true;
                default:
                    regularName = null;
                    boldName = null;
                    return false;
            }
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static Task DownloadPackAsync(string packName)
        {
            var completion = new TaskCompletionSource<bool>();
            AndroidAssetPacks.DownloadAssetPackAsync(new[] { packName }, state =>
            {
                if (state == null)
                    return;
                if (state.status == AndroidAssetPackStatus.Completed
                    || state.status == AndroidAssetPackStatus.Failed
                    || state.status == AndroidAssetPackStatus.Canceled)
                    completion.TrySetResult(state.status == AndroidAssetPackStatus.Completed);
            });
            return completion.Task;
        }
#endif

        private readonly struct PackFont
        {
            public readonly string Locale;
            public readonly string RegularResource;
            public readonly string BoldResource;

            public PackFont(string locale, string regularResource, string boldResource)
            {
                Locale = locale;
                RegularResource = regularResource;
                BoldResource = boldResource;
            }
        }
    }
}
