using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Yahtzee.Core;
using Yahtzee.Feedback;
using Yahtzee.Localization;
using Yahtzee.Network;

namespace Yahtzee.UI
{
    public sealed class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        [SerializeField] private List<UIScreen> screens = new List<UIScreen>();

        private UIScreen _currentScreen;

        private bool _fontsReady;
        private bool _startRequested;
        private bool _bootStarted;

        private void Awake()
        {
            // Canvas scale in the scene is 0. Repair it before any screen lays out,
            // including the frames spent waiting for a language font pack.
            var canvas = GetComponentInParent<Canvas>();
            UiFactory.RepairCanvas(canvas);
            if (canvas != null && canvas.GetComponent<SafeAreaFit>() == null)
                canvas.gameObject.AddComponent<SafeAreaFit>();

            StartCoroutine(BootSequence());
        }

        private System.Collections.IEnumerator BootSequence()
        {
            // Paint the loading screen before screen creation and prewarm hitch the first frame.
            ShowBootLoading();
            yield return null;

            if (!LanguageFontPacks.EnsureInstalled(GameLocale.Current))
            {
                var load = LanguageFontPacks.EnsureAsync(GameLocale.Current);
                while (!load.IsCompleted)
                    yield return null;
            }

            BootUi();
        }

        private void ShowBootLoading()
        {
            UIThemeConfig.ResolveFromResources();
            GameText.Reload();
            var loading = EnsureLoadingScreen();
            HideSceneMenuUntilBoot();
            if (loading == null)
                return;

            loading.Show();
            loading.SetProgress(0.04f);
            _currentScreen = loading;
        }

        private void HideSceneMenuUntilBoot()
        {
            var canvas = GetComponentInParent<Canvas>();
            var root = canvas != null ? canvas.transform : transform;
            var menu = root.Find("Screen_MainMenu");
            if (menu != null && menu.gameObject.activeSelf)
                menu.gameObject.SetActive(false);
        }

        private LoadingScreen EnsureLoadingScreen()
        {
            if (screens == null)
                screens = new List<UIScreen>();

            for (var index = 0; index < screens.Count; index++)
            {
                if (screens[index] is LoadingScreen existing)
                    return existing;
            }

            var created = CreateRuntimeScreen<LoadingScreen>("Screen_Loading");
            screens.Add(created);
            return created;
        }

        private void BootUi()
        {
            if (_fontsReady)
                return;
            _fontsReady = true;
            // Resolve Classic Clean theme/skin configs before any UI/3D paint.
            UIThemeConfig.ResolveFromResources();
            BoardSkinConfig.ResolveFromResources();
            NeonVisualBootstrap.Ensure();
            DiceSkinApplier.ApplySaved();
            TableBoxSkinApplier.ApplySaved(null);
            GameText.Reload();
            GameLocale.OnChanged -= ApplyLocaleDirection;
            GameLocale.OnChanged += ApplyLocaleDirection;
            ApplyLocaleDirection();
            var canvas = GetComponentInParent<Canvas>();
            UiFactory.RepairCanvas(canvas);
            DicePhysicsController.EnsurePhysicsRaycaster();
            // Menu boot only: pose the shared 3D table once. Dice-zone rebuilds stay on GameplayScreen.
            GameplayScreen.ApplyMenuSceneCamera();
            EnsureMenuScenePresentation();

            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            Stretch(GetComponent<RectTransform>());
            RebindScreensFromCanvas();
            EnsureLoadingScreen();
            EnsureLocalNetworkScreen();
            EnsureLobbyListScreen();
            EnsureCustomLobbyScreen();
            EnsureMyGamesScreen();
            EnsureLeaderboardScreen();
            EnsureOnlineMenuScreen();
            EnsureOfflineMenuScreen();
            EnsureShopScreen();
            EnsureCustomizationScreen();
            EnsureMatchResultsScreen();
            EnsureSettingsScreen();
            EnsureCoreSceneScreens();
            FeedbackOverlay.Ensure(transform);
            Yahtzee.Audio.GameAudio.Ensure();
            StretchScreens();

            if (NetworkManager.Instance != null)
                _ = NetworkManager.Instance.RefreshServiceStatusAsync();

            if (_startRequested)
                ShowInitialScreen();
        }

        /// <summary>
        /// Rebuilds the serialized screen list from Canvas children.
        /// Survives prefab rebuilds that leave Missing references in the Inspector.
        /// </summary>
        private void RebindScreensFromCanvas()
        {
            if (screens == null)
                screens = new List<UIScreen>();

            for (var index = screens.Count - 1; index >= 0; index--)
            {
                if (screens[index] == null)
                    screens.RemoveAt(index);
            }

            var canvas = GetComponentInParent<Canvas>();
            var root = canvas != null ? canvas.transform : transform.parent;
            if (root == null)
                return;

            var found = root.GetComponentsInChildren<UIScreen>(true);
            for (var index = 0; index < found.Length; index++)
            {
                var screen = found[index];
                if (screen == null)
                    continue;

                // Prefer the first instance of each ScreenType; destroy accidental duplicates.
                var existing = FindScreen(screen.Type);
                if (existing == null)
                {
                    screens.Add(screen);
                    continue;
                }

                if (existing == screen)
                    continue;

                // Keep the one already registered; drop extras created by prefab rebuilds.
                if (screen.gameObject != existing.gameObject)
                    Destroy(screen.gameObject);
            }
        }

        private void EnsureCoreSceneScreens()
        {
            EnsureScreenPresent<MainMenuScreen>("Screen_MainMenu");
            EnsureScreenPresent<MatchmakingScreen>("Screen_Matchmaking");
            EnsureScreenPresent<GameplayScreen>("Screen_Gameplay");
            EnsureScreenPresent<BannedOverlayScreen>("Screen_BannedOverlay");
        }

        private static void EnsureMenuScenePresentation()
        {
            var camera = Camera.main;
            if (camera == null)
                return;
            if (camera.GetComponent<MenuScenePresentation>() == null)
                camera.gameObject.AddComponent<MenuScenePresentation>();
        }

        private void EnsureScreenPresent<T>(string name) where T : UIScreen
        {
            if (FindScreenByType<T>() != null)
                return;

            screens.Add(CreateRuntimeScreen<T>(name));
        }

        private UIScreen FindScreen(ScreenType type)
        {
            for (var index = 0; index < screens.Count; index++)
            {
                var screen = screens[index];
                if (screen != null && screen.Type == type)
                    return screen;
            }

            return null;
        }

        private T FindScreenByType<T>() where T : UIScreen
        {
            for (var index = 0; index < screens.Count; index++)
            {
                if (screens[index] is T typed)
                    return typed;
            }

            return null;
        }

        private void StretchScreens()
        {
            if (screens == null)
                return;

            for (var index = 0; index < screens.Count; index++)
            {
                var screen = screens[index];
                if (screen == null)
                    continue;

                Stretch(screen.transform as RectTransform);
            }
        }

        private static void Stretch(RectTransform rect)
        {
            if (rect == null)
                return;

            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
            rect.localScale = Vector3.one;
        }

        private void EnsureOnlineMenuScreen()
        {
            if (screens == null)
                screens = new List<UIScreen>();

            for (var index = 0; index < screens.Count; index++)
            {
                if (screens[index] is OnlineMenuScreen)
                    return;
            }

            screens.Add(CreateRuntimeScreen<OnlineMenuScreen>("Screen_OnlineMenu"));
        }

        private void EnsureOfflineMenuScreen()
        {
            if (screens == null)
                screens = new List<UIScreen>();

            for (var index = 0; index < screens.Count; index++)
            {
                if (screens[index] is OfflineMenuScreen)
                    return;
            }

            screens.Add(CreateRuntimeScreen<OfflineMenuScreen>("Screen_OfflineMenu"));
        }

        private void EnsureShopScreen()
        {
            if (screens == null)
                screens = new List<UIScreen>();

            for (var index = 0; index < screens.Count; index++)
            {
                if (screens[index] is ShopWindowController)
                    return;
            }

            screens.Add(CreateRuntimeScreen<ShopWindowController>("Screen_Shop"));
        }

        private void EnsureCustomizationScreen()
        {
            if (screens == null)
                screens = new List<UIScreen>();

            for (var index = 0; index < screens.Count; index++)
            {
                if (screens[index] is CustomizationWindowController)
                    return;
            }

            screens.Add(CreateRuntimeScreen<CustomizationWindowController>("Screen_Customization"));
        }

        private void EnsureMatchResultsScreen()
        {
            if (screens == null)
                screens = new List<UIScreen>();

            for (var index = 0; index < screens.Count; index++)
            {
                if (screens[index] is MatchResultsScreen)
                    return;
            }

            screens.Add(CreateRuntimeScreen<MatchResultsScreen>("Screen_MatchResults"));
        }

        private void EnsureSettingsScreen()
        {
            if (screens == null)
                screens = new List<UIScreen>();

            for (var index = 0; index < screens.Count; index++)
            {
                if (screens[index] is SettingsScreen)
                    return;
            }

            screens.Add(CreateRuntimeScreen<SettingsScreen>("Screen_Settings"));
        }

        private void EnsureLeaderboardScreen()
        {
            if (screens == null)
                screens = new List<UIScreen>();

            for (var index = 0; index < screens.Count; index++)
            {
                if (screens[index] is LeaderboardScreen)
                    return;
            }

            screens.Add(CreateRuntimeScreen<LeaderboardScreen>("Screen_Leaderboard"));
        }

        private void EnsureLobbyListScreen()
        {
            if (screens == null)
                screens = new List<UIScreen>();

            for (var index = 0; index < screens.Count; index++)
            {
                if (screens[index] is LobbyListScreen)
                    return;
            }

            screens.Add(CreateRuntimeScreen<LobbyListScreen>("Screen_LobbyList"));
        }

        private void EnsureCustomLobbyScreen()
        {
            if (screens == null)
                screens = new List<UIScreen>();

            for (var index = 0; index < screens.Count; index++)
            {
                if (screens[index] is CustomLobbyScreen)
                    return;
            }

            screens.Add(CreateRuntimeScreen<CustomLobbyScreen>("Screen_CustomLobby"));
        }

        private void EnsureMyGamesScreen()
        {
            if (screens == null)
                screens = new List<UIScreen>();

            for (var index = 0; index < screens.Count; index++)
            {
                if (screens[index] is MyGamesScreen)
                    return;
            }

            screens.Add(CreateRuntimeScreen<MyGamesScreen>("Screen_MyGames"));
        }

        private void EnsureLocalNetworkScreen()
        {
            if (screens == null)
                screens = new List<UIScreen>();

            for (var index = 0; index < screens.Count; index++)
            {
                if (screens[index] is LocalNetworkScreen)
                    return;
            }

            screens.Add(CreateRuntimeScreen<LocalNetworkScreen>("Screen_LocalNetwork"));
        }

        private T CreateRuntimeScreen<T>(string name) where T : UIScreen
        {
            var parent = transform;
            var canvas = GetComponentInParent<Canvas>();
            if (canvas != null)
                parent = canvas.transform;

            var catalog = UiPrefabCatalog.Active;
            GameObject screenObject = null;
            if (catalog != null)
            {
                // Prefer the matching screen prefab when available.
                GameObject prefab = null;
                if (typeof(T) == typeof(OnlineMenuScreen)) prefab = catalog.screenOnlineMenu;
                else if (typeof(T) == typeof(OfflineMenuScreen)) prefab = catalog.screenOfflineMenu;
                else if (typeof(T) == typeof(LobbyListScreen)) prefab = catalog.screenLobbyList;
                else if (typeof(T) == typeof(LeaderboardScreen)) prefab = catalog.screenLeaderboard;
                else if (typeof(T) == typeof(ShopWindowController)) prefab = catalog.screenShop;
                else if (typeof(T) == typeof(CustomizationWindowController)) prefab = catalog.screenCustomization;
                else if (typeof(T) == typeof(MatchResultsScreen)) prefab = catalog.screenMatchResults;
                else if (typeof(T) == typeof(SettingsScreen)) prefab = catalog.screenSettings;
                else if (typeof(T) == typeof(CustomLobbyScreen)) prefab = catalog.screenCustomLobby;
                else if (typeof(T) == typeof(LocalNetworkScreen)) prefab = catalog.screenLocalNetwork;
                else if (typeof(T) == typeof(MatchmakingScreen)) prefab = catalog.screenMatchmaking;

                if (prefab != null)
                {
                    // Stay inactive until Show — avoids Selectable registry churn at boot.
                    screenObject = UiFactory.InstantiateControl(prefab, parent, name, activate: false);
                    Stretch(screenObject.GetComponent<RectTransform>());
                    var typed = screenObject.GetComponent<T>();
                    if (typed != null)
                        return typed;
                    typed = screenObject.AddComponent<T>();
                    return typed;
                }
            }

            screenObject = new GameObject(name, typeof(RectTransform));
            screenObject.layer = gameObject.layer;
            screenObject.SetActive(false);
            screenObject.transform.SetParent(parent, false);
            Stretch(screenObject.GetComponent<RectTransform>());
            return screenObject.AddComponent<T>();
        }

        private void OnEnable()
        {
            NetworkManager.OnUserBanned += HandleUserBanned;
            NetworkManager.OnConnectionLost += HandleConnectionLost;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
#endif
        }

        private void OnDisable()
        {
            NetworkManager.OnUserBanned -= HandleUserBanned;
            NetworkManager.OnConnectionLost -= HandleConnectionLost;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.playModeStateChanged -= HandlePlayModeStateChanged;
#endif
            // Hierarchy teardown disables children first; neutralize while we still can.
            UiFactory.NeutralizeSelectableRegistry();
        }

#if UNITY_EDITOR
        private static void HandlePlayModeStateChanged(UnityEditor.PlayModeStateChange state)
        {
            // ExitingEditMode = entering Play; ExitingPlayMode = leaving Play.
            // Must neutralize BEFORE Unity mass-disables Selectables or OnDisable IndexOutOfRanges.
            if (state == UnityEditor.PlayModeStateChange.ExitingEditMode
                || state == UnityEditor.PlayModeStateChange.ExitingPlayMode)
                UiFactory.NeutralizeSelectableRegistry();
        }
#endif

        private void Start()
        {
            _startRequested = true;
            if (!_fontsReady)
                return;

            ShowInitialScreen();
        }

        private void ShowInitialScreen()
        {
            if (!string.IsNullOrEmpty(NetworkManager.LastBanReason))
            {
                HandleUserBanned(NetworkManager.LastBanReason);
                return;
            }

            if (_bootStarted)
                return;

            _bootStarted = true;
            var loading = EnsureLoadingScreen();
            SwitchToScreen(ScreenType.Loading);
            if (loading != null)
                loading.SetProgress(0.08f);
            StartCoroutine(FinishBoot(loading));
        }

        private IEnumerator FinishBoot(LoadingScreen loading)
        {
            var started = Time.unscaledTime;
            yield return PrewarmModeHubs(loading);

            // Keep the indicator on screen long enough to read, even when prewarm is quick.
            while (Time.unscaledTime - started < 0.8f)
                yield return null;

            if (loading != null)
                loading.SetProgress(1f);
            yield return null;

            if (!string.IsNullOrEmpty(NetworkManager.LastBanReason))
            {
                HandleUserBanned(NetworkManager.LastBanReason);
                yield break;
            }

            SwitchToScreen(ScreenType.MainMenu);
        }

        /// <summary>
        /// Build Online/Offline hubs while the player is on Main Menu so the first
        /// submenu open does not hitch on Instantiates / Resources / layout.
        /// </summary>
        private IEnumerator PrewarmModeHubs(LoadingScreen loading)
        {
            yield return null;
            UiFactory.PreloadMenuIcons();
            ModeHubIcons.PreloadHubSet();
            SetBootProgress(loading, 0.16f);
            yield return null;

            var online = GetScreen<OnlineMenuScreen>();
            if (online != null)
                online.Prewarm();
            SetBootProgress(loading, 0.28f);
            yield return null;

            var offline = GetScreen<OfflineMenuScreen>();
            if (offline != null)
                offline.Prewarm();
            SetBootProgress(loading, 0.4f);
            yield return null;

            // Offline→Gameplay entry: bot difficulty / handoff / pass panel off the click frame.
            var gameplay = GetScreen<GameplayScreen>();
            if (gameplay != null)
                gameplay.PrewarmLocalOverlays();
            SetBootProgress(loading, 0.52f);
            yield return null;

            if (offline != null)
                offline.PrewarmPassPanel();
            SetBootProgress(loading, 0.62f);
            yield return null;

            // Online mode destinations — UI chrome only, no queue/API calls.
            var matchmaking = GetScreen<MatchmakingScreen>();
            if (matchmaking != null)
                matchmaking.Prewarm();
            else
                GetScreen<MatchmakingControllerUI>()?.Prewarm();
            SetBootProgress(loading, 0.72f);
            yield return null;

            GetScreen<LobbyListScreen>()?.Prewarm();
            SetBootProgress(loading, 0.8f);
            yield return null;
            GetScreen<LeaderboardScreen>()?.Prewarm();
            SetBootProgress(loading, 0.88f);
            yield return null;
            GetScreen<CustomLobbyScreen>()?.Prewarm();
            GetScreen<MyGamesScreen>()?.Prewarm();
            SetBootProgress(loading, 0.96f);
        }

        private static void SetBootProgress(LoadingScreen loading, float progress)
        {
            if (loading != null)
                loading.SetProgress(progress);
        }

        private void OnDestroy()
        {
            // Play Mode exit destroys UI before/while Selectable.OnDisable runs — neutralize first.
            UiFactory.NeutralizeSelectableRegistry();

            if (Instance == this)
                Instance = null;
        }

        private void OnApplicationQuit()
        {
            UiFactory.NeutralizeSelectableRegistry();
        }

        public T GetScreen<T>() where T : UIScreen
        {
            for (var index = 0; index < screens.Count; index++)
            {
                if (screens[index] is T typed)
                    return typed;
            }

            return null;
        }

        public void SwitchToScreen(ScreenType type)
        {
            // Last-chance rebind if Inspector refs were cleared (e.g. prefab library rebuild).
            var selected = FindScreen(type);
            if (selected == null)
            {
                RebindScreensFromCanvas();
                selected = FindScreen(type);
            }

            if (selected == null)
            {
                Debug.LogError("Экран не назначен в UIManager: " + type);
                return;
            }

            if (_currentScreen == selected && selected.gameObject.activeSelf)
                return;

            // Heal uGUI Selectable registry once per transition (Hide skips a second sanitize).
            UiFactory.SanitizeSelectableRegistry();

            // One screen at a time. Prewarm and the loading screen can leave siblings active,
            // and those leftovers would otherwise cover the screen being opened.
            for (var index = 0; index < screens.Count; index++)
            {
                var screen = screens[index];
                if (screen != null && screen != selected && screen.gameObject.activeSelf)
                    screen.Hide(sanitizeRegistry: false);
            }

            // Shared canvas: gameplay sets Pilot 375×840; every other screen expects menu 1080.
            if (type != ScreenType.Gameplay)
                UiFactory.FitCanvas(selected.GetComponentInParent<Canvas>());

            selected.Show();
            _currentScreen = selected;
        }

        private void HandleUserBanned(string reason)
        {
            for (var index = 0; index < screens.Count; index++)
            {
                if (screens[index] is BannedOverlayScreen overlay)
                    overlay.SetReason(reason);
            }

            SwitchToScreen(ScreenType.BannedOverlay);
        }

        private void HandleConnectionLost()
        {
            if (!string.IsNullOrEmpty(NetworkManager.LastBanReason))
                return;

            // Match already ended / forgotten — don't yank results or flash reconnect UI.
            if (NetworkManager.Instance == null || !NetworkManager.Instance.ActiveMatchId.HasValue)
                return;

            SwitchToScreen(ScreenType.MainMenu);
        }

        private static void ApplyLocaleDirection()
        {
            var rtl = GameLocale.IsRightToLeft;
            var labels = UnityEngine.Object.FindObjectsByType<TMPro.TextMeshProUGUI>(FindObjectsInactive.Include);
            for (var i = 0; i < labels.Length; i++)
            {
                if (labels[i] != null)
                    labels[i].isRightToLeftText = rtl;
            }
        }
    }
}
