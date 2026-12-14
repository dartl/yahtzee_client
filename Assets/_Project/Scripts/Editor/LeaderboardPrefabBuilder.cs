#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Yahtzee.UI;

namespace Yahtzee.Editor
{
    /// <summary>
    /// Bakes Leaders list row + self card into Assets/Prefabs/UI/Controls.
    /// Tabs reuse Lobby Primary/Neutral; Back reuses Mode Hub outline.
    /// </summary>
    public static class LeaderboardPrefabBuilder
    {
        private const string Controls = "Assets/Prefabs/UI/Controls";

        [MenuItem("Yahtzee/Prefabs/Leaderboard/Build All")]
        public static void BuildAll()
        {
            var previous = LobbyChrome.PreferPrefabs;
            LobbyChrome.PreferPrefabs = false;
            try
            {
                EnsureFolder();
                BuildEntryRow();
                BuildSelfCard();
                UiPrefabCatalogWire.WireIfNeeded();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("[LeaderboardPrefabBuilder] Leaderboard prefabs rebuilt.");
            }
            finally
            {
                LobbyChrome.PreferPrefabs = previous;
            }
        }

        [MenuItem("Yahtzee/Prefabs/Leaderboard/Build Entry Row")]
        public static void BuildEntryRow()
        {
            WithProcedural(() =>
            {
                EnsureFolder();
                var path = Controls + "/LeaderboardEntryRow.prefab";
                var host = NewHost();
                var row = LeaderboardChrome.CreateEntryRowProcedural(host.transform);
                StampPreview(row, 335f, LeaderboardChrome.RowHeight);
                Save(row, path, host);
            });
        }

        [MenuItem("Yahtzee/Prefabs/Leaderboard/Build Self Card")]
        public static void BuildSelfCard()
        {
            WithProcedural(() =>
            {
                EnsureFolder();
                var path = Controls + "/LeaderboardSelfCard.prefab";
                var host = NewHost();
                var card = LeaderboardChrome.CreateSelfCardProcedural(host.transform);
                StampPreview(card, 335f, LeaderboardChrome.SelfMinHeight);
                Save(card, path, host);
            });
        }

        private static void WithProcedural(System.Action action)
        {
            var previous = LobbyChrome.PreferPrefabs;
            LobbyChrome.PreferPrefabs = false;
            try
            {
                action();
            }
            finally
            {
                LobbyChrome.PreferPrefabs = previous;
            }
        }

        private static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
                AssetDatabase.CreateFolder("Assets", "Prefabs");
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs/UI"))
                AssetDatabase.CreateFolder("Assets/Prefabs", "UI");
            if (!AssetDatabase.IsValidFolder(Controls))
                AssetDatabase.CreateFolder("Assets/Prefabs/UI", "Controls");
        }

        private static GameObject NewHost()
        {
            return new GameObject("_LeaderboardPrefabHost", typeof(RectTransform), typeof(Canvas));
        }

        private static void StampPreview(GameObject go, float widthFigma, float heightFigma)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(UiFactory.FigmaPx(widthFigma), UiFactory.FigmaPx(heightFigma));
        }

        private static void Save(GameObject go, string path, GameObject host)
        {
            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(host);
            Debug.Log("[LeaderboardPrefabBuilder] Saved " + path);
        }
    }
}
#endif
