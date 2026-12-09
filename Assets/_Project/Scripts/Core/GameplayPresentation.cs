namespace Yahtzee.Core
{
    /// <summary>
    /// Shared switch so 3D board / tray systems idle while only UI menus are open.
    /// Set from <c>GameplayScreen.Show/Hide</c> — never from menu resize callbacks.
    /// </summary>
    public static class GameplayPresentation
    {
        public static bool Active { get; private set; }

        public static void SetActive(bool active)
        {
            Active = active;
        }
    }
}
