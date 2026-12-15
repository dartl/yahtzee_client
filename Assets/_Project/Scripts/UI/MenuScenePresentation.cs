using UnityEngine;
using Yahtzee.Core;

namespace Yahtzee.UI
{
    /// <summary>
    /// Keeps the shared table/camera filled in the Editor Game view (and idle play)
    /// so Device Simulator / Free Aspect resize does not leave a cream clear-color
    /// band above the table. No dice-zone work — menus only.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class MenuScenePresentation : MonoBehaviour
    {
        private const int SizeSlackPx = 8;
        private const float DebounceSeconds = 0.15f;

        private int _width = -1;
        private int _height = -1;
        private float _pendingSince = -1f;
        private int _pendingWidth = -1;
        private int _pendingHeight = -1;
        private Transform _table;

        private void OnEnable()
        {
            ApplyIfNeeded(force: true);
        }

        private void Update()
        {
            ApplyIfNeeded(force: false);
        }

        private void ApplyIfNeeded(bool force)
        {
            if (Application.isPlaying && GameplayPresentation.Active)
                return;

            var width = Screen.width;
            var height = Screen.height;
            if (!force)
            {
                if (IsClose(width, height, _width, _height))
                {
                    _pendingSince = -1f;
                    return;
                }

                if (!IsClose(width, height, _pendingWidth, _pendingHeight))
                {
                    _pendingWidth = width;
                    _pendingHeight = height;
                    _pendingSince = Time.unscaledTime;
                    return;
                }

                if (_pendingSince < 0f || Time.unscaledTime - _pendingSince < DebounceSeconds)
                    return;
            }

            _width = width;
            _height = height;
            _pendingSince = -1f;
            _pendingWidth = width;
            _pendingHeight = height;

            if (Camera.main == null)
                return;

            GameplayScreen.ApplyMenuSceneCamera(CacheTable());
        }

        private Transform CacheTable()
        {
            if (_table == null)
            {
                var go = GameObject.Find("Table");
                if (go != null)
                    _table = go.transform;
            }

            return _table;
        }

        private static bool IsClose(int width, int height, int otherWidth, int otherHeight)
        {
            return Mathf.Abs(width - otherWidth) < SizeSlackPx
                && Mathf.Abs(height - otherHeight) < SizeSlackPx;
        }
    }
}
