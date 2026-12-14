using System;
using System.Collections;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;
using Yahtzee.Localization;
using Yahtzee.Network;

namespace Yahtzee.Core
{
    /// <summary>
    /// Offline play log. Events stay on disk until the device can POST /api/telemetry/events.
    /// </summary>
    public sealed class PlayTelemetry : MonoBehaviour
    {
        private const int MaxQueued = 400;
        private const int BatchSize = 40;
        private const string QueueFile = "play-telemetry.json";
        private const string OpenFile = "play-telemetry-open.json";

        private static PlayTelemetry _instance;
        private string _queuePath;
        private string _openPath;
        private bool _uploading;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (_instance != null)
                return;

            var host = new GameObject("PlayTelemetry");
            DontDestroyOnLoad(host);
            _instance = host.AddComponent<PlayTelemetry>();
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            _queuePath = Path.Combine(Application.persistentDataPath, QueueFile);
            _openPath = Path.Combine(Application.persistentDataPath, OpenFile);
            CloseInterruptedSession();
            Flush();
        }

        public static void Begin(string mode, int playerCount)
        {
            if (_instance == null || string.IsNullOrEmpty(mode))
                return;

            _instance.BeginSession(mode, playerCount);
        }

        public static void NoteProgress(int categoriesFilled, int? tutorialStep)
        {
            if (_instance == null)
                return;

            _instance.WriteProgress(categoriesFilled, tutorialStep);
        }

        public static void End(string outcome, int categoriesFilled, int? tutorialStep)
        {
            if (_instance == null)
                return;

            _instance.EndSession(outcome, categoriesFilled, tutorialStep);
        }

        public static void CancelSearch(string mode, int durationSeconds)
        {
            if (_instance == null || string.IsNullOrEmpty(mode))
                return;

            _instance.Enqueue(BuildEvent(
                "search_cancelled",
                mode,
                null,
                Mathf.Max(0, durationSeconds),
                null,
                null,
                null));
            Flush();
        }

        public static void Flush()
        {
            if (_instance == null)
                return;

            _instance.StartFlush();
        }

        private void OnApplicationPause(bool paused)
        {
            if (!paused)
                Flush();
        }

        private void OnApplicationQuit()
        {
            var open = ReadOpen();
            if (open == null)
                return;

            EndSession("interrupted", open.Value<int?>("categoriesFilled") ?? 0, open.Value<int?>("tutorialStep"));
        }

        private void BeginSession(string mode, int playerCount)
        {
            var existing = ReadOpen();
            if (existing != null)
                EndSession("quit", existing.Value<int?>("categoriesFilled") ?? 0, existing.Value<int?>("tutorialStep"));

            var sessionId = Guid.NewGuid().ToString("N");
            var startedAt = DateTime.UtcNow.ToString("o");
            var open = new JObject
            {
                ["sessionId"] = sessionId,
                ["mode"] = mode,
                ["playerCount"] = Mathf.Clamp(playerCount, 1, 4),
                ["startedAt"] = startedAt,
                ["categoriesFilled"] = 0,
                ["tutorialStep"] = null
            };
            WriteFile(_openPath, open.ToString(Formatting.None));
            Enqueue(BuildEvent("match_started", mode, null, 0, 0, null, playerCount, startedAt));
        }

        private void WriteProgress(int categoriesFilled, int? tutorialStep)
        {
            var open = ReadOpen();
            if (open == null)
                return;

            open["categoriesFilled"] = Mathf.Clamp(categoriesFilled, 0, 13);
            if (tutorialStep.HasValue)
                open["tutorialStep"] = tutorialStep.Value;
            WriteFile(_openPath, open.ToString(Formatting.None));
        }

        private void EndSession(string outcome, int categoriesFilled, int? tutorialStep)
        {
            var open = ReadOpen();
            if (open == null)
                return;

            var mode = open.Value<string>("mode") ?? "bot_beginner";
            var startedAt = open.Value<string>("startedAt");
            var duration = 0;
            if (DateTime.TryParse(startedAt, null, System.Globalization.DateTimeStyles.RoundtripKind, out var started))
                duration = Mathf.Max(0, (int)(DateTime.UtcNow - started.ToUniversalTime()).TotalSeconds);

            Enqueue(BuildEvent(
                "match_ended",
                mode,
                outcome,
                duration,
                Mathf.Clamp(categoriesFilled, 0, 13),
                tutorialStep,
                open.Value<int?>("playerCount")));
            DeleteFile(_openPath);
            Flush();
        }

        private void CloseInterruptedSession()
        {
            var open = ReadOpen();
            if (open == null)
                return;

            EndSession("interrupted", open.Value<int?>("categoriesFilled") ?? 0, open.Value<int?>("tutorialStep"));
        }

        private void StartFlush()
        {
            if (_uploading)
                return;

            if (Application.internetReachability == NetworkReachability.NotReachable)
                return;

            var token = PlayerPrefs.GetString(YahtzeeConfig.Current.TokenPrefKey, string.Empty);
            if (string.IsNullOrEmpty(token))
                return;

            StartCoroutine(Upload(token));
        }

        private IEnumerator Upload(string token)
        {
            _uploading = true;
            var queue = ReadQueue();
            if (queue.Count == 0)
            {
                _uploading = false;
                yield break;
            }

            var take = Mathf.Min(BatchSize, queue.Count);
            var batch = new JArray();
            for (var i = 0; i < take; i++)
                batch.Add(queue[i]);

            var payload = new JObject { ["events"] = batch }.ToString(Formatting.None);
            var url = YahtzeeConfig.Current.ApiBaseUrl.TrimEnd('/') + "/api/telemetry/events";
            using (var request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
            {
                var body = Encoding.UTF8.GetBytes(payload);
                request.uploadHandler = new UploadHandlerRaw(body);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("Accept", "application/json");
                request.SetRequestHeader("Authorization", "Bearer " + token);
                request.SetRequestHeader("X-Client-Version", ClientGate.ClientVersion);
                request.timeout = 12;
                yield return request.SendWebRequest();

                if (request.result == UnityWebRequest.Result.Success && request.responseCode >= 200 && request.responseCode < 300)
                {
                    var remaining = new JArray();
                    for (var i = take; i < queue.Count; i++)
                        remaining.Add(queue[i]);
                    WriteQueue(remaining);
                }
            }

            _uploading = false;
            if (ReadQueue().Count > 0 && Application.internetReachability != NetworkReachability.NotReachable)
                StartFlush();
        }

        private void Enqueue(JObject item)
        {
            var queue = ReadQueue();
            queue.Add(item);
            while (queue.Count > MaxQueued)
                queue.RemoveAt(0);
            WriteQueue(queue);
        }

        private JArray ReadQueue()
        {
            var text = ReadFile(_queuePath);
            if (string.IsNullOrWhiteSpace(text))
                return new JArray();

            try
            {
                var parsed = JArray.Parse(text);
                return parsed ?? new JArray();
            }
            catch (JsonException)
            {
                return new JArray();
            }
        }

        private void WriteQueue(JArray queue)
        {
            WriteFile(_queuePath, queue.ToString(Formatting.None));
        }

        private JObject ReadOpen()
        {
            var text = ReadFile(_openPath);
            if (string.IsNullOrWhiteSpace(text))
                return null;

            try
            {
                return JObject.Parse(text);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private static JObject BuildEvent(
            string kind,
            string mode,
            string outcome,
            int durationSeconds,
            int? categoriesFilled,
            int? tutorialStep,
            int? playerCount,
            string occurredAt = null)
        {
            return new JObject
            {
                ["eventId"] = Guid.NewGuid().ToString("N"),
                ["kind"] = kind,
                ["mode"] = mode,
                ["outcome"] = outcome,
                ["durationSeconds"] = durationSeconds,
                ["categoriesFilled"] = categoriesFilled,
                ["tutorialStep"] = tutorialStep,
                ["playerCount"] = playerCount,
                ["occurredAt"] = occurredAt ?? DateTime.UtcNow.ToString("o"),
                ["platform"] = Application.platform.ToString(),
                ["store"] = StoreChannel.Current,
                ["clientVersion"] = ClientGate.ClientVersion,
                ["locale"] = GameLocale.Current
            };
        }

        private static string ReadFile(string path)
        {
            try
            {
                return File.Exists(path) ? File.ReadAllText(path) : string.Empty;
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        private static void WriteFile(string path, string text)
        {
            try
            {
                var temp = path + ".tmp";
                File.WriteAllText(temp, text);
                if (File.Exists(path))
                    File.Delete(path);
                File.Move(temp, path);
            }
            catch (Exception)
            {
            }
        }

        private static void DeleteFile(string path)
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch (Exception)
            {
            }
        }
    }
}
