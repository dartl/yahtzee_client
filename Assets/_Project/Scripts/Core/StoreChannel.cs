using UnityEngine;

namespace Yahtzee.Core
{
    /// <summary>
    /// Distribution store for this build. Android alone does not say Google Play or VK.
    /// Set YahtzeeConfig.storeChannel, or a YAHTZEE_STORE_* scripting define, before the store build.
    /// </summary>
    public static class StoreChannel
    {
        public static string Current
        {
            get
            {
                var configured = YahtzeeConfig.Current != null ? YahtzeeConfig.Current.StoreChannel : string.Empty;
                if (IsSlug(configured))
                    return configured;

#if YAHTZEE_STORE_GOOGLE_PLAY
                return "google_play";
#elif YAHTZEE_STORE_APP_STORE
                return "app_store";
#elif YAHTZEE_STORE_RUSTORE
                return "rustore";
#elif YAHTZEE_STORE_HUAWEI
                return "huawei";
#elif YAHTZEE_STORE_SAMSUNG
                return "samsung";
#elif YAHTZEE_STORE_VK
                return "vk";
#elif YAHTZEE_STORE_STEAM
                return "steam";
#elif YAHTZEE_STORE_WEB
                return "web";
#endif

                if (Application.isEditor)
                    return "editor";

                switch (Application.platform)
                {
                    case RuntimePlatform.IPhonePlayer:
                        return "app_store";
                    case RuntimePlatform.WebGLPlayer:
                        return "web";
                    case RuntimePlatform.Android:
                        return "android";
                    default:
                        return "pc";
                }
            }
        }

        private static bool IsSlug(string value)
        {
            if (string.IsNullOrEmpty(value) || value.Length > 32)
                return false;

            for (var i = 0; i < value.Length; i++)
            {
                var c = value[i];
                var ok = (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_';
                if (!ok)
                    return false;
            }

            return true;
        }
    }
}
