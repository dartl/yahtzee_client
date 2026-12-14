#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Yahtzee.UI;

namespace Yahtzee.Editor
{
    /// <summary>
    /// Ensures the Resources catalog points at Assets/Prefabs/UI after a rebuild / import.
    /// </summary>
    [InitializeOnLoad]
    public static class UiPrefabCatalogWire
    {
        private const string CatalogPath = "Assets/_Project/Resources/UI/UiPrefabCatalog.asset";

        static UiPrefabCatalogWire()
        {
            EditorApplication.delayCall += WireIfNeeded;
        }

        [MenuItem("Yahtzee/Prefabs/Place Classic Dice Tray In Scene")]
        public static void PlaceClassicTrayInScene()
        {
            var table = GameObject.Find("Table");
            if (table == null)
            {
                Debug.LogWarning("[UiPrefabCatalogWire] Table not found in the active scene.");
                return;
            }

            var existing = table.transform.Find("DiceTray_Classic");
            if (existing != null)
            {
                Selection.activeGameObject = existing.gameObject;
                Debug.Log("[UiPrefabCatalogWire] DiceTray_Classic already under Table.");
                return;
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Prefabs/UI/World/DiceTray_Classic.prefab");
            if (prefab == null)
            {
                Debug.LogError("[UiPrefabCatalogWire] Missing DiceTray_Classic prefab.");
                return;
            }

            var instance = PrefabUtility.InstantiatePrefab(prefab, table.transform) as GameObject;
            if (instance == null)
                return;

            instance.name = "DiceTray_Classic";
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;
            Undo.RegisterCreatedObjectUndo(instance, "Place Dice Tray Prefab");
            Selection.activeGameObject = instance;
            EditorSceneManager.MarkSceneDirty(table.scene);
            Debug.Log("[UiPrefabCatalogWire] Placed DiceTray_Classic under Table.");
        }

        [MenuItem("Yahtzee/Prefabs/Wire Prefab Catalog Refs")]
        public static void WireIfNeeded()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<UiPrefabCatalog>(CatalogPath);
            if (catalog == null)
                return;

            var dirty = false;
            dirty |= Assign(ref catalog.btnPrimary, "Assets/Prefabs/UI/Controls/BtnPrimary.prefab");
            dirty |= Assign(ref catalog.btnSecondary, "Assets/Prefabs/UI/Controls/BtnSecondary.prefab");
            dirty |= Assign(ref catalog.btnDestructive, "Assets/Prefabs/UI/Controls/BtnDestructive.prefab");
            dirty |= Assign(ref catalog.btnCommit, "Assets/Prefabs/UI/Controls/BtnCommit.prefab");
            dirty |= Assign(ref catalog.btnHome, "Assets/Prefabs/UI/Controls/BtnHome.prefab");
            dirty |= Assign(ref catalog.btnRoll, "Assets/Prefabs/UI/Controls/BtnRoll.prefab");
            dirty |= Assign(ref catalog.btnMenuRow, "Assets/Prefabs/UI/Controls/BtnMenuRow.prefab");
            dirty |= Assign(ref catalog.btnMenuTile, "Assets/Prefabs/UI/Controls/BtnMenuTile.prefab");
            dirty |= Assign(ref catalog.btnCoinsPlus, "Assets/Prefabs/UI/Controls/BtnCoinsPlus.prefab");
            dirty |= Assign(ref catalog.labelTmp, "Assets/Prefabs/UI/Controls/LabelTMP.prefab");
            dirty |= Assign(ref catalog.badgeScore, "Assets/Prefabs/UI/Controls/BadgeScore.prefab");
            dirty |= Assign(ref catalog.btnModeCardPrimary, "Assets/Prefabs/UI/Controls/BtnModeCardPrimary.prefab");
            dirty |= Assign(ref catalog.btnModeCardSecondary, "Assets/Prefabs/UI/Controls/BtnModeCardSecondary.prefab");
            dirty |= Assign(ref catalog.btnModeNavRow, "Assets/Prefabs/UI/Controls/BtnModeNavRow.prefab");
            dirty |= Assign(ref catalog.btnModeTutorial, "Assets/Prefabs/UI/Controls/BtnModeTutorial.prefab");
            dirty |= Assign(ref catalog.btnModeBackOutline, "Assets/Prefabs/UI/Controls/BtnModeBackOutline.prefab");
            dirty |= Assign(ref catalog.btnModeNeutral, "Assets/Prefabs/UI/Controls/BtnModeNeutral.prefab");
            dirty |= Assign(ref catalog.btnLobbyPrimary, "Assets/Prefabs/UI/Controls/BtnLobbyPrimary.prefab");
            dirty |= Assign(ref catalog.btnLobbyNeutral, "Assets/Prefabs/UI/Controls/BtnLobbyNeutral.prefab");
            dirty |= Assign(ref catalog.lobbyInputField, "Assets/Prefabs/UI/Controls/LobbyInputField.prefab");
            dirty |= Assign(ref catalog.lobbyPillToggle, "Assets/Prefabs/UI/Controls/LobbyPillToggle.prefab");
            dirty |= Assign(ref catalog.lobbyRoomRow, "Assets/Prefabs/UI/Controls/LobbyRoomRow.prefab");
            dirty |= Assign(ref catalog.lobbyPasswordCard, "Assets/Prefabs/UI/Controls/LobbyPasswordCard.prefab");
            dirty |= Assign(ref catalog.leaderboardEntryRow, "Assets/Prefabs/UI/Controls/LeaderboardEntryRow.prefab");
            dirty |= Assign(ref catalog.leaderboardSelfCard, "Assets/Prefabs/UI/Controls/LeaderboardSelfCard.prefab");
            dirty |= Assign(ref catalog.settingsVolumeSlider, "Assets/Prefabs/UI/Controls/SettingsVolumeSlider.prefab");
            dirty |= Assign(ref catalog.scoreCell, "Assets/Prefabs/UI/Gameplay/ScoreCell.prefab");
            dirty |= Assign(ref catalog.playerChip, "Assets/Prefabs/UI/Gameplay/PlayerChip.prefab");
            dirty |= Assign(ref catalog.playerScoreStrip, "Assets/Prefabs/UI/Gameplay/PlayerScoreStrip.prefab");
            dirty |= Assign(ref catalog.gameplayHeader, "Assets/Prefabs/UI/Gameplay/GameplayHeader.prefab");
            dirty |= Assign(ref catalog.gameplayFooter, "Assets/Prefabs/UI/Gameplay/GameplayFooter.prefab");
            dirty |= Assign(ref catalog.scorecard, "Assets/Prefabs/UI/Gameplay/Scorecard.prefab");
            dirty |= Assign(ref catalog.overlayCard, "Assets/Prefabs/UI/Overlays/OverlayCard.prefab");
            dirty |= Assign(ref catalog.overlayConnection, "Assets/Prefabs/UI/Overlays/OverlayConnection.prefab");
            dirty |= Assign(ref catalog.botDifficultyModal, "Assets/Prefabs/UI/Overlays/BotDifficultyModal.prefab");
            dirty |= Assign(ref catalog.turnHandoffModal, "Assets/Prefabs/UI/Overlays/TurnHandoffModal.prefab");
            dirty |= Assign(ref catalog.toastNotification, "Assets/Prefabs/UI/Overlays/ToastNotification.prefab");
            dirty |= Assign(ref catalog.diceTrayClassic, "Assets/Prefabs/UI/World/DiceTray_Classic.prefab");

            dirty |= Assign(ref catalog.screenMainMenu, "Assets/Prefabs/UI/Screens/Screen_MainMenu.prefab");
            dirty |= Assign(ref catalog.screenOnlineMenu, "Assets/Prefabs/UI/Screens/Screen_OnlineMenu.prefab");
            dirty |= Assign(ref catalog.screenOfflineMenu, "Assets/Prefabs/UI/Screens/Screen_OfflineMenu.prefab");
            dirty |= Assign(ref catalog.screenMatchmaking, "Assets/Prefabs/UI/Screens/Screen_Matchmaking.prefab");
            dirty |= Assign(ref catalog.screenCustomLobby, "Assets/Prefabs/UI/Screens/Screen_CustomLobby.prefab");
            dirty |= Assign(ref catalog.screenLobbyList, "Assets/Prefabs/UI/Screens/Screen_LobbyList.prefab");
            dirty |= Assign(ref catalog.screenLocalNetwork, "Assets/Prefabs/UI/Screens/Screen_LocalNetwork.prefab");
            dirty |= Assign(ref catalog.screenGameplay, "Assets/Prefabs/UI/Screens/Screen_Gameplay.prefab");
            dirty |= Assign(ref catalog.screenMatchResults, "Assets/Prefabs/UI/Screens/Screen_MatchResults.prefab");
            dirty |= Assign(ref catalog.screenSettings, "Assets/Prefabs/UI/Screens/Screen_Settings.prefab");
            dirty |= Assign(ref catalog.screenLeaderboard, "Assets/Prefabs/UI/Screens/Screen_Leaderboard.prefab");
            dirty |= Assign(ref catalog.screenShop, "Assets/Prefabs/UI/Screens/Screen_Shop.prefab");
            dirty |= Assign(ref catalog.screenCustomization, "Assets/Prefabs/UI/Screens/Screen_Customization.prefab");
            dirty |= Assign(ref catalog.screenBannedOverlay, "Assets/Prefabs/UI/Screens/Screen_BannedOverlay.prefab");

            if (!dirty)
                return;

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            UiPrefabCatalog.InvalidateCache();
            Debug.Log("[UiPrefabCatalogWire] Catalog refs wired to Assets/Prefabs/UI.");
        }

        private static bool Assign(ref GameObject field, string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null || field == prefab)
                return false;
            field = prefab;
            return true;
        }
    }
}
#endif
