using System.Collections.Generic;
using UnityEngine;

namespace Darklight
{
    static class DarklightCastActionFrames
    {
        const string ResourcesPath = "Darklight/OfficialCast/CastActions/";
        static readonly string[] Directions = { "S", "SW", "W", "NW", "N", "NE", "E", "SE" };
        static readonly string[] SheetBearings = { "S-E-N", "SW-W-NW", "SE-NE" };
        static readonly Dictionary<string, Dictionary<string, Sprite>> Clips = new();
        public const float FallFrameTime = .112f;

        // These two approved action sheets contain S/E/N only. Keep missing
        // bearings on an authored whole figure instead of mirroring the weapon.
        public static Sprite GetCampaignBoss(string character, string action, int direction, int phase)
        {
            var sprite = Get(character, action, direction, phase);
            if (sprite != null) return sprite;
            int bearing = direction == 3 || direction == 5 ? 4 : 0;
            return Get(character, action, bearing, phase);
        }

        public static int EnemyAttackPhase(bool preparing, float remaining, float preparation,
            float impact, float recovery)
        {
            if (preparing) return remaining > preparation * .64f ? 0 : 1;
            if (remaining > recovery) return 2;
            return remaining > recovery * .58f ? 3 : 4;
        }

        public static Sprite Get(string character, string action, int direction, int phase)
        {
            string prefix = $"{character}_{action}";
            string bearing = Directions[direction];
            if (!Clips.TryGetValue(prefix, out var frames))
            {
                frames = new Dictionary<string, Sprite>();
                // Which bearings a character was authored at is a property of the sheets, not of the
                // character name: every candidate sheet is read and the missing ones simply add nothing.
                foreach (string directions in SheetBearings)
                    foreach (var sprite in Resources.LoadAll<Sprite>(ResourcesPath + prefix + "_" + directions))
                        frames[sprite.name] = sprite;
                Clips.Add(prefix, frames);
            }
            frames.TryGetValue($"{prefix}_{bearing}_{phase}", out var result);
            return result;
        }

        public static int AttackPhase(CombatModel model, AttackDefinition attack)
        {
            if (model.ActiveThisTick) return 2;
            var elapsed = model.StateTime;
            if (elapsed < attack.startup) return elapsed < attack.startup * .36f ? 0 : 1;
            return elapsed < attack.startup + attack.active + attack.recovery * .42f ? 3 : 4;
        }

        public static int FallPhase(float elapsed) => Mathf.Clamp((int)(elapsed / FallFrameTime), 0, 4);
    }
}
