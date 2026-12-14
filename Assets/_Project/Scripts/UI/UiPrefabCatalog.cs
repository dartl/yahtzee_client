using UnityEngine;

namespace Yahtzee.UI
{
    /// <summary>
    /// Runtime catalog of UI / world prefabs under Assets/Prefabs/UI.
    /// Loaded from Resources so factories can instantiate without Addressables.
    /// </summary>
    [CreateAssetMenu(fileName = "UiPrefabCatalog", menuName = "Yahtzee/UI Prefab Catalog")]
    public sealed class UiPrefabCatalog : ScriptableObject
    {
        public const string ResourcePath = "UI/UiPrefabCatalog";

        [Header("Controls")]
        public GameObject btnPrimary;
        public GameObject btnSecondary;
        public GameObject btnDestructive;
        public GameObject btnCommit;
        public GameObject btnHome;
        public GameObject btnRoll;
        public GameObject btnMenuRow;
        public GameObject btnMenuTile;
        public GameObject btnCoinsPlus;
        public GameObject labelTmp;
        public GameObject badgeScore;

        [Header("Mode hub (Online / Offline)")]
        public GameObject btnModeCardPrimary;
        public GameObject btnModeCardSecondary;
        public GameObject btnModeNavRow;
        public GameObject btnModeTutorial;
        public GameObject btnModeBackOutline;
        public GameObject btnModeNeutral;

        [Header("Lobby (list / create / password)")]
        [Tooltip("Blue hard-depth CTA (Create / Join / confirm). Text & icons set in code.")]
        public GameObject btnLobbyPrimary;
        [Tooltip("White hard-depth button (Refresh / Cancel). Text & icons set in code.")]
        public GameObject btnLobbyNeutral;
        public GameObject lobbyInputField;
        public GameObject lobbyPillToggle;
        public GameObject lobbyRoomRow;
        public GameObject lobbyPasswordCard;
        public GameObject leaderboardEntryRow;
        public GameObject leaderboardSelfCard;
        [Tooltip("Shared Settings volume slider (sound + music).")]
        public GameObject settingsVolumeSlider;

        [Header("Gameplay")]
        public GameObject scoreCell;
        public GameObject playerChip;
        public GameObject playerScoreStrip;
        public GameObject gameplayHeader;
        public GameObject gameplayFooter;
        public GameObject scorecard;

        [Header("Overlays")]
        public GameObject overlayCard;
        public GameObject overlayConnection;
        public GameObject botDifficultyModal;
        public GameObject turnHandoffModal;
        public GameObject toastNotification;

        [Header("Screens")]
        public GameObject screenMainMenu;
        public GameObject screenOnlineMenu;
        public GameObject screenOfflineMenu;
        public GameObject screenMatchmaking;
        public GameObject screenCustomLobby;
        public GameObject screenLobbyList;
        public GameObject screenLocalNetwork;
        public GameObject screenGameplay;
        public GameObject screenMatchResults;
        public GameObject screenSettings;
        public GameObject screenLeaderboard;
        public GameObject screenShop;
        public GameObject screenCustomization;
        public GameObject screenBannedOverlay;

        [Header("World (3D)")]
        public GameObject diceTrayClassic;

        private static UiPrefabCatalog _cached;

        public static UiPrefabCatalog Active
        {
            get
            {
                if (_cached != null)
                    return _cached;
                _cached = Resources.Load<UiPrefabCatalog>(ResourcePath);
                return _cached;
            }
        }

        public static void InvalidateCache()
        {
            _cached = null;
        }

        public GameObject GetScreenPrefab(ScreenType type)
        {
            switch (type)
            {
                case ScreenType.MainMenu: return screenMainMenu;
                case ScreenType.OnlineMenu: return screenOnlineMenu;
                case ScreenType.OfflineMenu: return screenOfflineMenu;
                case ScreenType.Matchmaking: return screenMatchmaking;
                case ScreenType.CustomLobby: return screenCustomLobby;
                case ScreenType.LobbyList: return screenLobbyList;
                case ScreenType.LocalNetwork: return screenLocalNetwork;
                case ScreenType.Gameplay: return screenGameplay;
                case ScreenType.MatchResults: return screenMatchResults;
                case ScreenType.Settings: return screenSettings;
                case ScreenType.Leaderboard: return screenLeaderboard;
                case ScreenType.Shop: return screenShop;
                case ScreenType.Customization: return screenCustomization;
                case ScreenType.BannedOverlay: return screenBannedOverlay;
                default: return null;
            }
        }
    }
}
