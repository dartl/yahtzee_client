using System.Collections.Generic;
using UnityEngine;

namespace Yahtzee.UI
{
    /// <summary>
    /// Resources paths and design-unit sizes for Online/Offline mode hub icons (PNG @3x).
    /// Icon Image uses a square box + preserveAspect so glyphs never squash.
    /// </summary>
    public static class ModeHubIcons
    {
        public const string Root = "UI/Game/Icons/";

        public const string QuickPlay = Root + "mode_main";
        public const string Ranked = Root + "mode_raiting";
        public const string Tournament = Root + "mode_touranament";
        public const string Lobby = Root + "mode_lobby";
        public const string Bot = Root + "bot";
        public const string PassAndPlay = Root + "mode_one_phone";
        public const string Wifi = Root + "mode_wifi";
        public const string Bluetooth = Root + "mode_bluetooth";
        public const string Tutorial = Root + "training";
        public const string Leaders = Root + "leaderboard";

        /// <summary>Square icon box inside primary 64px badge.</summary>
        public const float PrimaryIconBox = 28f;

        /// <summary>Square icon box inside secondary 56px badge.</summary>
        public const float SecondaryIconBox = 28f;

        /// <summary>Tutorial chip glyph.</summary>
        public const float TutorialIconBox = 32f;

        /// <summary>Square icon box inside leaders 40px badge.</summary>
        public const float LeadersIconBox = 20f;

        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        private static readonly string[] HubPaths =
        {
            QuickPlay,
            Ranked,
            Tournament,
            Lobby,
            Bot,
            PassAndPlay,
            Wifi,
            Bluetooth,
            Tutorial,
            Leaders
        };

        public static Sprite Load(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath))
                return null;

            if (Cache.TryGetValue(resourcePath, out var cached) && cached != null)
                return cached;

            Sprite sprite = null;
            var sprites = Resources.LoadAll<Sprite>(resourcePath);
            if (sprites != null && sprites.Length > 0 && sprites[0] != null)
                sprite = sprites[0];
            if (sprite == null)
                sprite = Resources.Load<Sprite>(resourcePath);

            if (sprite != null)
                Cache[resourcePath] = sprite;

            return sprite;
        }

        /// <summary>Warm icon Resources so first Mode Hub open does not hitch on LoadAll.</summary>
        public static void PreloadHubSet()
        {
            for (var index = 0; index < HubPaths.Length; index++)
                Load(HubPaths[index]);
        }
    }
}
