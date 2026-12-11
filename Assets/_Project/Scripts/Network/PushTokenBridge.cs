using System;
using UnityEngine;

namespace Yahtzee.Network
{
    /// <summary>
    /// Registers FCM/APNs device tokens with the API after login.
    /// Respects <see cref="PushSettings.TurnNotificationsEnabled"/>.
    /// </summary>
    public sealed class PushTokenBridge : MonoBehaviour
    {
        public static PushTokenBridge Instance { get; private set; }

        private const string PrefToken = "yahtzee.push.token";
        private const string PrefPlatform = "yahtzee.push.platform";

        private string _pendingToken;
        private string _pendingPlatform;
        private bool _syncing;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            _pendingToken = PlayerPrefs.GetString(PrefToken, string.Empty);
            _pendingPlatform = PlayerPrefs.GetString(PrefPlatform, string.Empty);
            if (string.IsNullOrEmpty(_pendingPlatform))
                _pendingPlatform = DetectPlatform();

            PushSettings.OnTurnNotificationsChanged -= HandlePreferenceChanged;
            PushSettings.OnTurnNotificationsChanged += HandlePreferenceChanged;
        }

        private void OnDestroy()
        {
            PushSettings.OnTurnNotificationsChanged -= HandlePreferenceChanged;
            if (Instance == this)
                Instance = null;
        }

        private void OnEnable()
        {
            _ = TrySync();
        }

        private void Update()
        {
            if (!_syncing
                && PushSettings.TurnNotificationsEnabled
                && NetworkManager.Instance != null
                && NetworkManager.Instance.IsAuthenticated
                && !string.IsNullOrEmpty(_pendingToken))
            {
                _ = TrySync();
            }
        }

        /// <summary>Entry point for Firebase / native push SDKs.</summary>
        public static void SetToken(string token, string platform = null)
        {
            EnsureExists();
            Instance.ApplyToken(token, platform);
        }

        public void ApplyToken(string token, string platform = null)
        {
            if (string.IsNullOrWhiteSpace(token))
                return;

            _pendingToken = token.Trim();
            _pendingPlatform = string.IsNullOrWhiteSpace(platform) ? DetectPlatform() : platform.Trim().ToLowerInvariant();
            PlayerPrefs.SetString(PrefToken, _pendingToken);
            PlayerPrefs.SetString(PrefPlatform, _pendingPlatform);
            PlayerPrefs.Save();
            _ = TrySync();
        }

        private void HandlePreferenceChanged(bool enabled)
        {
            if (enabled)
                _ = TrySync();
            else
                _ = UnregisterAsync();
        }

        private async System.Threading.Tasks.Task TrySync()
        {
            if (_syncing || string.IsNullOrEmpty(_pendingToken))
                return;
            if (!PushSettings.TurnNotificationsEnabled)
                return;
            if (NetworkManager.Instance == null || !NetworkManager.Instance.IsAuthenticated)
                return;

            _syncing = true;
            try
            {
                await NetworkManager.Instance.RegisterPushToken(_pendingToken, _pendingPlatform);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Yahtzee push register: " + exception.Message);
            }
            finally
            {
                _syncing = false;
            }
        }

        private async System.Threading.Tasks.Task UnregisterAsync()
        {
            if (_syncing || string.IsNullOrEmpty(_pendingToken))
                return;
            if (NetworkManager.Instance == null || !NetworkManager.Instance.IsAuthenticated)
                return;

            _syncing = true;
            try
            {
                await NetworkManager.Instance.UnregisterPushToken(_pendingToken);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Yahtzee push unregister: " + exception.Message);
            }
            finally
            {
                _syncing = false;
            }
        }

        private static string DetectPlatform()
        {
            switch (Application.platform)
            {
                case RuntimePlatform.Android:
                    return "android";
                case RuntimePlatform.IPhonePlayer:
                    return "ios";
                case RuntimePlatform.WebGLPlayer:
                    return "webgl";
                default:
                    return "pc";
            }
        }

        public static void EnsureExists()
        {
            if (Instance != null)
                return;

            var host = new GameObject("PushTokenBridge");
            host.AddComponent<PushTokenBridge>();
        }
    }
}
