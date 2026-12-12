using Darklight;
using NUnit.Framework;
using UnityEngine;

namespace Darklight.Tests
{
    /// <summary>
    /// The ranged ally's tactics are a pure function, so every rule the player can feel
    /// (distance band, retreat, flanking, fair fire window) is asserted here instead of in PlayMode.
    /// </summary>
    public sealed class DarklightLadyRangedBrainTests
    {
        static LadyRangedInput Input(float targetDistance, bool lineClear = true, bool cooldownReady = true,
            bool targetReserved = false, bool recentlyHurt = false, bool hasTarget = true, float flankSign = 1f)
        {
            return new LadyRangedInput
            {
                self = Vector2.zero,
                player = Vector2.zero,
                target = Vector2.right * targetDistance,
                hasTarget = hasTarget,
                lineClear = lineClear,
                targetReserved = targetReserved,
                cooldownReady = cooldownReady,
                recentlyHurt = recentlyHurt,
                followDistance = DarklightLadyRangedBrain.DefaultFollowDistance,
                idealMin = DarklightLadyRangedBrain.DefaultIdealMin,
                idealMax = DarklightLadyRangedBrain.DefaultIdealMax,
                range = DarklightLadyRangedBrain.DefaultRange,
                flankSign = flankSign
            };
        }

        [Test]
        public void FiresInsideTheBandWithClearSightAndReadyCooldown()
        {
            var output = DarklightLadyRangedBrain.Evaluate(Input(4f));
            Assert.That(output.fire, Is.True);
            Assert.That(output.state, Is.EqualTo(LadyRangedState.Fire));
        }

        [Test]
        public void DoesNotFireAtATargetThePlayerAlreadyCommittedTo()
        {
            var output = DarklightLadyRangedBrain.Evaluate(Input(4f, targetReserved: true));
            Assert.That(output.fire, Is.False);
            Assert.That(output.state, Is.EqualTo(LadyRangedState.Hold));
        }

        [Test]
        public void DoesNotFireWithoutLineOfSightAndFlanksInsteadOfWalkingIntoTheObstacle()
        {
            var output = DarklightLadyRangedBrain.Evaluate(Input(4f, lineClear: false));
            Assert.That(output.fire, Is.False);
            Assert.That(output.state, Is.EqualTo(LadyRangedState.Flank));
            // Perpendicular to the target, not toward it.
            Assert.That(Vector2.Dot(output.move, Vector2.right), Is.EqualTo(0f).Within(0.001f));
            Assert.That(Mathf.Abs(output.move.y), Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void FlankSideFollowsTheCallersSignSoSheDoesNotJitter()
        {
            var positive = DarklightLadyRangedBrain.Evaluate(Input(4f, lineClear: false, flankSign: 1f));
            var negative = DarklightLadyRangedBrain.Evaluate(Input(4f, lineClear: false, flankSign: -1f));
            Assert.That(positive.move.y, Is.GreaterThan(0f));
            Assert.That(negative.move.y, Is.LessThan(0f));
        }

        [Test]
        public void RetreatsWhenTheTargetClosesInsideTheMinimum()
        {
            var output = DarklightLadyRangedBrain.Evaluate(Input(1.5f));
            Assert.That(output.state, Is.EqualTo(LadyRangedState.Retreat));
            Assert.That(output.fire, Is.False);
            Assert.That(output.move.x, Is.LessThan(0f)); // away from a target on +X
        }

        [Test]
        public void AdvancesWhenTheTargetIsBeyondTheMaximum()
        {
            var output = DarklightLadyRangedBrain.Evaluate(Input(8f));
            Assert.That(output.state, Is.EqualTo(LadyRangedState.Advance));
            Assert.That(output.fire, Is.False);
            Assert.That(output.move.x, Is.GreaterThan(0f));
        }

        [Test]
        public void HoldsGroundInsideTheBandWhileTheCooldownRuns()
        {
            var output = DarklightLadyRangedBrain.Evaluate(Input(4f, cooldownReady: false));
            Assert.That(output.state, Is.EqualTo(LadyRangedState.Hold));
            Assert.That(output.fire, Is.False);
            Assert.That(output.move, Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void DamageInterruptsTheShotAndPushesHerAway()
        {
            var output = DarklightLadyRangedBrain.Evaluate(Input(4f, recentlyHurt: true));
            Assert.That(output.state, Is.EqualTo(LadyRangedState.Staggered));
            Assert.That(output.fire, Is.False);
            Assert.That(output.move.x, Is.LessThan(0f));
        }

        [Test]
        public void WithoutATargetSheKeepsCloseToFabius()
        {
            var input = Input(0f, hasTarget: false);
            input.player = new Vector2(5f, 0f);
            var output = DarklightLadyRangedBrain.Evaluate(input);
            Assert.That(output.state, Is.EqualTo(LadyRangedState.FollowPlayer));
            Assert.That(output.move.x, Is.GreaterThan(0f));

            input.player = new Vector2(1f, 0f); // already inside the follow distance
            output = DarklightLadyRangedBrain.Evaluate(input);
            Assert.That(output.state, Is.EqualTo(LadyRangedState.Hold));
        }

        [Test]
        public void NeverFiresBeyondItsOwnRange()
        {
            var input = Input(4f);
            input.range = 3f; // in band but out of reach
            var output = DarklightLadyRangedBrain.Evaluate(input);
            Assert.That(output.fire, Is.False);
        }

        [Test]
        public void StepsAsideInsteadOfFiringWhileAShotIsOnCourse()
        {
            var input = Input(4f);
            input.dodgeStep = new Vector2(0f, 2f); // validated by the caller against walls
            var output = DarklightLadyRangedBrain.Evaluate(input);
            Assert.That(output.state, Is.EqualTo(LadyRangedState.Dodge));
            Assert.That(output.fire, Is.False, "An arrow already in the air outranks the next shot.");
            Assert.That(output.move.x, Is.EqualTo(0f).Within(.001f));
            Assert.That(output.move.y, Is.EqualTo(1f).Within(.001f));
        }

        [Test]
        public void BeingHurtOutranksDodgingSoSheNeverStepsIntoTheSameShotTwice()
        {
            var input = Input(4f, recentlyHurt: true);
            input.dodgeStep = Vector2.up;
            var output = DarklightLadyRangedBrain.Evaluate(input);
            Assert.That(output.state, Is.EqualTo(LadyRangedState.Staggered));
        }

        [Test]
        public void WithoutASafeStepHerTacticsStayExactlyAsBefore()
        {
            var withZero = DarklightLadyRangedBrain.Evaluate(Input(4f));
            Assert.That(withZero.state, Is.EqualTo(LadyRangedState.Fire));
            Assert.That(withZero.fire, Is.True);
            var input = Input(4f);
            input.dodgeStep = Vector2.zero;
            Assert.That(DarklightLadyRangedBrain.Evaluate(input).state, Is.EqualTo(LadyRangedState.Fire));
        }

        [Test]
        public void DodgingAlsoWorksWithoutATargetSoAShotNeverFreezesHer()
        {
            var input = Input(0f, hasTarget: false);
            input.dodgeStep = Vector2.right;
            var output = DarklightLadyRangedBrain.Evaluate(input);
            Assert.That(output.state, Is.EqualTo(LadyRangedState.Dodge));
        }
    }
}
