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
        public const string ChineseTraditional = "zh-tw";
        public const string Hindi = "hi";
        public const string Swedish = "sv";
        public const string Danish = "da";
        public const string Norwegian = "nb";
        public const string Italian = "it";
        public const string Polish = "pl";
        public const string Vietnamese = "vi";
        public const string Thai = "th";

        private const string PrefKey = "yahtzee.locale";

        private static string _current;

        /// <summary>Selectable languages for Settings. Picker order is English name, selected locale first.</summary>
        public static readonly Option[] Supported = new[]
        {
            new Option(Russian, "Russian", "Русский"),
            new Option(English, "English", "English"),
            new Option(Spanish, "Spanish", "Español"),
            new Option(PortugueseBrazil, "Portuguese", "Português (Brasil)"),
            new Option(Indonesian, "Indonesian", "Bahasa Indonesia"),
            new Option(German, "German", "Deutsch"),
            new Option(French, "French", "Français"),
            new Option(Turkish, "Turkish", "Türkçe"),
            new Option(Italian, "Italian", "Italiano"),
            new Option(Polish, "Polish", "Polski"),
            new Option(Swedish, "Swedish", "Svenska"),
            new Option(Danish, "Danish", "Dansk"),
            new Option(Norwegian, "Norwegian", "Norsk"),
            new Option(Japanese, "Japanese", "日本語"),
            new Option(Korean, "Korean", "한국어"),
            new Option(Arabic, "Arabic", "العربية"),
            new Option(ChineseSimplified, "Chinese (Simplified)", "简体中文"),
            new Option(ChineseTraditional, "Chinese (Traditional)", "繁體中文"),
            new Option(Hindi, "Hindi", "हिन्दी"),
            new Option(Vietnamese, "Vietnamese", "Tiếng Việt"),
            new Option(Thai, "Thai", "ไทย"),
        };

        public static event Action OnChanged;

        public readonly struct Option
        {
            public readonly string Code;
            public readonly string EnglishName;
            public readonly string NativeName;

            public Option(string code, string englishName, string nativeName)
            {
                Code = code;
                EnglishName = englishName;
                NativeName = nativeName;
            }

            public string PickerLabel => EnglishName + " (" + NativeName + ")";
        }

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

        public static string CurrentNativeName => GetNativeName(Current);

        public static string GetNativeName(string locale)
        {
            var code = Normalize(locale);
            for (var i = 0; i < Supported.Length; i++)
            {
                if (string.Equals(Supported[i].Code, code, StringComparison.Ordinal))
                    return Supported[i].NativeName;
            }

            return code;
        }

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
            // Traditional before generic zh (zh-tw / zh-hant / zh-hk).
            if (locale.StartsWith("zh-tw", StringComparison.Ordinal)
                || locale.StartsWith("zh-hant", StringComparison.Ordinal)
                || locale.StartsWith("zh-hk", StringComparison.Ordinal)
                || locale.StartsWith("zh-mo", StringComparison.Ordinal))
                return ChineseTraditional;
            if (locale.StartsWith("zh", StringComparison.Ordinal))
                return ChineseSimplified;
            if (locale.StartsWith("hi", StringComparison.Ordinal))
                return Hindi;
            if (locale.StartsWith("sv", StringComparison.Ordinal))
                return Swedish;
            if (locale.StartsWith("da", StringComparison.Ordinal))
                return Danish;
            if (locale.StartsWith("nb", StringComparison.Ordinal)
                || locale.StartsWith("nn", StringComparison.Ordinal)
                || locale.StartsWith("no", StringComparison.Ordinal))
                return Norwegian;
            if (locale.StartsWith("it", StringComparison.Ordinal))
                return Italian;
            if (locale.StartsWith("pl", StringComparison.Ordinal))
                return Polish;
            if (locale.StartsWith("vi", StringComparison.Ordinal))
                return Vietnamese;
            if (locale.StartsWith("th", StringComparison.Ordinal))
                return Thai;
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
                case SystemLanguage.ChineseTraditional:
                    return ChineseTraditional;
                case SystemLanguage.ChineseSimplified:
                case SystemLanguage.Chinese:
                    return ChineseSimplified;
                case SystemLanguage.Swedish:
                    return Swedish;
                case SystemLanguage.Danish:
                    return Danish;
                case SystemLanguage.Norwegian:
                    return Norwegian;
                case SystemLanguage.Italian:
                    return Italian;
                case SystemLanguage.Polish:
                    return Polish;
                case SystemLanguage.Vietnamese:
                    return Vietnamese;
                case SystemLanguage.Thai:
                    return Thai;
                case SystemLanguage.Russian:
                    return Russian;
                default:
                    return English;
            }
        }
    }
}
