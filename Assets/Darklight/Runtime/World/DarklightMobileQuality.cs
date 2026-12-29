using UnityEngine;

namespace Darklight
{
    // Change only the world target. The HUD remains at native resolution.
    public sealed class DarklightMobileQuality
    {
        public static bool Active => Application.isMobilePlatform && !Application.isEditor;
        public static int Profile { get; private set; } = 2;
        public static void SetProfile(int value) => Profile=Mathf.Clamp(value,1,3);
        public static int Limit { get; private set; } = 60;
        public static bool Economy { get; private set; }
        public static void Configure(bool economy)
        {
            Economy = economy;
            Limit = economy ? 30 : 60;
            Application.targetFrameRate = Limit;
            QualitySettings.vSyncCount = 0;
        }

        public float AdaptiveScale { get; private set; } = 1f;
        float loadElapsed; int loadFrames, loadSlow, loadGood;
        public void SampleLoad(float dt,int targetFps)
        {
            if(dt<=0 || dt>=.15f || targetFps<=0)return;
            loadFrames++;loadElapsed+=dt;
            if(loadElapsed<3f)return;
            float load=loadElapsed*targetFps/loadFrames;
            loadSlow=load>1.17f?loadSlow+1:0;loadGood=load<1.05f?loadGood+1:0;
            if(loadSlow>=2){AdaptiveScale=Mathf.Max(.75f,AdaptiveScale-.125f);loadSlow=0;}
            if(loadGood>=4){AdaptiveScale=Mathf.Min(1f,AdaptiveScale+.125f);loadGood=0;}
            loadFrames=0;loadElapsed=0;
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
            if(Active && Profile<3) return Profile==1||tier==0?540:720;
            return tier==0 ? 540 : tier==1 || memoryMb<6144 ? 720 : 900;
        }
    }
}
