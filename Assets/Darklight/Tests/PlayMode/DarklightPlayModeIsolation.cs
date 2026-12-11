using UnityEngine;

namespace Darklight.Tests
{
    /// <summary>
    /// Shared PlayMode cleanup helper so campaign scenes and isolated test storage never leak across tests.
    /// </summary>
    public static class DarklightTestCleanup
    {
        public static void ResetCampaignAndStorage()
        {
            if (DarklightCampaign.Instance != null)
                Object.DestroyImmediate(DarklightCampaign.Instance.gameObject);
            if (DarklightCombatLab.Instance != null)
                Object.DestroyImmediate(DarklightCombatLab.Instance.gameObject);
#if UNITY_EDITOR
            if (DarklightProgress.HasIsolatedTestStorage)
                DarklightProgress.ClearTestStorageForIsolation();
#endif
        }
    }
}
