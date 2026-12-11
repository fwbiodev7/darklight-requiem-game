using System;

namespace Darklight.Tests.EndToEnd
{
    // Pure candidate selection. The caller must validate standing room, attack sightline and physical route.
    public static class DarklightEndToEndCombatApproach
    {
        static readonly float[] Angles = { 0, 30, -30, 60, -60, 90, -90, 120, -120, 150, -150, 180 };
        static readonly float[] Rings = { .82f, .55f };
        public static bool TrySelect(float playerX, float playerY, float enemyX, float enemyY, float attackRange,
            Func<float, float, bool> reachableAttackPosition, out float selectedX, out float selectedY)
        {
            selectedX = selectedY = 0;
            if (reachableAttackPosition == null) throw new ArgumentNullException(nameof(reachableAttackPosition));
            if (!Finite(playerX) || !Finite(playerY) || !Finite(enemyX) || !Finite(enemyY) ||
                !Finite(attackRange) || attackRange <= 0) return false;
            double direction = Math.Atan2(playerY - enemyY, playerX - enemyX);
            foreach (float ring in Rings)
                foreach (float offset in Angles)
                {
                    double angle = direction + offset * Math.PI / 180;
                    float x = enemyX + (float)Math.Cos(angle) * attackRange * ring;
                    float y = enemyY + (float)Math.Sin(angle) * attackRange * ring;
                    if (!reachableAttackPosition(x, y)) continue;
                    selectedX = x; selectedY = y;
                    return true;
                }
            return false;
        }

        static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}

