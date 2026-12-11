using System;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
#if UNITY_ANDROID || UNITY_IOS
using Unity.Notifications;
#endif

namespace Yahtzee.Network
{
    /// <summary>
    /// Boots push plumbing: notification permission/channel + optional Firebase Messaging (reflection).
    /// Import Firebase App + Messaging and place google-services.json / GoogleService-Info.plist to get FCM tokens.
    /// </summary>
    public sealed class PushNotificationBootstrap : MonoBehaviour
    {
        public static PushNotificationBootstrap Instance { get; private set; }

        private static bool _started;
        private bool _firebaseHooked;
        private Delegate _tokenHandler;
        private Delegate _messageHandler;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoStart()
        {
            EnsureExists();
        }

        public static void EnsureExists()
        {
            if (Instance != null)
                return;

            var host = new GameObject("PushNotificationBootstrap");
            DontDestroyOnLoad(host);
            host.AddComponent<PushNotificationBootstrap>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            PushTokenBridge.EnsureExists();
            if (_started)
                return;

            _started = true;
            _ = BootAsync();
        }

        private void OnDestroy()
        {
            UnhookFirebase();
            if (Instance == this)
                Instance = null;
        }

        private async Task BootAsync()
        {
            try
            {
                await RequestPermissionAsync();
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Yahtzee push permission: " + exception.Message);
            }

            try
            {
                TryHookFirebaseMessaging();
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Yahtzee firebase hook: " + exception.Message);
            }
        }

        private static async Task RequestPermissionAsync()
        {
#if UNITY_ANDROID || UNITY_IOS
            var args = NotificationCenterArgs.Default;
            args.AndroidChannelId = "yahtzee_async";
            args.AndroidChannelName = "Yahtzee turns";
            args.AndroidChannelDescription = "Your turn in by-turns matches";
            NotificationCenter.Initialize(args);

            var request = NotificationCenter.RequestPermission();
            while (request.Status == NotificationsPermissionStatus.RequestPending)
                await Task.Yield();
#else
            await Task.CompletedTask;
#endif
        }

        private void TryHookFirebaseMessaging()
        {
            if (_firebaseHooked)
                return;

            var appType = Type.GetType("Firebase.FirebaseApp, Firebase.App");
            var messagingType = Type.GetType("Firebase.Messaging.FirebaseMessaging, Firebase.Messaging");
            var dependencyStatusType = Type.GetType("Firebase.DependencyStatus, Firebase.App");
            if (appType == null || messagingType == null || dependencyStatusType == null)
            {
                Debug.Log(
                    "Yahtzee push: Firebase Messaging SDK not imported yet. " +
                    "Add Firebase App + Messaging, then google-services.json (Android) / GoogleService-Info.plist (iOS).");
                return;
            }

            var checkMethod = appType.GetMethod(
                "CheckAndFixDependenciesAsync",
                BindingFlags.Public | BindingFlags.Static,
                binder: null,
                types: Type.EmptyTypes,
                modifiers: null);
            if (checkMethod == null)
                return;

            var taskObj = checkMethod.Invoke(null, null);
            _ = ContinueFirebaseAfterDeps(taskObj, messagingType, dependencyStatusType);
        }

        private async Task ContinueFirebaseAfterDeps(object taskObj, Type messagingType, Type dependencyStatusType)
        {
            if (taskObj is not Task task)
                return;

            await task.ConfigureAwait(true);
            if (this == null)
                return;

            var resultProperty = task.GetType().GetProperty("Result");
            var status = resultProperty != null ? resultProperty.GetValue(task) : null;
            var available = Enum.Parse(dependencyStatusType, "Available");
            if (status == null || !Equals(status, available))
            {
                Debug.LogWarning("Yahtzee push: Firebase dependencies not available: " + status);
                return;
            }

            var tokenReceivedEvent = messagingType.GetEvent("TokenReceived", BindingFlags.Public | BindingFlags.Static);
            if (tokenReceivedEvent != null)
            {
                _tokenHandler = CreateForwardingHandler(tokenReceivedEvent.EventHandlerType, OnFirebaseTokenArgs);
                tokenReceivedEvent.AddEventHandler(null, _tokenHandler);
            }

            var messageReceivedEvent = messagingType.GetEvent("MessageReceived", BindingFlags.Public | BindingFlags.Static);
            if (messageReceivedEvent != null)
            {
                _messageHandler = CreateForwardingHandler(messageReceivedEvent.EventHandlerType, OnFirebaseMessageArgs);
                messageReceivedEvent.AddEventHandler(null, _messageHandler);
            }

            var getToken = messagingType.GetMethod(
                "GetTokenAsync",
                BindingFlags.Public | BindingFlags.Static,
                binder: null,
                types: Type.EmptyTypes,
                modifiers: null);
            if (getToken != null)
            {
                var tokenTaskObj = getToken.Invoke(null, null);
                if (tokenTaskObj is Task tokenTask)
                {
                    await tokenTask.ConfigureAwait(true);
                    if (this == null)
                        return;

                    var tokenResult = tokenTask.GetType().GetProperty("Result")?.GetValue(tokenTask) as string;
                    if (!string.IsNullOrWhiteSpace(tokenResult))
                        PushTokenBridge.SetToken(tokenResult);
                }
            }

            _firebaseHooked = true;
            Debug.Log("Yahtzee push: Firebase Messaging hooked.");
        }

        private void UnhookFirebase()
        {
            var messagingType = Type.GetType("Firebase.Messaging.FirebaseMessaging, Firebase.Messaging");
            if (messagingType == null)
                return;

            if (_tokenHandler != null)
            {
                messagingType.GetEvent("TokenReceived", BindingFlags.Public | BindingFlags.Static)
                    ?.RemoveEventHandler(null, _tokenHandler);
                _tokenHandler = null;
            }

            if (_messageHandler != null)
            {
                messagingType.GetEvent("MessageReceived", BindingFlags.Public | BindingFlags.Static)
                    ?.RemoveEventHandler(null, _messageHandler);
                _messageHandler = null;
            }
        }

        private static Delegate CreateForwardingHandler(Type handlerType, Action<object> forward)
        {
            var invoke = handlerType.GetMethod("Invoke");
            var parameters = invoke.GetParameters();
            if (parameters.Length != 2)
                throw new InvalidOperationException("Unexpected Firebase event signature.");

            var senderParam = System.Linq.Expressions.Expression.Parameter(parameters[0].ParameterType, "sender");
            var argsParam = System.Linq.Expressions.Expression.Parameter(parameters[1].ParameterType, "args");
            var forwardConst = System.Linq.Expressions.Expression.Constant(forward);
            var call = System.Linq.Expressions.Expression.Invoke(
                forwardConst,
                System.Linq.Expressions.Expression.Convert(argsParam, typeof(object)));
            var lambda = System.Linq.Expressions.Expression.Lambda(handlerType, call, senderParam, argsParam);
            return lambda.Compile();
        }

        private void OnFirebaseTokenArgs(object args)
        {
            var token = args?.GetType().GetProperty("Token")?.GetValue(args) as string;
            if (!string.IsNullOrWhiteSpace(token))
                PushTokenBridge.SetToken(token);
        }

        private void OnFirebaseMessageArgs(object args)
        {
            try
            {
                var message = args?.GetType().GetProperty("Message")?.GetValue(args);
                var notification = message?.GetType().GetProperty("Notification")?.GetValue(message);
                var title = notification?.GetType().GetProperty("Title")?.GetValue(notification) as string ?? "Yahtzee";
                var body = notification?.GetType().GetProperty("Body")?.GetValue(notification) as string ?? "Ваш ход";
                ShowLocalBanner(title, body);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Yahtzee push message: " + exception.Message);
            }
        }

        private static void ShowLocalBanner(string title, string body)
        {
#if UNITY_ANDROID || UNITY_IOS
            var notification = new Notification
            {
                Title = title,
                Text = body,
                ShowInForeground = true,
            };
            NotificationCenter.ScheduleNotification(
                notification,
                new NotificationIntervalSchedule(TimeSpan.FromSeconds(0.25)));
#endif
        }
    }
}
