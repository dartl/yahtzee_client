using UnityEngine;

namespace Yahtzee.Core
{
    /// <summary>
    /// Phones and tablets stay portrait-only. Landscape gameplay is for PC / editor / desktop Web.
    /// </summary>
    public static class AppOrientation
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Apply()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            // Touch the bank so the first roll does not pay Resources.Load.
            _ = DiceThrowPresetBank.Current;

#if UNITY_ANDROID || UNITY_IOS
            Screen.autorotateToPortrait = true;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = false;
            Screen.autorotateToLandscapeRight = false;
            Screen.orientation = ScreenOrientation.Portrait;
#endif
        }
    }
}
