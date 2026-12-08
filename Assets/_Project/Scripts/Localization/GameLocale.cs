using System;
using UnityEngine;

namespace Yahtzee.Localization
{
    public static class GameLocale
    {
        public const string Russian = "ru";
        public const string English = "en";
        public const string Spanish = "es";
        public const string PortugueseBrazil = "pt-br";
        public const string Indonesian = "id";
        public const string German = "de";
        public const string French = "fr";
        public const string Japanese = "ja";
        public const string Korean = "ko";
        public const string Turkish = "tr";
        public const string Arabic = "ar";
        public const string ChineseSimplified = "zh-cn";
        public const string Hindi = "hi";

        private const string PrefKey = "yahtzee.locale";

        private static string _current;

        public static event Action OnChanged;

        public static string Current
        {
            get
            {
                if (!string.IsNullOrEmpty(_current))
                    return _current;

                _current = ResolveInitial();
                return _current;
            }
        }

        public static bool IsRightToLeft =>
            string.Equals(Current, Arabic, StringComparison.Ordinal);

        public static void Set(string locale)
        {
            var normalized = Normalize(locale);
            if (string.Equals(_current, normalized, StringComparison.Ordinal))
                return;

            _current = normalized;
            PlayerPrefs.SetString(PrefKey, normalized);
            PlayerPrefs.Save();
            GameText.Reload();
            OnChanged?.Invoke();
        }

        public static string Normalize(string locale)
        {
            if (string.IsNullOrWhiteSpace(locale))
                return Russian;

            locale = locale.Trim().ToLowerInvariant().Replace('_', '-');

            if (locale.StartsWith("en", StringComparison.Ordinal))
                return English;
            if (locale.StartsWith("es", StringComparison.Ordinal))
                return Spanish;
            if (locale.StartsWith("pt", StringComparison.Ordinal))
                return PortugueseBrazil;
            if (locale.StartsWith("id", StringComparison.Ordinal) || locale.StartsWith("in", StringComparison.Ordinal))
                return Indonesian;
            if (locale.StartsWith("de", StringComparison.Ordinal))
                return German;
            if (locale.StartsWith("fr", StringComparison.Ordinal))
                return French;
            if (locale.StartsWith("ja", StringComparison.Ordinal))
                return Japanese;
            if (locale.StartsWith("ko", StringComparison.Ordinal))
                return Korean;
            if (locale.StartsWith("tr", StringComparison.Ordinal))
                return Turkish;
            if (locale.StartsWith("ar", StringComparison.Ordinal))
                return Arabic;
            if (locale.StartsWith("zh", StringComparison.Ordinal))
                return ChineseSimplified;
            if (locale.StartsWith("hi", StringComparison.Ordinal))
                return Hindi;
            if (locale.StartsWith("ru", StringComparison.Ordinal))
                return Russian;

            return Russian;
        }

        private static string ResolveInitial()
        {
            if (PlayerPrefs.HasKey(PrefKey))
                return Normalize(PlayerPrefs.GetString(PrefKey));

            switch (Application.systemLanguage)
            {
                case SystemLanguage.English:
                    return English;
                case SystemLanguage.Spanish:
                    return Spanish;
                case SystemLanguage.Portuguese:
                    return PortugueseBrazil;
                case SystemLanguage.Indonesian:
                    return Indonesian;
                case SystemLanguage.German:
                    return German;
                case SystemLanguage.French:
                    return French;
                case SystemLanguage.Japanese:
                    return Japanese;
                case SystemLanguage.Korean:
                    return Korean;
                case SystemLanguage.Turkish:
                    return Turkish;
                case SystemLanguage.Arabic:
                    return Arabic;
                case SystemLanguage.ChineseSimplified:
                case SystemLanguage.Chinese:
                    return ChineseSimplified;
                case SystemLanguage.Russian:
                    return Russian;
                default:
                    // Hindi is not in older SystemLanguage enums on all Unity versions.
                    return English;
            }
        }
    }
}
