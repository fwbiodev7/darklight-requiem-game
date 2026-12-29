using UnityEngine;

namespace Darklight
{
    /// <summary>
    /// Living World 2.0 & Reactive World global shader parameter driver.
    /// Feeds per-map wind, gusts, combat impact shockwaves, player water ripples,
    /// and Ultimate Loki emerald resonance into URP 2D shaders with zero per-frame allocations.
    /// </summary>
    [DefaultExecutionOrder(1750)]
    public sealed class DarklightWindController : MonoBehaviour
    {
        static readonly int GlobalWindId = Shader.PropertyToID("_DLGlobalWind");
        static readonly int ImpactPulseId = Shader.PropertyToID("_DLImpactPulse");
        static readonly int LokiEmeraldId = Shader.PropertyToID("_DLLokiEmerald");
        static readonly int WaterRippleId = Shader.PropertyToID("_DLWaterRipple");
        static readonly int BandStepsId = Shader.PropertyToID("_DLBandSteps");
        static readonly int RegionWetnessId = Shader.PropertyToID("_DLRegionWetness");

        public static DarklightWindController Active { get; private set; }

        DarklightGothicEclipseProfile profile;
        Vector2 impactPos;
        float impactStrength;
        float impactTimer;
        Vector2 ripplePos;
        float rippleAge = 99f;
        Vector2 lokiPos;
        float lokiStrength;
        Vector2 lastPlayerPos;
        bool hasPlayerPos;

        bool lastReduced;
        bool hadImpact;
        bool hadLoki;
        bool settledRipple;

        public Vector2 CurrentWind { get; private set; }
        public float CurrentGust { get; private set; }
        public float ActiveImpactStrength => impactStrength;
        public float ActiveLokiResonance => lokiStrength;

        public void Configure(int chapter)
        {
            Active = this;
            ResetTransientGlobals();
            profile = DarklightGothicEclipseProfiles.ForChapter(chapter);
            Shader.SetGlobalFloat(BandStepsId, profile.BandSteps);
            Shader.SetGlobalFloat(RegionWetnessId, profile.Wetness);
            PushWind(0f);
        }

        public static void PulseImpact(Vector2 worldPos, float strength = 1f)
        {
            if (Active == null) return;
            Active.impactPos = worldPos;
            Active.impactStrength = Mathf.Clamp(Mathf.Max(Active.impactStrength, strength), 0f, 1.5f);
            Active.impactTimer = 0.28f;
            Active.ripplePos = worldPos;
            Active.rippleAge = 0f;
        }

        public static void SetLokiResonance(Vector2 worldPos, float strength)
        {
            if (Active == null) return;
            Active.lokiPos = worldPos;
            Active.lokiStrength = Mathf.Clamp01(strength);
        }

        public static void NotifyPlayerMove(Vector2 worldPos)
        {
            if (Active == null) return;
            if (!Active.hasPlayerPos)
            {
                Active.lastPlayerPos = worldPos;
                Active.hasPlayerPos = true;
                return;
            }
            if ((worldPos - Active.lastPlayerPos).sqrMagnitude > 0.14f)
            {
                Active.lastPlayerPos = worldPos;
                Active.ripplePos = worldPos;
                Active.rippleAge = 0f;
            }
        }

        void Update()
        {
            if (profile == null) return;
            float dt = Time.unscaledDeltaTime;
            bool reduced = DarklightCampaign.Instance?.ReducedFlashes == true;
            float t = reduced ? 0f : Time.unscaledTime;

            if (!reduced || !lastReduced)
            {
                PushWind(t);
                lastReduced = reduced;
            }

            if (impactTimer > 0f)
            {
                impactTimer = Mathf.Max(0f, impactTimer - dt);
                impactStrength = impactTimer / 0.28f;
                Shader.SetGlobalVector(ImpactPulseId, new Vector4(impactPos.x, impactPos.y, impactStrength*Mathf.Clamp01(DarklightSettings0662.Current.flashes), 1f));
                hadImpact = true;
            }
            else if (hadImpact)
            {
                impactStrength = 0f;
                Shader.SetGlobalVector(ImpactPulseId, new Vector4(impactPos.x, impactPos.y, 0f, 1f));
                hadImpact = false;
            }

            if (lokiStrength > 0.001f)
            {
                Shader.SetGlobalVector(LokiEmeraldId, new Vector4(lokiPos.x, lokiPos.y, reduced ? 0f : t, lokiStrength));
                hadLoki = true;
            }
            else if (hadLoki)
            {
                Shader.SetGlobalVector(LokiEmeraldId, new Vector4(lokiPos.x, lokiPos.y, 0f, 0f));
                hadLoki = false;
            }

            if (rippleAge < 1.8f)
            {
                rippleAge += dt;
                Shader.SetGlobalVector(WaterRippleId, new Vector4(ripplePos.x, ripplePos.y, rippleAge, profile.HasWater ? 1f : profile.Wetness));
                settledRipple = false;
            }
            else if (!settledRipple)
            {
                Shader.SetGlobalVector(WaterRippleId, new Vector4(ripplePos.x, ripplePos.y, rippleAge, profile.HasWater ? 1f : profile.Wetness));
                settledRipple = true;
            }
        }

        public void RefreshVideo() { if(profile!=null) PushWind(Time.unscaledTime); }
        void PushWind(float t)
        {
            if (profile == null) return;
            float gust = 1f + Mathf.Sin(t * 0.85f) * 0.35f * profile.GustStrength + Mathf.Sin(t * 2.13f + 0.7f) * 0.15f * profile.GustStrength;
            CurrentGust = gust;
            CurrentWind = DarklightSettings0662.Current.wind ? profile.WindDirection * (profile.WindSpeed * gust) : Vector2.zero;
            Shader.SetGlobalVector(GlobalWindId, new Vector4(CurrentWind.x, CurrentWind.y, t, DarklightSettings0662.Current.wind ? profile.WindSpeed : 0));
        }

        void ResetTransientGlobals()
        {
            impactStrength = impactTimer = lokiStrength = 0f;
            rippleAge = 99f;
            hasPlayerPos = hadImpact = hadLoki = settledRipple = false;
            Shader.SetGlobalVector(ImpactPulseId, Vector4.zero);
            Shader.SetGlobalVector(LokiEmeraldId, Vector4.zero);
            Shader.SetGlobalVector(WaterRippleId, new Vector4(0f, 0f, rippleAge, 0f));
        }

        void OnDestroy()
        {
            if (Active != this) return;
            ResetTransientGlobals();
            Active = null;
        }
    }
}
