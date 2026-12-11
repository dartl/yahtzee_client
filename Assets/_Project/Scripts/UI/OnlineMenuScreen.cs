using UnityEngine;
using UnityEngine.UI;
using Yahtzee.Audio;
using Yahtzee.Localization;

namespace Yahtzee.UI
{
    public sealed class OnlineMenuScreen : UIScreen
    {
        public override ScreenType Type => ScreenType.OnlineMenu;

        private bool _built;
        private bool _rebuildQueued;
        private bool _rebuildGuard;

        private void OnEnable()
        {
            GameLocale.OnChanged += HandleLocaleChanged;
        }

        private void OnDisable()
        {
            GameLocale.OnChanged -= HandleLocaleChanged;
        }

        private void HandleLocaleChanged()
        {
            InvalidateBuilt();
        }

        /// <summary>Drop cached hub so the next Prewarm/Show rebuilds with current chrome.</summary>
        public void InvalidateBuilt()
        {
            _built = false;
            if (isActiveAndEnabled)
                _rebuildQueued = true;
        }

        public override void Show()
        {
            base.Show();
            var rect = (RectTransform)transform;
            UiFactory.EnsureScreenFillsCanvas(rect);
            UiFactory.ApplyOpaqueMenuBackground(rect);
            UiFactory.FitCanvas(GetComponentInParent<Canvas>());

            if (!_built)
                Prewarm();

            UiMotion.PopIn(transform);
        }

        /// <summary>Build the hub off the click path so Online Mode opens immediately.</summary>
        public void Prewarm()
        {
            if (_built || _rebuildGuard)
                return;

            Rebuild();
            _built = true;
            _rebuildQueued = false;
        }

        private void LateUpdate()
        {
            if (!_rebuildQueued)
                return;

            _rebuildQueued = false;
            if (!isActiveAndEnabled || _built)
                return;

            Prewarm();
        }

        private void Rebuild()
        {
            if (_rebuildGuard)
                return;

            _rebuildGuard = true;
            try
            {
                Build();
            }
            finally
            {
                _rebuildGuard = false;
            }
        }

        private void Build()
        {
            var shell = ModeHubFactory.Begin(
                transform,
                GameText.Get("ui.mode_hub.online_title"),
                GameText.Get("ui.mode_hub.online_subtitle"),
                ModeHubFactory.PageBgOnline,
                OpenTutorial,
                ReturnToMenu);

            var stack = ModeHubFactory.BeginCardStack(shell.Content);

            Wire(ModeHubFactory.AddPrimaryCard(stack, new ModeHubFactory.ModeCardSpec
            {
                Title = GameText.Get("ui.mode_hub.quick_title"),
                Description = GameText.Get("ui.mode_hub.quick_desc"),
                IconKey = ModeHubIcons.QuickPlay,
                Primary = true,
                IconBadgeBg = ModeHubFactory.PrimaryIconBadge,
                IconWidth = ModeHubIcons.PrimaryIconBox,
                IconHeight = ModeHubIcons.PrimaryIconBox,
                TitleTracking = 0.1758f,
                DescTracking = 0.0137f
            }), () => OpenQueue(false));

            Wire(ModeHubFactory.AddSecondaryCard(stack, new ModeHubFactory.ModeCardSpec
            {
                Title = GameText.Get("ui.mode_hub.ranked_title"),
                Description = GameText.Get("ui.mode_hub.ranked_desc"),
                IconKey = ModeHubIcons.Ranked,
                IconBadgeBg = ModeHubFactory.IconBlue,
                IconWidth = ModeHubIcons.SecondaryIconBox,
                IconHeight = ModeHubIcons.SecondaryIconBox,
                TitleTracking = 0.0176f,
                DescTracking = 0.0273f
            }), () => OpenQueue(true));

            Wire(ModeHubFactory.AddSecondaryCard(stack, new ModeHubFactory.ModeCardSpec
            {
                Title = GameText.Get("ui.mode_hub.tournament_title"),
                Description = GameText.Get("ui.mode_hub.tournament_desc"),
                IconKey = ModeHubIcons.Tournament,
                IconBadgeBg = ModeHubFactory.IconOrange,
                IconWidth = ModeHubIcons.SecondaryIconBox,
                IconHeight = ModeHubIcons.SecondaryIconBox,
                TitleTracking = 0.0879f,
                DescTracking = 0f
            }), OpenTournament);

            Wire(ModeHubFactory.AddSecondaryCard(stack, new ModeHubFactory.ModeCardSpec
            {
                Title = GameText.Get("ui.mode_hub.lobby_title"),
                Description = GameText.Get("ui.mode_hub.lobby_desc"),
                IconKey = ModeHubIcons.Lobby,
                IconBadgeBg = ModeHubFactory.IconGreen,
                IconWidth = ModeHubIcons.SecondaryIconBox,
                IconHeight = ModeHubIcons.SecondaryIconBox,
                TitleTracking = 0.0527f,
                DescTracking = 0.0273f
            }), OpenLobby);

            Wire(ModeHubFactory.AddSecondaryCard(stack, new ModeHubFactory.ModeCardSpec
            {
                Title = GameText.Get("ui.lobby.my_games"),
                Description = GameText.Get("ui.lobby.mode_async"),
                IconKey = ModeHubIcons.Lobby,
                IconBadgeBg = ModeHubFactory.IconBlue,
                IconWidth = ModeHubIcons.SecondaryIconBox,
                IconHeight = ModeHubIcons.SecondaryIconBox,
                TitleTracking = 0.04f,
                DescTracking = 0.02f
            }), OpenMyGames);

            Wire(ModeHubFactory.AddLeadersRow(shell.Content, null), OpenLeaders);
            Wire(shell.TutorialButton, OpenTutorial);
            Wire(shell.BackButton, ReturnToMenu);
            ModeHubFactory.Finalize(shell);
        }

        private static void Wire(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button == null || action == null)
                return;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(GameAudio.PlayUiClick);
            button.onClick.AddListener(action);
        }

        private static void OpenTutorial()
        {
            if (UIManager.Instance == null)
                return;

            GameplayScreen.PrepareTutorial();
            if (Yahtzee.Network.NetworkManager.Instance != null)
                Yahtzee.Network.NetworkManager.Instance.ForgetLocalMatch();

            UIManager.Instance.SwitchToScreen(ScreenType.Gameplay);
        }

        private static void OpenQueue(bool ranked)
        {
            if (UIManager.Instance == null)
                return;

            var screen = FindAnyObjectByType<MatchmakingScreen>(FindObjectsInactive.Include);
            if (screen != null)
                screen.Prepare(ranked);

            var controller = FindAnyObjectByType<MatchmakingControllerUI>(FindObjectsInactive.Include);
            if (controller != null)
                controller.Prepare(ranked);

            UIManager.Instance.SwitchToScreen(ScreenType.Matchmaking);
        }

        private static void OpenTournament()
        {
            if (UIManager.Instance == null)
                return;

            var screen = FindAnyObjectByType<MatchmakingScreen>(FindObjectsInactive.Include);
            if (screen != null)
                screen.PrepareTournament();

            var controller = FindAnyObjectByType<MatchmakingControllerUI>(FindObjectsInactive.Include);
            if (controller != null)
                controller.PrepareTournament();

            UIManager.Instance.SwitchToScreen(ScreenType.Matchmaking);
        }

        private static void OpenLobby()
        {
            if (UIManager.Instance != null)
                UIManager.Instance.SwitchToScreen(ScreenType.LobbyList);
        }

        private static void OpenMyGames()
        {
            if (UIManager.Instance != null)
                UIManager.Instance.SwitchToScreen(ScreenType.MyGames);
        }

        private static void OpenLeaders()
        {
            if (UIManager.Instance != null)
                UIManager.Instance.SwitchToScreen(ScreenType.Leaderboard);
        }

        private static void ReturnToMenu()
        {
            if (UIManager.Instance != null)
                UIManager.Instance.SwitchToScreen(ScreenType.MainMenu);
        }
    }
}
