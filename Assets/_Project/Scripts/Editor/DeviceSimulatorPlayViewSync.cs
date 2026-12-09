#if UNITY_EDITOR
using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Yahtzee.Editor
{
    /// <summary>
    /// Device Simulator + sibling Game view desync:
    /// Simulator device (e.g. Pixel 4) is 1080×2280 while Game stays MainPlayModeView at
    /// 1080×1920. Screen/UI letterbox cream clear inside the phone — a huge top gap on resize.
    ///
    /// Reads the immutable device screen from Simulator (currentScreen), forces every
    /// play-mode view to that size, and keeps Simulator as MainPlayModeView.
    /// </summary>
    [InitializeOnLoad]
    internal static class DeviceSimulatorPlayViewSync
    {
        private static readonly Type PlayModeViewType;
        private static readonly Type SimulatorWindowType;
        private static readonly Type SimulatorMainType;
        private static readonly MethodInfo GetMainPlayModeView;
        private static readonly MethodInfo SetFocusMethod;
        private static readonly PropertyInfo TargetSizeProperty;
        private static readonly PropertyInfo SimulatorMainProperty;
        private static readonly PropertyInfo CurrentScreenProperty;
        private static readonly PropertyInfo ScreenSimulationProperty;
        private static readonly FieldInfo ScreenWidthField;
        private static readonly FieldInfo ScreenHeightField;
        private static readonly MethodInfo ScreenSimulationEnable;
        private static Vector2 _lastDevice = new Vector2(-1f, -1f);

        static DeviceSimulatorPlayViewSync()
        {
            var editorAsm = typeof(EditorWindow).Assembly;
            PlayModeViewType = editorAsm.GetType("UnityEditor.PlayModeView");
            GetMainPlayModeView = PlayModeViewType?.GetMethod(
                "GetMainPlayModeView",
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            TargetSizeProperty = PlayModeViewType?.GetProperty(
                "targetSize",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            SetFocusMethod = PlayModeViewType?.GetMethod(
                "SetFocus",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null,
                new[] { typeof(bool) },
                null);

            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (!string.Equals(asm.GetName().Name, "UnityEditor.DeviceSimulatorModule", StringComparison.Ordinal))
                    continue;

                SimulatorWindowType = asm.GetType("UnityEditor.DeviceSimulation.SimulatorWindow");
                SimulatorMainType = asm.GetType("UnityEditor.DeviceSimulation.DeviceSimulatorMain");
                var screenDataType = asm.GetType("UnityEditor.DeviceSimulation.ScreenData");
                if (screenDataType != null)
                {
                    ScreenWidthField = screenDataType.GetField("width", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    ScreenHeightField = screenDataType.GetField("height", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                }

                break;
            }

            if (SimulatorWindowType != null)
            {
                SimulatorMainProperty = SimulatorWindowType.GetProperty(
                    "main",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            }

            if (SimulatorMainType != null)
            {
                CurrentScreenProperty = SimulatorMainType.GetProperty(
                    "currentScreen",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                ScreenSimulationProperty = SimulatorMainType.GetProperty(
                    "ScreenSimulation",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            }

            var screenSimType = ScreenSimulationProperty?.PropertyType;
            ScreenSimulationEnable = screenSimType?.GetMethod(
                "Enable",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += _ => { _lastDevice = new Vector2(-1f, -1f); };
        }

        private static void Tick()
        {
            if (SimulatorWindowType == null || PlayModeViewType == null || TargetSizeProperty == null)
                return;

            var sims = Resources.FindObjectsOfTypeAll(SimulatorWindowType);
            if (sims == null || sims.Length == 0)
                return;

            if (!TryGetDeviceSize(sims[0], out var device))
                return;

            var simWindow = sims[0];
            var deviceChanged = Vector2.Distance(device, _lastDevice) > 0.5f;
            var mismatched = AnyPlayModeViewMismatched(device);
            if (deviceChanged || mismatched)
            {
                _lastDevice = device;
                SyncAllPlayModeViewSizes(device);
            }

            EnsureSimulatorIsMain(simWindow as EditorWindow);
            EnsureScreenSimulationEnabled(simWindow);
        }

        private static void EnsureScreenSimulationEnabled(object simulatorWindow)
        {
            if (SimulatorMainProperty == null || ScreenSimulationProperty == null || ScreenSimulationEnable == null)
                return;

            try
            {
                var main = SimulatorMainProperty.GetValue(simulatorWindow, null);
                if (main == null)
                    return;
                var screenSim = ScreenSimulationProperty.GetValue(main, null);
                if (screenSim == null)
                    return;
                ScreenSimulationEnable.Invoke(screenSim, null);
            }
            catch
            {
                // ignore
            }
        }

        private static bool TryGetDeviceSize(object simulatorWindow, out Vector2 size)
        {
            size = Vector2.zero;
            try
            {
                if (SimulatorMainProperty == null || CurrentScreenProperty == null
                    || ScreenWidthField == null || ScreenHeightField == null)
                    return false;

                var main = SimulatorMainProperty.GetValue(simulatorWindow, null);
                if (main == null)
                    return false;

                var screen = CurrentScreenProperty.GetValue(main, null);
                if (screen == null)
                    return false;

                var w = Convert.ToSingle(ScreenWidthField.GetValue(screen));
                var h = Convert.ToSingle(ScreenHeightField.GetValue(screen));
                if (w < 2f || h < 2f)
                    return false;

                size = new Vector2(w, h);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static bool AnyPlayModeViewMismatched(Vector2 device)
        {
            var views = Resources.FindObjectsOfTypeAll(PlayModeViewType);
            if (views == null)
                return false;

            for (var i = 0; i < views.Length; i++)
            {
                try
                {
                    var current = (Vector2)TargetSizeProperty.GetValue(views[i], null);
                    if (Vector2.Distance(current, device) > 0.5f)
                        return true;
                }
                catch
                {
                    // ignore
                }
            }

            return false;
        }

        private static void SyncAllPlayModeViewSizes(Vector2 device)
        {
            if (!TargetSizeProperty.CanWrite)
                return;

            var views = Resources.FindObjectsOfTypeAll(PlayModeViewType);
            if (views == null)
                return;

            var gameViewType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
            var w = Mathf.RoundToInt(device.x);
            var h = Mathf.RoundToInt(device.y);

            for (var i = 0; i < views.Length; i++)
            {
                var view = views[i];
                if (view == null)
                    continue;
                try
                {
                    // Game view rebuilds targetSize from its Size dropdown every frame —
                    // must select/create a Fixed Resolution entry or the write is lost.
                    if (gameViewType != null && view.GetType() == gameViewType)
                        TrySelectGameViewResolution(view, w, h);

                    var current = (Vector2)TargetSizeProperty.GetValue(view, null);
                    if (Vector2.Distance(current, device) > 0.5f)
                        TargetSizeProperty.SetValue(view, device, null);
                }
                catch
                {
                    // Unity version drift
                }
            }
        }

        private static void TrySelectGameViewResolution(object gameView, int width, int height)
        {
            var sizesType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameViewSizes");
            var instanceProp = sizesType?.GetProperty(
                "instance",
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            var instance = instanceProp?.GetValue(null, null);
            if (instance == null)
                return;

            var currentGroup = sizesType
                .GetProperty("currentGroup", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                ?.GetValue(instance, null);
            if (currentGroup == null)
                return;

            var groupType = currentGroup.GetType();
            var getTotalCount = groupType.GetMethod("GetTotalCount", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var getGameViewSize = groupType.GetMethod("GetGameViewSize", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (getTotalCount == null || getGameViewSize == null)
                return;

            var total = (int)getTotalCount.Invoke(currentGroup, null);
            var matchIndex = -1;
            for (var i = 0; i < total; i++)
            {
                var size = getGameViewSize.Invoke(currentGroup, new object[] { i });
                if (size == null)
                    continue;
                var st = size.GetType();
                var sw = (int)st.GetProperty("width").GetValue(size, null);
                var sh = (int)st.GetProperty("height").GetValue(size, null);
                if (sw == width && sh == height)
                {
                    matchIndex = i;
                    break;
                }
            }

            if (matchIndex < 0)
            {
                var sizeType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameViewSize");
                var sizeKind = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameViewSizeType");
                var fixedRes = Enum.Parse(sizeKind, "FixedResolution");
                var created = Activator.CreateInstance(sizeType, fixedRes, width, height, width + "x" + height);
                var add = groupType.GetMethod("AddCustomSize", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                add?.Invoke(currentGroup, new[] { created });
                total = (int)getTotalCount.Invoke(currentGroup, null);
                matchIndex = total - 1;
            }

            if (matchIndex < 0)
                return;

            var selectedSizeIndex = gameView.GetType().GetProperty(
                "selectedSizeIndex",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (selectedSizeIndex == null || !selectedSizeIndex.CanWrite)
                return;

            var currentIndex = (int)selectedSizeIndex.GetValue(gameView, null);
            if (currentIndex != matchIndex)
                selectedSizeIndex.SetValue(gameView, matchIndex, null);
        }

        private static void EnsureSimulatorIsMain(EditorWindow sim)
        {
            if (sim == null || GetMainPlayModeView == null)
                return;

            try
            {
                var main = GetMainPlayModeView.Invoke(null, null);
                if (main != null && main.GetType() == SimulatorWindowType)
                    return;

                if (SetFocusMethod != null)
                    SetFocusMethod.Invoke(sim, new object[] { true });
                else
                    sim.Focus();
            }
            catch
            {
                // ignore
            }
        }
    }
}
#endif
