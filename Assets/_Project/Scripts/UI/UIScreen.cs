using System;
using UnityEngine;
using Yahtzee.Localization;

namespace Yahtzee.UI
{
    public abstract class UIScreen : MonoBehaviour
    {
        public abstract ScreenType Type { get; }

        private string _builtLocale;

        /// <summary>
        /// True when this screen's cached labels were built for a different language.
        /// Hidden screens miss <see cref="GameLocale.OnChanged"/> because they unsubscribe in OnDisable.
        /// </summary>
        protected bool NeedsLocaleRefresh =>
            !string.Equals(_builtLocale, GameLocale.Current, StringComparison.Ordinal);

        protected void MarkBuiltLocale()
        {
            _builtLocale = GameLocale.Current;
        }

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
