using UnityEngine;

namespace Darklight
{
    public sealed class DarklightActorIdle : MonoBehaviour
    {
        SpriteRenderer art;
        DarklightIdleMotion idle;
        void Awake() => art = GetComponent<SpriteRenderer>();

        void LateUpdate()
        {
            float dt = DarklightCombatLab.Instance?.CombatDelta ?? 0;
            idle.Present(art, true, dt, DarklightIdleMotion.Profile.Veteran);
        }
    }

    // Applied in vertex space around the existing foot anchor. The sprite, rendered
    // scale, sorting, collider and selection of authored animation frames stay intact.
    internal struct DarklightIdleMotion
    {
        internal enum Profile { Quiet, Fighter, Veteran, Archer, Sylvie, Hunter, Spectral, Armored, Boss, Rupture, Serafim, Arconte }

        static readonly int Breath = Shader.PropertyToID("_IdleBreath");
        MaterialPropertyBlock block;
        SpriteRenderer previous;
        float clock, blend;

        internal static float Weather
        {
            get
            {
                var atmosphere = DarklightAtmosphereController.Current;
                return atmosphere != null && atmosphere.isActiveAndEnabled && atmosphere.EffectsEnabled
                    ? atmosphere.Intensity : 0;
            }
        }

        internal static Vector2 Sample(Profile profile, float time, float weather)
        {
            // Period, vertical breath, lateral weight shift.
            Vector3 rhythm = profile switch
            {
                Profile.Fighter => new Vector3(3.4f, .013f, .005f),
                Profile.Veteran => new Vector3(4.7f, .008f, .003f),
                Profile.Archer => new Vector3(3.8f, .012f, .006f),
                Profile.Sylvie => new Vector3(4.1f, .010f, .009f),
                Profile.Hunter => new Vector3(2.3f, .019f, .013f),
                Profile.Spectral => new Vector3(5.4f, .008f, .017f),
                Profile.Armored => new Vector3(4.8f, .008f, .002f),
                Profile.Boss => new Vector3(3.9f, .013f, .004f),
                Profile.Rupture => new Vector3(2.8f, .016f, .007f),
                Profile.Serafim => new Vector3(4.4f, .009f, .002f),
                Profile.Arconte => new Vector3(5f, .008f, .003f),
                _ => new Vector3(4.4f, .010f, .005f)
            };
            float phase = (Mathf.PI * 2f) * (time / rhythm.x);
            // A longer exhalation on calm profiles. A second weight shift stays
            // out of phase with breathing, with less wind response under armour.
            float phrasing = profile switch
            {
                Profile.Hunter or Profile.Rupture => .22f,
                Profile.Veteran or Profile.Armored => .05f,
                Profile.Sylvie or Profile.Archer => .15f,
                _ => .10f
            };
            float breath = .5f - .5f * Mathf.Cos(phase + phrasing * (1-Mathf.Cos(phase)));
            float breeze = Mathf.Clamp01(weather) * (profile == Profile.Armored ? .001f : .003f);
            float lean = Mathf.Sin(.5f*phase) * (rhythm.z + breeze)
                + Mathf.Sin(phase*1.5f) * rhythm.z * phrasing;
            return new Vector2(lean, rhythm.y * breath);
        }

        internal void Present(SpriteRenderer art, bool idle, float delta, Profile profile)
        {
            if (art == null) return;
            if (previous != art)
            {
                previous = art;
                // Stable offset keeps adjacent actors from breathing in lockstep.
                Vector2 p = art.transform.position;
                clock = Mathf.Repeat(p.x * .73f + p.y * .69f, 5f);
                blend = 0;
            }
            if (idle)
            {
                clock += Mathf.Max(0, delta);
                blend = Mathf.MoveTowards(blend, 1, Mathf.Max(0, delta) / .26f);
            }
            else
            {
                if (blend == 0) return;
                blend = 0;
            }

            block ??= new MaterialPropertyBlock();
            art.GetPropertyBlock(block);
            Vector2 motion = Sample(profile, clock, Weather) * blend;
            block.SetVector(Breath, new Vector4(motion.x, motion.y, 0, 0));
            art.SetPropertyBlock(block);
        }
    }
}
