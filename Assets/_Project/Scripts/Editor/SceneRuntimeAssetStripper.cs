using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Yahtzee.EditorTools
{
    /// <summary>
    /// Prevents runtime-generated UI sprites/textures/meshes from being serialized into
    /// open scenes/prefabs (the cause of SampleScene ballooning to hundreds of MB).
    /// </summary>
    [InitializeOnLoad]
    public static class SceneRuntimeAssetStripper
    {
        static SceneRuntimeAssetStripper()
        {
            EditorSceneManager.sceneSaving += OnSceneSaving;
            PrefabStage.prefabSaving += OnPrefabSaving;
        }

        private static void OnSceneSaving(Scene scene, string path)
        {
            if (!scene.IsValid() || !scene.isLoaded)
                return;
            StripRoots(scene.GetRootGameObjects(), log: false);
            DestroyOrphanRuntimeAssets(log: false);
        }

        private static void OnPrefabSaving(GameObject prefabContentsRoot)
        {
            if (prefabContentsRoot == null)
                return;
            StripRoots(new[] { prefabContentsRoot }, log: false);
            DestroyOrphanRuntimeAssets(log: false);
        }

        [MenuItem("Yahtzee/Scenes/Strip Embedded Runtime Assets From Open Scenes")]
        public static void StripOpenScenesMenu()
        {
            var total = 0;
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (!scene.IsValid() || !scene.isLoaded)
                    continue;
                total += StripRoots(scene.GetRootGameObjects(), log: true);
                total += DestroyOrphanRuntimeAssets(log: true);
                EditorSceneManager.MarkSceneDirty(scene);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[SceneRuntimeAssetStripper] Stripped {total} embedded runtime asset reference(s) from open scenes.");
        }

        private static int StripRoots(GameObject[] roots, bool log)
        {
            var stripped = 0;
            if (roots == null)
                return 0;

            for (var r = 0; r < roots.Length; r++)
            {
                if (roots[r] == null)
                    continue;

                var images = roots[r].GetComponentsInChildren<Image>(true);
                for (var i = 0; i < images.Length; i++)
                {
                    var img = images[i];
                    if (img == null || img.sprite == null)
                        continue;
                    if (IsAssetSprite(img.sprite))
                        continue;

                    if (log)
                        Debug.Log($"[SceneRuntimeAssetStripper] Clearing runtime sprite on {GetPath(img.transform)}", img);
                    // Null serializes cleanly; UiRoundedImage/OnEnable regenerates at edit/runtime.
                    img.sprite = null;
                    stripped++;
                }

                var rawImages = roots[r].GetComponentsInChildren<RawImage>(true);
                for (var i = 0; i < rawImages.Length; i++)
                {
                    var raw = rawImages[i];
                    if (raw == null || raw.texture == null)
                        continue;
                    if (IsAssetTexture(raw.texture))
                        continue;
                    if (log)
                        Debug.Log($"[SceneRuntimeAssetStripper] Clearing runtime texture on {GetPath(raw.transform)}", raw);
                    raw.texture = null;
                    stripped++;
                }

                var filters = roots[r].GetComponentsInChildren<MeshFilter>(true);
                for (var i = 0; i < filters.Length; i++)
                {
                    var filter = filters[i];
                    if (filter == null || filter.sharedMesh == null)
                        continue;
                    if (IsAssetMesh(filter.sharedMesh))
                        continue;
                    filter.sharedMesh.hideFlags |= HideFlags.DontSave;
                }
            }

            return stripped;
        }

        private static int DestroyOrphanRuntimeAssets(bool log)
        {
            var destroyed = 0;
            var textures = Resources.FindObjectsOfTypeAll<Texture2D>();
            for (var i = 0; i < textures.Length; i++)
            {
                var tex = textures[i];
                if (!ShouldDestroyRuntimeObject(tex))
                    continue;
                if (log)
                    Debug.Log($"[SceneRuntimeAssetStripper] Destroy texture {tex.name} {tex.width}x{tex.height}");
                Object.DestroyImmediate(tex, true);
                destroyed++;
            }

            var sprites = Resources.FindObjectsOfTypeAll<Sprite>();
            for (var i = 0; i < sprites.Length; i++)
            {
                var sprite = sprites[i];
                if (!ShouldDestroyRuntimeObject(sprite))
                    continue;
                Object.DestroyImmediate(sprite, true);
                destroyed++;
            }

            return destroyed;
        }

        private static bool ShouldDestroyRuntimeObject(Object obj)
        {
            if (obj == null)
                return false;
            if (!string.IsNullOrEmpty(AssetDatabase.GetAssetPath(obj)))
                return false;
            if (EditorUtility.IsPersistent(obj))
                return false;
            if ((obj.hideFlags & HideFlags.DontSave) != 0)
                return false;
            if ((obj.hideFlags & HideFlags.HideAndDontSave) == HideFlags.HideAndDontSave)
                return false;
            return true;
        }

        private static bool IsAssetSprite(Sprite sprite)
        {
            return sprite != null && !string.IsNullOrEmpty(AssetDatabase.GetAssetPath(sprite));
        }

        private static bool IsAssetTexture(Texture texture)
        {
            return texture != null && !string.IsNullOrEmpty(AssetDatabase.GetAssetPath(texture));
        }

        private static bool IsAssetMesh(Mesh mesh)
        {
            return mesh != null && !string.IsNullOrEmpty(AssetDatabase.GetAssetPath(mesh));
        }

        private static string GetPath(Transform t)
        {
            var s = t.name;
            while (t.parent != null)
            {
                t = t.parent;
                s = t.name + "/" + s;
            }

            return s;
        }
    }
}
