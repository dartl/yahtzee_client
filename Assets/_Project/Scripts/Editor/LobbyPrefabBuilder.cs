#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Yahtzee.Localization;
using Yahtzee.UI;

namespace Yahtzee.Editor
{
    /// <summary>
    /// Bakes lobby control prefabs into Assets/Prefabs/UI/Controls and wires <see cref="UiPrefabCatalog"/>.
    /// Color variants are separate shells; text/icons are always set in code.
    /// Outline Back reuses Mode Hub <c>BtnModeBackOutline</c>.
    /// </summary>
    public static class LobbyPrefabBuilder
    {
        private const string Controls = "Assets/Prefabs/UI/Controls";

        [MenuItem("Yahtzee/Prefabs/Lobby/Build All Lobby Prefabs")]
        public static void BuildAll()
        {
            var previous = LobbyChrome.PreferPrefabs;
            LobbyChrome.PreferPrefabs = false;
            try
            {
                EnsureFolder();
                BuildPrimary();
                BuildNeutral();
                BuildInputField();
                BuildPillToggle();
                BuildRoomRow();
                BuildPasswordCard();
                DeleteObsoleteLobbyButtonPrefabs();
                UiPrefabCatalogWire.WireIfNeeded();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("[LobbyPrefabBuilder] Lobby prefabs rebuilt (Primary + Neutral shells).");
            }
            finally
            {
                LobbyChrome.PreferPrefabs = previous;
            }
        }

        [MenuItem("Yahtzee/Prefabs/Lobby/Build Primary Button")]
        public static void BuildPrimary()
        {
            WithProcedural(() =>
            {
                EnsureFolder();
                var path = Controls + "/BtnLobbyPrimary.prefab";
                var host = NewHost();
                var button = LobbyChrome.CreateShadowButtonProcedural(
                    host.transform,
                    "BtnLobbyPrimary",
                    LobbyChrome.ShadowKind.Primary,
                    64f,
                    16f);
                StampPreview(button.gameObject, 335f, 64f);
                Save(button.gameObject, path, host);
            });
        }

        [MenuItem("Yahtzee/Prefabs/Lobby/Build Neutral Button")]
        public static void BuildNeutral()
        {
            WithProcedural(() =>
            {
                EnsureFolder();
                var path = Controls + "/BtnLobbyNeutral.prefab";
                var host = NewHost();
                var button = LobbyChrome.CreateShadowButtonProcedural(
                    host.transform,
                    "BtnLobbyNeutral",
                    LobbyChrome.ShadowKind.Neutral,
                    64f,
                    16f);
                StampPreview(button.gameObject, 160f, 64f);
                Save(button.gameObject, path, host);
            });
        }

        [MenuItem("Yahtzee/Prefabs/Lobby/Build Input Field")]
        public static void BuildInputField()
        {
            WithProcedural(() =>
            {
                EnsureFolder();
                var path = Controls + "/LobbyInputField.prefab";
                var host = NewHost();
                var field = LobbyChrome.CreateFieldProcedural(
                    host.transform,
                    "LobbyInputField",
                    GameText.Get("ui.common.optional"),
                    56f,
                    LobbyChrome.FieldBg);
                StampPreview(field.gameObject, 335f, 56f);
                Save(field.gameObject, path, host);
            });
        }

        [MenuItem("Yahtzee/Prefabs/Lobby/Build Pill Toggle")]
        public static void BuildPillToggle()
        {
            WithProcedural(() =>
            {
                EnsureFolder();
                var path = Controls + "/LobbyPillToggle.prefab";
                var host = NewHost();
                var toggle = LobbyChrome.CreatePillToggle(
                    host.transform,
                    "LobbyPillToggle",
                    GameText.Get("ui.lobby.hide_full"),
                    true);
                StampPreview(toggle.gameObject, 220f, 40f);
                Save(toggle.gameObject, path, host);
            });
        }

        [MenuItem("Yahtzee/Prefabs/Lobby/Build Room Row")]
        public static void BuildRoomRow()
        {
            WithProcedural(() =>
            {
                EnsureFolder();
                var path = Controls + "/LobbyRoomRow.prefab";
                var host = NewHost();
                var row = LobbyListScreen.BuildRowTemplateForBake(host.transform);
                StampPreview(row, 303f, 76f);
                Save(row, path, host);
            });
        }

        [MenuItem("Yahtzee/Prefabs/Lobby/Build Password Card")]
        public static void BuildPasswordCard()
        {
            WithProcedural(() =>
            {
                EnsureFolder();
                var path = Controls + "/LobbyPasswordCard.prefab";
                var host = NewHost();
                var card = LobbyListScreen.BuildPasswordCardForBake(host.transform);
                StampPreview(card, 328f, 420f);
                Save(card, path, host);
            });
        }

        private static void DeleteObsoleteLobbyButtonPrefabs()
        {
            var obsolete = new[]
            {
                Controls + "/BtnLobbyShadow.prefab",
                Controls + "/BtnLobbyChip.prefab",
            };
            foreach (var path in obsolete)
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                    continue;
                AssetDatabase.DeleteAsset(path);
                Debug.Log("[LobbyPrefabBuilder] Removed obsolete " + path);
            }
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

        private static GameObject NewHost()
        {
            var host = new GameObject("__LobbyBakeHost", typeof(RectTransform));
            host.hideFlags = HideFlags.HideAndDontSave;
            return host;
        }

        private static void StampPreview(GameObject root, float designW, float designH)
        {
            if (root == null)
                return;
            var rt = root.GetComponent<RectTransform>();
            if (rt != null)
                rt.sizeDelta = new Vector2(UiFactory.FigmaPx(designW), UiFactory.FigmaPx(designH));
            var le = root.GetComponent<LayoutElement>();
            if (le != null)
            {
                le.preferredWidth = UiFactory.FigmaPx(designW);
                le.preferredHeight = UiFactory.FigmaPx(designH);
                le.minHeight = le.preferredHeight;
            }
        }

        private static void Save(GameObject built, string path, GameObject host)
        {
            built.name = System.IO.Path.GetFileNameWithoutExtension(path);
            built.transform.SetParent(null, false);
            Canvas.ForceUpdateCanvases();
            var rt = built.GetComponent<RectTransform>();
            if (rt != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(rt);

            PrefabUtility.SaveAsPrefabAsset(built, path);
            Object.DestroyImmediate(built);
            if (host != null)
                Object.DestroyImmediate(host);
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Debug.Log("[LobbyPrefabBuilder] Saved " + path);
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
    }
}
#endif
