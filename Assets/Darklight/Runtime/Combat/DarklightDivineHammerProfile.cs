using UnityEngine;

namespace Darklight
{
    // Cosmetic-only profile: this sentinel is never written into weapon inventory or saves.
    public static class DarklightDivineHammerProfile
    {
        public const int WeaponIndex = -1;
        public const float OriginalAttackDuration = .80f;
        public static CombatLoadout Create()
        {
            var attack = ScriptableObject.CreateInstance<AttackDefinition>();
            attack.name = "DivineHammerHeavy";
            attack.displayName = "Golpe de Martelo";
            attack.animationKey = "DivineHammerHeavy";
            attack.kind = StrikeKind.Heavy;
            attack.startup = .28f; attack.active = .12f;
            attack.recovery = OriginalAttackDuration - attack.startup - attack.active;
            attack.damage = 36; attack.postureDamage = 3;
            attack.range = 1.8f; attack.angle = 110; attack.hitShape = HitShape.Sector;
            attack.hitPulses = 1; attack.knockback = .55f; attack.hitstop = .05f;
            attack.windupMove = .2f; attack.recoveryMove = .35f;
            attack.recoveryChainFraction = 1;
            attack.hitCancelFraction = attack.whiffCancelFraction = 1;
            return new CombatLoadout { weapon = WeaponIndex, lights = new[] { attack }, heavy = attack };
        }
    }
}
