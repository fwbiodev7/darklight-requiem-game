using UnityEngine;

namespace Darklight
{
    // Change only the world target. The HUD remains at native resolution.
    public sealed class DarklightMobileQuality
    {
        public static bool Active => Application.isMobilePlatform && !Application.isEditor;
        public static int Limit { get; private set; } = 60;
        public static bool Economy { get; private set; }
        public static void Configure(bool economy)
        {
            Economy = economy;
            Limit = economy ? 30 : 60;
            Application.targetFrameRate = Limit;
            QualitySettings.vSyncCount = 0;
        }

        int tier = 1, goodWindows, slowWindows, frames;
        float elapsed;

        public int Sample(float dt, int memoryMb, int fps, bool economy)
        {
            // Ignore app resume, loading stalls and single-frame spikes.
            if (dt > 0 && dt < .15f)
            {
                frames++;
                elapsed += dt;
                if (elapsed >= 3f)
                {
                    float load = elapsed * fps / frames;
                    slowWindows = load > 1.17f ? slowWindows + 1 : 0;
                    goodWindows = load < 1.05f ? goodWindows + 1 : 0;
                    if (slowWindows >= 2) { tier = Mathf.Max(0,tier-1); slowWindows=0; }
                    if (goodWindows >= 4) { tier = Mathf.Min(2,tier+1); goodWindows=0; }
                    frames=0; elapsed=0;
                }
            }
            if (economy || memoryMb < 4096) return 540;
            return tier==0 ? 540 : tier==1 || memoryMb<6144 ? 720 : 900;
        }
    }
}
