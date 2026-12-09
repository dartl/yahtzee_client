using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
#if !(UNITY_WEBGL && !UNITY_EDITOR)
using System.Net;
using System.Net.Sockets;
using System.Threading;
#endif
using Newtonsoft.Json;
using UnityEngine;
using Yahtzee.Core;
using Yahtzee.Localization;
using Yahtzee.Models;

namespace Yahtzee.Network
{
    /// <summary>
    /// Language-independent classification of <see cref="LocalNetworkManager.Status"/>,
    /// so UI never has to match localized status text.
    /// </summary>
    public enum LocalNetworkStatusKind
    {
        Info = 0,
        RoomOpen = 1,
        InRoom = 2
    }

    public sealed class LocalDiceRolled
    {
        public int Seat;
        public string PlayerName;
        public int[] Dice;
        public int RollsLeft;
        public bool[] Held;
    }

    public sealed class LocalCategorySelected
    {
        public int Seat;
        public string PlayerName;
        public YahtzeeCategory Category;
        public int Score;
        public int NextSeat;
    }

    public sealed class LocalPlayerJoined
    {
        public int Seat;
        public string PlayerName;
        public int PlayerCount;
    }

    public sealed class LocalPlayerLeft
    {
        public int Seat;
        public string PlayerName;
        public int NextSeat;
        public bool MatchOver;
    }

    public sealed class LocalPlayerRejoined
    {
        public int Seat;
        public string PlayerName;
        public int NextSeat;
    }

    public sealed class LocalHostFound
    {
        public string Name;
        public string Address;
        public int Port;
        public bool InMatch;
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    public sealed class LocalNetworkManager : MonoBehaviour
    {
        public const int MaxPlayers = 4;

        private static LocalNetworkManager _instance;

        public static LocalNetworkManager Instance
        {
            get
            {
                if (_instance != null)
                    return _instance;

                var host = new GameObject(nameof(LocalNetworkManager));
                _instance = host.AddComponent<LocalNetworkManager>();
                return _instance;
            }
        }

        public static bool HasInstance => _instance != null;
        public static bool IsSupported => false;

        public event Action<LocalDiceRolled> LocalDiceRolled;
        public event Action<LocalCategorySelected> LocalCategorySelected;
        public event Action<LocalPlayerJoined> LocalPlayerJoined;
        public event Action<LocalPlayerLeft> LocalPlayerLeft;
        public event Action<LocalPlayerRejoined> LocalPlayerRejoined;
        public event Action MatchStarted;
        public event Action MatchAborted;
        public event Action<string> StatusChanged;
        public event Action<LocalHostFound> LocalHostDiscovered;
        public event Action<int, bool[]> LocalDiceHeld;

        public bool InMatch => false;
        public bool IsHost => false;
        public int SessionId => 0;
        public int LocalSeat => 0;
        public int TurnSeat => 0;
        public int PlayerCount => 0;
        public int RollsLeft => 0;
        public bool IsLocalTurn => false;
        public string Status { get; private set; } = string.Empty;
        public LocalNetworkStatusKind StatusKind => LocalNetworkStatusKind.Info;
        public string LocalAddress => string.Empty;
        public int[] CurrentDice => Array.Empty<int>();
        public Scorecard LocalSheet => SheetForSeat(0);

        public bool IsSeatAbandoned(int seat) => false;
        public bool HasAbandonedSeats => false;

        private readonly Scorecard[] _sheets = { new Scorecard(), new Scorecard(), new Scorecard(), new Scorecard() };

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            Status = GameText.Get("ui.local_network.web_unavailable");
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (_instance == this)
                _instance = null;
        }

        public Scorecard SheetForSeat(int seat)
        {
            var index = seat >= 0 && seat < _sheets.Length ? seat : 0;
            return _sheets[index];
        }

        public string NameOf(int seat)
        {
            return GameText.Format("ui.common.player_n", seat + 1);
        }

        public string AddressOf(int seat)
        {
            return string.Empty;
        }

        public bool KickGuest(int seat)
        {
            return false;
        }

        public void StartLocalHost()
        {
            Status = GameText.Get("ui.local_network.web_unavailable");
            StatusChanged?.Invoke(Status);
        }

        public void ConnectToLocalHost(string targetIp)
        {
            Status = GameText.Get("ui.local_network.web_unavailable");
            StatusChanged?.Invoke(Status);
        }

        public void StartMatch()
        {
            Status = GameText.Get("ui.local_network.web_unavailable");
            StatusChanged?.Invoke(Status);
        }

        public void SubmitRoll(bool[] keep)
        {
        }

        public void SubmitHold(bool[] keep)
        {
        }

        public bool SubmitCategory(YahtzeeCategory category)
        {
            return false;
        }

        public void StopSession()
        {
        }

        public void StartDiscovery()
        {
            Status = GameText.Get("ui.local_network.web_unavailable");
            StatusChanged?.Invoke(Status);
        }

        public void StopDiscovery()
        {
        }
    }
#else
    public sealed class LocalNetworkManager : MonoBehaviour
    {
        public const int MaxPlayers = 4;

        private const int BufferSize = 1024;

        private static LocalNetworkManager _instance;

        private readonly List<Peer> _peers = new List<Peer>();
        private readonly Scorecard[] _sheets = new Scorecard[MaxPlayers];
        private readonly string[] _names = new string[MaxPlayers];
        private readonly string[] _addresses = new string[MaxPlayers];
        private readonly bool[] _seatAbandoned = new bool[MaxPlayers];
        private readonly object _writeGate = new object();
        private readonly System.Random _random = new System.Random();

        private SynchronizationContext _main;
        private TcpListener _listener;
        private UdpClient _beacon;
        private int _discoveryGeneration;
        private TcpClient _serverLink;
        private StreamWriter _serverWriter;
        private int _sessionId;
        private int _playerCount = 1;
        private int _turnSeat;
        private int _rollsLeft;
        private int[] _dice = Array.Empty<int>();
        private bool _listening;
        private bool _started;
        private string _pendingHostAddress = string.Empty;

        public static LocalNetworkManager Instance
        {
            get
            {
                if (_instance != null)
                    return _instance;

                var host = new GameObject(nameof(LocalNetworkManager));
                _instance = host.AddComponent<LocalNetworkManager>();
                return _instance;
            }
        }

        public static bool HasInstance => _instance != null;

        public static bool IsSupported
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return false;
#else
                return true;
#endif
            }
        }

        public event Action<LocalDiceRolled> LocalDiceRolled;
        public event Action<LocalCategorySelected> LocalCategorySelected;
        public event Action<LocalPlayerJoined> LocalPlayerJoined;
        public event Action<LocalPlayerLeft> LocalPlayerLeft;
        public event Action<LocalPlayerRejoined> LocalPlayerRejoined;
        public event Action MatchStarted;
        public event Action MatchAborted;
        public event Action<string> StatusChanged;
        public event Action<LocalHostFound> LocalHostDiscovered;
        public event Action<int, bool[]> LocalDiceHeld;

        public bool InMatch => _started;
        public bool IsHost { get; private set; }
        public int SessionId => _sessionId;
        public int LocalSeat { get; private set; }
        public int TurnSeat => _turnSeat;
        public int PlayerCount => _playerCount;
        public int RollsLeft => _rollsLeft;
        public bool IsLocalTurn => _started && _turnSeat == LocalSeat && !IsSeatAbandoned(LocalSeat);

        public bool IsSeatAbandoned(int seat)
        {
            return seat >= 0 && seat < MaxPlayers && _seatAbandoned[seat];
        }

        public bool HasAbandonedSeats
        {
            get
            {
                for (var index = 0; index < _playerCount; index++)
                {
                    if (_seatAbandoned[index])
                        return true;
                }

                return false;
            }
        }
        public string Status { get; private set; } = string.Empty;
        public LocalNetworkStatusKind StatusKind { get; private set; } = LocalNetworkStatusKind.Info;
        public string LocalAddress { get; private set; } = "127.0.0.1";

        public int[] CurrentDice
        {
            get
            {
                if (_dice == null || _dice.Length == 0)
                    return Array.Empty<int>();

                var copy = new int[_dice.Length];
                Array.Copy(_dice, copy, _dice.Length);
                return copy;
            }
        }

        public Scorecard LocalSheet => SheetForSeat(LocalSeat);

        private int Port => YahtzeeConfig.Current.LocalTablePort;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            if (transform.parent != null)
                transform.SetParent(null, false);

            DontDestroyOnLoad(gameObject);
            _main = SynchronizationContext.Current;
            for (var index = 0; index < _sheets.Length; index++)
                _sheets[index] = new Scorecard();
        }

        private void OnDestroy()
        {
            if (_instance == this)
                _instance = null;

            CloseSockets();
        }

        public Scorecard SheetForSeat(int seat)
        {
            if (seat < 0 || seat >= MaxPlayers)
                return _sheets[0];

            return _sheets[seat];
        }

        public string NameOf(int seat)
        {
            if (seat < 0 || seat >= _playerCount || string.IsNullOrWhiteSpace(_names[seat]))
                return GameText.Format("ui.common.player_n", seat + 1);

            return _names[seat];
        }

        public string AddressOf(int seat)
        {
            if (seat < 0 || seat >= _playerCount || string.IsNullOrWhiteSpace(_addresses[seat]))
                return string.Empty;

            return _addresses[seat];
        }

        public void StartLocalHost()
        {
            if (!IsSupported)
            {
                SetStatus(GameText.Get("ui.local_network.web_unavailable"));
                return;
            }

            Application.runInBackground = true;
            StopSession();
            IsHost = true;
            LocalSeat = 0;
            _playerCount = 1;
            _names[0] = DeviceName(GameText.Get("ui.common.host"));
            _started = false;
            LocalAddress = FindLocalAddress();
            _addresses[0] = LocalAddress;
#if UNITY_WEBGL && !UNITY_EDITOR
            SetStatus(GameText.Get("ui.local_network.web_unavailable"));
#else
            try
            {
                _listener = new TcpListener(IPAddress.Any, Port);
                _listener.Start();
                _listening = true;
                ThreadPool.QueueUserWorkItem(_ => AcceptLoop());
                StartBeacon();
                SetStatus(GameText.Format("ui.local_network.room_open_addr", LocalAddress, Port), LocalNetworkStatusKind.RoomOpen);
                RaiseJoined(0, _names[0], _playerCount);
            }
            catch (Exception exception)
            {
                SetStatus(GameText.Format("ui.local_network.open_failed", exception.Message));
                CloseSockets();
            }
#endif
        }

        public void ConnectToLocalHost(string targetIp)
        {
            if (!IsSupported)
            {
                SetStatus(GameText.Get("ui.local_network.web_unavailable"));
                return;
            }

            var address = ParseAddress(targetIp);
            if (address == null)
            {
                SetStatus(GameText.Get("ui.local_network.enter_host_addr"));
                return;
            }

            Application.runInBackground = true;
            StopSession();
            IsHost = false;
            _started = false;
            _pendingHostAddress = address;
            _addresses[0] = address;
            LocalAddress = FindLocalAddress();
#if UNITY_WEBGL && !UNITY_EDITOR
            SetStatus(GameText.Get("ui.local_network.web_unavailable"));
#else
            ThreadPool.QueueUserWorkItem(_ => ConnectLoop(address));
#endif
        }

        public bool KickGuest(int seat)
        {
            if (!IsHost || _started || seat <= 0 || seat >= _playerCount)
                return false;

#if !(UNITY_WEBGL && !UNITY_EDITOR)
            Peer target = null;
            for (var index = 0; index < _peers.Count; index++)
            {
                if (_peers[index] != null && _peers[index].Seat == seat)
                {
                    target = _peers[index];
                    break;
                }
            }

            if (target == null)
                return false;

            _peers.Remove(target);
            target.Seat = -1;
            try
            {
                target.Client?.Close();
            }
            catch (Exception)
            {
                // Peer already disconnected.
            }

            CompactLobbyAfterKick(seat);
            Broadcast(new WireMessage
            {
                kind = "joined",
                seat = -1,
                name = string.Empty,
                count = _playerCount,
                players = SnapshotPlayers()
            });
            SetStatus(GameText.Format("ui.local_network.room_count_short", _playerCount, MaxPlayers), LocalNetworkStatusKind.RoomOpen);
            RaiseJoined(0, NameOf(0), _playerCount);
            return true;
#else
            return false;
#endif
        }

        public void StartMatch()
        {
            if (!IsHost || _started || _playerCount < 2)
            {
                SetStatus(GameText.Get("ui.local_network.need_one_nearby"));
                return;
            }

            for (var index = 0; index < MaxPlayers; index++)
            {
                _sheets[index].Reset();
                _seatAbandoned[index] = false;
            }

            _dice = Array.Empty<int>();
            _turnSeat = 0;
            _rollsLeft = YahtzeeConfig.Current.RollsPerTurn;
            _started = true;
            _sessionId++;
            Broadcast(new WireMessage
            {
                kind = "start",
                next = _turnSeat,
                rollsLeft = _rollsLeft,
                count = _playerCount,
                players = SnapshotPlayers()
            });
            SetStatus(GameText.Get("ui.local_network.match_started"));
            MatchStarted?.Invoke();
        }

        public void SubmitRoll(bool[] keep)
        {
            if (!_started)
                return;

            if (IsHost)
            {
                ApplyRoll(LocalSeat, keep);
                return;
            }

            SendToHost(new WireMessage
            {
                kind = "roll",
                seat = LocalSeat,
                keep = keep ?? Array.Empty<bool>()
            });
        }

        public void SubmitHold(bool[] keep)
        {
            if (!_started || !IsLocalTurn)
                return;

            if (IsHost)
            {
                ApplyHold(LocalSeat, keep);
                return;
            }

            SendToHost(new WireMessage
            {
                kind = "hold",
                seat = LocalSeat,
                keep = keep ?? Array.Empty<bool>()
            });
        }

        public bool SubmitCategory(YahtzeeCategory category)
        {
            if (!_started)
                return false;

            if (IsHost)
                return ApplyScore(LocalSeat, category);

            SendToHost(new WireMessage
            {
                kind = "score",
                seat = LocalSeat,
                category = (int)category
            });
            return true;
        }

        public void StartDiscovery()
        {
            if (!IsSupported)
            {
                SetStatus(GameText.Get("ui.local_network.web_unavailable"));
                return;
            }

            var generation = ++_discoveryGeneration;
            SetStatus(GameText.Get("ui.local_network.scanning"));
#if !(UNITY_WEBGL && !UNITY_EDITOR)
            ThreadPool.QueueUserWorkItem(_ => DiscoverLoop(generation));
#endif
        }

        public void StopDiscovery()
        {
            _discoveryGeneration++;
        }

        public void StopSession()
        {
            _discoveryGeneration++;
            _started = false;
            _listening = false;
            IsHost = false;
            _playerCount = 1;
            _turnSeat = 0;
            _rollsLeft = 0;
            _dice = Array.Empty<int>();
            _pendingHostAddress = string.Empty;
            for (var index = 0; index < MaxPlayers; index++)
            {
                _names[index] = null;
                _addresses[index] = null;
                _seatAbandoned[index] = false;
            }

            CloseSockets();
        }

#if !(UNITY_WEBGL && !UNITY_EDITOR)
        private void AcceptLoop()
        {
            while (_listening && _listener != null)
            {
                TcpClient client;
                try
                {
                    client = _listener.AcceptTcpClient();
                }
                catch (Exception)
                {
                    break;
                }

                if (!_listening)
                {
                    client.Close();
                    break;
                }

                client.NoDelay = true;
                // Localized text must be resolved on the main thread (Resources access).
                Post(() => AdoptGuest(client));
            }
        }

        private void ConnectLoop(string address)
        {
            try
            {
                var client = new TcpClient();
                client.NoDelay = true;
                client.Connect(address, Port);
                Post(() => CompleteJoin(client));
            }
            catch (Exception exception)
            {
                Post(() => SetStatus(GameText.Format("ui.local_network.no_conn_to", address, exception.Message)));
            }
        }

        private void AdoptGuest(TcpClient client)
        {
            if (_started)
            {
                if (!HasAbandonedSeats)
                {
                    client.Close();
                    SetStatus(GameText.Get("ui.local_network.match_already"));
                    return;
                }

                // Seat is assigned on hello — reclaim an abandoned place for reconnect.
                var pending = OpenPeer(client, -1);
                pending.Address = PeerAddress(client);
                pending.Welcomed = false;
                _peers.Add(pending);
                ThreadPool.QueueUserWorkItem(_ => ReadLoop(pending));
                return;
            }

            if (_playerCount >= MaxPlayers)
            {
                client.Close();
                SetStatus(GameText.Get("ui.local_network.room_full"));
                return;
            }

            var seat = _playerCount;
            var peer = OpenPeer(client, seat);
            peer.Address = PeerAddress(client);
            peer.Welcomed = false;
            _peers.Add(peer);
            _playerCount++;
            _names[seat] = GameText.Format("ui.common.player_n", seat + 1);
            _addresses[seat] = peer.Address;
            ThreadPool.QueueUserWorkItem(_ => ReadLoop(peer));
        }

        private void CompleteJoin(TcpClient client)
        {
            _serverLink = client;
            var stream = client.GetStream();
            _serverWriter = new StreamWriter(stream, new UTF8Encoding(false), BufferSize, true) { AutoFlush = true };
            var peer = new Peer
            {
                Client = client,
                Writer = _serverWriter,
                Seat = -1,
                Address = _pendingHostAddress
            };
            if (!string.IsNullOrWhiteSpace(_pendingHostAddress))
                _addresses[0] = _pendingHostAddress;
            ThreadPool.QueueUserWorkItem(_ => ReadLoop(peer));
            Send(_serverWriter, new WireMessage { kind = "hello", name = DeviceName(GameText.Get("ui.common.guest")) });
        }

        private void ReadLoop(Peer peer)
        {
            try
            {
                using (var reader = new StreamReader(peer.Client.GetStream(), Encoding.UTF8, false, BufferSize, true))
                {
                    while (true)
                    {
                        var line = reader.ReadLine();
                        if (line == null)
                            break;

                        if (line.Length == 0)
                            continue;

                        var message = JsonConvert.DeserializeObject<WireMessage>(line);
                        if (message == null)
                            continue;

                        Post(() => HandleMessage(peer, message));
                    }
                }
            }
            catch (Exception exception)
            {
                Post(() => SetStatus(GameText.Format("ui.local_network.link_lost", exception.Message)));
            }
            finally
            {
                Post(() => DropPeer(peer));
            }
        }
#endif

        private void HandleMessage(Peer peer, WireMessage message)
        {
            if (message == null || string.IsNullOrEmpty(message.kind))
                return;

            if (!IsHost)
            {
                HandleGuestMessage(message);
                return;
            }

            switch (message.kind)
            {
                case "hello":
                    WelcomeGuest(peer, message.name);
                    break;
                case "roll":
                    ApplyRoll(peer.Seat, message.keep);
                    break;
                case "hold":
                    ApplyHold(message.seat >= 0 ? message.seat : peer.Seat, message.keep);
                    break;
                case "score":
                    if (Enum.IsDefined(typeof(YahtzeeCategory), message.category))
                        ApplyScore(peer.Seat, (YahtzeeCategory)message.category);
                    break;
            }
        }

        private void HandleGuestMessage(WireMessage message)
        {
            switch (message.kind)
            {
                case "welcome":
                    LocalSeat = message.seat;
                    _playerCount = message.count > 0 ? message.count : 1;
                    ApplyRoster(message.players);
                    if (string.IsNullOrWhiteSpace(_addresses[LocalSeat]))
                        _addresses[LocalSeat] = LocalAddress;
                    if (string.IsNullOrWhiteSpace(_addresses[0]) && !string.IsNullOrWhiteSpace(_pendingHostAddress))
                        _addresses[0] = _pendingHostAddress;
                    SetStatus(GameText.Get("ui.local_network.waiting_host_short"), LocalNetworkStatusKind.InRoom);
                    RaiseJoined(LocalSeat, NameOf(LocalSeat), _playerCount);
                    break;
                case "joined":
                    _playerCount = message.count > 0 ? message.count : _playerCount;
                    ApplyRoster(message.players);
                    if (message.seat >= 0 && message.seat < MaxPlayers && !string.IsNullOrWhiteSpace(message.name))
                        _names[message.seat] = message.name;
                    RaiseJoined(
                        message.seat >= 0 ? message.seat : LocalSeat,
                        message.seat >= 0 ? NameOf(message.seat) : NameOf(LocalSeat),
                        _playerCount);
                    break;
                case "start":
                    ApplyRoster(message.players);
                    BeginMirror(message.next, message.rollsLeft);
                    MatchStarted?.Invoke();
                    break;
                case "dice":
                    _dice = message.dice ?? Array.Empty<int>();
                    _rollsLeft = message.rollsLeft;
                    _turnSeat = message.seat;
                    LocalDiceRolled?.Invoke(new LocalDiceRolled
                    {
                        Seat = message.seat,
                        PlayerName = NameOf(message.seat),
                        Dice = CurrentDice,
                        RollsLeft = _rollsLeft,
                        Held = message.keep
                    });
                    break;
                case "hold":
                    LocalDiceHeld?.Invoke(message.seat, message.keep ?? Array.Empty<bool>());
                    break;
                case "scored":
                    ApplyRemoteScore(message);
                    break;
                case "left":
                    ApplyRemoteLeft(message);
                    break;
                case "rejoin":
                    ApplyRemoteRejoin(message);
                    break;
                case "resume":
                    ApplyResume(message);
                    break;
                case "reject":
                    SetStatus(GameText.Get("ui.local_network.reconnect_denied"));
                    StopSession();
                    break;
                case "turn":
                    _dice = Array.Empty<int>();
                    _turnSeat = message.next;
                    _rollsLeft = message.rollsLeft;
                    LocalCategorySelected?.Invoke(new LocalCategorySelected
                    {
                        Seat = -1,
                        PlayerName = string.Empty,
                        Category = YahtzeeCategory.Chance,
                        Score = 0,
                        NextSeat = message.next
                    });
                    break;
            }
        }

        private void WelcomeGuest(Peer peer, string requestedName)
        {
            if (peer == null)
                return;

            if (_started && peer.Seat < 0)
            {
                ResumeAbandonedSeat(peer, requestedName);
                return;
            }

            if (peer.Seat < 0 || peer.Seat >= MaxPlayers)
                return;

            if (!string.IsNullOrWhiteSpace(requestedName))
                _names[peer.Seat] = SanitizeName(requestedName, GameText.Format("ui.common.player_n", peer.Seat + 1));

            if (string.IsNullOrWhiteSpace(_addresses[peer.Seat]))
                _addresses[peer.Seat] = peer.Address ?? PeerAddress(peer.Client);

            if (peer.Welcomed)
            {
                Broadcast(new WireMessage
                {
                    kind = "joined",
                    seat = peer.Seat,
                    name = _names[peer.Seat],
                    count = _playerCount,
                    players = SnapshotPlayers()
                });
                SetStatus(GameText.Format("ui.local_network.room_count_short", _playerCount, MaxPlayers), LocalNetworkStatusKind.RoomOpen);
                RaiseJoined(peer.Seat, _names[peer.Seat], _playerCount);
                return;
            }

            peer.Welcomed = true;
            Send(peer.Writer, new WireMessage
            {
                kind = "welcome",
                seat = peer.Seat,
                name = _names[peer.Seat],
                count = _playerCount,
                players = SnapshotPlayers()
            });
            Broadcast(new WireMessage
            {
                kind = "joined",
                seat = peer.Seat,
                name = _names[peer.Seat],
                count = _playerCount,
                players = SnapshotPlayers()
            });
            SetStatus(GameText.Format("ui.local_network.room_count_short", _playerCount, MaxPlayers), LocalNetworkStatusKind.RoomOpen);
            RaiseJoined(peer.Seat, _names[peer.Seat], _playerCount);
        }

        private void ResumeAbandonedSeat(Peer peer, string requestedName)
        {
            var seat = FindAbandonedSeat(requestedName);
            if (seat < 0)
            {
                Send(peer.Writer, new WireMessage { kind = "reject" });
                _peers.Remove(peer);
                try
                {
                    peer.Client?.Close();
                }
                catch (Exception)
                {
                    // Already closed.
                }

                SetStatus(GameText.Get("ui.local_network.reconnect_denied"));
                return;
            }

            peer.Seat = seat;
            peer.Welcomed = true;
            _seatAbandoned[seat] = false;
            if (!string.IsNullOrWhiteSpace(requestedName))
                _names[seat] = SanitizeName(requestedName, NameOf(seat));
            _addresses[seat] = peer.Address ?? PeerAddress(peer.Client) ?? _addresses[seat];

            Send(peer.Writer, BuildResumeMessage(seat));
            Broadcast(new WireMessage
            {
                kind = "rejoin",
                seat = seat,
                name = NameOf(seat),
                next = _turnSeat,
                rollsLeft = _rollsLeft,
                count = _playerCount,
                players = SnapshotPlayers(),
                abandoned = SnapshotAbandoned()
            });

            SetStatus(GameText.Format("ui.local_network.player_rejoined", NameOf(seat)));
            LocalPlayerRejoined?.Invoke(new LocalPlayerRejoined
            {
                Seat = seat,
                PlayerName = NameOf(seat),
                NextSeat = _turnSeat
            });
        }

        private int FindAbandonedSeat(string preferredName)
        {
            if (!string.IsNullOrWhiteSpace(preferredName))
            {
                var want = preferredName.Trim();
                for (var index = 0; index < _playerCount; index++)
                {
                    if (!_seatAbandoned[index])
                        continue;

                    if (string.Equals(NameOf(index), want, StringComparison.OrdinalIgnoreCase))
                        return index;
                }
            }

            for (var index = 1; index < _playerCount; index++)
            {
                if (_seatAbandoned[index])
                    return index;
            }

            return -1;
        }

        private WireMessage BuildResumeMessage(int seat)
        {
            return new WireMessage
            {
                kind = "resume",
                seat = seat,
                name = NameOf(seat),
                next = _turnSeat,
                rollsLeft = _rollsLeft,
                dice = CurrentDice,
                count = _playerCount,
                players = SnapshotPlayers(),
                sheets = SnapshotSheets(),
                abandoned = SnapshotAbandoned()
            };
        }

        private void ApplyResume(WireMessage message)
        {
            if (message == null)
                return;

            LocalSeat = message.seat;
            _playerCount = message.count > 0 ? message.count : _playerCount;
            ApplyRoster(message.players);
            ApplySheets(message.sheets);
            ApplyAbandoned(message.abandoned);
            _seatAbandoned[LocalSeat] = false;
            _dice = message.dice ?? Array.Empty<int>();
            _turnSeat = message.next;
            _rollsLeft = message.rollsLeft > 0
                ? message.rollsLeft
                : _turnSeat >= 0 ? YahtzeeConfig.Current.RollsPerTurn : 0;
            _started = true;
            _sessionId++;
            SetStatus(GameText.Get("ui.local_network.reconnected"), LocalNetworkStatusKind.InRoom);
            MatchStarted?.Invoke();
            LocalCategorySelected?.Invoke(new LocalCategorySelected
            {
                Seat = -1,
                PlayerName = NameOf(LocalSeat),
                Category = YahtzeeCategory.Chance,
                Score = 0,
                NextSeat = _turnSeat
            });
        }

        private void ApplyRemoteRejoin(WireMessage message)
        {
            if (message == null)
                return;

            var seat = message.seat;
            if (seat >= 0 && seat < MaxPlayers)
                _seatAbandoned[seat] = false;

            ApplyRoster(message.players);
            ApplyAbandoned(message.abandoned);
            if (seat >= 0 && seat < MaxPlayers && !string.IsNullOrWhiteSpace(message.name))
                _names[seat] = message.name;

            LocalPlayerRejoined?.Invoke(new LocalPlayerRejoined
            {
                Seat = seat,
                PlayerName = !string.IsNullOrWhiteSpace(message.name) ? message.name : NameOf(seat),
                NextSeat = message.next >= 0 ? message.next : _turnSeat
            });
        }

        private void ApplyHold(int seat, bool[] keep)
        {
            if (!_started || seat != _turnSeat || IsSeatAbandoned(seat) || _dice == null || _dice.Length != DiceGameEngine.DiceCount)
                return;

            if (_rollsLeft >= YahtzeeConfig.Current.RollsPerTurn)
                return;

            var mask = new bool[DiceGameEngine.DiceCount];
            if (keep != null)
            {
                var length = keep.Length < mask.Length ? keep.Length : mask.Length;
                Array.Copy(keep, mask, length);
            }

            Broadcast(new WireMessage
            {
                kind = "hold",
                seat = seat,
                keep = mask
            });
            LocalDiceHeld?.Invoke(seat, mask);
        }

        private void ApplyRoll(int seat, bool[] keep)
        {
            if (!_started || seat != _turnSeat || IsSeatAbandoned(seat) || _rollsLeft <= 0)
                return;

            var count = DiceGameEngine.DiceCount;
            if (_dice == null || _dice.Length != count)
                _dice = new int[count];

            var throwing = 0;
            var kept = new bool[count];
            for (var index = 0; index < count; index++)
            {
                var held = keep != null && index < keep.Length && keep[index] && _rollsLeft < YahtzeeConfig.Current.RollsPerTurn;
                kept[index] = held;
                if (held)
                    continue;

                throwing++;
                _dice[index] = _random.Next(1, 7);
            }

            if (throwing == 0)
                return;

            _rollsLeft--;
            var rolled = new LocalDiceRolled
            {
                Seat = seat,
                PlayerName = NameOf(seat),
                Dice = CurrentDice,
                RollsLeft = _rollsLeft,
                Held = kept
            };
            Broadcast(new WireMessage
            {
                kind = "dice",
                seat = seat,
                dice = rolled.Dice,
                rollsLeft = _rollsLeft,
                keep = kept
            });
            LocalDiceRolled?.Invoke(rolled);
        }

        private bool ApplyScore(int seat, YahtzeeCategory category)
        {
            if (!_started || seat != _turnSeat || IsSeatAbandoned(seat) || _dice == null || _dice.Length != DiceGameEngine.DiceCount)
                return false;

            var score = DiceGameEngine.CalculateScore(category, _dice, _sheets[seat]);
            if (!_sheets[seat].RegisterScore(category, score, _dice))
                return false;

            var finished = EveryoneFinished();
            _dice = Array.Empty<int>();
            _turnSeat = finished ? -1 : NextOpenSeat(seat);
            _rollsLeft = finished ? 0 : YahtzeeConfig.Current.RollsPerTurn;
            var selected = new LocalCategorySelected
            {
                Seat = seat,
                PlayerName = NameOf(seat),
                Category = category,
                Score = score,
                NextSeat = _turnSeat
            };
            Broadcast(new WireMessage
            {
                kind = "scored",
                seat = seat,
                category = (int)category,
                score = score,
                next = _turnSeat,
                rollsLeft = _rollsLeft
            });
            LocalCategorySelected?.Invoke(selected);
            if (finished)
                SetStatus(GameText.Get("ui.local_network.match_over"));

            return true;
        }

        private void ApplyRemoteScore(WireMessage message)
        {
            if (message.seat >= 0 && message.seat < MaxPlayers && Enum.IsDefined(typeof(YahtzeeCategory), message.category))
            {
                var category = (YahtzeeCategory)message.category;
                var sheet = _sheets[message.seat];
                if (!sheet.Scores.TryGetValue(category, out var existing) || !existing.HasValue)
                    sheet.RegisterScore(category, message.score);
            }

            _dice = Array.Empty<int>();
            _turnSeat = message.next;
            _rollsLeft = message.rollsLeft > 0 ? message.rollsLeft : _turnSeat >= 0 ? YahtzeeConfig.Current.RollsPerTurn : 0;
            LocalCategorySelected?.Invoke(new LocalCategorySelected
            {
                Seat = message.seat,
                PlayerName = NameOf(message.seat),
                Category = Enum.IsDefined(typeof(YahtzeeCategory), message.category)
                    ? (YahtzeeCategory)message.category
                    : YahtzeeCategory.Chance,
                Score = message.score,
                NextSeat = message.next
            });
        }

        private void BeginMirror(int turn, int rollsLeft)
        {
            for (var index = 0; index < MaxPlayers; index++)
            {
                _sheets[index].Reset();
                _seatAbandoned[index] = false;
            }

            _dice = Array.Empty<int>();
            _turnSeat = turn;
            _rollsLeft = rollsLeft > 0 ? rollsLeft : YahtzeeConfig.Current.RollsPerTurn;
            _started = true;
            _sessionId++;
            SetStatus(GameText.Get("ui.local_network.match_started"));
        }

        private void ApplyRemoteLeft(WireMessage message)
        {
            if (message == null)
                return;

            var seat = message.seat;
            if (seat >= 0 && seat < MaxPlayers)
                _seatAbandoned[seat] = true;

            _dice = Array.Empty<int>();
            _turnSeat = message.next;
            _rollsLeft = message.rollsLeft > 0
                ? message.rollsLeft
                : _turnSeat >= 0 ? YahtzeeConfig.Current.RollsPerTurn : 0;

            var name = !string.IsNullOrWhiteSpace(message.name) ? message.name : NameOf(seat);
            var matchOver = _turnSeat < 0 || EveryoneFinished();
            if (matchOver)
            {
                _turnSeat = -1;
                _rollsLeft = 0;
                SetStatus(GameText.Get("ui.local_network.match_over"));
            }

            RaisePlayerLeft(seat, name, _turnSeat, matchOver);
            LocalCategorySelected?.Invoke(new LocalCategorySelected
            {
                Seat = -1,
                PlayerName = name,
                Category = YahtzeeCategory.Chance,
                Score = 0,
                NextSeat = _turnSeat
            });
        }

        private void CompactLobbyAfterKick(int removedSeat)
        {
            for (var index = removedSeat; index < _playerCount - 1; index++)
            {
                _names[index] = _names[index + 1];
                _addresses[index] = _addresses[index + 1];
            }

            _names[_playerCount - 1] = null;
            _addresses[_playerCount - 1] = null;
            _playerCount = Math.Max(1, _playerCount - 1);

            for (var index = 0; index < _peers.Count; index++)
            {
                var peer = _peers[index];
                if (peer == null)
                    continue;

                if (peer.Seat > removedSeat)
                    peer.Seat--;
            }
        }

        private void ApplyRoster(WirePlayer[] players)
        {
            if (players == null)
                return;

            for (var index = 0; index < MaxPlayers; index++)
            {
                _names[index] = null;
                _addresses[index] = null;
            }

            var count = 0;
            for (var index = 0; index < players.Length && index < MaxPlayers; index++)
            {
                var player = players[index];
                if (player == null || player.seat < 0 || player.seat >= MaxPlayers)
                    continue;

                if (!string.IsNullOrWhiteSpace(player.name))
                    _names[player.seat] = player.name;

                if (!string.IsNullOrWhiteSpace(player.address))
                    _addresses[player.seat] = player.address.Trim();

                if (player.seat + 1 > count)
                    count = player.seat + 1;
            }

            if (count > 0)
                _playerCount = count;
        }

        private WirePlayer[] SnapshotPlayers()
        {
            var players = new WirePlayer[_playerCount];
            for (var index = 0; index < _playerCount; index++)
            {
                players[index] = new WirePlayer
                {
                    seat = index,
                    name = NameOf(index),
                    address = AddressOf(index),
                    score = _sheets[index].GetTotalScore()
                };
            }

            return players;
        }

        private WireSheet[] SnapshotSheets()
        {
            var sheets = new WireSheet[_playerCount];
            for (var index = 0; index < _playerCount; index++)
            {
                sheets[index] = new WireSheet
                {
                    seat = index,
                    scores = _sheets[index].SnapshotScores(),
                    yahtzeeBonus = _sheets[index].YahtzeeBonusCount
                };
            }

            return sheets;
        }

        private void ApplySheets(WireSheet[] sheets)
        {
            if (sheets == null)
                return;

            for (var index = 0; index < sheets.Length; index++)
            {
                var sheet = sheets[index];
                if (sheet == null)
                    continue;

                var seat = sheet.seat >= 0 && sheet.seat < MaxPlayers ? sheet.seat : index;
                if (seat < 0 || seat >= MaxPlayers)
                    continue;

                _sheets[seat].ApplySnapshot(sheet.scores, sheet.yahtzeeBonus);
            }
        }

        private bool[] SnapshotAbandoned()
        {
            var flags = new bool[_playerCount];
            for (var index = 0; index < _playerCount; index++)
                flags[index] = _seatAbandoned[index];
            return flags;
        }

        private void ApplyAbandoned(bool[] flags)
        {
            for (var index = 0; index < MaxPlayers; index++)
                _seatAbandoned[index] = false;

            if (flags == null)
                return;

            for (var index = 0; index < flags.Length && index < MaxPlayers; index++)
                _seatAbandoned[index] = flags[index];
        }

        private void RaiseJoined(int seat, string playerName, int count)
        {
            LocalPlayerJoined?.Invoke(new LocalPlayerJoined
            {
                Seat = seat,
                PlayerName = playerName,
                PlayerCount = count
            });
        }

        private bool EveryoneFinished()
        {
            for (var index = 0; index < _playerCount; index++)
            {
                if (_seatAbandoned[index])
                    continue;

                if (!_sheets[index].IsFullyCompleted())
                    return false;
            }

            return true;
        }

        private int NextOpenSeat(int from)
        {
            for (var step = 1; step <= _playerCount; step++)
            {
                var seat = (from + step) % _playerCount;
                if (_seatAbandoned[seat])
                    continue;

                if (!_sheets[seat].IsFullyCompleted())
                    return seat;
            }

            return -1;
        }

        private void DropPeer(Peer peer)
        {
            if (peer == null)
                return;

            _peers.Remove(peer);
            try
            {
                peer.Client.Close();
            }
            catch (Exception)
            {
                // Сокет уже закрыт другой стороной.
            }

            if (!IsHost)
            {
                var wasMatch = _started;
                _started = false;
                SetStatus(GameText.Get("ui.local_network.room_closed"));
                if (wasMatch)
                    MatchAborted?.Invoke();
                return;
            }

            if (peer.Seat < 0)
                return;

            if (peer.Seat >= _playerCount)
                return;

            if (_started)
            {
                AbandonSeat(peer.Seat);
                return;
            }

            SetStatus(GameText.Format("ui.local_network.player_left", NameOf(peer.Seat)));
        }

        private void AbandonSeat(int seat)
        {
            if (seat < 0 || seat >= _playerCount || _seatAbandoned[seat])
                return;

            _seatAbandoned[seat] = true;
            var name = NameOf(seat);
            var matchOver = EveryoneFinished();
            var turnChanged = _turnSeat == seat || matchOver;

            if (turnChanged)
            {
                _dice = Array.Empty<int>();
                _turnSeat = matchOver ? -1 : NextOpenSeat(seat);
                _rollsLeft = _turnSeat >= 0 ? YahtzeeConfig.Current.RollsPerTurn : 0;
            }

            Broadcast(new WireMessage
            {
                kind = "left",
                seat = seat,
                name = name,
                next = _turnSeat,
                rollsLeft = _rollsLeft,
                count = _playerCount
            });

            SetStatus(GameText.Format("ui.local_network.player_left", name));
            RaisePlayerLeft(seat, name, _turnSeat, matchOver);

            if (turnChanged)
            {
                LocalCategorySelected?.Invoke(new LocalCategorySelected
                {
                    Seat = -1,
                    PlayerName = name,
                    Category = YahtzeeCategory.Chance,
                    Score = 0,
                    NextSeat = _turnSeat
                });
            }

            if (matchOver)
                SetStatus(GameText.Get("ui.local_network.match_over"));
        }

        private void RaisePlayerLeft(int seat, string playerName, int nextSeat, bool matchOver)
        {
            LocalPlayerLeft?.Invoke(new LocalPlayerLeft
            {
                Seat = seat,
                PlayerName = playerName ?? string.Empty,
                NextSeat = nextSeat,
                MatchOver = matchOver
            });
        }

        private void Broadcast(WireMessage message)
        {
            for (var index = 0; index < _peers.Count; index++)
                Send(_peers[index].Writer, message);
        }

        private void SendToHost(WireMessage message)
        {
            Send(_serverWriter, message);
        }

        private void Send(StreamWriter writer, WireMessage message)
        {
            if (writer == null || message == null)
                return;

            var line = JsonConvert.SerializeObject(message);
            lock (_writeGate)
            {
                try
                {
                    writer.WriteLine(line);
                }
                catch (Exception exception)
                {
                    SetStatus(GameText.Format("ui.local_network.send_failed", exception.Message));
                }
            }
        }

        private static Peer OpenPeer(TcpClient client, int seat)
        {
            var writer = new StreamWriter(client.GetStream(), new UTF8Encoding(false), BufferSize, true)
            {
                AutoFlush = true
            };
            return new Peer
            {
                Client = client,
                Writer = writer,
                Seat = seat
            };
        }

        private int DiscoveryPort => Port >= 65535 ? 40778 : Port + 1;

        private void StartBeacon()
        {
            StopBeacon();
            try
            {
                _beacon = new UdpClient(DiscoveryPort);
                _beacon.EnableBroadcast = true;
                ThreadPool.QueueUserWorkItem(_ => BeaconLoop());
            }
            catch (Exception exception)
            {
                SetStatus(GameText.Format("ui.local_network.open_no_autodiscover", exception.Message), LocalNetworkStatusKind.RoomOpen);
            }
        }

        private void StopBeacon()
        {
            if (_beacon == null)
                return;

            try
            {
                _beacon.Close();
            }
            catch (Exception)
            {
                // Маяк уже закрыт.
            }

            _beacon = null;
        }

        private void BeaconLoop()
        {
            var beacon = _beacon;
            while (_listening && beacon != null && ReferenceEquals(beacon, _beacon))
            {
                try
                {
                    var remote = new IPEndPoint(IPAddress.Any, 0);
                    var data = beacon.Receive(ref remote);
                    var text = Encoding.UTF8.GetString(data);
                    if (!text.StartsWith("YAHTZEE?", StringComparison.Ordinal))
                        continue;

                    // In-match rooms appear only while at least one seat can be reclaimed.
                    if (_started && !HasAbandonedSeats)
                        continue;

                    var safeName = (_names[0] ?? GameText.Get("ui.common.host")).Replace("|", " ");
                    // |1 = match in progress (Reconnect); |0 = open lobby.
                    var payload = "YAHTZEE|" + safeName + "|" + LocalAddress + "|" + Port + "|" + (_started ? "1" : "0");
                    var response = Encoding.UTF8.GetBytes(payload);
                    beacon.Send(response, response.Length, remote);
                }
                catch (Exception)
                {
                    break;
                }
            }
        }

        private void DiscoverLoop(int generation)
        {
            UdpClient client = null;
            try
            {
                client = new UdpClient();
                client.EnableBroadcast = true;
                client.Client.ReceiveTimeout = 400;
                var request = Encoding.UTF8.GetBytes("YAHTZEE?");
                client.Send(request, request.Length, new IPEndPoint(IPAddress.Broadcast, DiscoveryPort));
                var broadcasts = LocalBroadcasts();
                for (var index = 0; index < broadcasts.Count; index++)
                    client.Send(request, request.Length, new IPEndPoint(broadcasts[index], DiscoveryPort));

                var seen = new HashSet<string>();
                var foundAny = false;
                var until = DateTime.UtcNow.AddMilliseconds(2500);
                while (DateTime.UtcNow < until && generation == _discoveryGeneration)
                {
                    try
                    {
                        var remote = new IPEndPoint(IPAddress.Any, 0);
                        var data = client.Receive(ref remote);
                        var text = Encoding.UTF8.GetString(data);
                        if (!TryParseBeacon(text, remote, out var found))
                            continue;

                        if (found.Address == LocalAddress && IsHost)
                            continue;

                        if (!seen.Add(found.Address))
                            continue;

                        foundAny = true;
                        var captured = found;
                        Post(() =>
                        {
                            if (generation != _discoveryGeneration)
                                return;

                            LocalHostDiscovered?.Invoke(captured);
                        });
                    }
                    catch (SocketException)
                    {
                        // Таймаут приёма: продолжаем слушать до конца окна поиска.
                    }
                }

                Post(() =>
                {
                    if (generation != _discoveryGeneration)
                        return;

                    SetStatus(GameText.Get(foundAny ? "ui.local_network.search_done" : "ui.local_network.none_found"));
                });
            }
            catch (Exception exception)
            {
                Post(() =>
                {
                    if (generation == _discoveryGeneration)
                        SetStatus(GameText.Format("ui.local_network.comm_error", exception.Message));
                });
            }
            finally
            {
                if (client != null)
                    client.Close();
            }
        }

        private static bool TryParseBeacon(string text, IPEndPoint remote, out LocalHostFound found)
        {
            found = null;
            if (string.IsNullOrEmpty(text) || !text.StartsWith("YAHTZEE|", StringComparison.Ordinal))
                return false;

            var parts = text.Split('|');
            if (parts.Length < 4)
                return false;

            var address = string.IsNullOrWhiteSpace(parts[2]) ? remote.Address.ToString() : parts[2].Trim();
            if (!int.TryParse(parts[3], out var port))
                port = YahtzeeConfig.Current.LocalTablePort;

            var inMatch = parts.Length >= 5
                && (parts[4] == "1" || parts[4].Equals("true", StringComparison.OrdinalIgnoreCase));

            found = new LocalHostFound
            {
                Name = string.IsNullOrWhiteSpace(parts[1]) ? GameText.Get("ui.lobby.room_default") : parts[1].Trim(),
                Address = address,
                Port = port,
                InMatch = inMatch
            };
            return true;
        }

        private static List<IPAddress> LocalBroadcasts()
        {
            var list = new List<IPAddress>();
            try
            {
                var addresses = Dns.GetHostAddresses(Dns.GetHostName());
                for (var index = 0; index < addresses.Length; index++)
                {
                    var address = addresses[index];
                    if (address.AddressFamily != AddressFamily.InterNetwork || IPAddress.IsLoopback(address))
                        continue;

                    var bytes = address.GetAddressBytes();
                    bytes[3] = 255;
                    list.Add(new IPAddress(bytes));
                }
            }
            catch (Exception)
            {
                return list;
            }

            return list;
        }

        private void CloseSockets()
        {
            _listening = false;
            StopBeacon();
            if (_listener != null)
            {
                try
                {
                    _listener.Stop();
                }
                catch (Exception)
                {
                    // Слушатель уже остановлен.
                }

                _listener = null;
            }

            for (var index = 0; index < _peers.Count; index++)
            {
                try
                {
                    _peers[index].Client.Close();
                }
                catch (Exception)
                {
                    // Сокет гостя уже закрыт.
                }
            }

            _peers.Clear();
            if (_serverLink != null)
            {
                try
                {
                    _serverLink.Close();
                }
                catch (Exception)
                {
                    // Сокет хоста уже закрыт.
                }

                _serverLink = null;
                _serverWriter = null;
            }
        }

        private void Post(Action action)
        {
            if (action == null)
                return;

            if (_main != null)
                _main.Post(_ => action(), null);
            else
                action();
        }

        private void SetStatus(string status, LocalNetworkStatusKind kind = LocalNetworkStatusKind.Info)
        {
            Status = status ?? string.Empty;
            StatusKind = kind;
            StatusChanged?.Invoke(Status);
        }

        private static string DeviceName(string fallback)
        {
            var nickname = PlayerPrefs.GetString("yahtzee.local.nickname", string.Empty);
            if (!string.IsNullOrWhiteSpace(nickname))
                return SanitizeName(nickname, fallback);

            var name = SystemInfo.deviceName;
            if (string.IsNullOrWhiteSpace(name))
                return fallback;

            return SanitizeName(name, fallback);
        }

        private static string SanitizeName(string value, string fallback)
        {
            if (string.IsNullOrWhiteSpace(value))
                return fallback;

            var name = value.Trim().Replace("|", " ");
            return name.Length > 18 ? name.Substring(0, 18) : name;
        }

        private static string PeerAddress(TcpClient client)
        {
            if (client == null)
                return string.Empty;

            try
            {
                var endpoint = client.Client.RemoteEndPoint as IPEndPoint;
                return endpoint != null ? endpoint.Address.ToString() : string.Empty;
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        private static string FindLocalAddress()
        {
            try
            {
                var addresses = Dns.GetHostAddresses(Dns.GetHostName());
                for (var index = 0; index < addresses.Length; index++)
                {
                    var address = addresses[index];
                    if (address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(address))
                        return address.ToString();
                }
            }
            catch (Exception)
            {
                return "127.0.0.1";
            }

            return "127.0.0.1";
        }

        private static string ParseAddress(string targetIp)
        {
            if (string.IsNullOrWhiteSpace(targetIp))
                return null;

            var value = targetIp.Trim();
            var colon = value.LastIndexOf(':');
            if (colon > 0)
                value = value.Substring(0, colon);

            return value.Length == 0 ? null : value;
        }

        private sealed class Peer
        {
            public TcpClient Client;
            public StreamWriter Writer;
            public int Seat;
            public bool Welcomed;
            public string Address;
        }

        private sealed class WireMessage
        {
            public string kind;
            public int seat;
            public string name;
            public int[] dice;
            public int rollsLeft;
            public int category;
            public int score;
            public int next;
            public int count;
            public bool[] keep;
            public WirePlayer[] players;
            public WireSheet[] sheets;
            public bool[] abandoned;
        }

        private sealed class WirePlayer
        {
            public int seat;
            public string name;
            public string address;
            public int score;
        }

        private sealed class WireSheet
        {
            public int seat;
            public int[] scores;
            public int yahtzeeBonus;
        }
    }
#endif
}
