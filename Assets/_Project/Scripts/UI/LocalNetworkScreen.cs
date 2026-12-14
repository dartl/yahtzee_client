using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Yahtzee.Audio;
using Yahtzee.Core;
using Yahtzee.Feedback;
using Yahtzee.Localization;
using Yahtzee.Network;

namespace Yahtzee.UI
{
    public sealed class LocalNetworkScreen : UIScreen
    {
        public override ScreenType Type => ScreenType.LocalNetwork;

        private static readonly Color TitleBlue = Hex(0x3B59FF);
        private static readonly Color JoinFace = Hex(0x3457F0);
        private static readonly Color JoinDepth = Hex(0x2A44C4);
        private static readonly Color CardFace = Hex(0xFDFDF9);
        private static readonly Color CardBorder = Hex(0xEBE8E0);
        private static readonly Color CardDepth = Hex(0xE4E0D6);
        private static readonly Color PlayerCardFace = Color.white;
        private static readonly Color PlayerCardShadow = new Color(0f, 0f, 0f, 0.08f);
        private static readonly Color IpPill = Hex(0xF0EDE4);
        private static readonly Color TextDark = Hex(0x1A1A1A);
        private static readonly Color TextMuted = Hex(0x7D7D7D);
        private static readonly Color HostBadgeBg = Hex(0xE8ECFF);
        private static readonly Color KickFace = Hex(0xFEF2F2);
        private static readonly Color KickBorder = Hex(0xFEE2E2);
        private static readonly Color KickText = Hex(0xEF4444);

        [SerializeField] private Button startHostButton;
        [SerializeField] private TMP_InputField ipInputField;
        [SerializeField] private Button connectManualButton;
        [SerializeField] private Button scanNetworkButton;
        [SerializeField] private Transform serverListContainer;
        [SerializeField] private GameObject serverRowPrefab;
        [SerializeField] private Button backToMenuButton;
        [SerializeField] private Button startMatchButton;
        [SerializeField] private TextMeshProUGUI statusText;

        private readonly HashSet<string> _seenAddresses = new HashSet<string>();
        private bool _wired;
        private bool _bluetoothMode;
        private bool _openBluetooth;
        private bool _scanning;
        private bool _scanMode;
        private int _bluetoothScanId;
        private bool _bluetoothSearching;
        private float _bluetoothScanArmedAt;
        private Coroutine _bluetoothScanWatch;
        private bool _joining;
        private bool _joinFromIp;
        private Button _bluetoothModeButton;
        private ScrollRect _deviceScroll;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _subtitleText;
        private TextMeshProUGUI _scanStatusText;
        private TextMeshProUGUI _ipLabelText;
        private TextMeshProUGUI _ipPillText;
        private GameObject _ipPill;
        private TextMeshProUGUI _rosterTitle;
        private Transform _rosterContainer;
        private GameObject _playerRowPrefab;
        private Transform _backWrap;

        public void Prepare(bool bluetooth)
        {
            _openBluetooth = bluetooth && BluetoothNetworkManager.IsSupported;
        }

        private void Awake()
        {
            ApplyPageBackground();
            EnsureWidgets();
            Wire();
        }

        public override void Show()
        {
            UiFactory.EnsureScreenFillsCanvas((RectTransform)transform);
            ApplyPageBackground();
            FeedbackOverlay.Ensure(transform);
            EnsureWidgets();
            Wire();
            if (!BluetoothNetworkManager.IsSupported)
                _openBluetooth = false;
            if (_bluetoothMode != _openBluetooth)
                ReleaseIdleTransport(_bluetoothMode);
            _bluetoothMode = _openBluetooth;
            base.Show();
            ClearServerList();
            _scanning = false;
            _scanMode = false;
            _joining = false;
            _joinFromIp = false;
            ApplyTransportLabels();
            RefreshModeUi();
        }

        public override void Hide(bool sanitizeRegistry = true)
        {
            if (LocalNetworkManager.HasInstance)
                LocalNetworkManager.Instance.StopDiscovery();
            if (BluetoothNetworkManager.HasInstance && !BluetoothNetworkManager.Instance.InMatch)
                BluetoothNetworkManager.Instance.StopDiscovery();

            base.Hide(sanitizeRegistry);
        }

        private void OnEnable()
        {
            var table = LocalNetworkManager.Instance;
            table.StatusChanged += OnStatusChanged;
            table.LocalPlayerJoined += OnPlayerJoined;
            table.LocalHostDiscovered += OnHostDiscovered;
            table.MatchStarted += OnMatchStarted;
            if (!BluetoothNetworkManager.IsSupported)
                return;

            var radio = BluetoothNetworkManager.Instance;
            radio.DeviceFound += OnBluetoothFound;
            radio.StatusChanged += OnBluetoothStatus;
            radio.MatchStarted += OnMatchStarted;
        }

        private void OnDisable()
        {
            if (!LocalNetworkManager.HasInstance)
                return;

            var table = LocalNetworkManager.Instance;
            table.StatusChanged -= OnStatusChanged;
            table.LocalPlayerJoined -= OnPlayerJoined;
            table.LocalHostDiscovered -= OnHostDiscovered;
            table.MatchStarted -= OnMatchStarted;
            if (!BluetoothNetworkManager.HasInstance)
                return;

            var radio = BluetoothNetworkManager.Instance;
            radio.DeviceFound -= OnBluetoothFound;
            radio.StatusChanged -= OnBluetoothStatus;
            radio.MatchStarted -= OnMatchStarted;
        }

        private void OnBluetoothMode()
        {
            if (!BluetoothNetworkManager.IsSupported)
                return;

            _bluetoothMode = !_bluetoothMode;
            ClearServerList();
            if (_bluetoothMode)
            {
                if (LocalNetworkManager.HasInstance)
                {
                    var table = LocalNetworkManager.Instance;
                    table.StopDiscovery();
                    if (!table.InMatch)
                        table.StopSession();
                }

                if (BluetoothNetworkManager.HasInstance)
                    BluetoothNetworkManager.Instance.StopDiscovery();
            }
            else
            {
                if (BluetoothNetworkManager.HasInstance)
                {
                    var radio = BluetoothNetworkManager.Instance;
                    radio.StopDiscovery();
                    if (!radio.InMatch)
                        radio.StopSession();
                }

                if (LocalNetworkManager.HasInstance)
                    LocalNetworkManager.Instance.StopDiscovery();
            }

            ApplyTransportLabels();
            RefreshModeUi();
        }

        private void OnStartHost()
        {
            if (_bluetoothMode)
            {
                CancelBluetoothScan();
                PassAndPlayManager.Close();
                if (LocalNetworkManager.HasInstance)
                    LocalNetworkManager.Instance.StopSession();
                ClearServerList();
                BluetoothNetworkManager.Instance.StartBluetoothHost();
                RefreshModeUi();
                return;
            }

            if (_scanMode || !LocalNetworkManager.IsSupported)
            {
                if (!LocalNetworkManager.IsSupported)
                    PlayerFeedback.Toast(GameText.Get("ui.local_network.web_unavailable"), ToastKind.Warning);
                return;
            }

            PassAndPlayManager.Close();
            if (LocalNetworkManager.HasInstance)
                LocalNetworkManager.Instance.StopDiscovery();
            ClearServerList();
            _scanning = false;
            _scanMode = false;
            _joining = false;
            _joinFromIp = false;
            var table = LocalNetworkManager.Instance;
            table.StartLocalHost();
            RefreshModeUi();
        }

        private void OnConnectManual()
        {
            if (!LocalNetworkManager.IsSupported)
            {
                PlayerFeedback.Toast(GameText.Get("ui.local_network.web_unavailable"), ToastKind.Warning);
                return;
            }

            var address = ipInputField != null ? ipInputField.text : string.Empty;
            if (string.IsNullOrWhiteSpace(address))
            {
                PlayerFeedback.Toast(GameText.Get("ui.local_network.enter_ip"), ToastKind.Error);
                return;
            }

            ConnectTo(address.Trim(), fromIp: true);
        }

        private static void StyleTitle(TextMeshProUGUI label, string text, float fontPx, float leadingPx, bool wrap)
        {
            if (label == null)
                return;

            UiFactory.StyleFigmaTmp(label, text, fontPx, ModeHubFactory.ExtraBold, TitleBlue, TextAlignmentOptions.Center, fontPx >= 36f ? -0.9f : -0.6f);
            label.enableWordWrapping = wrap;
            label.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            // TMP lineSpacing is % of font size; match Figma leading (36→45 / 28→36).
            var target = leadingPx / Mathf.Max(0.01f, fontPx);
            label.lineSpacing = (target - 1.15f) * 100f;
        }

        private static void StyleSubtitle(TextMeshProUGUI label, string text)
        {
            if (label == null)
                return;

            UiFactory.StyleFigmaTmp(label, text, 17f, FontWeight.Medium, TextDark, TextAlignmentOptions.Center, 0.0166f);
            var c = label.color;
            c.a = 0.8f;
            label.color = c;
            label.enableWordWrapping = true;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.lineSpacing = ((25.5f / 17f) - 1.15f) * 100f;
        }

        private void OnScan()
        {
            if (_bluetoothMode)
            {
                CancelBluetoothScan();
                _bluetoothSearching = true;
                _bluetoothScanArmedAt = Time.realtimeSinceStartup;
                _bluetoothScanId++;
                ClearServerList();
                RefreshModeUi();
                BluetoothNetworkManager.Instance.DiscoverAndConnectBluetooth();
#if UNITY_EDITOR
                var scanId = _bluetoothScanId;
                _bluetoothScanWatch = StartCoroutine(WatchEmptyBluetoothScan(scanId));
#endif
                return;
            }

            if (IsHostingWifi())
                return;

            if (!LocalNetworkManager.IsSupported)
            {
                PlayerFeedback.Toast(GameText.Get("ui.local_network.web_unavailable"), ToastKind.Warning);
                return;
            }

            ClearServerList();
            _scanMode = true;
            _scanning = true;
            WriteScanStatus(GameText.Get("ui.local_network.scanning"));
            RefreshModeUi();
            LocalNetworkManager.Instance.StartDiscovery();
        }

        private void OnBack()
        {
            if (!_bluetoothMode && IsHostingWifi())
            {
                CloseHostRoom();
                return;
            }

            if (!_bluetoothMode && _scanMode)
            {
                ExitScanMode();
                return;
            }

            if (LocalNetworkManager.HasInstance)
            {
                var table = LocalNetworkManager.Instance;
                table.StopDiscovery();
                if (!table.InMatch)
                    table.StopSession();
            }

            CancelBluetoothScan();
            if (BluetoothNetworkManager.HasInstance)
            {
                var radio = BluetoothNetworkManager.Instance;
                radio.StopDiscovery();
                if (!radio.InMatch)
                    radio.StopSession();
            }

            if (UIManager.Instance != null)
                UIManager.Instance.SwitchToScreen(ScreenType.OfflineMenu);
        }

        private void CloseHostRoom()
        {
            if (LocalNetworkManager.HasInstance)
            {
                var table = LocalNetworkManager.Instance;
                table.StopDiscovery();
                if (!table.InMatch)
                    table.StopSession();
            }

            _scanning = false;
            _scanMode = false;
            _joining = false;
            _joinFromIp = false;
            ClearServerList();
            RefreshModeUi();
        }

        private void ExitScanMode()
        {
            if (LocalNetworkManager.HasInstance)
                LocalNetworkManager.Instance.StopDiscovery();

            _scanning = false;
            _scanMode = false;
            _joining = false;
            _joinFromIp = false;
            ClearServerList();
            RefreshModeUi();
        }

        private void ReleaseIdleTransport(bool bluetooth)
        {
            if (bluetooth)
            {
                if (!BluetoothNetworkManager.HasInstance)
                    return;

                var radio = BluetoothNetworkManager.Instance;
                radio.StopDiscovery();
                if (!radio.InMatch)
                    radio.StopSession();
                return;
            }

            if (!LocalNetworkManager.HasInstance)
                return;

            var table = LocalNetworkManager.Instance;
            table.StopDiscovery();
            if (!table.InMatch)
                table.StopSession();
        }

        private void OnStatusChanged(string status)
        {
            if (!isActiveAndEnabled || _bluetoothMode)
                return;

            var table = LocalNetworkManager.Instance;
            var kind = table.StatusKind;
            if (table.IsHost && !table.InMatch && !string.IsNullOrEmpty(table.LocalAddress) &&
                kind == LocalNetworkStatusKind.RoomOpen)
            {
                _scanMode = false;
                _scanning = false;
                _joining = false;
                _joinFromIp = false;
                RefreshModeUi();
                return;
            }

            if (!table.IsHost && !table.InMatch && kind == LocalNetworkStatusKind.InRoom)
            {
                _scanMode = false;
                _scanning = false;
                _joining = false;
                _joinFromIp = false;
                RefreshModeUi();
                return;
            }

            if (_scanMode)
            {
                var done = status == GameText.Get("ui.local_network.search_done")
                           || status == GameText.Get("ui.local_network.none_found")
                           || (!string.IsNullOrEmpty(status)
                               && status.IndexOf(GameText.Get("ui.local_network.comm_error").Replace("{0}", string.Empty).Trim(), StringComparison.Ordinal) >= 0);
                if (done)
                {
                    _scanning = false;
                    if (status == GameText.Get("ui.local_network.none_found")
                        || (!string.IsNullOrEmpty(status) && status.IndexOf(GameText.Get("ui.local_network.comm_error").Replace("{0}", string.Empty).Trim(), StringComparison.Ordinal) >= 0))
                        PlayerFeedback.Toast(status, ToastKind.Warning);
                    else
                        WriteScanStatus(GameText.Get("ui.local_network.open_rooms_hint"));
                }
                else
                {
                    WriteScanStatus(string.IsNullOrWhiteSpace(status)
                        ? GameText.Get("ui.local_network.scanning")
                        : status);
                }

                RefreshModeUi();
                return;
            }

            if (status == GameText.Get("ui.local_network.connected_wait_seat"))
                return;

            var message = string.IsNullOrWhiteSpace(status) ? GameText.Get("ui.common.link_error") : status;
            if (_joinFromIp || (!_joining && IsIpJoinFeedback(message)))
            {
                _joining = false;
                _joinFromIp = false;
                PlayerFeedback.Toast(message, ToastKind.Error);
                RefreshModeUi();
                return;
            }

            if (_joining)
            {
                _joining = false;
                PlayerFeedback.Toast(message, ToastKind.Error);
            }

            RefreshModeUi();
        }

        private static bool IsIpJoinFeedback(string message)
        {
            if (string.IsNullOrEmpty(message))
                return false;

            return message == GameText.Get("ui.local_network.enter_ip")
                   || message == GameText.Get("ui.local_network.enter_host_addr")
                   || message.StartsWith(GameText.Get("ui.local_network.no_conn_to").Split('{')[0], StringComparison.Ordinal);
        }

        private void OnPlayerJoined(LocalPlayerJoined joined)
        {
            if (_bluetoothMode || !isActiveAndEnabled || joined == null || !LocalNetworkManager.HasInstance)
                return;

            var table = LocalNetworkManager.Instance;
            if (table.InMatch)
                return;

            if (table.IsHost && joined.Seat > 0)
                PlayerFeedback.Toast(GameText.Format("ui.local_network.player_joined_toast", joined.PlayerName), ToastKind.Info);

            RefreshModeUi();
        }

        private void OnStartMatch()
        {
            if (!LocalNetworkManager.HasInstance)
                return;

            var table = LocalNetworkManager.Instance;
            if (!table.IsHost || table.InMatch)
                return;

            if (table.PlayerCount < 2)
            {
                PlayerFeedback.Toast(GameText.Get("ui.local_network.need_one_more_ip"), ToastKind.Warning);
                RefreshModeUi();
                return;
            }

            table.StartMatch();
        }

        private void OnHostDiscovered(LocalHostFound found)
        {
            if (_bluetoothMode || !isActiveAndEnabled || found == null || string.IsNullOrWhiteSpace(found.Address))
                return;

            if (!_seenAddresses.Add(found.Address))
                return;

            SpawnServerRow(found);
        }

        private void OnMatchStarted()
        {
            if (!isActiveAndEnabled || UIManager.Instance == null)
                return;

            UIManager.Instance.SwitchToScreen(ScreenType.Gameplay);
        }

        private void ConnectTo(string address, bool fromIp = false)
        {
            PassAndPlayManager.Close();
            if (LocalNetworkManager.HasInstance)
                LocalNetworkManager.Instance.StopDiscovery();
            _scanning = false;
            _scanMode = false;
            _joinFromIp = fromIp;
            _joining = !fromIp;
            ClearServerList();
            LocalNetworkManager.Instance.ConnectToLocalHost(address);
            RefreshModeUi();
        }

        private void SpawnServerRow(LocalHostFound found)
        {
            if (serverRowPrefab == null || serverListContainer == null)
                return;

            var row = Instantiate(serverRowPrefab, serverListContainer);
            row.SetActive(true);
            row.transform.localScale = Vector3.one;

            var nameLabel = row.transform.Find("Content/Name")?.GetComponent<TextMeshProUGUI>();
            var ipLabel = row.transform.Find("Content/Ip")?.GetComponent<TextMeshProUGUI>();
            if (nameLabel != null)
            {
                nameLabel.text = string.IsNullOrWhiteSpace(found.Name)
                    ? GameText.Get("ui.lobby.room_default")
                    : found.Name.Trim();
                nameLabel.ForceMeshUpdate(true);
            }
            if (ipLabel != null)
            {
                ipLabel.text = found.Address ?? string.Empty;
                ipLabel.ForceMeshUpdate(true);
            }

            var rowRect = row.transform as RectTransform;
            if (rowRect != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(rowRect);

            var join = row.transform.Find("Join")?.GetComponent<Button>();
            if (join == null)
                return;

            var joinLabel = row.transform.Find("Join/Label")?.GetComponent<TextMeshProUGUI>();
            if (joinLabel != null)
            {
                joinLabel.text = found.InMatch
                    ? GameText.Get("ui.local_network.reconnect_row")
                    : GameText.Get("ui.local_network.join_row");
                joinLabel.ForceMeshUpdate(true);
            }

            if (found.InMatch && ipLabel != null)
            {
                ipLabel.text = GameText.Format("ui.local_network.room_in_match", found.Address ?? string.Empty);
                ipLabel.ForceMeshUpdate(true);
            }

            var address = found.Address;
            var bluetooth = _bluetoothMode;
            join.interactable = true;
            WireJoin(join, address, bluetooth);
            var card = row.GetComponent<Button>();
            if (card != null)
                WireJoin(card, address, bluetooth);
        }

        private void WireJoin(Button button, string address, bool bluetooth)
        {
            if (button == null)
                return;

            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(GameAudio.PlayUiClick);
            button.onClick.AddListener(() =>
            {
                if (bluetooth)
                    ConnectBluetooth(address);
                else
                    ConnectTo(address);
            });
        }

        private void RefreshRoster()
        {
            if (_rosterContainer == null || !LocalNetworkManager.HasInstance)
                return;

            for (var index = _rosterContainer.childCount - 1; index >= 0; index--)
                Destroy(_rosterContainer.GetChild(index).gameObject);

            var table = LocalNetworkManager.Instance;
            var show = (IsHostingWifi() || IsGuestInLobby()) && !table.InMatch;
            if (_rosterTitle != null)
                _rosterTitle.gameObject.SetActive(show);
            _rosterContainer.gameObject.SetActive(show);
            if (!show || _playerRowPrefab == null)
                return;

            for (var seat = 0; seat < table.PlayerCount; seat++)
            {
                var row = Instantiate(_playerRowPrefab, _rosterContainer);
                row.SetActive(true);
                row.transform.localScale = Vector3.one;

                var nameLabel = row.transform.Find("Content/NameRow/Name")?.GetComponent<TextMeshProUGUI>()
                    ?? row.transform.Find("Content/Name")?.GetComponent<TextMeshProUGUI>();
                var ipLabel = row.transform.Find("Content/Ip")?.GetComponent<TextMeshProUGUI>();
                var badge = row.transform.Find("Content/NameRow/HostBadge")
                    ?? row.transform.Find("Content/HostBadge");
                var kick = row.transform.Find("Kick")?.GetComponent<Button>();

                if (nameLabel != null)
                    nameLabel.text = table.NameOf(seat);
                if (ipLabel != null)
                    ipLabel.text = table.AddressOf(seat);

                var isHostSeat = seat == 0;
                if (badge != null)
                    badge.gameObject.SetActive(isHostSeat);

                if (kick != null)
                {
                    var canKick = table.IsHost && !isHostSeat;
                    kick.gameObject.SetActive(canKick);
                    if (canKick)
                    {
                        var seatToKick = seat;
                        kick.onClick.RemoveAllListeners();
                        kick.onClick.AddListener(GameAudio.PlayUiClick);
                        kick.onClick.AddListener(() =>
                        {
                            if (LocalNetworkManager.HasInstance)
                                LocalNetworkManager.Instance.KickGuest(seatToKick);
                            RefreshModeUi();
                        });
                    }
                }
            }
        }

        private void OnBluetoothFound(BluetoothDeviceFound found)
        {
            if (!_bluetoothMode || !isActiveAndEnabled || found == null || string.IsNullOrWhiteSpace(found.Address))
                return;

            if (!_seenAddresses.Add("bt:" + found.Address))
                return;

            SpawnServerRow(new LocalHostFound
            {
                Name = found.Name,
                Address = found.Address
            });
            if (serverListContainer != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(serverListContainer.GetComponent<RectTransform>());
        }

        private void OnBluetoothStatus(string status)
        {
            if (!_bluetoothMode || !isActiveAndEnabled || string.IsNullOrWhiteSpace(status))
                return;

            if (IsBluetoothUnavailable(status))
            {
                CancelBluetoothScan();
                RefreshModeUi();
                PlayerFeedback.Toast(status, ToastKind.Warning);
                return;
            }

            var noneFound = GameText.Get("ui.bluetooth.none_found");
            var searchFinished = status == GameText.Get("ui.bluetooth.search_done")
                                 || status == GameText.Get("ui.bluetooth.scan_done_pick")
                                 || status == noneFound;
            if (status == GameText.Get("ui.bluetooth.scan_not_started")
                || MatchesBluetoothFormat(status, "ui.bluetooth.scan_failed")
                || MatchesBluetoothFormat(status, "ui.bluetooth.search_unavailable"))
            {
                CancelBluetoothScan();
                RefreshModeUi();
                PlayerFeedback.Toast(status, ToastKind.Warning);
                return;
            }

            if (searchFinished)
            {
                if (!_bluetoothSearching)
                    return;

                // A finish signal queued by the scan we just closed is not this search.
                if (Time.realtimeSinceStartup - _bluetoothScanArmedAt < 0.75f)
                    return;

                var empty = status == noneFound || serverListContainer == null || serverListContainer.childCount == 0;
                CancelBluetoothScan();
                RefreshModeUi();
                if (empty)
                    PlayerFeedback.Toast(noneFound, ToastKind.Warning);
                return;
            }

            if (IsBluetoothHostReady(status) || IsBluetoothJoinNotice(status))
            {
                PlayerFeedback.Toast(status, ToastKind.Info);
                return;
            }

            if (IsBluetoothProgress(status))
                return;

            PlayerFeedback.Toast(status, ToastKind.Warning);
        }

        private static bool IsBluetoothProgress(string status)
        {
            if (status == GameText.Get("ui.bluetooth.searching")
                || status == GameText.Get("ui.bluetooth.scanning_local")
                || status == GameText.Get("ui.bluetooth.scan_prompt")
                || status == GameText.Get("ui.bluetooth.enabling_visibility")
                || status == GameText.Get("ui.bluetooth.opening")
                || status == GameText.Get("ui.bluetooth.connecting")
                || status == GameText.Get("ui.bluetooth.channel_open")
                || status == GameText.Get("ui.bluetooth.already_waiting")
                || status == GameText.Get("ui.bluetooth.already_connected")
                || status == GameText.Get("ui.bluetooth.paired")
                || status == GameText.Get("ui.bluetooth.match_started")
                || status == GameText.Get("ui.bluetooth.match_over")
                || status == GameText.Get("ui.bluetooth.peer_joined_local"))
                return true;

            return false;
        }

        private static bool IsBluetoothJoinNotice(string status)
        {
            if (status == GameText.Get("ui.bluetooth.host_waits"))
                return true;

            return MatchesBluetoothFormat(status, "ui.bluetooth.connecting_to");
        }

        private static bool MatchesBluetoothFormat(string status, string key)
        {
            var template = GameText.Get(key);
            var brace = template.IndexOf('{');
            if (brace < 0)
                return status == template;

            var end = template.IndexOf('}', brace);
            if (end < 0)
                return false;

            var prefix = template.Substring(0, brace);
            var suffix = template.Substring(end + 1);
            return status.Length >= prefix.Length + suffix.Length
                   && (prefix.Length == 0 || status.StartsWith(prefix, StringComparison.Ordinal))
                   && (suffix.Length == 0 || status.EndsWith(suffix, StringComparison.Ordinal));
        }

        private static bool IsBluetoothHostReady(string status)
        {
            if (status == GameText.Get("ui.bluetooth.confirm_visibility"))
                return true;

            var emulation = GameText.Get("ui.bluetooth.emulation");
            var brace = emulation.IndexOf('{');
            return brace > 0 && status.StartsWith(emulation.Substring(0, brace), StringComparison.Ordinal);
        }

        private static bool IsBluetoothUnavailable(string status)
        {
            return status == GameText.Get("ui.bluetooth.enable_bluetooth")
                   || status == GameText.Get("ui.bluetooth.no_adapter")
                   || status == GameText.Get("ui.bluetooth.permission_bluetooth")
                   || status == GameText.Get("ui.bluetooth.permission_location")
                   || status == GameText.Get("ui.bluetooth.web_unavailable");
        }

        private void CancelBluetoothScan()
        {
            _bluetoothSearching = false;
            _bluetoothScanId++;
            if (_bluetoothScanWatch == null)
                return;

            StopCoroutine(_bluetoothScanWatch);
            _bluetoothScanWatch = null;
        }

        private IEnumerator WatchEmptyBluetoothScan(int scanId)
        {
            yield return new WaitForSeconds(3f);
            _bluetoothScanWatch = null;
            if (!isActiveAndEnabled || !_bluetoothMode || !_bluetoothSearching || scanId != _bluetoothScanId)
                yield break;

            if (serverListContainer != null && serverListContainer.childCount > 0)
            {
                _bluetoothSearching = false;
                RefreshModeUi();
                yield break;
            }

            _bluetoothSearching = false;
            RefreshModeUi();
            PlayerFeedback.Toast(GameText.Get("ui.bluetooth.none_found"), ToastKind.Warning);
        }

        private void ConnectBluetooth(string address)
        {
            PassAndPlayManager.Close();
            if (LocalNetworkManager.HasInstance)
                LocalNetworkManager.Instance.StopSession();
            BluetoothNetworkManager.Instance.ConnectBluetooth(address);
        }

        private void ClearServerList()
        {
            _seenAddresses.Clear();
            if (_deviceScroll != null)
                _deviceScroll.verticalNormalizedPosition = 1f;
            if (serverListContainer == null)
                return;

            for (var index = serverListContainer.childCount - 1; index >= 0; index--)
                Destroy(serverListContainer.GetChild(index).gameObject);
        }

        private void WriteScanStatus(string message)
        {
            if (_scanStatusText != null)
                _scanStatusText.text = message ?? string.Empty;
        }

        private bool IsHostingWifi()
        {
            if (_bluetoothMode || !LocalNetworkManager.HasInstance)
                return false;

            var table = LocalNetworkManager.Instance;
            return table.IsHost && !table.InMatch;
        }

        private bool IsGuestInLobby()
        {
            if (_bluetoothMode || !LocalNetworkManager.HasInstance)
                return false;

            var table = LocalNetworkManager.Instance;
            return !table.IsHost && !table.InMatch && table.StatusKind == LocalNetworkStatusKind.InRoom;
        }

        private void Wire()
        {
            // Always rebind: EnsureWidgets may recreate Back / Scan chrome after radius updates.
            _wired = true;
            Bind(startHostButton, OnStartHost);
            Bind(connectManualButton, OnConnectManual);
            Bind(scanNetworkButton, OnScan);
            Bind(backToMenuButton, OnBack);
            Bind(startMatchButton, OnStartMatch);
            Bind(_bluetoothModeButton, OnBluetoothMode);
        }

        private static void Bind(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button == null || action == null)
                return;

            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(GameAudio.PlayUiClick);
            button.onClick.AddListener(action);
        }

        private void EnsureWidgets()
        {
            if (_titleText == null)
            {
                _titleText = UiFactory.CreateFigmaLabel(transform, "Title", GameText.Get("ui.local_network.title"), 36f, FontWeight.Heavy, TitleBlue, TextAlignmentOptions.Center, -0.9f);
                _titleText.textWrappingMode = TextWrappingModes.Normal;
            }

            if (_subtitleText == null)
            {
                _subtitleText = UiFactory.CreateFigmaLabel(transform, "Subtitle", GameText.Get("ui.local_network.hint_create_or_scan"), 17f, FontWeight.Medium, TextDark, TextAlignmentOptions.Center, 0.0166f);
                _subtitleText.textWrappingMode = TextWrappingModes.Normal;
                var c = _subtitleText.color;
                c.a = 0.8f;
                _subtitleText.color = c;
            }

            if (statusText == null)
            {
                statusText = UiFactory.CreateFigmaLabel(transform, "Status", string.Empty, 14f, FontWeight.SemiBold, TextMuted, TextAlignmentOptions.Center);
                statusText.textWrappingMode = TextWrappingModes.Normal;
            }

            if (startHostButton == null)
                startHostButton = UiFactory.CreatePrimaryButton(transform, GameText.Get("ui.local_network.create_room"));

            // Match Create Room capsule rounding (PillSprite), keep cream secondary face.
            if (scanNetworkButton != null && scanNetworkButton.name == "BtnNeutral")
            {
                Destroy(scanNetworkButton.gameObject);
                scanNetworkButton = null;
            }

            if (scanNetworkButton == null)
            {
                scanNetworkButton = UiFactory.CreatePrimaryButton(transform, GameText.Get("ui.local_network.scan_devices"));
                UiFactory.StyleSecondaryPill(scanNetworkButton);
            }

            if (ipInputField == null)
                ipInputField = CreateIpField();

            if (connectManualButton == null)
                connectManualButton = UiFactory.CreatePrimaryButton(transform, GameText.Get("ui.local_network.connect_by_ip"));

            if (_scanStatusText == null)
            {
                _scanStatusText = UiFactory.CreateFigmaLabel(transform, "ScanStatus", string.Empty, 17f, FontWeight.Medium, TextDark, TextAlignmentOptions.Center);
                _scanStatusText.textWrappingMode = TextWrappingModes.Normal;
            }

            if (_ipLabelText == null)
            {
                _ipLabelText = UiFactory.CreateFigmaLabel(transform, "IpLabel", GameText.Get("ui.local_network.your_ip_label"), 14f, FontWeight.SemiBold, TextMuted, TextAlignmentOptions.Center);
            }

            if (_ipPill == null)
                _ipPill = CreateIpPill();

            if (serverListContainer == null)
                serverListContainer = CreateVerticalList("ServerList");

            // Rebuild rows that still let the name/address paint over the Join button.
            var nameLabel = serverRowPrefab != null
                ? serverRowPrefab.transform.Find("Content/Name")?.GetComponent<TextMeshProUGUI>()
                : null;
            var rowContent = serverRowPrefab != null ? serverRowPrefab.transform.Find("Content") : null;
            if (serverRowPrefab == null
                || serverRowPrefab.GetComponent<Button>() == null
                || serverRowPrefab.transform.Find("Join/Label") == null
                || nameLabel == null
                || nameLabel.overflowMode != TextOverflowModes.Ellipsis
                || rowContent == null
                || rowContent.GetComponent<RectMask2D>() == null)
            {
                if (serverRowPrefab != null)
                    Destroy(serverRowPrefab);
                serverRowPrefab = CreateServerRowPrefab();
            }

            if (_rosterTitle == null)
            {
                _rosterTitle = UiFactory.CreateFigmaLabel(transform, "RosterTitle", GameText.Get("ui.local_network.players_title"), 18f, FontWeight.Bold, TextDark, TextAlignmentOptions.Left, 0.1406f);
            }

            if (_rosterContainer == null)
                _rosterContainer = CreateVerticalList("RosterList", topAlign: true);
            else
                ConfigureVerticalList(_rosterContainer.gameObject, topAlign: true);

            // Rebuild if structure is stale or Avatar still has UiRoundedImage (wipes the icon sprite).
            var avatarRounded = _playerRowPrefab != null
                ? _playerRowPrefab.transform.Find("Avatar")?.GetComponent<UiRoundedImage>()
                : null;
            if (_playerRowPrefab == null
                || _playerRowPrefab.transform.Find("Content/NameRow/Name") == null
                || avatarRounded != null)
            {
                if (_playerRowPrefab != null)
                    Destroy(_playerRowPrefab);
                _playerRowPrefab = CreatePlayerRowPrefab();
            }

            if (_bluetoothModeButton != null)
            {
                _bluetoothModeButton.gameObject.SetActive(false);
                Destroy(_bluetoothModeButton.gameObject);
                _bluetoothModeButton = null;
            }

            // Recreate Back when chrome radius changes (old outline kept a 12px atlas).
            if (backToMenuButton != null && BackOutlineNeedsRebuild(backToMenuButton))
            {
                if (_backWrap != null)
                    Destroy(_backWrap.gameObject);
                else
                    Destroy(backToMenuButton.gameObject);
                _backWrap = null;
                backToMenuButton = null;
            }

            if (backToMenuButton == null)
            {
                // Same outline Back as Offline/Online Mode Hub — face = page cream, full hub width.
                backToMenuButton = ModeHubFactory.CreateBackOutline(transform, ModeHubFactory.PageBgOffline);
                _backWrap = backToMenuButton != null ? backToMenuButton.transform.parent : null;
            }
            else
            {
                ModeCardChrome.ApplyBackOutline(backToMenuButton, ModeHubFactory.PageBgOffline);
            }

            if (startMatchButton == null)
                startMatchButton = UiFactory.CreatePrimaryButton(transform, GameText.Get("ui.common.start"));

            ApplyTransportLabels();
            RefreshModeUi();
        }

        private void ApplyTransportLabels()
        {
            SetButtonCaption(startHostButton, GameText.Get(_bluetoothMode ? "ui.bluetooth.become_visible" : "ui.local_network.create_room"));
            SetButtonCaption(_bluetoothModeButton, GameText.Get(_bluetoothMode ? "ui.local_network.mode_wifi" : "ui.local_network.mode_bluetooth"));
            if (_bluetoothModeButton != null)
            {
                if (_bluetoothMode)
                    UiFactory.StyleAccent(_bluetoothModeButton);
                else
                    UiFactory.StyleGlass(_bluetoothModeButton);
            }
        }

        private static void SetButtonCaption(Button button, string caption)
        {
            if (button == null)
                return;

            var tmp = UiFactory.GetButtonCaptionTmp(button);
            if (tmp != null)
            {
                tmp.text = caption;
                return;
            }

            ModeHubFactorySetLabel(button.transform, caption);

            var label = button.GetComponentInChildren<Text>(true);
            if (label != null)
                label.text = caption;
        }

        private static void ModeHubFactorySetLabel(Transform root, string caption)
        {
            if (root == null)
                return;

            var paths = new[] { "Face/Label", "Face/Content/Title", "Label" };
            for (var i = 0; i < paths.Length; i++)
            {
                var t = root.Find(paths[i]);
                if (t == null)
                    continue;
                var tmp = t.GetComponent<TextMeshProUGUI>();
                if (tmp != null)
                {
                    tmp.text = caption;
                    return;
                }
            }
        }

        private void RefreshModeUi()
        {
            var hosting = IsHostingWifi();
            var guestLobby = IsGuestInLobby();
            var scanningUi = !_bluetoothMode && _scanMode && !hosting && !guestLobby && !_joining;
            var idleWifi = !_bluetoothMode && !hosting && !_scanMode && !guestLobby && !_joining;
            var table = LocalNetworkManager.HasInstance ? LocalNetworkManager.Instance : null;

            if (_titleText != null)
            {
                _titleText.gameObject.SetActive(true);
                if (_bluetoothMode)
                    StyleTitle(_titleText, GameText.Get("ui.bluetooth.title"), 36f, 45f, wrap: false);
                else if (hosting)
                    StyleTitle(_titleText, GameText.Get("ui.local_network.room_open_title"), 28f, 36f, wrap: false);
                else if (scanningUi)
                    StyleTitle(_titleText, GameText.Get("ui.local_network.open_rooms_title"), 36f, 45f, wrap: true);
                else if (guestLobby)
                    StyleTitle(_titleText, GameText.Get("ui.local_network.waiting_host_short"), 28f, 36f, wrap: true);
                else
                    StyleTitle(_titleText, GameText.Get("ui.local_network.title"), 36f, 45f, wrap: false);
            }

            if (_subtitleText != null)
            {
                if (_bluetoothMode)
                {
                    _subtitleText.gameObject.SetActive(true);
                    StyleSubtitle(_subtitleText, GameText.Get("ui.bluetooth.mode_hint"));
                    _subtitleText.color = ModeHubFactory.Subtitle;
                }
                else if (idleWifi)
                {
                    _subtitleText.gameObject.SetActive(true);
                    StyleSubtitle(_subtitleText, GameText.Get("ui.local_network.hint_create_or_scan"));
                }
                else if (scanningUi)
                {
                    _subtitleText.gameObject.SetActive(true);
                    StyleSubtitle(_subtitleText, _scanning
                        ? GameText.Get("ui.local_network.scanning")
                        : GameText.Get("ui.local_network.open_rooms_hint"));
                }
                else
                {
                    _subtitleText.gameObject.SetActive(false);
                }
            }

            if (statusText != null)
                statusText.gameObject.SetActive(false);

            if (_ipLabelText != null)
                _ipLabelText.gameObject.SetActive(hosting);
            if (_ipPill != null)
            {
                _ipPill.SetActive(hosting && table != null);
                if (hosting && table != null && _ipPillText != null)
                    _ipPillText.text = table.LocalAddress;
            }

            if (startHostButton != null)
                startHostButton.gameObject.SetActive(idleWifi || _bluetoothMode);

            if (ipInputField != null)
                ipInputField.gameObject.SetActive(idleWifi);
            if (connectManualButton != null)
                connectManualButton.gameObject.SetActive(idleWifi);

            if (_scanStatusText != null)
                _scanStatusText.gameObject.SetActive(false);

            if (scanNetworkButton != null)
            {
                var showScanButton = idleWifi || _bluetoothMode || (scanningUi && !_scanning);
                scanNetworkButton.gameObject.SetActive(showScanButton);
                scanNetworkButton.interactable = !_bluetoothMode || !_bluetoothSearching;
                if (_bluetoothMode)
                    SetButtonCaption(scanNetworkButton, GameText.Get(_bluetoothSearching
                        ? "ui.bluetooth.searching"
                        : "ui.bluetooth.search_devices"));
                else if (scanningUi)
                    SetButtonCaption(scanNetworkButton, GameText.Get("ui.local_network.scan_again"));
                else
                    SetButtonCaption(scanNetworkButton, GameText.Get("ui.local_network.scan_devices"));
            }

            if (serverListContainer != null)
                serverListContainer.gameObject.SetActive(scanningUi || _bluetoothMode);

            if (_bluetoothModeButton != null)
                _bluetoothModeButton.gameObject.SetActive(false);

            if (startMatchButton != null)
            {
                // Keep clickable while alone so Start can show the "need 2 players" toast.
                startMatchButton.gameObject.SetActive(hosting);
                startMatchButton.interactable = hosting;
            }

            if (backToMenuButton != null)
            {
                string backLabel;
                if (hosting)
                    backLabel = GameText.Get("ui.local_network.close_room");
                else if (scanningUi)
                    backLabel = GameText.Get("ui.local_network.cancel_search");
                else
                    backLabel = GameText.Get("ui.common.back");
                SetButtonCaption(backToMenuButton, backLabel);
            }

            ApplyLayout(hosting, guestLobby, scanningUi, idleWifi);
            RefreshRoster();
        }

        private void ApplyLayout(bool hosting, bool guestLobby, bool scanningUi, bool idleWifi)
        {
            if (_bluetoothModeButton != null)
                UiFactory.Place(_bluetoothModeButton.GetComponent<RectTransform>(), 0.12f, 0.91f, 0.88f, 0.98f);

            // Match Mode Hub footer width (PagePadX 20 on 375 artboard).
            var backPad = ModeHubFactory.PagePadX / 375f;
            PlaceBack(backPad, 0.04f, 1f - backPad, 0.105f);

            if (startMatchButton != null)
                UiFactory.Place(startMatchButton.GetComponent<RectTransform>(), 0.085f, 0.13f, 0.915f, 0.205f);

            if (_bluetoothMode)
            {
                const float column = 0.053f;
                if (_titleText != null)
                    UiFactory.Place(_titleText.rectTransform, column, 0.86f, 1f - column, 0.94f);
                if (_subtitleText != null)
                    UiFactory.Place(_subtitleText.rectTransform, column, 0.76f, 1f - column, 0.855f);
                if (startHostButton != null)
                    UiFactory.Place(startHostButton.GetComponent<RectTransform>(), column, 0.655f, 1f - column, 0.74f);
                if (scanNetworkButton != null)
                    UiFactory.Place(scanNetworkButton.GetComponent<RectTransform>(), column, 0.555f, 1f - column, 0.64f);
                PlaceDeviceScroll(column, 0.125f, 1f - column, 0.535f);
                return;
            }

            ReleaseDeviceScroll();

            if ((hosting || guestLobby) && !_bluetoothMode)
            {
                // Figma 87:53 — top stack, list grows down from "Игроки" (not vertically centered).
                if (_titleText != null)
                    UiFactory.Place(_titleText.rectTransform, 0.08f, 0.90f, 0.92f, 0.96f);
                if (_ipLabelText != null)
                    UiFactory.Place(_ipLabelText.rectTransform, 0.1f, 0.845f, 0.9f, 0.89f);
                if (_ipPill != null)
                    UiFactory.Place(_ipPill.GetComponent<RectTransform>(), 0.28f, 0.78f, 0.72f, 0.835f);
                if (_rosterTitle != null)
                    UiFactory.PlaceExact(_rosterTitle.rectTransform, 0.064f, 0.725f, 0.936f, 0.76f);
                if (_rosterContainer != null)
                {
                    // Top-anchored band under "Игроки", above Start (host) / Back (guest).
                    PlaceTopAlignedList(
                        _rosterContainer.GetComponent<RectTransform>(),
                        0.064f,
                        0.936f,
                        0.715f);
                }

                return;
            }

            if (scanningUi)
            {
                if (_titleText != null)
                    UiFactory.Place(_titleText.rectTransform, 0.08f, 0.76f, 0.92f, 0.94f);
                if (_subtitleText != null)
                    UiFactory.Place(_subtitleText.rectTransform, 0.12f, 0.69f, 0.88f, 0.76f);
                if (scanNetworkButton != null)
                    UiFactory.Place(scanNetworkButton.GetComponent<RectTransform>(), 0.043f, 0.59f, 0.957f, 0.67f);
                if (serverListContainer != null)
                    UiFactory.Place(serverListContainer.GetComponent<RectTransform>(), 0.043f, 0.14f, 0.957f, _scanning ? 0.67f : 0.57f);
                return;
            }

            if (_titleText != null)
                UiFactory.Place(_titleText.rectTransform, 0.08f, 0.84f, 0.92f, 0.94f);
            if (_subtitleText != null)
                UiFactory.Place(_subtitleText.rectTransform, 0.12f, 0.74f, 0.88f, 0.84f);
            if (startHostButton != null)
                UiFactory.Place(startHostButton.GetComponent<RectTransform>(), 0.043f, 0.64f, 0.957f, 0.72f);
            if (scanNetworkButton != null)
                UiFactory.Place(scanNetworkButton.GetComponent<RectTransform>(), 0.043f, 0.55f, 0.957f, 0.63f);
            if (ipInputField != null)
                UiFactory.Place(ipInputField.GetComponent<RectTransform>(), 0.043f, 0.36f, 0.957f, 0.43f);
            if (connectManualButton != null)
                UiFactory.Place(connectManualButton.GetComponent<RectTransform>(), 0.043f, 0.26f, 0.957f, 0.34f);
        }

        private void PlaceDeviceScroll(float xMin, float yMin, float xMax, float yMax)
        {
            if (serverListContainer == null)
                return;

            var scroll = EnsureDeviceScroll();
            var content = serverListContainer.GetComponent<RectTransform>();
            if (content.parent != scroll.viewport)
                content.SetParent(scroll.viewport, false);

            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, content.sizeDelta.y);

            var contentMask = serverListContainer.GetComponent<RectMask2D>();
            if (contentMask != null)
                Destroy(contentMask);

            var fitter = serverListContainer.GetComponent<ContentSizeFitter>();
            if (fitter != null)
                fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.gameObject.SetActive(serverListContainer.gameObject.activeSelf);
            UiFactory.Place(scroll.GetComponent<RectTransform>(), xMin, yMin, xMax, yMax);
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        }

        private void ReleaseDeviceScroll()
        {
            if (_deviceScroll != null)
                _deviceScroll.gameObject.SetActive(false);

            if (serverListContainer == null || serverListContainer.parent == transform)
                return;

            serverListContainer.SetParent(transform, false);
            var fitter = serverListContainer.GetComponent<ContentSizeFitter>();
            if (fitter != null)
                fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        private ScrollRect EnsureDeviceScroll()
        {
            if (_deviceScroll != null)
                return _deviceScroll;

            var scrollObject = new GameObject(
                "DeviceScroll",
                typeof(RectTransform),
                typeof(Image),
                typeof(ScrollRect));
            scrollObject.layer = gameObject.layer;
            scrollObject.transform.SetParent(transform, false);
            var hit = scrollObject.GetComponent<Image>();
            hit.sprite = UiFactory.SolidSprite;
            hit.color = new Color(1f, 1f, 1f, 0.01f);
            hit.raycastTarget = true;

            var viewportObject = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            viewportObject.layer = gameObject.layer;
            viewportObject.transform.SetParent(scrollObject.transform, false);
            UiFactory.Stretch(viewportObject.GetComponent<RectTransform>());
            var viewportImage = viewportObject.GetComponent<Image>();
            viewportImage.sprite = UiFactory.SolidSprite;
            viewportImage.color = new Color(1f, 1f, 1f, 0.01f);
            viewportImage.raycastTarget = true;

            var scroll = scrollObject.GetComponent<ScrollRect>();
            scroll.viewport = viewportObject.GetComponent<RectTransform>();
            scroll.content = serverListContainer.GetComponent<RectTransform>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;
            scroll.inertia = true;
            _deviceScroll = scroll;
            return scroll;
        }

        private void PlaceBack(float x0, float y0, float x1, float y1)
        {
            var target = _backWrap != null
                ? (RectTransform)_backWrap
                : backToMenuButton != null ? backToMenuButton.GetComponent<RectTransform>() : null;
            if (target != null)
                UiFactory.Place(target, x0, y0, x1, y1);

            if (backToMenuButton != null)
                ModeCardChrome.ApplyBackOutline(backToMenuButton, ModeHubFactory.PageBgOffline);
        }

        private void ApplyPageBackground()
        {
            UiFactory.ApplyOpaqueMenuBackground((RectTransform)transform);
            var backdrop = transform.Find("MenuBackdrop");
            if (backdrop == null)
                return;

            var image = backdrop.GetComponent<Image>();
            if (image != null)
                image.color = ModeHubFactory.PageBgOffline;
        }

        private TMP_InputField CreateIpField()
        {
            var field = LobbyChrome.CreateField(
                transform,
                "IpInput",
                GameText.Get("ui.local_network.ip_placeholder"),
                56f,
                LobbyChrome.White);
            LobbyChrome.AddHardDepth(field.transform, LobbyChrome.SoftDepth, 16f, 335, 56);
            field.contentType = TMP_InputField.ContentType.Standard;
            return field;
        }

        private GameObject CreateIpPill()
        {
            var go = new GameObject("IpPill", typeof(RectTransform), typeof(Image));
            go.layer = gameObject.layer;
            go.transform.SetParent(transform, false);
            var image = go.GetComponent<Image>();
            image.sprite = UiFactory.SolidSprite;
            image.type = Image.Type.Sliced;
            image.color = IpPill;
            UiFactory.EnsureRoundedImage(go).Configure(999f, 200, 40, false);
            _ipPillText = UiFactory.CreateFigmaLabel(go.transform, "Value", "0.0.0.0", 18f, FontWeight.Bold, TextDark, TextAlignmentOptions.Center, 0.45f);
            UiFactory.Stretch(_ipPillText.rectTransform);
            go.SetActive(false);
            return go;
        }

        private Transform CreateVerticalList(string name, bool topAlign = false)
        {
            var listObject = new GameObject(name, typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            listObject.layer = gameObject.layer;
            listObject.transform.SetParent(transform, false);
            ConfigureVerticalList(listObject, topAlign);
            return listObject.transform;
        }

        private static void ConfigureVerticalList(GameObject listObject, bool topAlign)
        {
            if (listObject == null)
                return;

            var layout = listObject.GetComponent<VerticalLayoutGroup>();
            if (layout == null)
                layout = listObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = UiFactory.FigmaPx(12f);
            layout.childAlignment = topAlign ? TextAnchor.UpperLeft : TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.padding = new RectOffset(0, 0, 0, 0);

            var fitter = listObject.GetComponent<ContentSizeFitter>();
            if (fitter == null)
                fitter = listObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            if (!topAlign)
                return;

            var rect = listObject.GetComponent<RectTransform>();
            rect.pivot = new Vector2(0.5f, 1f);
        }

        private static void PlaceTopAlignedList(RectTransform rect, float xMin, float xMax, float topY)
        {
            if (rect == null)
                return;

            // Stretch width, pin top under "Игроки"; height comes from ContentSizeFitter (grows down).
            rect.anchorMin = new Vector2(xMin, topY);
            rect.anchorMax = new Vector2(xMax, topY);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
            rect.localScale = Vector3.one;
        }

        private GameObject CreateServerRowPrefab()
        {
            // Figma 87:20 — cream card, r22, p20, name 20 + IP 15@60%, Join 96×40 r14.
            // 96 tall: TMP line metrics for FigmaPx(20) need more than Figma's 25px leading box.
            const float rowH = 96f;
            var row = new GameObject("ServerRowPrefab", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            row.layer = gameObject.layer;
            row.transform.SetParent(transform, false);
            var image = row.GetComponent<Image>();
            image.sprite = UiFactory.SolidSprite;
            image.type = Image.Type.Sliced;
            image.color = CardFace;
            UiFactory.EnsureRoundedImage(row).Configure(
                UiFactory.FigmaPx(22f),
                Mathf.RoundToInt(UiFactory.FigmaPx(343f)),
                Mathf.RoundToInt(UiFactory.FigmaPx(rowH)),
                false);
            var outline = row.AddComponent<Outline>();
            outline.effectColor = CardBorder;
            outline.effectDistance = new Vector2(1f, -1f);
            var shadow = row.AddComponent<Shadow>();
            shadow.effectColor = CardDepth;
            shadow.effectDistance = new Vector2(0f, -UiFactory.FigmaPx(4f));
            shadow.useGraphicAlpha = true;
            var cardButton = row.AddComponent<Button>();
            cardButton.targetGraphic = image;
            cardButton.transition = Selectable.Transition.None;
            var element = row.GetComponent<LayoutElement>();
            var rowPx = UiFactory.FigmaPx(rowH);
            element.minHeight = rowPx;
            element.preferredHeight = rowPx;
            element.flexibleWidth = 1f;

            var layout = row.AddComponent<HorizontalLayoutGroup>();
            var padX = Mathf.RoundToInt(UiFactory.FigmaPx(20f));
            var padY = Mathf.RoundToInt(UiFactory.FigmaPx(18f));
            layout.padding = new RectOffset(padX, padX, padY, padY);
            layout.spacing = UiFactory.FigmaPx(12f);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            var content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            content.layer = gameObject.layer;
            content.transform.SetParent(row.transform, false);
            var contentLe = content.GetComponent<LayoutElement>();
            contentLe.flexibleWidth = 1f;
            contentLe.minWidth = 0f;
            contentLe.preferredWidth = 0f;
            content.AddComponent<RectMask2D>();
            var v = content.GetComponent<VerticalLayoutGroup>();
            v.childAlignment = TextAnchor.MiddleLeft;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            v.spacing = 0f;

            var name = UiFactory.CreateFigmaLabel(
                content.transform, "Name", string.Empty, 20f, FontWeight.SemiBold, TextDark, TextAlignmentOptions.Left, 0.0586f);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;
            FitRowLabel(name, 24f);

            var ip = UiFactory.CreateFigmaLabel(
                content.transform, "Ip", string.Empty, 15f, FontWeight.Regular, TextDark, TextAlignmentOptions.Left, 0.0732f);
            ip.textWrappingMode = TextWrappingModes.NoWrap;
            ip.overflowMode = TextOverflowModes.Ellipsis;
            FitRowLabel(ip, 20f);
            var ipColor = ip.color;
            ipColor.a = 0.6f;
            ip.color = ipColor;

            var joinW = UiFactory.FigmaPx(96f);
            var joinH = UiFactory.FigmaPx(40f);
            var join = new GameObject("Join", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement), typeof(HorizontalLayoutGroup));
            join.layer = gameObject.layer;
            join.transform.SetParent(row.transform, false);
            var joinImg = join.GetComponent<Image>();
            joinImg.sprite = UiFactory.SolidSprite;
            joinImg.type = Image.Type.Sliced;
            joinImg.color = JoinFace;
            UiFactory.EnsureRoundedImage(join).Configure(
                UiFactory.FigmaPx(14f),
                Mathf.RoundToInt(joinW),
                Mathf.RoundToInt(joinH),
                false);
            var joinShadow = join.AddComponent<Shadow>();
            joinShadow.effectColor = JoinDepth;
            joinShadow.effectDistance = new Vector2(0f, -UiFactory.FigmaPx(4f));
            joinShadow.useGraphicAlpha = true;
            var joinLayout = join.GetComponent<HorizontalLayoutGroup>();
            joinLayout.padding = new RectOffset(4, 4, 2, 2);
            joinLayout.childAlignment = TextAnchor.MiddleCenter;
            joinLayout.childControlWidth = true;
            joinLayout.childControlHeight = true;
            joinLayout.childForceExpandWidth = false;
            joinLayout.childForceExpandHeight = false;
            var joinLe = join.GetComponent<LayoutElement>();
            joinLe.preferredWidth = joinW;
            joinLe.minWidth = joinW;
            joinLe.preferredHeight = joinH;
            joinLe.minHeight = joinH;
            joinLe.flexibleWidth = 0f;
            var joinLabel = UiFactory.CreateFigmaLabel(
                join.transform, "Label", GameText.Get("ui.local_network.join_row"), 16f, FontWeight.SemiBold, Color.white, TextAlignmentOptions.Center, 0.1406f);
            joinLabel.textWrappingMode = TextWrappingModes.NoWrap;
            joinLabel.overflowMode = TextOverflowModes.Ellipsis;
            joinImg.raycastTarget = true;
            var joinBtn = join.GetComponent<Button>();
            joinBtn.targetGraphic = joinImg;
            joinBtn.transition = Selectable.Transition.ColorTint;
            var colors = joinBtn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.92f, 0.92f, 0.92f, 1f);
            colors.pressedColor = new Color(0.72f, 0.72f, 0.78f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(1f, 1f, 1f, 0.45f);
            colors.fadeDuration = 0.08f;
            joinBtn.colors = colors;

            row.SetActive(false);
            return row;
        }

        private static void FitRowLabel(TextMeshProUGUI label, float minHeightFigma)
        {
            if (label == null)
                return;

            var element = label.gameObject.GetComponent<LayoutElement>();
            if (element == null)
                element = label.gameObject.AddComponent<LayoutElement>();
            element.flexibleWidth = 1f;
            element.minWidth = 0f;
            // preferredWidth 0 stops TMP from reserving the full unwrapped string and sliding under Join.
            // Leave preferredHeight unset: a short forced height plus Ellipsis drops the whole line.
            element.preferredWidth = 0f;
            element.minHeight = UiFactory.FigmaPx(minHeightFigma);
        }

        private GameObject CreatePlayerRowPrefab()
        {
            // Figma 87:73 / 87:86 — white card, soft shadow, 76 tall, p16, avatar 40, gap 12.
            const float rowH = 76f;
            var row = new GameObject("PlayerRowPrefab", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            row.layer = gameObject.layer;
            row.transform.SetParent(transform, false);
            var image = row.GetComponent<Image>();
            image.sprite = UiFactory.SolidSprite;
            image.type = Image.Type.Sliced;
            image.color = PlayerCardFace;
            UiFactory.EnsureRoundedImage(row).Configure(
                UiFactory.FigmaPx(16f),
                Mathf.RoundToInt(UiFactory.FigmaPx(327f)),
                Mathf.RoundToInt(UiFactory.FigmaPx(rowH)),
                false);
            var shadow = row.AddComponent<Shadow>();
            shadow.effectColor = PlayerCardShadow;
            shadow.effectDistance = new Vector2(0f, -UiFactory.FigmaPx(4f));
            shadow.useGraphicAlpha = true;
            var element = row.GetComponent<LayoutElement>();
            var rowPx = UiFactory.FigmaPx(rowH);
            element.minHeight = rowPx;
            element.preferredHeight = rowPx;
            element.flexibleWidth = 1f;

            var layout = row.AddComponent<HorizontalLayoutGroup>();
            var pad = Mathf.RoundToInt(UiFactory.FigmaPx(16f));
            layout.padding = new RectOffset(pad, pad, pad, pad);
            layout.spacing = UiFactory.FigmaPx(12f);
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            var avatarPx = UiFactory.FigmaPx(40f);
            var avatar = new GameObject("Avatar", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            avatar.layer = gameObject.layer;
            avatar.transform.SetParent(row.transform, false);
            var avatarImg = avatar.GetComponent<Image>();
            // PNG is already circular — UiRoundedImage.Configure would replace it with a solid disc.
            avatarImg.sprite = LoadAvatarSprite();
            avatarImg.color = Color.white;
            avatarImg.preserveAspect = true;
            avatarImg.type = Image.Type.Simple;
            avatarImg.raycastTarget = false;
            var avatarLe = avatar.GetComponent<LayoutElement>();
            avatarLe.preferredWidth = avatarPx;
            avatarLe.preferredHeight = avatarPx;
            avatarLe.minWidth = avatarPx;
            avatarLe.minHeight = avatarPx;

            var content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            content.layer = gameObject.layer;
            content.transform.SetParent(row.transform, false);
            content.GetComponent<LayoutElement>().flexibleWidth = 1f;
            var v = content.GetComponent<VerticalLayoutGroup>();
            v.childAlignment = TextAnchor.MiddleLeft;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            v.spacing = 0f;

            var nameRow = new GameObject("NameRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            nameRow.layer = gameObject.layer;
            nameRow.transform.SetParent(content.transform, false);
            var nameLayout = nameRow.GetComponent<HorizontalLayoutGroup>();
            nameLayout.spacing = UiFactory.FigmaPx(6f);
            nameLayout.childAlignment = TextAnchor.MiddleLeft;
            nameLayout.childControlWidth = true;
            nameLayout.childControlHeight = true;
            nameLayout.childForceExpandWidth = false;
            nameLayout.childForceExpandHeight = false;

            var name = UiFactory.CreateFigmaLabel(
                nameRow.transform, "Name", string.Empty, 17f, FontWeight.Bold, TextDark, TextAlignmentOptions.Left, 0.1162f);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;

            var badge = new GameObject("HostBadge", typeof(RectTransform), typeof(Image), typeof(LayoutElement), typeof(HorizontalLayoutGroup));
            badge.layer = gameObject.layer;
            badge.transform.SetParent(nameRow.transform, false);
            var badgeImg = badge.GetComponent<Image>();
            badgeImg.sprite = UiFactory.SolidSprite;
            badgeImg.type = Image.Type.Sliced;
            badgeImg.color = HostBadgeBg;
            UiFactory.EnsureRoundedImage(badge).Configure(999f, 48, 20, true);
            var badgePadX = Mathf.RoundToInt(UiFactory.FigmaPx(8f));
            var badgePadY = Mathf.RoundToInt(UiFactory.FigmaPx(2f));
            var badgeLayout = badge.GetComponent<HorizontalLayoutGroup>();
            badgeLayout.padding = new RectOffset(badgePadX, badgePadX, badgePadY, badgePadY);
            badgeLayout.childAlignment = TextAnchor.MiddleCenter;
            badgeLayout.childControlWidth = true;
            badgeLayout.childControlHeight = true;
            badgeLayout.childForceExpandWidth = false;
            badgeLayout.childForceExpandHeight = false;
            var badgeLe = badge.GetComponent<LayoutElement>();
            badgeLe.preferredHeight = UiFactory.FigmaPx(20f);
            badgeLe.minHeight = UiFactory.FigmaPx(20f);
            var badgeLabel = UiFactory.CreateFigmaLabel(
                badge.transform, "Label", GameText.Get("ui.local_network.host_badge"), 11f, FontWeight.Bold, TitleBlue, TextAlignmentOptions.Center);
            badgeLabel.textWrappingMode = TextWrappingModes.NoWrap;

            var ip = UiFactory.CreateFigmaLabel(
                content.transform, "Ip", string.Empty, 12f, FontWeight.Medium, TextMuted, TextAlignmentOptions.Left, 0.0703f);
            ip.textWrappingMode = TextWrappingModes.NoWrap;

            var kick = new GameObject("Kick", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement), typeof(HorizontalLayoutGroup));
            kick.layer = gameObject.layer;
            kick.transform.SetParent(row.transform, false);
            var kickImg = kick.GetComponent<Image>();
            kickImg.sprite = UiFactory.SolidSprite;
            kickImg.type = Image.Type.Sliced;
            kickImg.color = KickFace;
            UiFactory.EnsureRoundedImage(kick).Configure(
                UiFactory.FigmaPx(8f),
                Mathf.RoundToInt(UiFactory.FigmaPx(92f)),
                Mathf.RoundToInt(UiFactory.FigmaPx(30f)),
                false);
            var kickOutline = kick.AddComponent<Outline>();
            kickOutline.effectColor = KickBorder;
            kickOutline.effectDistance = new Vector2(1f, -1f);
            var kickPadX = Mathf.RoundToInt(UiFactory.FigmaPx(12f));
            var kickPadY = Mathf.RoundToInt(UiFactory.FigmaPx(6f));
            var kickLayout = kick.GetComponent<HorizontalLayoutGroup>();
            kickLayout.padding = new RectOffset(kickPadX, kickPadX, kickPadY, kickPadY);
            kickLayout.childAlignment = TextAnchor.MiddleCenter;
            kickLayout.childControlWidth = true;
            kickLayout.childControlHeight = true;
            kickLayout.childForceExpandWidth = false;
            kickLayout.childForceExpandHeight = false;
            var kickLe = kick.GetComponent<LayoutElement>();
            kickLe.preferredWidth = UiFactory.FigmaPx(92f);
            kickLe.preferredHeight = UiFactory.FigmaPx(30f);
            kickLe.minWidth = UiFactory.FigmaPx(88f);
            kickLe.minHeight = UiFactory.FigmaPx(30f);
            var kickLabel = UiFactory.CreateFigmaLabel(
                kick.transform, "Label", GameText.Get("ui.local_network.kick"), 12f, FontWeight.Bold, KickText, TextAlignmentOptions.Center, 0.1289f);
            kickLabel.textWrappingMode = TextWrappingModes.NoWrap;
            kick.GetComponent<Button>().targetGraphic = kickImg;
            kick.GetComponent<Button>().transition = Selectable.Transition.None;

            row.SetActive(false);
            return row;
        }

        private static Sprite LoadAvatarSprite()
        {
            var sprites = Resources.LoadAll<Sprite>("UI/Feedback/avatar_placeholder");
            if (sprites != null && sprites.Length > 0 && sprites[0] != null)
                return sprites[0];

            return Resources.Load<Sprite>("UI/Feedback/avatar_placeholder") ?? UiFactory.SolidSprite;
        }

        private static bool BackOutlineNeedsRebuild(Button back)
        {
            if (back == null)
                return false;

            var minRadius = UiFactory.FigmaPx(ModeHubFactory.BackRadius) * 0.75f;
            var rounded = back.GetComponentsInChildren<UiRoundedImage>(true);
            if (rounded == null || rounded.Length == 0)
                return true;

            for (var index = 0; index < rounded.Length; index++)
            {
                if (rounded[index] != null && rounded[index].CornerRadius + 0.01f < minRadius)
                    return true;
            }

            return false;
        }

        private static Color Hex(int rgb)
        {
            return new Color(
                ((rgb >> 16) & 0xFF) / 255f,
                ((rgb >> 8) & 0xFF) / 255f,
                (rgb & 0xFF) / 255f,
                1f);
        }
    }
}
