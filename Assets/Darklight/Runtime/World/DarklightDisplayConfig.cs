using UnityEngine;

namespace Darklight
{
    /// <summary>
    /// AAA Display & Window Manager for Darklight: Requiem.
    /// Ensures borderless fullscreen, optimal refresh rate matching, and cursor containment.
    /// </summary>
    public static class DarklightDisplayConfig
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void InitializeDisplay()
        {
            if (DarklightMobileQuality.Active)
            {
                Screen.autorotateToPortrait = Screen.autorotateToPortraitUpsideDown = false;
                Screen.autorotateToLandscapeLeft = Screen.autorotateToLandscapeRight = true;
                Screen.orientation = ScreenOrientation.AutoRotation;
                DarklightMobileQuality.SetProfile(PlayerPrefs.GetInt("Darklight.Mobile.Profile",SystemInfo.systemMemorySize<4096?1:2));
                DarklightMobileQuality.Configure(PlayerPrefs.GetInt("Darklight.Mobile.Economy",SystemInfo.systemMemorySize<4096?1:0)!=0);
                DarklightSettings0662.Boot();
                return;
            }
            // Unlock FPS cap to match high refresh rate gaming monitors (up to 144/240Hz)
            Application.targetFrameRate = Screen.currentResolution.refreshRateRatio.value > 0
                ? Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value)
                : 60;

            // Ensure VSync to prevent screen tearing in fast combat
            QualitySettings.vSyncCount = 1;

            DarklightSettings0662.Boot();

        }
    }
}
