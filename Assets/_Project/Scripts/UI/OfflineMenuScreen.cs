using UnityEngine;
using UnityEngine.UI;
using Yahtzee.Audio;
using Yahtzee.Core;
using Yahtzee.Localization;
using Yahtzee.Network;

namespace Yahtzee.UI
{
    public sealed class OfflineMenuScreen : UIScreen
    {
        public override ScreenType Type => ScreenType.OfflineMenu;

        private bool _built;
        private bool _rebuildQueued;
        private bool _rebuildGuard;
        private GameObject _passPanel;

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
            _built = false;
            _passPanel = null;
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
                _rebuildQueued = true;

            if (_passPanel != null)
                HidePassPanel(_passPanel);

            UiMotion.PopIn(transform);
        }

        private void LateUpdate()
        {
            if (!_rebuildQueued)
                return;

            _rebuildQueued = false;
            if (!isActiveAndEnabled || _built)
                return;

            Rebuild();
            _built = true;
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
                GameText.Get("ui.mode_hub.offline_title"),
                GameText.Get("ui.mode_hub.offline_subtitle"),
                ModeHubFactory.PageBgOffline,
                OpenTutorial,
                ReturnToMenu);

            Wire(ModeHubFactory.AddPrimaryCard(shell.Content, new ModeHubFactory.ModeCardSpec
            {
                Title = GameText.Get("ui.mode_hub.bot_title"),
                Description = GameText.Get("ui.mode_hub.bot_desc"),
                IconKey = ModeHubIcons.Bot,
                Primary = true,
                IconBadgeBg = ModeHubFactory.PrimaryIconBadge,
                IconWidth = ModeHubIcons.PrimaryIconBox,
                IconHeight = ModeHubIcons.PrimaryIconBox,
                TitleTracking = 0.1758f,
                DescTracking = 0.0137f
            }), OpenBot);

            var stack = ModeHubFactory.BeginCardStack(shell.Content);

            Wire(ModeHubFactory.AddSecondaryCard(stack, new ModeHubFactory.ModeCardSpec
            {
                Title = GameText.Get("ui.mode_hub.pass_title"),
                Description = GameText.Get("ui.mode_hub.pass_desc"),
                IconKey = ModeHubIcons.PassAndPlay,
                IconBadgeBg = ModeHubFactory.IconBlue,
                IconWidth = ModeHubIcons.SecondaryIconBox,
                IconHeight = ModeHubIcons.SecondaryIconBox,
                TitleTracking = 0.0176f,
                DescTracking = 0.0273f
            }), OpenPassPanel);

            Wire(ModeHubFactory.AddSecondaryCard(stack, new ModeHubFactory.ModeCardSpec
            {
                Title = GameText.Get("ui.mode_hub.wifi_title"),
                Description = GameText.Get("ui.mode_hub.wifi_desc"),
                IconKey = ModeHubIcons.Wifi,
                IconBadgeBg = ModeHubFactory.IconGreen,
                IconWidth = ModeHubIcons.SecondaryIconBox,
                IconHeight = ModeHubIcons.SecondaryIconBox,
                TitleTracking = 0.0879f,
                DescTracking = 0f
            }), () => OpenTable(false));

            if (BluetoothNetworkManager.IsSupported)
            {
                Wire(ModeHubFactory.AddSecondaryCard(stack, new ModeHubFactory.ModeCardSpec
                {
                    Title = GameText.Get("ui.mode_hub.bluetooth_title"),
                    Description = GameText.Get("ui.mode_hub.bluetooth_desc"),
                    IconKey = ModeHubIcons.Bluetooth,
                    IconBadgeBg = ModeHubFactory.IconYellow,
                    IconWidth = ModeHubIcons.SecondaryIconBox,
                    IconHeight = ModeHubIcons.SecondaryIconBox,
                    TitleTracking = 0.0527f,
                    DescTracking = 0.0273f
                }), () => OpenTable(true));
            }

            Wire(shell.TutorialButton, OpenTutorial);
            Wire(shell.BackButton, ReturnToMenu);
            ModeHubFactory.Finalize(shell);

            _passPanel = CreatePassPanel();
        }

        private static void Wire(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button == null || action == null)
                return;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(GameAudio.PlayUiClick);
            button.onClick.AddListener(action);
        }

        private void OpenTutorial()
        {
            if (UIManager.Instance == null)
                return;

            GameplayScreen.PrepareTutorial();
            if (NetworkManager.Instance != null)
                NetworkManager.Instance.ForgetLocalMatch();

            UIManager.Instance.SwitchToScreen(ScreenType.Gameplay);
        }

        private void OpenBot()
        {
            if (UIManager.Instance == null)
                return;

            GameplayScreen.DiscardLocalSessions();
            if (NetworkManager.Instance != null)
                NetworkManager.Instance.ForgetLocalMatch();

            GameplayScreen.PrepareBotChoice();
            UIManager.Instance.SwitchToScreen(ScreenType.Gameplay);
        }

        private void OpenPassPanel()
        {
            if (_passPanel == null)
                return;

            _passPanel.SetActive(true);
            _passPanel.transform.SetAsLastSibling();
        }

        private static void OpenTable(bool bluetooth)
        {
            if (UIManager.Instance == null)
                return;

            GameplayScreen.DiscardLocalSessions();
            if (NetworkManager.Instance != null)
                NetworkManager.Instance.ForgetLocalMatch();

            var screen = FindAnyObjectByType<LocalNetworkScreen>(FindObjectsInactive.Include);
            if (screen != null)
                screen.Prepare(bluetooth);

            UIManager.Instance.SwitchToScreen(ScreenType.LocalNetwork);
        }

        private void StartPassAndPlay(int playerCount)
        {
            if (UIManager.Instance == null)
                return;

            GameplayScreen.DiscardLocalSessions();
            if (NetworkManager.Instance != null)
                NetworkManager.Instance.ForgetLocalMatch();

            PassAndPlayManager.Begin(playerCount);
            if (_passPanel != null)
                HidePassPanel(_passPanel);

            UIManager.Instance.SwitchToScreen(ScreenType.Gameplay);
        }

        private static void HidePassPanel(GameObject panel)
        {
            if (panel == null || !panel.activeSelf)
                return;

            UiFactory.PrepareSelectablesForTeardown(panel.transform);
            panel.SetActive(false);
        }

        private GameObject CreatePassPanel()
        {
            var panel = new GameObject("PassPanel", typeof(RectTransform), typeof(Image));
            panel.layer = gameObject.layer;
            panel.transform.SetParent(transform, false);
            var image = panel.GetComponent<Image>();
            image.sprite = UiFactory.SolidSprite;
            image.type = Image.Type.Simple;
            image.color = UIThemeConfig.Backdrop;
            image.raycastTarget = true;
            UiFactory.Stretch(panel.GetComponent<RectTransform>());

            var content = UiFactory.BeginScrollForm(panel.transform, out var scroll);

            UiFactory.AddMenuTitle(
                content,
                GameText.Get("ui.mode_hub.pass_panel_title"),
                GameText.Get("ui.mode_hub.pass_panel_subtitle"));
            Wire(UiFactory.AddMenuAction(content, GameText.Get("ui.mode_hub.players_2"), true), () => StartPassAndPlay(2));
            Wire(UiFactory.AddMenuAction(content, GameText.Get("ui.mode_hub.players_3"), false), () => StartPassAndPlay(3));
            Wire(UiFactory.AddMenuAction(content, GameText.Get("ui.mode_hub.players_4"), false), () => StartPassAndPlay(4));
            Wire(UiFactory.AddMenuAction(content, GameText.Get("ui.common.back"), false), () => HidePassPanel(panel));
            UiFactory.FinalizeMenuForm(scroll);

            HidePassPanel(panel);
            return panel;
        }

        private static void ReturnToMenu()
        {
            if (UIManager.Instance != null)
                UIManager.Instance.SwitchToScreen(ScreenType.MainMenu);
        }
    }
}
