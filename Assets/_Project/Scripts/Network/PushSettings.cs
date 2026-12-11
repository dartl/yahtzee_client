using System;
using UnityEngine;

namespace Yahtzee.Network
{
    /// <summary>
    /// Local preference for async "your turn" push notifications.
    /// </summary>
    public static class PushSettings
    {
        private const string PrefKey = "yahtzee.push.turn_notifications";

        public static event Action<bool> OnTurnNotificationsChanged;

        public static bool TurnNotificationsEnabled
        {
            get => PlayerPrefs.GetInt(PrefKey, 1) != 0;
            set
            {
                var next = value ? 1 : 0;
                if (PlayerPrefs.GetInt(PrefKey, 1) == next)
                    return;

                PlayerPrefs.SetInt(PrefKey, next);
                PlayerPrefs.Save();
                OnTurnNotificationsChanged?.Invoke(value);
            }
        }
    }
}
