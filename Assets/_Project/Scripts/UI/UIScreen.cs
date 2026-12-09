using UnityEngine;

namespace Yahtzee.UI
{
    public abstract class UIScreen : MonoBehaviour
    {
        public abstract ScreenType Type { get; }

        public virtual void Show()
        {
            gameObject.SetActive(true);
        }

        /// <param name="sanitizeRegistry">
        /// When false, caller already sanitized the uGUI Selectable registry for this transition.
        /// </param>
        public virtual void Hide(bool sanitizeRegistry = true)
        {
            if (!gameObject.activeSelf)
                return;

            // Compact any corrupt uGUI Selectable slots first, then detach this screen's
            // controls so Selectable.OnDisable is a no-op (avoids IndexOutOfRange when
            // s_SelectableCount is already 0 but m_EnableCalled is still true).
            if (sanitizeRegistry)
                UiFactory.SanitizeSelectableRegistry();
            UiFactory.PrepareSelectablesForTeardown(transform);
            gameObject.SetActive(false);
        }
    }
}
