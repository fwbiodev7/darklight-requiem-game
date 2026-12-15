using NUnit.Framework;
using UnityEngine;

namespace Darklight.Tests
{
    public sealed class DarklightLadyRefinement0381Tests
    {
        [Test]
        public void CanonicalWalkSpeedMatchesNormalReference()
        {
            Assert.That(DarklightMovementConfig.CanonicalWalkSpeed, Is.EqualTo(4.5f).Within(0.001f));
        }

        [Test]
        public void EightDirectionsMapDistinctlyInCharacterView()
        {
            Vector2[] dirs =
            {
                Vector2.down,
                new Vector2(-1, -1).normalized,
                Vector2.left,
                new Vector2(-1, 1).normalized,
                Vector2.up,
                new Vector2(1, 1).normalized,
                Vector2.right,
                new Vector2(1, -1).normalized
            };

            for (int i = 0; i < dirs.Length; i++)
            {
                Assert.That(dirs[i].magnitude, Is.EqualTo(1f).Within(0.001f));
                Assert.That(DarklightCharacterView.DirectionIndex(dirs[i]), Is.EqualTo(i));
            }
        }

        [Test]
        public void LadyRangedBrainFiresAutonomouslyAndRepositionsAndInterruptsOnHurt()
        {
            // Autonomous fire within range & clear sight
            var fireOut = DarklightLadyRangedBrain.Evaluate(new LadyRangedInput
            {
                self = Vector2.zero,
                player = new Vector2(-1f, 0f),
                target = new Vector2(4f, 0f),
                hasTarget = true,
                lineClear = true,
                targetReserved = false,
                cooldownReady = true,
                recentlyHurt = false,
                followDistance = DarklightLadyRangedBrain.DefaultFollowDistance,
                idealMin = DarklightLadyRangedBrain.DefaultIdealMin,
                idealMax = 4.32f,
                range = DarklightLadyRangedBrain.DefaultRange,
                flankSign = 1f
            });
            Assert.That(fireOut.state, Is.EqualTo(LadyRangedState.Fire));
            Assert.That(fireOut.fire, Is.True);

            // Reposition (Retreat) when enemy gets too close
            var retreatOut = DarklightLadyRangedBrain.Evaluate(new LadyRangedInput
            {
                self = Vector2.zero,
                player = new Vector2(-2f, 0f),
                target = new Vector2(1.5f, 0f),
                hasTarget = true,
                lineClear = true,
                cooldownReady = true,
                idealMin = DarklightLadyRangedBrain.DefaultIdealMin,
                idealMax = 4.32f,
                range = DarklightLadyRangedBrain.DefaultRange,
                flankSign = 1f
            });
            Assert.That(retreatOut.state, Is.EqualTo(LadyRangedState.Retreat));
            Assert.That(retreatOut.move.x, Is.LessThan(0f));

            // Interrupted when recentlyHurt
            var hurtOut = DarklightLadyRangedBrain.Evaluate(new LadyRangedInput
            {
                self = Vector2.zero,
                target = new Vector2(4f, 0f),
                hasTarget = true,
                lineClear = true,
                cooldownReady = true,
                recentlyHurt = true,
                idealMin = DarklightLadyRangedBrain.DefaultIdealMin,
                idealMax = 4.32f,
                range = DarklightLadyRangedBrain.DefaultRange,
                flankSign = 1f
            });
            Assert.That(hurtOut.state, Is.EqualTo(LadyRangedState.Staggered));
            Assert.That(hurtOut.fire, Is.False);
        }
    }
}
