using System;
using System.Globalization;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Yahtzee.Core;
using Yahtzee.Feedback;
using Yahtzee.Localization;
using Yahtzee.Network;

namespace Yahtzee.UI
{
    public sealed class MainMenuController : MonoBehaviour
    {
        private const string DeviceIdKey = "yahtzee.device.id";
        private const string DeviceSecretKey = "yahtzee.device.secret";
        private const string LocalNicknameKey = "yahtzee.local.nickname";
        private const string LocalCoinsKey = SkinManager.CoinsPrefKey;
        private const string LocalMmrKey = "yahtzee.local.mmr";

        [SerializeField] private TextMeshProUGUI nicknameText;
        [SerializeField] private TextMeshProUGUI coinBalanceText;
        [SerializeField] private TextMeshProUGUI mmrText;

        private MainMenuScreen _menu;
        private TextMeshProUGUI _offlineNotice;
        private RectTransform _profileCard;
        private TextMeshProUGUI _balanceLabel;
        private TextMeshProUGUI _ratingLabel;
        private Image _coinIcon;
        private Image _ratingIcon;
        private Image _divider;
        private Image _divider2;
        private Button _coinsPlusButton;
        private GameObject _connectionPanel;
        private Text _connectionLabel;
        private Button _reconnectButton;
        private bool _subscribed;
        private bool _banned;
        private bool _reconnectBusy;
        private bool _manualReconnect;

        private void Awake()
        {
            _menu = GetComponent<MainMenuScreen>();
            EnsureProfileLabels();
            ShowStoredProfile();
        }

        /// <summary>
        /// Refresh profile card. Full layout only when chrome was rebuilt (scaler/locale);
        /// otherwise only sync coin/MMR/nickname text.
        /// </summary>
        public void RefreshMenuChrome(bool fullLayout = false)
        {
            if (fullLayout || _profileCard == null)
                EnsureProfileLabels(forceRestyle: true);
            else
                EnsureProfileLabels(forceRestyle: false);

            SyncBalanceFromNetwork();
        }

        private void OnEnable()
        {
            if (!_subscribed)
            {
                NetworkManager.OnUserBanned += HandleUserBanned;
                NetworkManager.OnConnectionLost += HandleConnectionLost;
                NetworkManager.OnConnectionRestored += HandleConnectionRestored;
                NetworkManager.OnMatchOver += HandleMatchOverUnlock;
                SkinManager.CurrencyChanged += HandleSkinCurrency;
                _subscribed = true;
            }

            SyncBalanceFromNetwork();
            RefreshOnlinePlayLocks();
            if (NetworkManager.Instance != null
                && NetworkManager.Instance.ConnectionDropped
                && NetworkManager.Instance.ActiveMatchId.HasValue)
                ShowConnectionPanel();
            else if (NetworkManager.Instance != null && NetworkManager.Instance.ActiveMatchId.HasValue)
                ResumeOnlineMatch();
            else
                HideConnectionPanel();
        }

        private void OnDisable()
        {
            if (!_subscribed)
                return;

            NetworkManager.OnUserBanned -= HandleUserBanned;
            NetworkManager.OnConnectionLost -= HandleConnectionLost;
            NetworkManager.OnConnectionRestored -= HandleConnectionRestored;
            NetworkManager.OnMatchOver -= HandleMatchOverUnlock;
            SkinManager.CurrencyChanged -= HandleSkinCurrency;
            _subscribed = false;
        }

        private void HandleMatchOverUnlock(MatchOverEvent _)
        {
            if (_banned || this == null)
                return;

            RefreshOnlinePlayLocks();
        }

        private async void Start()
        {
            if (_menu != null)
                _menu.SetOnlinePlayAvailable(false);

            try
            {
                await Bootstrap();
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Yahtzee menu: " + exception.Message);
                if (!_banned)
                    EnterOffline();
            }
            finally
            {
                if (!_banned && this != null)
                    TryLaunchFirstRunTutorial();
            }
        }

        private static void TryLaunchFirstRunTutorial()
        {
            if (TutorialCampaign.HasSeen || UIManager.Instance == null)
                return;

            GameplayScreen.PrepareTutorial();
            if (NetworkManager.Instance != null)
                NetworkManager.Instance.ForgetLocalMatch();
            UIManager.Instance.SwitchToScreen(ScreenType.Gameplay);
        }

        private async Task Bootstrap()
        {
            var network = ResolveNetwork();
            if (network == null)
            {
                EnterOffline();
                return;
            }

            try
            {
                await ClientGate.RefreshAsync();
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Yahtzee client gate: " + exception.Message);
            }

            if (PlayerFeedback.ServiceStatus == ServiceUiStatus.VersionBlocked)
            {
                EnterOffline();
                return;
            }

            var token = PlayerPrefs.GetString(YahtzeeConfig.Current.TokenPrefKey, string.Empty);
            if (string.IsNullOrEmpty(token))
            {
                await LoginGuest(network);
                return;
            }

            try
            {
                var profile = await network.GetProfile();
                if (_banned || this == null)
                    return;

                ApplyProfile(profile);
                await OfferReconnectIfNeeded(network);
                RefreshOnlinePlayLocks();
            }
            catch (NetworkException exception)
            {
                if (_banned || exception.ErrorCode == "USER_BANNED")
                {
                    HandleUserBanned(string.IsNullOrEmpty(exception.Message)
                        ? NetworkManager.LastBanReason
                        : exception.Message);
                    return;
                }

                if (exception.StatusCode == 401)
                {
                    await LoginGuest(network);
                    return;
                }

                EnterOffline();
            }
        }

        private async Task OfferReconnectIfNeeded(NetworkManager network)
        {
            if (network == null || _banned || this == null)
                return;

            var pending = await network.TryRestorePersistedMatch();
            if (_banned || this == null)
                return;

            RefreshOnlinePlayLocks();
            // Only unfinished online matches need the reconnect modal — not a soft idle disconnect.
            if (pending)
                ShowConnectionPanel();
        }

        private async Task LoginGuest(NetworkManager network)
        {
            var nickname = "Guest_" + UnityEngine.Random.Range(1000, 9999).ToString(CultureInfo.InvariantCulture);
            PlayerPrefs.SetString(LocalNicknameKey, nickname);
            PlayerPrefs.Save();
            ShowStoredProfile();

            var signedIn = await network.LoginAsGuest(
                ResolveDeviceId(),
                nickname,
                CurrentPlatform(),
                ResolveDeviceSecret());
            if (_banned || this == null)
                return;

            if (!signedIn)
            {
                EnterOffline();
                return;
            }

            if (network.CurrentUser != null)
                ApplyProfile(network.CurrentUser);
            else
                ApplyLocalNickname(nickname);

            RefreshOnlinePlayLocks();
        }

        private void HandleUserBanned(string reason)
        {
            _banned = true;
            HideOfflineNotice();
            if (_menu == null)
                _menu = GetComponent<MainMenuScreen>();
            if (_menu == null)
                _menu = FindAnyObjectByType<MainMenuScreen>(FindObjectsInactive.Include);
            if (_menu != null)
                _menu.SetMenuLocked(true);

            var overlay = FindAnyObjectByType<BannedOverlayScreen>(FindObjectsInactive.Include);
            if (overlay != null)
                overlay.SetBan(
                    string.IsNullOrEmpty(reason) ? NetworkManager.LastBanReason : reason,
                    NetworkManager.LastBanUntil);

            if (UIManager.Instance != null)
                UIManager.Instance.SwitchToScreen(ScreenType.BannedOverlay);
        }

        private void EnterOffline()
        {
            if (_banned || this == null)
                return;

            ShowStoredProfile();
            RefreshOnlinePlayLocks();
            if (_menu != null)
                _menu.SetOnlinePlayAvailable(false);

            // No banner over hero dice — Online stays locked via RefreshOnlinePlayLocks.
            HideOfflineNotice();
            // Soft network loss without a live match: keep Offline/bot play free of modals.
            if (NetworkManager.Instance != null
                && NetworkManager.Instance.ConnectionDropped
                && NetworkManager.Instance.ActiveMatchId.HasValue)
            {
                ShowConnectionPanel();
            }
        }

        private void ApplyProfile(ProfileResponse profile)
        {
            if (profile == null)
            {
                EnterOffline();
                return;
            }

            var nickname = string.IsNullOrWhiteSpace(profile.Nickname)
                ? PlayerPrefs.GetString(LocalNicknameKey, GameText.Get("ui.common.guest"))
                : profile.Nickname.Trim();
            var coins = profile.SoftCurrency.ToString(CultureInfo.InvariantCulture);
            var mmr = profile.Mmr.ToString(CultureInfo.InvariantCulture);

            PlayerPrefs.SetString(LocalNicknameKey, nickname);
            PlayerPrefs.SetString(LocalCoinsKey, coins);
            PlayerPrefs.SetString(LocalMmrKey, mmr);
            PlayerPrefs.Save();

            WriteProfile(nickname, coins, mmr);
            HideOfflineNotice();
            HideConnectionPanel();
            SkinManager.Remember(profile);
        }

        private void HandleSkinCurrency(int coins)
        {
            var nickname = PlayerPrefs.GetString(LocalNicknameKey, GameText.Get("ui.common.guest"));
            var mmr = PlayerPrefs.GetString(LocalMmrKey, "1000");
            var text = coins.ToString(CultureInfo.InvariantCulture);
            PlayerPrefs.SetString(LocalCoinsKey, text);
            PlayerPrefs.Save();
            WriteProfile(nickname, text, mmr);
        }

        private void SyncBalanceFromNetwork()
        {
            if (SkinManager.Instance != null && SkinManager.Instance.HasCatalog)
            {
                HandleSkinCurrency(SkinManager.Instance.SoftCurrency);
                return;
            }

            var network = NetworkManager.Instance;
            if (network != null && network.CurrentUser != null)
                HandleSkinCurrency(network.CurrentUser.SoftCurrency);
            else
                ShowStoredProfile();
        }

        private void ApplyLocalNickname(string nickname)
        {
            PlayerPrefs.SetString(LocalNicknameKey, nickname);
            PlayerPrefs.Save();
            ShowStoredProfile();
        }

        private void ShowStoredProfile()
        {
            WriteProfile(
                PlayerPrefs.GetString(LocalNicknameKey, GameText.Get("ui.common.guest")),
                PlayerPrefs.GetString(LocalCoinsKey, "0"),
                PlayerPrefs.GetString(LocalMmrKey, "0"));
        }

        private void WriteProfile(string nickname, string coins, string mmr)
        {
            EnsureProfileLabels();
            if (nicknameText != null)
                nicknameText.text = nickname;
            if (_balanceLabel != null)
                _balanceLabel.text = GameText.Get("ui.menu.coins");
            if (coinBalanceText != null)
                coinBalanceText.text = coins;
            if (_ratingLabel != null)
                _ratingLabel.text = GameText.Get("ui.menu.rating");
            if (mmrText != null)
                mmrText.text = mmr;
        }

        private void EnsureProfileLabels(bool forceRestyle = true)
        {
            var created = false;
            if (_profileCard == null)
            {
                created = true;
                _profileCard = UiFactory.CreateFramedCard(transform, "ProfileCard");
                _profileCard.SetSiblingIndex(2);
                // Player card: left 24, top 28, 394×92 on 442×889
                UiFactory.PlaceExact(_profileCard, 24f / 442f, 1f - 120f / 889f, 418f / 442f, 1f - 28f / 889f);

                var cardImage = _profileCard.GetComponent<Image>();
                if (cardImage != null)
                    cardImage.color = UIThemeConfig.CardBg;

                EnsureDividers();
                _coinIcon = UiFactory.CreateBadge(_profileCard, "CoinIcon", true);
                _ratingIcon = UiFactory.CreateBadge(_profileCard, "RatingIcon", false);
                EnsureCoinsPlus();
            }

            // Coins cell between dividers 133↔258. Left content (Монеты / icon_money) at 138 → pad 5.
            const float coinsContentLeft = 138f;
            const float coinsDividerRight = 133f;
            const float ratingDividerLeft = 258f;
            const float plusSizeFigma = 28f;
            var coinsSidePad = coinsContentLeft - coinsDividerRight;
            var plusLeft = ratingDividerLeft - coinsSidePad - plusSizeFigma;

            if (nicknameText == null)
            {
                nicknameText = UiFactory.CreateFigmaLabel(
                    _profileCard,
                    "Nickname",
                    "Guest",
                    15f,
                    FontWeight.SemiBold,
                    UIThemeConfig.TextPrimary,
                    TextAlignmentOptions.MidlineLeft);
                created = true;
            }
            else
                nicknameText.transform.SetParent(_profileCard, false);

            if (_balanceLabel == null)
            {
                _balanceLabel = UiFactory.CreateFigmaLabel(
                    _profileCard,
                    "BalanceLabel",
                    GameText.Get("ui.menu.coins"),
                    11f,
                    FontWeight.Medium,
                    UIThemeConfig.TextMuted,
                    TextAlignmentOptions.TopLeft);
                created = true;
            }

            if (coinBalanceText == null)
            {
                coinBalanceText = UiFactory.CreateFigmaLabel(
                    _profileCard,
                    "Coins",
                    "0",
                    19f,
                    FontWeight.SemiBold,
                    UIThemeConfig.TextPrimary,
                    TextAlignmentOptions.MidlineLeft);
                created = true;
            }
            else
                coinBalanceText.transform.SetParent(_profileCard, false);

            if (_ratingLabel == null)
            {
                _ratingLabel = UiFactory.CreateFigmaLabel(
                    _profileCard,
                    "RatingLabel",
                    GameText.Get("ui.menu.rating"),
                    11f,
                    FontWeight.Medium,
                    UIThemeConfig.TextMuted,
                    TextAlignmentOptions.TopLeft);
                created = true;
            }

            if (mmrText == null)
            {
                mmrText = UiFactory.CreateFigmaLabel(
                    _profileCard,
                    "Mmr",
                    "0",
                    19f,
                    FontWeight.SemiBold,
                    UIThemeConfig.TextPrimary,
                    TextAlignmentOptions.MidlineLeft);
                created = true;
            }
            else
                mmrText.transform.SetParent(_profileCard, false);

            // Fast path: labels already placed — only refresh locale-bound captions.
            if (!forceRestyle && !created)
            {
                if (_balanceLabel != null)
                    _balanceLabel.text = GameText.Get("ui.menu.coins");
                if (_ratingLabel != null)
                    _ratingLabel.text = GameText.Get("ui.menu.rating");
                return;
            }

            // Nickname | Монеты (chest + value +) | Рейтинг (trophy + value)
            UiFactory.StyleFigmaTmp(
                nicknameText,
                nicknameText.text,
                15f,
                FontWeight.SemiBold,
                UIThemeConfig.TextPrimary,
                TextAlignmentOptions.MidlineLeft);
            UiFactory.PlaceExact(nicknameText.rectTransform, 16f / 394f, 1f - 60f / 92f, 124f / 394f, 1f - 32f / 92f);

            UiFactory.StyleFigmaTmp(
                _balanceLabel,
                GameText.Get("ui.menu.coins"),
                11f,
                FontWeight.Medium,
                UIThemeConfig.TextMuted,
                TextAlignmentOptions.TopLeft);
            UiFactory.PlaceExact(
                _balanceLabel.rectTransform,
                coinsContentLeft / 394f,
                1f - 32f / 92f,
                plusLeft / 394f,
                1f - 18f / 92f);

            UiFactory.StyleFigmaTmp(
                coinBalanceText,
                coinBalanceText.text,
                19f,
                FontWeight.SemiBold,
                UIThemeConfig.TextPrimary,
                TextAlignmentOptions.MidlineLeft);

            var valueIconSize = UiFactory.FigmaPx(20f);
            if (_coinIcon != null)
                _coinIcon.preserveAspect = true;
            PlaceBadge(_coinIcon.rectTransform, coinsContentLeft / 394f, 56f / 92f, valueIconSize);
            UiFactory.PlaceExact(
                coinBalanceText.rectTransform,
                163f / 394f,
                1f - 70f / 92f,
                (plusLeft - 4f) / 394f,
                1f - 40f / 92f);
            PlacePlusChip(_coinsPlusButton, plusLeft / 394f, 56f / 92f, UiFactory.FigmaPx(plusSizeFigma));

            UiFactory.StyleFigmaTmp(
                _ratingLabel,
                GameText.Get("ui.menu.rating"),
                11f,
                FontWeight.Medium,
                UIThemeConfig.TextMuted,
                TextAlignmentOptions.TopLeft);
            UiFactory.PlaceExact(_ratingLabel.rectTransform, 272f / 394f, 1f - 32f / 92f, 0.98f, 1f - 18f / 92f);

            UiFactory.StyleFigmaTmp(
                mmrText,
                mmrText.text,
                19f,
                FontWeight.SemiBold,
                UIThemeConfig.TextPrimary,
                TextAlignmentOptions.MidlineLeft);

            if (_ratingIcon != null)
            {
                _ratingIcon.preserveAspect = true;
                _ratingIcon.rectTransform.localEulerAngles = Vector3.zero;
                PlaceBadge(_ratingIcon.rectTransform, 274f / 394f, 56f / 92f, valueIconSize);
            }

            UiFactory.PlaceExact(mmrText.rectTransform, 298f / 394f, 1f - 70f / 92f, 0.98f, 1f - 40f / 92f);
        }

        private void EnsureDividers()
        {
            if (_divider == null)
            {
                var go = new GameObject("Divider", typeof(RectTransform), typeof(Image));
                go.layer = gameObject.layer;
                go.transform.SetParent(_profileCard, false);
                _divider = go.GetComponent<Image>();
                _divider.sprite = UiFactory.SolidSprite;
                _divider.color = new Color(0.90f, 0.91f, 0.88f, 1f);
                _divider.raycastTarget = false;
            }

            // Nickname | coins
            UiFactory.PlaceExact(_divider.rectTransform, 132f / 394f, 22f / 92f, 133f / 394f, 70f / 92f);

            if (_divider2 == null)
            {
                var go2 = new GameObject("Divider2", typeof(RectTransform), typeof(Image));
                go2.layer = gameObject.layer;
                go2.transform.SetParent(_profileCard, false);
                _divider2 = go2.GetComponent<Image>();
                _divider2.sprite = UiFactory.SolidSprite;
                _divider2.color = new Color(0.90f, 0.91f, 0.88f, 1f);
                _divider2.raycastTarget = false;
            }

            // Coins | rating
            UiFactory.PlaceExact(_divider2.rectTransform, 258f / 394f, 22f / 92f, 259f / 394f, 70f / 92f);
        }

        private void EnsureCoinsPlus()
        {
            if (_coinsPlusButton != null)
                return;

            var stale = _profileCard.Find("CoinsPlus");
            if (stale != null)
                UiFactory.DestroyUiObject(stale.gameObject);

            _coinsPlusButton = UiFactory.CreateCoinsPlusButton(_profileCard);
            _coinsPlusButton.onClick.AddListener(OpenShopFromPlus);
        }

        private void OpenShopFromPlus()
        {
            if (_menu == null)
                _menu = GetComponent<MainMenuScreen>();
            if (_menu == null || UIManager.Instance == null)
                return;

            // Reuse menu gate (auth + shop flag) via public shop entry.
            _menu.OpenShopFromProfile();
        }

        private static void PlaceBadge(RectTransform rect, float xAnchor, float yNormFromBottom, float size)
        {
            if (rect == null)
                return;

            var y = 1f - yNormFromBottom;
            rect.anchorMin = new Vector2(xAnchor, y);
            rect.anchorMax = new Vector2(xAnchor, y);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(size, size);
            rect.localScale = Vector3.one;
        }

        private static void PlacePlusChip(Button button, float xAnchor, float yNormFromBottom, float size)
        {
            if (button == null)
                return;

            // Left-edge anchor matches coin/mmr badges; chip itself is square like Figma 28×28.
            var rect = button.GetComponent<RectTransform>();
            var y = 1f - yNormFromBottom;
            rect.anchorMin = new Vector2(xAnchor, y);
            rect.anchorMax = new Vector2(xAnchor, y);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(size, size);
            rect.localScale = Vector3.one;

            UiFactory.EnsureCoinsPlusChrome(button);
        }

        private void HideOfflineNotice()
        {
            // Legacy yellow «Игра в офлайн-режиме» sat on top of the hero dice — remove if present.
            if (_offlineNotice != null)
            {
                _offlineNotice.gameObject.SetActive(false);
                Destroy(_offlineNotice.gameObject);
                _offlineNotice = null;
            }

            var leftover = transform.Find("OfflineNotice");
            if (leftover != null)
                Destroy(leftover.gameObject);
        }

        private void HandleConnectionLost()
        {
            if (_banned || this == null)
                return;

            RefreshOnlinePlayLocks();
            // Reconnect modal is for interrupted online matches only.
            if (NetworkManager.Instance != null && NetworkManager.Instance.ActiveMatchId.HasValue)
                ShowConnectionPanel();
            else
                HideConnectionPanel();
        }

        private void HandleConnectionRestored()
        {
            if (_banned || this == null)
                return;

            _reconnectBusy = false;
            HideConnectionPanel();
            RefreshOnlinePlayLocks();

            var network = NetworkManager.Instance;
            if (network != null && network.CurrentUser != null)
                ApplyProfile(network.CurrentUser);

            // Manual «Переподключиться» resumes itself; auto socket recovery resumes here.
            if (!_manualReconnect)
                _ = ResumeOnlineMatchAsync();
        }

        private void ShowConnectionPanel()
        {
            EnsureConnectionPanel();
            HideOfflineNotice();
            if (_connectionLabel != null)
            {
                var inMatch = NetworkManager.Instance != null && NetworkManager.Instance.ActiveMatchId.HasValue;
                _connectionLabel.text = inMatch
                    ? GameText.Get("ui.connection.lost_match")
                    : GameText.Get("service.body_offline");
            }

            if (_reconnectButton != null)
            {
                var caption = _reconnectButton.GetComponentInChildren<Text>();
                if (caption != null)
                    caption.text = GameText.Get("ui.connection.reconnect");
            }

            if (_reconnectButton != null)
                _reconnectButton.interactable = !_reconnectBusy;
            if (_connectionPanel != null)
            {
                _connectionPanel.SetActive(true);
                _connectionPanel.transform.SetAsLastSibling();
            }
        }

        private void HideConnectionPanel()
        {
            if (_connectionPanel != null)
                _connectionPanel.SetActive(false);
        }

        private void EnsureConnectionPanel()
        {
            if (_connectionPanel != null)
                return;

            _connectionPanel = new GameObject("ConnectionPanel", typeof(RectTransform), typeof(Image));
            _connectionPanel.layer = gameObject.layer;
            _connectionPanel.transform.SetParent(transform, false);
            var image = _connectionPanel.GetComponent<Image>();
            image.color = UIThemeConfig.PanelBgSolid;
            UiFactory.EnsureSoftShadow(_connectionPanel);
            var rect = _connectionPanel.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.1f, 0.34f);
            rect.anchorMax = new Vector2(0.9f, 0.78f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            _connectionLabel = UiFactory.CreateLabel(
                _connectionPanel.transform,
                "Text",
                GameText.Get("service.body_offline"),
                26,
                TextAnchor.MiddleCenter);
            _connectionLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            _connectionLabel.verticalOverflow = VerticalWrapMode.Truncate;
            _connectionLabel.resizeTextForBestFit = true;
            _connectionLabel.resizeTextMinSize = 16;
            _connectionLabel.resizeTextMaxSize = 26;
            UiFactory.Place(_connectionLabel.rectTransform, 0.08f, 0.44f, 0.92f, 0.92f);

            _reconnectButton = UiFactory.CreatePrimaryButton(_connectionPanel.transform, GameText.Get("ui.connection.reconnect"));
            UiFactory.Place(_reconnectButton.GetComponent<RectTransform>(), 0.14f, 0.1f, 0.86f, 0.36f);
            _reconnectButton.onClick.AddListener(OnReconnectClicked);
            _connectionPanel.SetActive(false);
        }

        private async void OnReconnectClicked()
        {
            var network = NetworkManager.Instance;
            if (_reconnectBusy || network == null)
                return;

            _reconnectBusy = true;
            _manualReconnect = true;
            if (_reconnectButton != null)
                _reconnectButton.interactable = false;
            if (_connectionLabel != null)
                _connectionLabel.text = GameText.Get("ui.connection.reconnecting");

            var restored = false;
            try
            {
                restored = await network.TryReconnect();
            }
            catch (OperationCanceledException)
            {
                restored = false;
            }

            if (this == null)
                return;

            if (!restored)
            {
                _manualReconnect = false;
                _reconnectBusy = false;
                if (_connectionLabel != null)
                    _connectionLabel.text = GameText.Get("service.body_offline");
                if (_reconnectButton != null)
                    _reconnectButton.interactable = true;
                return;
            }

            HideConnectionPanel();
            RefreshOnlinePlayLocks();
            if (network.CurrentUser != null)
                ApplyProfile(network.CurrentUser);
            await ResumeOnlineMatchAsync();
            _manualReconnect = false;
            _reconnectBusy = false;
        }

        private void RefreshOnlinePlayLocks()
        {
            if (_menu == null || _banned)
                return;

            var network = NetworkManager.Instance;
            var onlineOk = network != null
                && network.IsAuthenticated
                && !network.ConnectionDropped
                && !network.ActiveMatchId.HasValue
                && (ClientGate.MatchmakingEnabled || ClientGate.LobbiesEnabled);
            _menu.SetOnlinePlayAvailable(onlineOk);
            _menu.SetShopAvailable(ClientGate.ShopEnabled && !_banned && network != null && network.IsAuthenticated);
        }

        private void ResumeOnlineMatch()
        {
            _ = ResumeOnlineMatchAsync();
        }

        private async Task ResumeOnlineMatchAsync()
        {
            var network = NetworkManager.Instance;
            if (network == null || !network.ActiveMatchId.HasValue || UIManager.Instance == null)
                return;

            var gameplay = GameplayScreen.Instance != null
                ? GameplayScreen.Instance
                : FindAnyObjectByType<GameplayScreen>(FindObjectsInactive.Include);
            if (gameplay == null)
                return;

            var matchKey = network.ActiveMatchId.Value.ToString(CultureInfo.InvariantCulture);
            MatchReconnectResponseDto snapshot = null;
            if (network.ResumeState != null && network.ResumeState.Match != null)
            {
                snapshot = MatchReconnectResponseDto.From(network.ResumeState);
                network.ClearResumeState();
            }

            if (snapshot == null || snapshot.Match == null || snapshot.Match.Status != "playing")
            {
                try
                {
                    snapshot = await network.SendReconnectRequest(matchKey);
                }
                catch (Exception exception)
                {
                    Debug.LogWarning("Yahtzee resume match: " + exception.Message);
                    return;
                }
            }

            if (snapshot == null || snapshot.Match == null || snapshot.Match.Status != "playing")
                return;

            UIManager.Instance.SwitchToScreen(ScreenType.Gameplay);
            await gameplay.RestoreReconnectedMatch(snapshot, true);
        }

        private static NetworkManager ResolveNetwork()
        {
            if (NetworkManager.Instance != null)
                return NetworkManager.Instance;

            var existing = FindAnyObjectByType<NetworkManager>();
            if (existing != null)
                return existing;

            var host = new GameObject("NetworkManager");
            return host.AddComponent<NetworkManager>();
        }

        private static string ResolveDeviceId()
        {
            var saved = PlayerPrefs.GetString(DeviceIdKey, string.Empty);
            if (IsDeviceId(saved))
                return saved;

            // Random local id — deviceUniqueIdentifier alone is not a credential.
            var built = "device-" + Guid.NewGuid().ToString("N");

#if UNITY_EDITOR
            built += "_Editor";
#else
            built += "_Build";
#endif

            PlayerPrefs.SetString(DeviceIdKey, built);
            PlayerPrefs.Save();
            return built;
        }

        private static string ResolveDeviceSecret()
        {
            var saved = PlayerPrefs.GetString(DeviceSecretKey, string.Empty);
            if (!string.IsNullOrEmpty(saved) && saved.Length >= 32 && saved.Length <= 128)
                return saved;

            var secret = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");
            PlayerPrefs.SetString(DeviceSecretKey, secret);
            PlayerPrefs.Save();
            return secret;
        }

        private static string SanitizeDeviceId(string raw)
        {
            if (string.IsNullOrEmpty(raw))
                return string.Empty;

            var buffer = new char[Math.Min(raw.Length, 128)];
            var count = 0;
            for (var index = 0; index < raw.Length && count < buffer.Length; index++)
            {
                var character = raw[index];
                var allowed = (character >= 'A' && character <= 'Z')
                    || (character >= 'a' && character <= 'z')
                    || (character >= '0' && character <= '9')
                    || character == '.'
                    || character == '_'
                    || character == ':'
                    || character == '-';
                if (allowed)
                    buffer[count++] = character;
            }

            return count == 0 ? string.Empty : new string(buffer, 0, count);
        }

        private static bool IsDeviceId(string value)
        {
            if (string.IsNullOrEmpty(value) || value.Length < 8 || value.Length > 128)
                return false;

            for (var index = 0; index < value.Length; index++)
            {
                var character = value[index];
                var allowed = (character >= 'A' && character <= 'Z')
                    || (character >= 'a' && character <= 'z')
                    || (character >= '0' && character <= '9')
                    || character == '.'
                    || character == '_'
                    || character == ':'
                    || character == '-';
                if (!allowed)
                    return false;
            }

            return true;
        }

        private static string CurrentPlatform()
        {
#if UNITY_ANDROID
            return "android";
#elif UNITY_IOS
            return "ios";
#elif UNITY_WEBGL
            return "webgl";
#else
            return "pc";
#endif
        }
    }
}
