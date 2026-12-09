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
        private int _width = -1;
        private int _height = -1;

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
            if (!force && width == _width && height == _height)
                return;

            _width = width;
            _height = height;

            if (Camera.main == null)
                return;

            GameplayScreen.ApplyMenuSceneCamera();
        }
    }
}
