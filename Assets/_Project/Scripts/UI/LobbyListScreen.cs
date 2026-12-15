using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Yahtzee.Core;
using Yahtzee.Localization;
using Yahtzee.Network;

namespace Yahtzee.UI
{
    public sealed class LobbyListScreen : UIScreen
    {
        public override ScreenType Type => ScreenType.LobbyList;

        [SerializeField] private TMP_InputField searchInputField;
        [SerializeField] private Toggle hideFullToggle;
        [SerializeField] private Toggle hidePasswordToggle;
        [SerializeField] private Transform lobbyContainer;
        [SerializeField] private GameObject lobbyRowPrefab;
        [SerializeField] private TMP_InputField roomPasswordInputField;
        [SerializeField] private Button createNewLobbyButton;

        private GameObject _listRoot;
        private GameObject _passwordRoot;
        private GameObject _waitingRoot;
        private TextMeshProUGUI _passwordError;
        private TextMeshProUGUI _passwordSubtitle;
        private TextMeshProUGUI _emptyLabel;
        private TextMeshProUGUI _waitingLabel;
        private Button _startButton;
        private Button _confirmPasswordButton;
        private Image _passwordEyeIcon;
        private Image _listCardImage;
        private GameObject _listCardDepth;
        private GameObject _listScroll;
        private bool _passwordVisible;
        private LobbyRoomDto _pendingRoom;
        private MatchState _waitingMatch;
        private bool _openWaitingOnShow;
        private bool _busy;
        private bool _enteringGame;
        private int _refreshGeneration;
        private int _page = 1;
        private int _usedRows;
        private bool _hasMore;
        private bool _loadingPage;
        private ScrollRect _scroll;
        private readonly List<GameObject> _rowPool = new List<GameObject>();

        private const int PageSize = 20;

        public override void Show()
        {
            base.Show();
            if (NeedsLocaleRefresh)
                ClearInterface();
            EnsureInterface();
            if (_openWaitingOnShow && _waitingMatch != null)
            {
                _openWaitingOnShow = false;
                PresentWaiting(_waitingMatch);
                return;
            }

            PresentList();
            QueueRefresh(true);
        }

        /// <summary>Build lobby list chrome while in Online hub — no lobby fetch.</summary>
        public void Prewarm()
        {
            if (_listRoot != null && searchInputField != null && lobbyContainer != null)
                return;

            var rect = (RectTransform)transform;
            LobbyChrome.PaintPage(transform);
            if (_listRoot != null)
                ClearInterface();
            BuildInterface();
            Wire();
        }

        private void EnsureInterface()
        {
            var rect = (RectTransform)transform;
            LobbyChrome.PaintPage(transform);
            if (_listRoot != null && searchInputField != null && lobbyContainer != null && rect.rect.width >= 200f)
                return;

            ClearInterface();
            LobbyChrome.PaintPage(transform);
            BuildInterface();
            Wire();
        }

        private void ClearInterface()
        {
            if (_listRoot != null)
                UiFactory.DestroyUiObject(_listRoot);
            if (_passwordRoot != null)
                UiFactory.DestroyUiObject(_passwordRoot);
            if (_waitingRoot != null)
                UiFactory.DestroyUiObject(_waitingRoot);
            if (lobbyRowPrefab != null)
                UiFactory.DestroyUiObject(lobbyRowPrefab);

            _listRoot = null;
            _passwordRoot = null;
            _waitingRoot = null;
            lobbyRowPrefab = null;
            searchInputField = null;
            hideFullToggle = null;
            hidePasswordToggle = null;
            lobbyContainer = null;
            roomPasswordInputField = null;
            createNewLobbyButton = null;
            _passwordError = null;
            _passwordSubtitle = null;
            _emptyLabel = null;
            _listCardImage = null;
            _listCardDepth = null;
            _listScroll = null;
            _waitingLabel = null;
            _startButton = null;
            _confirmPasswordButton = null;
            _passwordEyeIcon = null;
            _passwordVisible = false;
            _scroll = null;
            _rowPool.Clear();
            _usedRows = 0;
            _page = 1;
            _hasMore = false;
            _loadingPage = false;
        }

        private void OnEnable()
        {
            NetworkManager.OnLobbyJoinFailed += HandleLobbyJoinFailed;
            NetworkManager.OnMatchStarted += HandleMatchStarted;
        }

        private void OnDisable()
        {
            NetworkManager.OnLobbyJoinFailed -= HandleLobbyJoinFailed;
            NetworkManager.OnMatchStarted -= HandleMatchStarted;
        }


        public void OpenWaitingRoom(MatchState match)
        {
            _waitingMatch = match;
            _openWaitingOnShow = match != null;
        }

        /// <summary>
        /// Enter the host waiting room after create. Call after SwitchToScreen(LobbyList)
        /// so we hit the UIManager-owned screen instance (not a stray FindAnyObject).
        /// </summary>
        public void EnterWaitingRoom(MatchState match)
        {
            if (match == null)
                return;

            EnsureInterface();
            _openWaitingOnShow = false;
            PresentWaiting(match);
        }

        public async Task RefreshLobbyList()
        {
            await LoadRooms(true);
        }

        private async Task LoadRooms(bool reset)
        {
            if (NetworkManager.Instance == null || lobbyContainer == null)
                return;
            if (!reset && (_loadingPage || !_hasMore))
                return;

            var generation = _refreshGeneration;
            var page = reset ? 1 : _page + 1;
            var search = searchInputField != null ? searchInputField.text : string.Empty;
            var hideFull = hideFullToggle == null || hideFullToggle.isOn;
            var hidePassword = hidePasswordToggle != null && hidePasswordToggle.isOn;
            _loadingPage = true;
            LobbyListResponseDto parsed;
            try
            {
                parsed = await NetworkManager.Instance.GetLobbies(search, hideFull, hidePassword, page, PageSize);
            }
            catch (Exception exception)
            {
                if (generation == _refreshGeneration)
                    _loadingPage = false;

                if (generation != _refreshGeneration || this == null)
                    return;

                if (reset)
                {
                    ReleaseRows();
                    ShowEmpty(GameText.FromException(exception));
                }

                return;
            }

            if (generation != _refreshGeneration || this == null || lobbyContainer == null || parsed == null)
            {
                if (generation == _refreshGeneration)
                    _loadingPage = false;

                return;
            }

            var rooms = parsed.Lobbies;
            var added = 0;
            if (reset)
                ReleaseRows();

            if (reset)
                added += await SpawnActiveMatches(generation);

            if (generation != _refreshGeneration || this == null || lobbyContainer == null)
            {
                if (generation == _refreshGeneration)
                    _loadingPage = false;
                return;
            }

            if (rooms != null)
            {
                for (var index = 0; index < rooms.Length; index++)
                {
                    var room = rooms[index];
                    if (room == null || room.MatchId <= 0)
                        continue;

                    SpawnRow(room);
                    added++;
                }
            }

            _page = page;
            _hasMore = parsed.HasMore && added > 0;
            _loadingPage = false;
            if (reset && _usedRows == 0)
            {
                ShowEmpty(GameText.Get("ui.lobby.empty_list"));
                return;
            }

            ShowEmpty(null);
            Canvas.ForceUpdateCanvases();
            if (reset && _scroll != null)
                _scroll.verticalNormalizedPosition = 1f;

            if (_hasMore && ContentHasHeight() && ListShorterThanView())
                _ = LoadRooms(false);
        }

        private bool ContentHasHeight()
        {
            var content = lobbyContainer as RectTransform;
            return content != null && content.rect.height > 40f;
        }

        private bool ListShorterThanView()
        {
            var content = lobbyContainer as RectTransform;
            if (content == null || _scroll == null || _scroll.viewport == null)
                return false;

            return content.rect.height <= _scroll.viewport.rect.height + 4f;
        }

        private void Wire()
        {
            if (searchInputField != null)
            {
                searchInputField.onValueChanged.RemoveListener(OnSearchChanged);
                searchInputField.onValueChanged.AddListener(OnSearchChanged);
            }

            if (hideFullToggle != null)
            {
                hideFullToggle.onValueChanged.RemoveListener(OnFilterChanged);
                hideFullToggle.onValueChanged.AddListener(OnFilterChanged);
            }

            if (hidePasswordToggle != null)
            {
                hidePasswordToggle.onValueChanged.RemoveListener(OnFilterChanged);
                hidePasswordToggle.onValueChanged.AddListener(OnFilterChanged);
            }

            if (createNewLobbyButton != null)
            {
                createNewLobbyButton.onClick.RemoveListener(OpenCreateLobby);
                createNewLobbyButton.onClick.AddListener(OpenCreateLobby);
            }

            if (_scroll != null)
            {
                _scroll.onValueChanged.RemoveListener(OnListScrolled);
                _scroll.onValueChanged.AddListener(OnListScrolled);
            }

            if (_confirmPasswordButton != null)
            {
                _confirmPasswordButton.onClick.RemoveListener(ConfirmPassword);
                _confirmPasswordButton.onClick.AddListener(ConfirmPassword);
            }
        }

        private void RefreshWithFilters()
        {
            QueueRefresh(true);
        }

        private void OnSearchChanged(string _)
        {
            QueueRefresh(false);
        }

        private void OnFilterChanged(bool _)
        {
            QueueRefresh(true);
        }

        private void OnListScrolled(Vector2 position)
        {
            if (_loadingPage || !_hasMore || position.y > 0.08f)
                return;
            if (_waitingRoot != null && _waitingRoot.activeSelf || ListShorterThanView())
                return;

            _ = LoadRooms(false);
        }

        private void QueueRefresh(bool immediate)
        {
            var generation = ++_refreshGeneration;
            _ = RefreshAfter(generation, immediate ? 0 : 350);
        }

        private async Task RefreshAfter(int generation, int delayMilliseconds)
        {
            if (delayMilliseconds > 0)
            {
                try
                {
                    await Task.Delay(delayMilliseconds);
                }
                catch (Exception)
                {
                    return;
                }
            }

            if (generation != _refreshGeneration || this == null || !isActiveAndEnabled || _waitingRoot != null && _waitingRoot.activeSelf)
                return;

            await RefreshLobbyList();
        }

        private async Task<int> SpawnActiveMatches(int generation)
        {
            if (NetworkManager.Instance == null || !NetworkManager.Instance.IsAuthenticated)
                return 0;

            MyMatchesResponseDto mine;
            try
            {
                mine = await NetworkManager.Instance.GetMyMatches();
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Yahtzee active matches: " + exception.Message);
                return 0;
            }

            if (generation != _refreshGeneration || this == null || mine == null || mine.Matches == null)
                return 0;

            var added = 0;
            for (var index = 0; index < mine.Matches.Length; index++)
            {
                var item = mine.Matches[index];
                var room = ToActiveRoom(item);
                if (room == null)
                    continue;

                SpawnRow(room);
                added++;
            }

            return added;
        }

        private static LobbyRoomDto ToActiveRoom(MyMatchItemDto item)
        {
            if (item == null || item.Match == null || item.Match.Id <= 0)
                return null;

            var match = item.Match;
            var me = NetworkManager.Instance != null && NetworkManager.Instance.CurrentUser != null
                ? NetworkManager.Instance.CurrentUser.Id
                : 0;
            var opponent = GameText.Get("ui.lobby.room_default");
            if (match.Players != null)
            {
                for (var index = 0; index < match.Players.Length; index++)
                {
                    var seat = match.Players[index];
                    if (seat == null || !seat.UserId.HasValue || seat.UserId.Value == me)
                        continue;
                    if (!string.IsNullOrWhiteSpace(seat.Nickname))
                    {
                        opponent = seat.Nickname.Trim();
                        break;
                    }
                }
            }

            return new LobbyRoomDto
            {
                MatchId = match.Id,
                RoomName = opponent,
                CurrentPlayersCount = match.PlayerCount,
                MaxPlayers = match.MaxPlayers,
                HasPassword = false,
                PlayMode = "async",
                IsActiveMatch = true,
                IsMyTurn = item.IsMyTurn,
                TurnDeadlineAt = item.TurnDeadlineAt,
            };
        }

        private void SpawnRow(LobbyRoomDto room)
        {
            if (room == null || lobbyRowPrefab == null || lobbyContainer == null)
                return;

            GameObject rowObject;
            if (_usedRows < _rowPool.Count)
            {
                rowObject = _rowPool[_usedRows];
            }
            else
            {
                rowObject = Instantiate(lobbyRowPrefab, lobbyContainer);
                _rowPool.Add(rowObject);
            }

            _usedRows++;
            rowObject.transform.SetParent(lobbyContainer, false);
            rowObject.SetActive(true);
            rowObject.transform.SetSiblingIndex(_usedRows - 1);
            var row = rowObject.GetComponent<LobbyRoomRow>();
            if (row == null)
                row = rowObject.AddComponent<LobbyRoomRow>();

            if (room.IsActiveMatch)
                row.Bind(room, () => _ = EnterActiveMatch(room));
            else
                row.Bind(room, () => OnJoinClicked(room));
        }

        private async Task EnterActiveMatch(LobbyRoomDto room)
        {
            if (room == null || room.MatchId <= 0 || _busy || NetworkManager.Instance == null || UIManager.Instance == null)
                return;

            _busy = true;
            ShowEmpty(GameText.Get("ui.common.loading"));
            try
            {
                var state = await NetworkManager.Instance.GetMatchState(room.MatchId);
                if (this == null || state == null || state.Match == null)
                    return;

                NetworkManager.Instance.PinActiveMatch(state.Match, state);
                var gameplay = UIManager.Instance.GetScreen<GameplayScreen>();
                if (gameplay != null)
                    await gameplay.RestoreReconnectedMatch(MatchReconnectResponseDto.From(state), openSocket: false);

                UIManager.Instance.SwitchToScreen(ScreenType.Gameplay);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Yahtzee enter active match: " + exception.Message);
                ShowEmpty(GameText.FromException(exception));
            }
            finally
            {
                _busy = false;
            }
        }

        private void ReleaseRows()
        {
            for (var index = 0; index < _rowPool.Count; index++)
            {
                var row = _rowPool[index];
                if (row != null)
                    row.SetActive(false);
            }

            _usedRows = 0;
        }

        private void ShowEmpty(string message)
        {
            if (_emptyLabel == null)
                return;

            var show = !string.IsNullOrEmpty(message);
            _emptyLabel.gameObject.SetActive(show);
            if (show)
                _emptyLabel.text = message;

            // Keep the white list card (Figma Background+Shadow). Only hide the scroll when empty.
            if (_listCardImage != null)
            {
                _listCardImage.enabled = true;
                _listCardImage.color = LobbyChrome.White;
            }

            if (_listCardDepth != null)
                _listCardDepth.SetActive(true);
            if (_listScroll != null)
                _listScroll.SetActive(!show);
        }

        private void OnJoinClicked(LobbyRoomDto room)
        {
            if (room == null || _busy)
                return;

            if (!room.HasPassword)
            {
                _ = EnterRoom(room, null);
                return;
            }

            _pendingRoom = room;
            if (roomPasswordInputField != null)
                roomPasswordInputField.text = string.Empty;
            if (_passwordError != null)
                _passwordError.text = string.Empty;
            if (_passwordSubtitle != null)
            {
                var title = room != null && !string.IsNullOrWhiteSpace(room.RoomName)
                    ? room.RoomName.Trim()
                    : GameText.Get("ui.lobby.room_default");
                _passwordSubtitle.text = GameText.Format("ui.lobby.password_dialog_subtitle", title);
            }

            SetPasswordVisible(false);
            if (_passwordRoot != null)
            {
                _passwordRoot.SetActive(true);
                _passwordRoot.transform.SetAsLastSibling();
            }
        }

        private void ConfirmPassword()
        {
            if (_pendingRoom == null || _busy)
                return;

            var password = roomPasswordInputField != null ? roomPasswordInputField.text : string.Empty;
            _ = EnterRoom(_pendingRoom, password);
        }

        private async Task EnterRoom(LobbyRoomDto room, string password)
        {
            if (room == null || NetworkManager.Instance == null)
                return;

            _busy = true;
            try
            {
                var joined = await NetworkManager.Instance.JoinLobbyWithPassword(
                    room.MatchId.ToString(CultureInfo.InvariantCulture),
                    password);
                if (!joined || this == null)
                    return;

                if (_passwordRoot != null)
                    _passwordRoot.SetActive(false);
                PresentWaiting(NetworkManager.Instance.LastLobby);
            }
            catch (Exception exception)
            {
                if (_passwordRoot != null && _passwordRoot.activeSelf && _passwordError != null)
                {
                    _passwordError.color = LobbyChrome.Error;
                    _passwordError.text = GameText.FromException(exception);
                }
                else
                    ShowEmpty(GameText.FromException(exception));
            }
            finally
            {
                _busy = false;
            }
        }

        private void HandleLobbyJoinFailed(string message)
        {
            if (!isActiveAndEnabled || _passwordRoot == null || !_passwordRoot.activeSelf)
                return;

            if (_passwordError != null)
            {
                _passwordError.color = LobbyChrome.Error;
                _passwordError.text = string.IsNullOrEmpty(message)
                    ? GameText.Get("ui.lobby.wrong_password")
                    : GameText.FromError(ApiErrorCode.InvalidPassword, message);
            }
        }

        private void PresentList()
        {
            if (_listRoot != null)
                _listRoot.SetActive(true);
            if (_passwordRoot != null)
                _passwordRoot.SetActive(false);
            if (_waitingRoot != null)
                _waitingRoot.SetActive(false);
            _waitingMatch = null;
        }

        private void PresentWaiting(MatchState match)
        {
            _waitingMatch = match;
            if (_listRoot != null)
                _listRoot.SetActive(false);
            if (_passwordRoot != null)
                _passwordRoot.SetActive(false);
            if (_waitingRoot != null)
                _waitingRoot.SetActive(true);

            var title = match != null && match.Players != null ? RoomTitle(match) : GameText.Get("ui.lobby.room_default");
            var count = match != null ? match.PlayerCount : 0;
            var max = match != null ? match.MaxPlayers : 0;
            var names = PlayerNames(match);
            if (_waitingLabel != null)
                _waitingLabel.text = title + "\n" + GameText.Format("ui.lobby.players_line", count, max) + "\n" + names;

            var localId = NetworkManager.Instance != null && NetworkManager.Instance.CurrentUser != null
                ? NetworkManager.Instance.CurrentUser.Id
                : 0;
            var host = match != null && match.HostUserId.HasValue && match.HostUserId.Value == localId;
            if (_startButton != null)
                _startButton.gameObject.SetActive(host);

            if (match != null && NetworkManager.Instance != null)
                _ = Watch(match.Id);
        }

        private async Task Watch(int matchId)
        {
            try
            {
                await NetworkManager.Instance.WatchLobby(matchId.ToString(CultureInfo.InvariantCulture));
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Yatzy lobby watch: " + exception.Message);
            }
        }

        private async void HandleMatchStarted(MatchStartedEvent started)
        {
            if (!isActiveAndEnabled || _enteringGame || started == null || _waitingMatch == null || started.MatchId != _waitingMatch.Id)
                return;

            if (NetworkManager.Instance == null)
                return;

            _enteringGame = true;
            try
            {
                await NetworkManager.Instance.SendReconnectRequest(started.MatchId.ToString(CultureInfo.InvariantCulture));
                if (this == null || UIManager.Instance == null)
                    return;

                var gameplay = GameplayScreen.Instance != null
                    ? GameplayScreen.Instance
                    : FindAnyObjectByType<GameplayScreen>(FindObjectsInactive.Include);
                if (gameplay != null)
                    gameplay.InitializeMatchMode(true, started.MatchId.ToString(CultureInfo.InvariantCulture));
                UIManager.Instance.SwitchToScreen(ScreenType.Gameplay);
            }
            catch (Exception exception)
            {
                _enteringGame = false;
                Debug.LogWarning("Yatzy lobby start: " + exception.Message);
            }
        }

        private async void StartWaitingMatch()
        {
            if (_busy || _waitingMatch == null || NetworkManager.Instance == null)
                return;

            _busy = true;
            _enteringGame = true;
            try
            {
                await NetworkManager.Instance.StartLobbyMatch(_waitingMatch.Id.ToString(CultureInfo.InvariantCulture));
                if (this == null || UIManager.Instance == null)
                    return;

                var gameplay = GameplayScreen.Instance != null
                    ? GameplayScreen.Instance
                    : FindAnyObjectByType<GameplayScreen>(FindObjectsInactive.Include);
                if (gameplay != null)
                    gameplay.InitializeMatchMode(true, _waitingMatch.Id.ToString(CultureInfo.InvariantCulture));
                UIManager.Instance.SwitchToScreen(ScreenType.Gameplay);
            }
            catch (Exception exception)
            {
                _enteringGame = false;
                if (_waitingLabel != null)
                {
                    _waitingLabel.color = LobbyChrome.Error;
                    _waitingLabel.text = GameText.FromException(exception);
                }
            }
            finally
            {
                _busy = false;
            }
        }

        private async void LeaveWaitingMatch()
        {
            if (_busy)
                return;

            var match = _waitingMatch;
            _busy = true;
            try
            {
                if (match != null && NetworkManager.Instance != null)
                    await NetworkManager.Instance.LeaveLobby(match.Id.ToString(CultureInfo.InvariantCulture));
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Yatzy lobby leave: " + exception.Message);
            }
            finally
            {
                _busy = false;
            }

            if (this == null)
                return;

            PresentList();
            QueueRefresh(true);
        }

        private void OpenCreateLobby()
        {
            if (UIManager.Instance != null)
                UIManager.Instance.SwitchToScreen(ScreenType.CustomLobby);
        }

        private void ClosePassword()
        {
            _pendingRoom = null;
            if (_passwordRoot != null)
                _passwordRoot.SetActive(false);
        }

        private void ReturnToMenu()
        {
            if (UIManager.Instance != null)
                UIManager.Instance.SwitchToScreen(ScreenType.OnlineMenu);
        }

        private static string RoomTitle(MatchState match)
        {
            if (match.Players == null)
                return GameText.Get("ui.lobby.host_lobby");

            for (var index = 0; index < match.Players.Length; index++)
            {
                var seat = match.Players[index];
                if (seat == null || !seat.IsHost)
                    continue;

                var nickname = string.IsNullOrWhiteSpace(seat.Nickname) ? GameText.Get("ui.gameplay.player_default") : seat.Nickname.Trim();
                return GameText.Format("ui.lobby.host_lobby_named", nickname);
            }

            return GameText.Get("ui.lobby.host_lobby");
        }

        private static string PlayerNames(MatchState match)
        {
            if (match == null || match.Players == null || match.Players.Length == 0)
                return GameText.Get("ui.lobby.nobody_yet");

            var names = new List<string>(match.Players.Length);
            for (var index = 0; index < match.Players.Length; index++)
            {
                var seat = match.Players[index];
                if (seat == null)
                    continue;

                var nickname = string.IsNullOrWhiteSpace(seat.Nickname) ? GameText.Get("ui.gameplay.player_default") : seat.Nickname.Trim();
                names.Add(seat.IsHost ? nickname + " " + GameText.Get("ui.lobby.host_suffix") : nickname);
            }

            return names.Count == 0 ? GameText.Get("ui.lobby.nobody_yet") : string.Join("\n", names);
        }

        private void BuildInterface()
        {
            LobbyChrome.ClearIconCache();
            _listRoot = new GameObject("List", typeof(RectTransform), typeof(VerticalLayoutGroup));
            _listRoot.layer = gameObject.layer;
            _listRoot.transform.SetParent(transform, false);
            Stretch((RectTransform)_listRoot.transform);
            var rootLayout = _listRoot.GetComponent<VerticalLayoutGroup>();
            rootLayout.padding = new RectOffset(
                Mathf.RoundToInt(UiFactory.FigmaPx(ModeHubFactory.PagePadX)),
                Mathf.RoundToInt(UiFactory.FigmaPx(ModeHubFactory.PagePadX)),
                Mathf.RoundToInt(UiFactory.FigmaPx(ModeHubFactory.PagePadTop)),
                Mathf.RoundToInt(UiFactory.FigmaPx(24f)));
            rootLayout.spacing = UiFactory.FigmaPx(24f);
            rootLayout.childAlignment = TextAnchor.UpperCenter;
            rootLayout.childControlWidth = true;
            rootLayout.childControlHeight = true;
            rootLayout.childForceExpandWidth = true;
            rootLayout.childForceExpandHeight = false;

            var title = UiFactory.CreateFigmaLabel(
                _listRoot.transform, "Title", GameText.Get("ui.lobby.list_title"),
                ModeHubFactory.TitleSize, LobbyChrome.ExtraBold, LobbyChrome.Accent, TextAlignmentOptions.Center);
            ModeHubFactory.StyleMenuTitle(title, centered: true);
            var titleLe = title.gameObject.AddComponent<LayoutElement>();
            titleLe.preferredHeight = UiFactory.FigmaPx(ModeHubFactory.TitleLine);
            titleLe.minHeight = titleLe.preferredHeight;

            var filters = new GameObject("Filters", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            filters.layer = gameObject.layer;
            filters.transform.SetParent(_listRoot.transform, false);
            var filtersLayout = filters.GetComponent<VerticalLayoutGroup>();
            filtersLayout.spacing = UiFactory.FigmaPx(16f);
            filtersLayout.childAlignment = TextAnchor.UpperLeft;
            filtersLayout.childControlWidth = true;
            filtersLayout.childControlHeight = true;
            filtersLayout.childForceExpandWidth = true;
            filtersLayout.childForceExpandHeight = false;

            var searchWrap = new GameObject("SearchWrap", typeof(RectTransform), typeof(LayoutElement));
            searchWrap.layer = gameObject.layer;
            searchWrap.transform.SetParent(filters.transform, false);
            var searchWrapLe = searchWrap.GetComponent<LayoutElement>();
            // Figma 103:16 — h=56 with py≈17; lock min so layout cannot squash the field.
            var searchHeight = UiFactory.FigmaPx(56f);
            searchWrapLe.preferredHeight = searchHeight;
            searchWrapLe.minHeight = searchHeight;
            searchWrapLe.flexibleHeight = 0f;
            searchInputField = LobbyChrome.CreateField(
                searchWrap.transform, "Search", GameText.Get("ui.lobby.search_placeholder"), 56f, LobbyChrome.White, 48f, 16f);
            Stretch(searchInputField.GetComponent<RectTransform>());
            var searchFieldLe = searchInputField.GetComponent<LayoutElement>() ?? searchInputField.gameObject.AddComponent<LayoutElement>();
            searchFieldLe.preferredHeight = searchHeight;
            searchFieldLe.minHeight = searchHeight;
            searchFieldLe.flexibleHeight = 0f;
            LobbyChrome.AddHardDepth(searchInputField.transform, LobbyChrome.SoftDepth, 16f, 335, 56);
            // Match Figma vertical padding feel (py-17) for placeholder/text.
            var textPadY = UiFactory.FigmaPx(17f);
            if (searchInputField.textComponent != null)
            {
                var tr = searchInputField.textComponent.rectTransform;
                tr.offsetMin = new Vector2(tr.offsetMin.x, textPadY);
                tr.offsetMax = new Vector2(tr.offsetMax.x, -textPadY);
            }
            if (searchInputField.placeholder is TextMeshProUGUI ph)
            {
                var pr = ph.rectTransform;
                pr.offsetMin = new Vector2(pr.offsetMin.x, textPadY);
                pr.offsetMax = new Vector2(pr.offsetMax.x, -textPadY);
            }

            var searchIcon = LobbyChrome.AddIcon(searchWrap.transform, LobbyChrome.IconSearch, 16f, 16f, LobbyChrome.TextHint);
            var iconRt = searchIcon.rectTransform;
            var searchLe = searchIcon.GetComponent<LayoutElement>();
            if (searchLe != null)
                searchLe.ignoreLayout = true;
            iconRt.anchorMin = new Vector2(0f, 0.5f);
            iconRt.anchorMax = new Vector2(0f, 0.5f);
            iconRt.pivot = new Vector2(0.5f, 0.5f);
            iconRt.anchoredPosition = new Vector2(UiFactory.FigmaPx(16f + 8f), 0f);
            iconRt.sizeDelta = new Vector2(UiFactory.FigmaPx(16f), UiFactory.FigmaPx(16f));

            var toggleRow = new GameObject("Toggles", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            toggleRow.layer = gameObject.layer;
            toggleRow.transform.SetParent(filters.transform, false);
            toggleRow.GetComponent<LayoutElement>().preferredHeight = UiFactory.FigmaPx(40f);
            toggleRow.GetComponent<LayoutElement>().minHeight = UiFactory.FigmaPx(40f);
            var toggleLayout = toggleRow.GetComponent<HorizontalLayoutGroup>();
            toggleLayout.spacing = UiFactory.FigmaPx(8f);
            toggleLayout.childAlignment = TextAnchor.MiddleLeft;
            toggleLayout.childControlWidth = true;
            toggleLayout.childControlHeight = true;
            toggleLayout.childForceExpandWidth = true;
            toggleLayout.childForceExpandHeight = false;
            hideFullToggle = LobbyChrome.CreatePillToggle(toggleRow.transform, "HideFull", GameText.Get("ui.lobby.hide_full"), true);
            hidePasswordToggle = LobbyChrome.CreatePillToggle(toggleRow.transform, "HidePassword", GameText.Get("ui.lobby.hide_password"), false);
            LobbyChrome.FitPillToggleInRow(hideFullToggle);
            LobbyChrome.FitPillToggleInRow(hidePasswordToggle);

            // Figma 103:31 Background+Shadow — white Face above SoftDepth ledge (same stack as shadow buttons).
            // Putting SoftDepth on a child that draws over the card Image made the empty state look gray.
            var listCard = new GameObject("ListCard", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            listCard.layer = gameObject.layer;
            listCard.transform.SetParent(_listRoot.transform, false);
            listCard.GetComponent<LayoutElement>().flexibleHeight = 1f;
            listCard.GetComponent<LayoutElement>().minHeight = UiFactory.FigmaPx(220f);
            var listCardHit = listCard.GetComponent<Image>();
            listCardHit.sprite = UiFactory.SolidSprite;
            listCardHit.color = new Color(1f, 1f, 1f, 0.001f);
            listCardHit.raycastTarget = false;
            LobbyChrome.AddHardDepth(listCard.transform, LobbyChrome.SoftDepth, 24f, 335, 420);
            _listCardDepth = listCard.transform.Find("DepthLedge")?.gameObject;

            var listFace = new GameObject("Face", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            listFace.layer = gameObject.layer;
            listFace.transform.SetParent(listCard.transform, false);
            UiFactory.Stretch(listFace.GetComponent<RectTransform>());
            _listCardImage = listFace.GetComponent<Image>();
            _listCardImage.sprite = UiFactory.SolidSprite;
            _listCardImage.color = LobbyChrome.White;
            LobbyChrome.ApplyRounded(listFace, 24f, 335, 420);
            var cardLayout = listFace.GetComponent<VerticalLayoutGroup>();
            cardLayout.padding = new RectOffset(
                Mathf.RoundToInt(UiFactory.FigmaPx(16f)),
                Mathf.RoundToInt(UiFactory.FigmaPx(16f)),
                Mathf.RoundToInt(UiFactory.FigmaPx(16f)),
                Mathf.RoundToInt(UiFactory.FigmaPx(16f)));
            cardLayout.spacing = UiFactory.FigmaPx(12f);
            cardLayout.childAlignment = TextAnchor.UpperCenter;
            cardLayout.childControlWidth = true;
            cardLayout.childControlHeight = true;
            cardLayout.childForceExpandWidth = true;
            cardLayout.childForceExpandHeight = false;

            var scroll = CreateScroll(listFace.transform, out var content);
            _listScroll = scroll.gameObject;
            _scroll = scroll.GetComponent<ScrollRect>();
            var scrollLe = scroll.GetComponent<LayoutElement>();
            scrollLe.flexibleHeight = 1f;
            scrollLe.minHeight = UiFactory.FigmaPx(160f);
            lobbyContainer = content;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = UiFactory.FigmaPx(12f);
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            lobbyRowPrefab = BuildRowTemplate();
            lobbyRowPrefab.transform.SetParent(transform, false);
            lobbyRowPrefab.SetActive(false);

            _emptyLabel = UiFactory.CreateFigmaLabel(
                listFace.transform, "Empty", GameText.Get("ui.lobby.empty_list"),
                16f, FontWeight.Bold, LobbyChrome.TextMuted, TextAlignmentOptions.Center);
            var emptyLe = _emptyLabel.gameObject.AddComponent<LayoutElement>();
            emptyLe.ignoreLayout = true;
            var emptyRt = _emptyLabel.rectTransform;
            emptyRt.anchorMin = new Vector2(0.5f, 0.5f);
            emptyRt.anchorMax = new Vector2(0.5f, 0.5f);
            emptyRt.pivot = new Vector2(0.5f, 0.5f);
            emptyRt.sizeDelta = new Vector2(UiFactory.FigmaPx(260f), UiFactory.FigmaPx(48f));
            emptyRt.anchoredPosition = Vector2.zero;
            _emptyLabel.gameObject.SetActive(false);

            var actions = new GameObject("Actions", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            actions.layer = gameObject.layer;
            actions.transform.SetParent(_listRoot.transform, false);
            var actionsHeight = UiFactory.FigmaPx(64f);
            var actionsLe = actions.GetComponent<LayoutElement>();
            actionsLe.preferredHeight = actionsHeight;
            actionsLe.minHeight = actionsHeight;
            actionsLe.flexibleHeight = 0f;
            var actionsLayout = actions.GetComponent<HorizontalLayoutGroup>();
            actionsLayout.spacing = UiFactory.FigmaPx(12f);
            actionsLayout.childAlignment = TextAnchor.MiddleCenter;
            actionsLayout.childControlWidth = true;
            actionsLayout.childControlHeight = true;
            // Figma 103:94 — equal ~158px siblings (gap 12), content centered; not content-fit widths.
            actionsLayout.childForceExpandWidth = true;
            actionsLayout.childForceExpandHeight = true;

            var refresh = LobbyChrome.CreateShadowButton(
                actions.transform, "Refresh", LobbyChrome.ShadowKind.Neutral, 64f, 16f, RefreshWithFilters);
            LobbyChrome.BuildIconCaption(
                refresh,
                LobbyChrome.IconRefresh,
                18f,
                18f,
                LobbyChrome.TextDark,
                GameText.Get("ui.lobby.refresh"),
                18f,
                LobbyChrome.ExtraBold,
                LobbyChrome.TextDark,
                8f);
            LobbyChrome.EqualizeActionButton(refresh);

            createNewLobbyButton = LobbyChrome.CreateShadowButton(
                actions.transform, "Create", LobbyChrome.ShadowKind.Primary, 64f, 16f, null);
            LobbyChrome.BuildIconCaption(
                createNewLobbyButton,
                LobbyChrome.IconPlusWhite,
                15.75f,
                18f,
                LobbyChrome.White,
                GameText.Get("ui.lobby.create_room"),
                18f,
                LobbyChrome.ExtraBold,
                LobbyChrome.White,
                8f);
            LobbyChrome.EqualizeActionButton(createNewLobbyButton);

            LobbyChrome.CreateOutlineButton(
                _listRoot.transform, "Back", GameText.Get("ui.common.back"), 64f, ModeHubFactory.BackRadius, ReturnToMenu);

            BuildPasswordPanel();
            BuildWaitingPanel();
            MarkBuiltLocale();
        }

        public static GameObject BuildPasswordCardForBake(Transform parent)
        {
            return BuildPasswordCardCore(parent, parent != null ? parent.gameObject.layer : 0);
        }

        private void BuildPasswordPanel()
        {
            _passwordRoot = new GameObject("PasswordPanel", typeof(RectTransform), typeof(Image));
            _passwordRoot.layer = gameObject.layer;
            _passwordRoot.transform.SetParent(transform, false);
            Stretch((RectTransform)_passwordRoot.transform);
            _passwordRoot.GetComponent<Image>().color = LobbyChrome.DimOverlay;

            GameObject card = null;
            if (LobbyChrome.PreferPrefabs)
            {
                var prefab = UiPrefabCatalog.Active?.lobbyPasswordCard;
                if (prefab != null)
                    card = UiFactory.InstantiateControl(prefab, _passwordRoot.transform, "Card");
            }

            if (card == null)
                card = BuildPasswordCardCore(_passwordRoot.transform, gameObject.layer);

            WirePasswordCard(card);
            _passwordRoot.SetActive(false);
        }

        private void WirePasswordCard(GameObject card)
        {
            if (card == null)
                return;

            _passwordSubtitle = card.transform.Find("Heading/Subtitle")?.GetComponent<TextMeshProUGUI>();
            roomPasswordInputField = card.transform.Find("FieldBlock/FieldWrap/RoomPassword")?.GetComponent<TMP_InputField>();
            if (roomPasswordInputField != null)
                roomPasswordInputField.contentType = TMP_InputField.ContentType.Password;

            _passwordError = card.transform.Find("FieldBlock/PasswordError")?.GetComponent<TextMeshProUGUI>();
            _passwordEyeIcon = card.transform.Find("FieldBlock/FieldWrap/Eye/Icon")?.GetComponent<Image>();

            var eyeBtn = card.transform.Find("FieldBlock/FieldWrap/Eye")?.GetComponent<Button>();
            if (eyeBtn != null)
            {
                eyeBtn.onClick.RemoveAllListeners();
                eyeBtn.onClick.AddListener(TogglePasswordVisible);
            }

            var cancel = card.transform.Find("Buttons/Cancel")?.GetComponent<Button>();
            if (cancel != null)
            {
                cancel.onClick.RemoveAllListeners();
                cancel.onClick.AddListener(ClosePassword);
                LobbyChrome.SetButtonCaption(cancel, GameText.Get("ui.common.cancel"), 16f, LobbyChrome.ExtraBold, LobbyChrome.TextDark);
            }

            _confirmPasswordButton = card.transform.Find("Buttons/Confirm")?.GetComponent<Button>();
            if (_confirmPasswordButton != null)
            {
                _confirmPasswordButton.onClick.RemoveAllListeners();
                LobbyChrome.SetButtonCaption(
                    _confirmPasswordButton, GameText.Get("ui.common.join"), 16f, LobbyChrome.ExtraBold, LobbyChrome.White);
            }

            SetPasswordVisible(false);
        }

        private static GameObject BuildPasswordCardCore(Transform parent, int layer)
        {
            var card = new GameObject("Card", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            card.layer = layer;
            if (parent != null)
                card.transform.SetParent(parent, false);
            var cardRt = card.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(UiFactory.FigmaPx(328f), UiFactory.FigmaPx(420f));
            var cardImg = card.GetComponent<Image>();
            cardImg.sprite = UiFactory.SolidSprite;
            cardImg.color = LobbyChrome.White;
            LobbyChrome.ApplyRounded(card, 40f, 328, 420);
            LobbyChrome.AddHardDepth(card.transform, LobbyChrome.SoftDepth, 40f, 328, 420);

            var cardLayout = card.GetComponent<VerticalLayoutGroup>();
            cardLayout.padding = new RectOffset(
                Mathf.RoundToInt(UiFactory.FigmaPx(32f)),
                Mathf.RoundToInt(UiFactory.FigmaPx(32f)),
                Mathf.RoundToInt(UiFactory.FigmaPx(32f)),
                Mathf.RoundToInt(UiFactory.FigmaPx(32f)));
            cardLayout.spacing = 0f;
            cardLayout.childAlignment = TextAnchor.UpperCenter;
            cardLayout.childControlWidth = true;
            cardLayout.childControlHeight = true;
            cardLayout.childForceExpandWidth = true;
            cardLayout.childForceExpandHeight = false;

            var badgeWrap = new GameObject("Badge", typeof(RectTransform), typeof(LayoutElement));
            badgeWrap.layer = layer;
            badgeWrap.transform.SetParent(card.transform, false);
            badgeWrap.GetComponent<LayoutElement>().preferredHeight = UiFactory.FigmaPx(104f);
            var ring = new GameObject("Ring", typeof(RectTransform), typeof(Image));
            ring.layer = layer;
            ring.transform.SetParent(badgeWrap.transform, false);
            var ringRt = ring.GetComponent<RectTransform>();
            ringRt.anchorMin = new Vector2(0.5f, 1f);
            ringRt.anchorMax = new Vector2(0.5f, 1f);
            ringRt.pivot = new Vector2(0.5f, 1f);
            ringRt.sizeDelta = new Vector2(UiFactory.FigmaPx(80f), UiFactory.FigmaPx(80f));
            ring.GetComponent<Image>().sprite = UiFactory.SolidSprite;
            ring.GetComponent<Image>().color = LobbyChrome.LockRing;
            LobbyChrome.ApplyRounded(ring, 999f, 80, 80, true);
            var core = new GameObject("Core", typeof(RectTransform), typeof(Image));
            core.layer = layer;
            core.transform.SetParent(ring.transform, false);
            var coreRt = core.GetComponent<RectTransform>();
            coreRt.anchorMin = new Vector2(0.5f, 0.5f);
            coreRt.anchorMax = new Vector2(0.5f, 0.5f);
            coreRt.sizeDelta = new Vector2(UiFactory.FigmaPx(48f), UiFactory.FigmaPx(48f));
            core.GetComponent<Image>().sprite = UiFactory.SolidSprite;
            core.GetComponent<Image>().color = LobbyChrome.AccentAlt;
            LobbyChrome.ApplyRounded(core, 999f, 48, 48, true);
            var lockGlyph = LobbyChrome.AddIcon(core.transform, LobbyChrome.IconLockWhite, 17.5f, 20f, LobbyChrome.White);
            var lockLe = lockGlyph.GetComponent<LayoutElement>();
            if (lockLe != null)
                lockLe.ignoreLayout = true;
            lockGlyph.rectTransform.anchoredPosition = Vector2.zero;

            var heading = new GameObject("Heading", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            heading.layer = layer;
            heading.transform.SetParent(card.transform, false);
            heading.GetComponent<LayoutElement>().preferredHeight = UiFactory.FigmaPx(88f);
            var headingLayout = heading.GetComponent<VerticalLayoutGroup>();
            headingLayout.spacing = UiFactory.FigmaPx(8f);
            headingLayout.padding = new RectOffset(0, 0, 0, Mathf.RoundToInt(UiFactory.FigmaPx(24f)));
            headingLayout.childAlignment = TextAnchor.UpperCenter;
            headingLayout.childControlWidth = true;
            headingLayout.childControlHeight = true;
            headingLayout.childForceExpandWidth = true;
            headingLayout.childForceExpandHeight = false;
            UiFactory.CreateFigmaLabel(
                heading.transform, "Title", GameText.Get("ui.lobby.password_dialog_title"),
                24f, LobbyChrome.ExtraBold, LobbyChrome.AccentAlt, TextAlignmentOptions.Center, 0.07f);
            var subtitle = UiFactory.CreateFigmaLabel(
                heading.transform, "Subtitle", string.Empty,
                14f, FontWeight.SemiBold, LobbyChrome.TextHint, TextAlignmentOptions.Center);
            subtitle.enableWordWrapping = true;

            var fieldBlock = new GameObject("FieldBlock", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            fieldBlock.layer = layer;
            fieldBlock.transform.SetParent(card.transform, false);
            fieldBlock.GetComponent<LayoutElement>().preferredHeight = UiFactory.FigmaPx(120f);
            var fieldLayout = fieldBlock.GetComponent<VerticalLayoutGroup>();
            fieldLayout.spacing = UiFactory.FigmaPx(8f);
            fieldLayout.padding = new RectOffset(0, 0, 0, Mathf.RoundToInt(UiFactory.FigmaPx(24f)));
            fieldLayout.childControlWidth = true;
            fieldLayout.childControlHeight = true;
            fieldLayout.childForceExpandWidth = true;
            fieldLayout.childForceExpandHeight = false;
            UiFactory.CreateFigmaLabel(
                fieldBlock.transform, "FieldLabel", GameText.Get("ui.lobby.password_caption"),
                14f, LobbyChrome.ExtraBold, LobbyChrome.TextDark, TextAlignmentOptions.MidlineLeft, 0.041f);

            var fieldWrap = new GameObject("FieldWrap", typeof(RectTransform), typeof(LayoutElement));
            fieldWrap.layer = layer;
            fieldWrap.transform.SetParent(fieldBlock.transform, false);
            fieldWrap.GetComponent<LayoutElement>().preferredHeight = UiFactory.FigmaPx(56f);
            var passwordField = LobbyChrome.CreateField(
                fieldWrap.transform, "RoomPassword", GameText.Get("ui.common.password"), 56f, LobbyChrome.White, 20f, 48f);
            Stretch(passwordField.GetComponent<RectTransform>());
            LobbyChrome.AddHardDepth(passwordField.transform, LobbyChrome.SoftDepth, 16f, 335, 56);
            passwordField.contentType = TMP_InputField.ContentType.Password;

            var eyeBtn = new GameObject("Eye", typeof(RectTransform), typeof(Image), typeof(Button));
            eyeBtn.layer = layer;
            eyeBtn.transform.SetParent(fieldWrap.transform, false);
            var eyeRt = eyeBtn.GetComponent<RectTransform>();
            eyeRt.anchorMin = new Vector2(1f, 0.5f);
            eyeRt.anchorMax = new Vector2(1f, 0.5f);
            eyeRt.pivot = new Vector2(1f, 0.5f);
            eyeRt.sizeDelta = new Vector2(UiFactory.FigmaPx(44f), UiFactory.FigmaPx(44f));
            eyeRt.anchoredPosition = new Vector2(-UiFactory.FigmaPx(6f), 0f);
            eyeBtn.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.001f);
            var eyeIcon = LobbyChrome.AddIcon(eyeBtn.transform, LobbyChrome.IconEyeSlash, 28f, 28f, LobbyChrome.TextHint);
            var eyeLe = eyeIcon.GetComponent<LayoutElement>();
            if (eyeLe != null)
                eyeLe.ignoreLayout = true;
            eyeIcon.rectTransform.anchoredPosition = Vector2.zero;

            UiFactory.CreateFigmaLabel(
                fieldBlock.transform, "PasswordError", string.Empty,
                12f, FontWeight.Bold, LobbyChrome.Error, TextAlignmentOptions.MidlineLeft, 0.0234f);

            var buttons = new GameObject("Buttons", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            buttons.layer = layer;
            buttons.transform.SetParent(card.transform, false);
            buttons.GetComponent<LayoutElement>().preferredHeight = UiFactory.FigmaPx(56f);
            var buttonsLayout = buttons.GetComponent<HorizontalLayoutGroup>();
            buttonsLayout.spacing = UiFactory.FigmaPx(12f);
            buttonsLayout.childControlWidth = true;
            buttonsLayout.childControlHeight = true;
            buttonsLayout.childForceExpandWidth = true;
            buttonsLayout.childForceExpandHeight = true;

            var cancel = LobbyChrome.CreateShadowButton(
                buttons.transform, "Cancel", LobbyChrome.ShadowKind.Neutral, 56f, 16f, null);
            LobbyChrome.SetButtonCaption(cancel, GameText.Get("ui.common.cancel"), 16f, LobbyChrome.ExtraBold, LobbyChrome.TextDark);

            var confirm = LobbyChrome.CreateShadowButton(
                buttons.transform, "Confirm", LobbyChrome.ShadowKind.Primary, 56f, 16f, null);
            LobbyChrome.SetButtonCaption(confirm, GameText.Get("ui.common.join"), 16f, LobbyChrome.ExtraBold, LobbyChrome.White);

            return card;
        }

        private void TogglePasswordVisible()
        {
            SetPasswordVisible(!_passwordVisible);
        }

        private void SetPasswordVisible(bool visible)
        {
            _passwordVisible = visible;
            if (roomPasswordInputField != null)
            {
                roomPasswordInputField.contentType = visible
                    ? TMP_InputField.ContentType.Standard
                    : TMP_InputField.ContentType.Password;
                roomPasswordInputField.ForceLabelUpdate();
            }

            if (_passwordEyeIcon != null)
                _passwordEyeIcon.sprite = LobbyChrome.LoadIcon(visible ? LobbyChrome.IconEye : LobbyChrome.IconEyeSlash);
        }

        private void BuildWaitingPanel()
        {
            _waitingRoot = new GameObject("Waiting", typeof(RectTransform), typeof(VerticalLayoutGroup));
            _waitingRoot.layer = gameObject.layer;
            _waitingRoot.transform.SetParent(transform, false);
            Stretch((RectTransform)_waitingRoot.transform);
            var layout = _waitingRoot.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(
                Mathf.RoundToInt(UiFactory.FigmaPx(ModeHubFactory.PagePadX)),
                Mathf.RoundToInt(UiFactory.FigmaPx(ModeHubFactory.PagePadX)),
                Mathf.RoundToInt(UiFactory.FigmaPx(ModeHubFactory.PagePadTop)),
                Mathf.RoundToInt(UiFactory.FigmaPx(24f)));
            layout.spacing = UiFactory.FigmaPx(16f);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var caption = UiFactory.CreateFigmaLabel(
                _waitingRoot.transform, "WaitingTitle", GameText.Get("ui.lobby.waiting_title"),
                ModeHubFactory.TitleSize, LobbyChrome.ExtraBold, LobbyChrome.Accent, TextAlignmentOptions.Center);
            ModeHubFactory.StyleMenuTitle(caption, centered: true);
            var captionLe = caption.gameObject.AddComponent<LayoutElement>();
            captionLe.preferredHeight = UiFactory.FigmaPx(ModeHubFactory.TitleLine);
            captionLe.minHeight = captionLe.preferredHeight;

            _waitingLabel = UiFactory.CreateFigmaLabel(
                _waitingRoot.transform, "WaitingBody", string.Empty,
                16f, FontWeight.Bold, LobbyChrome.TextMuted, TextAlignmentOptions.Top);
            _waitingLabel.enableWordWrapping = true;
            var bodyLe = _waitingLabel.gameObject.AddComponent<LayoutElement>();
            bodyLe.flexibleHeight = 1f;
            bodyLe.minHeight = UiFactory.FigmaPx(160f);

            _startButton = LobbyChrome.CreateShadowButton(
                _waitingRoot.transform, "Start", LobbyChrome.ShadowKind.Primary, 64f, 16f, StartWaitingMatch);
            LobbyChrome.SetButtonCaption(_startButton, GameText.Get("ui.common.start"), 18f, LobbyChrome.ExtraBold, LobbyChrome.White);

            LobbyChrome.CreateOutlineButton(
                _waitingRoot.transform, "Leave", GameText.Get("ui.lobby.leave_room"), 64f, 12f, LeaveWaitingMatch);

            _waitingRoot.SetActive(false);
        }

        public static GameObject BuildRowTemplateForBake(Transform parent)
        {
            return BuildRowTemplateCore(parent, parent != null ? parent.gameObject.layer : 0);
        }

        private GameObject BuildRowTemplate()
        {
            if (LobbyChrome.PreferPrefabs)
            {
                var prefab = UiPrefabCatalog.Active?.lobbyRoomRow;
                if (prefab != null)
                {
                    var go = UiFactory.InstantiateControl(prefab, transform, "LobbyRow");
                    go.SetActive(false);
                    var view = go.GetComponent<LobbyRoomRow>();
                    if (view != null)
                        view.ResolveBindings();
                    return go;
                }
            }

            return BuildRowTemplateCore(transform, gameObject.layer);
        }

        private static GameObject BuildRowTemplateCore(Transform parent, int layer)
        {
            var row = new GameObject("LobbyRow", typeof(RectTransform), typeof(Image), typeof(LayoutElement), typeof(LobbyRoomRow));
            row.layer = layer;
            if (parent != null)
                row.transform.SetParent(parent, false);
            var bg = row.GetComponent<Image>();
            bg.sprite = UiFactory.SolidSprite;
            bg.color = LobbyChrome.PageBg;
            LobbyChrome.ApplyRounded(row, 16f, 303, 76);
            var element = row.GetComponent<LayoutElement>();
            element.minHeight = UiFactory.FigmaPx(76f);
            element.preferredHeight = UiFactory.FigmaPx(76f);

            var pad = new GameObject("Pad", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            pad.layer = layer;
            pad.transform.SetParent(row.transform, false);
            Stretch(pad.GetComponent<RectTransform>());
            var h = pad.GetComponent<HorizontalLayoutGroup>();
            h.padding = new RectOffset(
                Mathf.RoundToInt(UiFactory.FigmaPx(16f)),
                Mathf.RoundToInt(UiFactory.FigmaPx(16f)),
                Mathf.RoundToInt(UiFactory.FigmaPx(16f)),
                Mathf.RoundToInt(UiFactory.FigmaPx(16f)));
            h.spacing = UiFactory.FigmaPx(12f);
            h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = false;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = true;

            var copy = new GameObject("Copy", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            copy.layer = layer;
            copy.transform.SetParent(pad.transform, false);
            copy.GetComponent<LayoutElement>().flexibleWidth = 1f;
            var copyLayout = copy.GetComponent<VerticalLayoutGroup>();
            copyLayout.spacing = UiFactory.FigmaPx(4f);
            copyLayout.childAlignment = TextAnchor.MiddleLeft;
            copyLayout.childControlWidth = true;
            copyLayout.childControlHeight = true;
            copyLayout.childForceExpandWidth = true;
            copyLayout.childForceExpandHeight = false;

            var titleRow = new GameObject("TitleRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            titleRow.layer = layer;
            titleRow.transform.SetParent(copy.transform, false);
            titleRow.GetComponent<LayoutElement>().preferredHeight = UiFactory.FigmaPx(28f);
            var titleLayout = titleRow.GetComponent<HorizontalLayoutGroup>();
            titleLayout.spacing = UiFactory.FigmaPx(8f);
            titleLayout.childAlignment = TextAnchor.MiddleLeft;
            titleLayout.childControlWidth = false;
            titleLayout.childControlHeight = true;
            titleLayout.childForceExpandWidth = false;
            titleLayout.childForceExpandHeight = true;

            var name = UiFactory.CreateFigmaLabel(
                titleRow.transform, "RoomName", GameText.Get("ui.lobby.room_default"),
                18f, LobbyChrome.ExtraBold, LobbyChrome.TextDark, TextAlignmentOptions.MidlineLeft);
            name.enableWordWrapping = false;
            name.overflowMode = TextOverflowModes.Ellipsis;
            var nameLe = name.gameObject.AddComponent<LayoutElement>();
            nameLe.flexibleWidth = 1f;

            var lockIcon = LobbyChrome.AddIcon(titleRow.transform, LobbyChrome.IconLock, 10.5f, 12f, LobbyChrome.TextMuted).gameObject;
            lockIcon.name = "LockIcon";
            var trophyIcon = LobbyChrome.AddIcon(titleRow.transform, LobbyChrome.IconTrophy, 13.5f, 12f, LobbyChrome.AccentAlt).gameObject;
            trophyIcon.name = "TrophyIcon";
            trophyIcon.SetActive(false);

            var meta = new GameObject("Meta", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            meta.layer = layer;
            meta.transform.SetParent(copy.transform, false);
            meta.GetComponent<LayoutElement>().preferredHeight = UiFactory.FigmaPx(16f);
            var metaLayout = meta.GetComponent<HorizontalLayoutGroup>();
            metaLayout.spacing = UiFactory.FigmaPx(8f);
            metaLayout.childAlignment = TextAnchor.MiddleLeft;
            metaLayout.childControlWidth = false;
            metaLayout.childControlHeight = true;
            metaLayout.childForceExpandWidth = false;
            metaLayout.childForceExpandHeight = true;

            var occupancy = UiFactory.CreateFigmaLabel(
                meta.transform, "Occupancy", "0/4",
                12f, FontWeight.Bold, LobbyChrome.TextMuted, TextAlignmentOptions.MidlineLeft, 0.0938f);
            var fill = LobbyChrome.CreateProgressBar(meta.transform, 0f);

            var join = LobbyChrome.CreateShadowButton(
                pad.transform, "Join", LobbyChrome.ShadowKind.Primary, 40f, 12f, null);
            join.GetComponent<LayoutElement>().flexibleWidth = 0f;
            join.GetComponent<LayoutElement>().preferredWidth = UiFactory.FigmaPx(104f);
            join.GetComponent<LayoutElement>().minWidth = UiFactory.FigmaPx(96f);
            LobbyChrome.SetButtonCaption(join, GameText.Get("ui.common.join"), 16f, LobbyChrome.ExtraBold, LobbyChrome.White);

            var view = row.GetComponent<LobbyRoomRow>();
            view.Capture(name, occupancy, lockIcon, trophyIcon, fill, join, bg);
            return row;
        }

        private static RectTransform CreateScroll(Transform parent, out RectTransform content)
        {
            var scrollObject = new GameObject("Scroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(LayoutElement));
            scrollObject.layer = parent.gameObject.layer;
            scrollObject.transform.SetParent(parent, false);
            var scrollImg = scrollObject.GetComponent<Image>();
            scrollImg.sprite = UiFactory.SolidSprite;
            scrollImg.color = Color.clear;
            scrollImg.raycastTarget = true;
            var scroll = scrollObject.GetComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
            viewport.layer = parent.gameObject.layer;
            viewport.transform.SetParent(scrollObject.transform, false);
            Stretch((RectTransform)viewport.transform);
            var viewportImg = viewport.GetComponent<Image>();
            viewportImg.sprite = UiFactory.SolidSprite;
            viewportImg.color = Color.clear;
            viewportImg.raycastTarget = true;
            viewport.GetComponent<Mask>().showMaskGraphic = false;

            var contentObject = new GameObject("Content", typeof(RectTransform));
            contentObject.layer = parent.gameObject.layer;
            contentObject.transform.SetParent(viewport.transform, false);
            content = contentObject.GetComponent<RectTransform>();
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;

            scroll.viewport = (RectTransform)viewport.transform;
            scroll.content = content;
            return (RectTransform)scrollObject.transform;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
        }
    }
}
