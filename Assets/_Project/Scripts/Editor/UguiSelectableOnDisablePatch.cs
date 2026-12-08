#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Yahtzee.Editor
{
    /// <summary>
    /// Re-applies a bounds-safe Selectable.OnDisable patch after ugui package restores.
    /// PackageCache edits are otherwise wiped when Unity re-downloads the package.
    /// </summary>
    [InitializeOnLoad]
    internal static class UguiSelectableOnDisablePatch
    {
        private const string Marker = "Yahtzee: clear the flag first so a re-entrant/failed unregister";

        static UguiSelectableOnDisablePatch()
        {
            EditorApplication.delayCall += TryPatch;
        }

        private static void TryPatch()
        {
            var packageCache = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Library", "PackageCache"));
            if (!Directory.Exists(packageCache))
                return;

            string[] matches;
            try
            {
                matches = Directory.GetFiles(packageCache, "Selectable.cs", SearchOption.AllDirectories);
            }
            catch
            {
                return;
            }

            for (var i = 0; i < matches.Length; i++)
            {
                var path = matches[i].Replace('\\', '/');
                if (!path.Contains("/com.unity.ugui") || !path.Contains("/UI/Core/Selectable.cs"))
                    continue;

                string text;
                try
                {
                    text = File.ReadAllText(path);
                }
                catch
                {
                    continue;
                }

                if (text.Contains(Marker))
                    continue;

                const string needle =
                    "        // Remove from the list.\r\n" +
                    "        protected override void OnDisable()\r\n" +
                    "        {\r\n" +
                    "            //Check to avoid multiple OnDisable() calls for each selectable\r\n" +
                    "            if (!m_EnableCalled)\r\n" +
                    "                return;\r\n" +
                    "\r\n" +
                    "            s_SelectableCount--;\r\n" +
                    "\r\n" +
                    "            // Update the last elements index to be this index\r\n" +
                    "            s_Selectables[s_SelectableCount].m_CurrentIndex = m_CurrentIndex;\r\n" +
                    "\r\n" +
                    "            // Swap the last element and this element\r\n" +
                    "            s_Selectables[m_CurrentIndex] = s_Selectables[s_SelectableCount];\r\n" +
                    "\r\n" +
                    "            // null out last element.\r\n" +
                    "            s_Selectables[s_SelectableCount] = null;\r\n" +
                    "\r\n" +
                    "            InstantClearState();\r\n" +
                    "            base.OnDisable();\r\n" +
                    "\r\n" +
                    "            m_EnableCalled = false;\r\n" +
                    "        }";

                const string needleLf =
                    "        // Remove from the list.\n" +
                    "        protected override void OnDisable()\n" +
                    "        {\n" +
                    "            //Check to avoid multiple OnDisable() calls for each selectable\n" +
                    "            if (!m_EnableCalled)\n" +
                    "                return;\n" +
                    "\n" +
                    "            s_SelectableCount--;\n" +
                    "\n" +
                    "            // Update the last elements index to be this index\n" +
                    "            s_Selectables[s_SelectableCount].m_CurrentIndex = m_CurrentIndex;\n" +
                    "\n" +
                    "            // Swap the last element and this element\n" +
                    "            s_Selectables[m_CurrentIndex] = s_Selectables[s_SelectableCount];\n" +
                    "\n" +
                    "            // null out last element.\n" +
                    "            s_Selectables[s_SelectableCount] = null;\n" +
                    "\n" +
                    "            InstantClearState();\n" +
                    "            base.OnDisable();\n" +
                    "\n" +
                    "            m_EnableCalled = false;\n" +
                    "        }";

                const string replacement =
                    "        // Remove from the list.\n" +
                    "        protected override void OnDisable()\n" +
                    "        {\n" +
                    "            //Check to avoid multiple OnDisable() calls for each selectable\n" +
                    "            if (!m_EnableCalled)\n" +
                    "                return;\n" +
                    "\n" +
                    "            // Yahtzee: clear the flag first so a re-entrant/failed unregister cannot IndexOutOfRange\n" +
                    "            // when s_SelectableCount is already 0 (Play Mode enter/exit, UI rebuild races).\n" +
                    "            m_EnableCalled = false;\n" +
                    "\n" +
                    "            if (s_SelectableCount <= 0)\n" +
                    "            {\n" +
                    "                s_SelectableCount = 0;\n" +
                    "                InstantClearState();\n" +
                    "                base.OnDisable();\n" +
                    "                return;\n" +
                    "            }\n" +
                    "\n" +
                    "            s_SelectableCount--;\n" +
                    "\n" +
                    "            if ((uint)s_SelectableCount < (uint)s_Selectables.Length)\n" +
                    "            {\n" +
                    "                var last = s_Selectables[s_SelectableCount];\n" +
                    "                if (last != null)\n" +
                    "                    last.m_CurrentIndex = m_CurrentIndex;\n" +
                    "\n" +
                    "                if ((uint)m_CurrentIndex < (uint)s_Selectables.Length)\n" +
                    "                    s_Selectables[m_CurrentIndex] = last;\n" +
                    "\n" +
                    "                s_Selectables[s_SelectableCount] = null;\n" +
                    "            }\n" +
                    "            else\n" +
                    "            {\n" +
                    "                s_SelectableCount = 0;\n" +
                    "            }\n" +
                    "\n" +
                    "            InstantClearState();\n" +
                    "            base.OnDisable();\n" +
                    "        }";

                string patched = null;
                if (text.Contains(needle))
                    patched = text.Replace(needle, replacement.Replace("\n", "\r\n"));
                else if (text.Contains(needleLf))
                    patched = text.Replace(needleLf, replacement);

                if (patched == null)
                    continue;

                try
                {
                    File.WriteAllText(path, patched);
                    Debug.Log("Yahtzee: patched ugui Selectable.OnDisable at " + path);
                    AssetDatabase.Refresh();
                }
                catch (System.Exception ex)
                {
                    Debug.LogWarning("Yahtzee: failed to patch Selectable.OnDisable: " + ex.Message);
                }
            }
        }
    }
}
#endif
