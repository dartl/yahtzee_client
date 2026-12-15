using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Yahtzee.Core;
using Yahtzee.Localization;
using Yahtzee.Network;

namespace Yahtzee.UI
{
    public sealed class MatchmakingControllerUI : UIScreen
    {
        public override ScreenType Type => ScreenType.Matchmaking;

        [SerializeField] private MatchmakingSearchView searchView;

        private CancellationTokenSource _loops;
        private int _elapsedSeconds;
        private int _session;
        private bool _pollInFlight;
        private bool _enteringMatch;
        private bool _accepting;
        private bool _wired;
        private int _queueMode;
        private bool _patienceShown;

        private void Awake()
        {
            UiFactory.PaintMenuBackdrop((RectTransform)transform, MatchmakingSearchViewBuilder.PageBg);
            EnsureSearchView();
        }

        public void Prepare(bool ranked)
        {
            _queueMode = ranked ? 1 : 0;
            EnsureSearchView()?.SetQueueMode(_queueMode);
        }

        public void PrepareTournament()
        {
            _queueMode = 2;
            EnsureSearchView()?.SetQueueMode(_queueMode);
        }

        /// <summary>Build queue UI while still in Online hub — no network search.</summary>
        public void Prewarm()
        {
            UiFactory.PaintMenuBackdrop((RectTransform)transform, MatchmakingSearchViewBuilder.PageBg);
            EnsureSearchView();
            MarkBuiltLocale();
        }

        public override void Show()
        {
            UiFactory.EnsureScreenFillsCanvas((RectTransform)transform);
            UiFactory.PaintMenuBackdrop((RectTransform)transform, MatchmakingSearchViewBuilder.PageBg);
            base.Show();
            if (NeedsLocaleRefresh)
            {
                EnsureSearchView()?.RefreshLocalizedCopy();
                MarkBuiltLocale();
            }

            // When MatchmakingScreen lives on the same GO it owns Show→StartQueueSearch.
            if (GetComponent<MatchmakingScreen>() == null)
                StartQueueSearch();
        }

        public override void Hide(bool sanitizeRegistry = true)
        {
            StopSearch();
            base.Hide(sanitizeRegistry);
        }

        private void OnEnable()
        {
            NetworkManager.OnQuickMatchUpdated += HandleQuickMatchUpdated;
            EnsureSearchView();
            WireButtons();
        }

        private void OnDisable()
        {
            NetworkManager.OnQuickMatchUpdated -= HandleQuickMatchUpdated;
            UnwireButtons();
        }

        private void OnDestroy()
        {
            StopLoops();
        }

        private void WireButtons()
        {
            if (searchView == null)
                searchView = MatchmakingSearchViewBuilder.Ensure(transform);
            if (searchView == null)
                return;

            Bind(searchView.BackButton, OnCancelClicked);
            Bind(searchView.ContinueButton, OnContinueSearchClicked);
            _wired = searchView.BackButton != null;
        }

        private void UnwireButtons()
        {
            if (searchView != null)
            {
                Unbind(searchView.BackButton, OnCancelClicked);
                Unbind(searchView.ContinueButton, OnContinueSearchClicked);
            }

            _wired = false;
        }

        private static void Bind(UnityEngine.UI.Button button, UnityEngine.Events.UnityAction action)
        {
            if (button == null || action == null)
                return;

            button.onClick.RemoveListener(action);
            button.onClick.AddListener(action);
        }

        private static void Unbind(UnityEngine.UI.Button button, UnityEngine.Events.UnityAction action)
        {
            if (button == null || action == null)
                return;

            button.onClick.RemoveListener(action);
        }

        public async void StartQueueSearch()
        {
            var session = ++_session;
            StopLoops();
            _enteringMatch = false;
            _accepting = true;
            _elapsedSeconds = 0;
            _patienceShown = false;

            var view = EnsureSearchView();
            if (view != null)
            {
                view.SetQueueMode(_queueMode);
                view.SetState(MatchmakingSearchView.ViewState.Searching);
                view.HideTip();
                view.SetQueueCount(1);
                WriteTimer();
                WriteEstimate(null);
            }

            if (view != null && view.BackButton != null)
                view.BackButton.interactable = true;

            if (NetworkManager.Instance == null)
            {
                Debug.LogWarning("NetworkManager не найден. Поиск матча недоступен.");
                return;
            }

            _loops = new CancellationTokenSource();
            var token = _loops.Token;
            _ = RunTimer(session, token);

            try
            {
                var response = await JoinCurrentQueue();
                if (session != _session || this == null)
                    return;

                HandleQuickMatchUpdated(response);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (NetworkException exception)
            {
                if (exception.ErrorCode == "USER_BANNED" || session != _session || this == null)
                    return;

                Debug.LogWarning("Yahtzee queue: " + exception.Message);
            }
            catch (Exception exception)
            {
                if (session != _session || this == null)
                    return;

                Debug.LogWarning("Yahtzee queue: " + exception.Message);
            }

            if (session != _session || this == null || _enteringMatch)
                return;

            _ = RunPoll(session, token);
        }

        public void StopSearch()
        {
            _accepting = false;
            _session++;
            StopLoops();
        }

        private async Task RunTimer(int session, CancellationToken token)
        {
            while (!token.IsCancellationRequested && session == _session)
            {
                try
                {
                    await Task.Delay(1000, token);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                catch (ObjectDisposedException)
                {
                    return;
                }

                if (session != _session || this == null)
                    return;

                _elapsedSeconds++;
                WriteTimer();
                if (_elapsedSeconds == 30)
                    ShowEmptyState();
            }
        }

        private async Task RunPoll(int session, CancellationToken token)
        {
            var delay = TimeSpan.FromSeconds(YahtzeeConfig.Current.MatchmakingPollSeconds);
            while (!token.IsCancellationRequested && session == _session && !_enteringMatch)
            {
                try
                {
                    await Task.Delay(delay, token);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                catch (ObjectDisposedException)
                {
                    return;
                }

                if (session != _session || this == null || _enteringMatch || NetworkManager.Instance == null)
                    return;

                _pollInFlight = true;
                try
                {
                    var response = await JoinCurrentQueue();
                    if (session == _session && this != null)
                        HandleQuickMatchUpdated(response);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                catch (NetworkException exception)
                {
                    if (exception.ErrorCode == "USER_BANNED")
                        return;

                    Debug.LogWarning("Yahtzee queue poll: " + exception.Message);
                }
                catch (Exception exception)
                {
                    Debug.LogWarning("Yahtzee queue poll: " + exception.Message);
                }
                finally
                {
                    _pollInFlight = false;
                }
            }
        }

        private void HandleQuickMatchUpdated(MatchmakingResponse response)
        {
            if (!_accepting || response == null || _enteringMatch)
                return;

            WriteEstimate(response);
            WriteQueueCount(response);
            WriteTip(response);
            if (response.Status == "matched" && response.Match != null)
                _ = EnterMatch(response.Match.Id);
        }

        private void WriteTip(MatchmakingResponse response)
        {
            var view = EnsureSearchView();
            if (view == null)
                return;

            var enabled = response != null && response.TipEnabled == true;
            var message = response != null ? response.TipMessage : null;
            if (enabled && !string.IsNullOrWhiteSpace(message))
                view.SetTip(message);
            else
                view.HideTip();
        }

        private async Task EnterMatch(int matchId)
        {
            if (_enteringMatch || NetworkManager.Instance == null || matchId <= 0)
                return;

            _enteringMatch = true;
            _accepting = false;
            _session++;
            StopLoops();

            var view = EnsureSearchView();
            if (view != null)
            {
                if (view.BackButton != null)
                    view.BackButton.interactable = false;
                if (view.ContinueButton != null)
                    view.ContinueButton.interactable = false;
                view.SetEstimate(GameText.Get("ui.matchmaking.searching"));
            }

            var matchKey = matchId.ToString(CultureInfo.InvariantCulture);
            try
            {
                await NetworkManager.Instance.ConnectToMatchWebSocket(matchKey);
                await NetworkManager.Instance.SendReconnectRequest(matchKey);
                if (this == null)
                    return;

                var gameplay = GameplayScreen.Instance;
                if (gameplay == null)
                    gameplay = FindAnyObjectByType<GameplayScreen>(FindObjectsInactive.Include);
                if (gameplay != null)
                    gameplay.InitializeMatchMode(true, matchKey);

                if (UIManager.Instance != null)
                    UIManager.Instance.SwitchToScreen(ScreenType.Gameplay);
            }
            catch (Exception exception)
            {
                _enteringMatch = false;
                Debug.LogWarning("Yahtzee match join: " + exception.Message);
                if (this == null || !isActiveAndEnabled)
                    return;

                if (view != null)
                {
                    view.SetEstimate(GameText.FromException(exception));
                    if (view.BackButton != null)
                        view.BackButton.interactable = true;
                    if (view.ContinueButton != null)
                        view.ContinueButton.interactable = true;
                }

                var session = _session;
                _ = RetryEnter(matchId, session);
            }
        }

        private async Task RetryEnter(int matchId, int session)
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(YahtzeeConfig.Current.MatchmakingPollSeconds));
            }
            catch (Exception)
            {
                return;
            }

            if (session != _session || this == null || !isActiveAndEnabled || _enteringMatch)
                return;

            await EnterMatch(matchId);
        }

        private async void OnCancelClicked()
        {
            if (_enteringMatch)
                return;

            var searchMode = _queueMode == 2 ? "tournament" : _queueMode == 1 ? "ranked" : "quick";
            PlayTelemetry.CancelSearch(searchMode, _elapsedSeconds);

            var session = ++_session;
            _accepting = false;
            StopLoops();

            var view = EnsureSearchView();
            if (view != null && view.BackButton != null)
                view.BackButton.interactable = false;

            while (_pollInFlight && session == _session)
                await Task.Yield();

            if (session != _session || this == null)
                return;

            try
            {
                if (NetworkManager.Instance != null)
                {
                    if (_queueMode == 2)
                        await NetworkManager.Instance.LeaveTournamentQueue();
                    else
                        await NetworkManager.Instance.LeaveQuickMatch();
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Yahtzee leave queue: " + exception.Message);
            }

            if (view != null && view.BackButton != null)
                view.BackButton.interactable = true;

            if (session == _session && UIManager.Instance != null)
                UIManager.Instance.SwitchToScreen(ScreenType.OnlineMenu);
        }

        private void OnContinueSearchClicked()
        {
            if (_enteringMatch)
                return;

            _patienceShown = false;
            var view = EnsureSearchView();
            if (view == null)
                return;

            view.SetState(MatchmakingSearchView.ViewState.Searching);
            view.SetQueueMode(_queueMode);
        }

        private void StopLoops()
        {
            if (_loops == null)
                return;

            _loops.Cancel();
            _loops.Dispose();
            _loops = null;
        }

        private Task<MatchmakingResponse> JoinCurrentQueue()
        {
            if (_queueMode == 1)
                return NetworkManager.Instance.JoinRankedMatch();
            if (_queueMode == 2)
                return NetworkManager.Instance.JoinTournamentQueue();

            return NetworkManager.Instance.JoinQuickMatch();
        }

        private void WriteTimer()
        {
            var view = searchView != null ? searchView : EnsureSearchView();
            if (view == null)
                return;

            var minutes = _elapsedSeconds / 60;
            var seconds = _elapsedSeconds % 60;
            view.SetTimer(
                minutes.ToString("00", CultureInfo.InvariantCulture)
                + ":"
                + seconds.ToString("00", CultureInfo.InvariantCulture));
        }

        private void WriteEstimate(MatchmakingResponse response)
        {
            var view = searchView != null ? searchView : EnsureSearchView();
            if (view == null)
                return;

            if (response == null || !response.EstimatedWaitTime.HasValue)
            {
                view.SetEstimate(GameText.Get("ui.matchmaking.eta_unknown"));
                return;
            }

            view.SetEstimate(GameText.Format(
                "ui.matchmaking.eta_seconds",
                response.EstimatedWaitTime.Value.ToString(CultureInfo.InvariantCulture)));
        }

        private void WriteQueueCount(MatchmakingResponse response)
        {
            var view = searchView != null ? searchView : EnsureSearchView();
            if (view == null)
                return;

            if (response != null && string.Equals(response.Status, "matched", StringComparison.OrdinalIgnoreCase))
            {
                view.SetQueueCount(0);
                return;
            }

            var count = response != null && response.QueueCount.HasValue
                ? Mathf.Max(0, response.QueueCount.Value)
                : 1;
            view.SetQueueCount(count);
        }

        private void ShowEmptyState()
        {
            if (_patienceShown || _enteringMatch)
                return;

            _patienceShown = true;
            var view = EnsureSearchView();
            if (view == null)
                return;

            view.SetState(MatchmakingSearchView.ViewState.Empty);
        }

        private MatchmakingSearchView EnsureSearchView()
        {
            // Always go through Ensure — it collapses duplicate MatchmakingSearch roots
            // (two timers / overlapping chrome) down to a single view.
            searchView = MatchmakingSearchViewBuilder.Ensure(transform);

            if (isActiveAndEnabled && !_wired && searchView != null)
                WireButtons();

            return searchView;
        }
    }
}
