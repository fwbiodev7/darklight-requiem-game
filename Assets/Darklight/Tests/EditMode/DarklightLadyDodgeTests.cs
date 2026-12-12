using Darklight;
using NUnit.Framework;
using UnityEngine;

namespace Darklight.Tests
{
    /// <summary>
    /// The archer's side step is decided by a pure function that receives the wall test as a
    /// delegate, so "does she dodge into geometry?" is answered here without a scene or a body.
    /// </summary>
    public sealed class DarklightLadyDodgeTests
    {
        static readonly System.Func<Vector2, Vector2, bool> Open = (_, _) => true;
        static readonly System.Func<Vector2, Vector2, bool> Blocked = (_, _) => false;

        [Test]
        public void StepsPerpendicularToTheShotOnTheSideSheAlreadyOccupies()
        {
            // Arrow travels +X along y = 0; she stands above the line, so the step must stay above it.
            var chosen = DarklightLadyDodge.TryStep(new Vector2(2f, .4f), Vector2.zero, Vector2.right,
                1f, 1.2f, Open, out var step);
            Assert.That(chosen, Is.True);
            Assert.That(step.x, Is.EqualTo(0f).Within(.001f));
            Assert.That(step.y, Is.EqualTo(1f).Within(.001f));
        }

        [Test]
        public void UsesThePreferredSideWhenThePathIsExactlyOnHer()
        {
            var above = DarklightLadyDodge.TryStep(new Vector2(2f, 0f), Vector2.zero, Vector2.right, 1f, 1.2f, Open, out var up);
            var below = DarklightLadyDodge.TryStep(new Vector2(2f, 0f), Vector2.zero, Vector2.right, -1f, 1.2f, Open, out var down);
            Assert.That(above, Is.True);
            Assert.That(below, Is.True);
            Assert.That(up.y, Is.EqualTo(1f).Within(.001f));
            Assert.That(down.y, Is.EqualTo(-1f).Within(.001f));
        }

        [Test]
        public void FlipsToTheOtherSideWhenThePreferredOneIsAWall()
        {
            // Block everything to +Y only.
            bool Clear(Vector2 from, Vector2 to) => to.y <= from.y;
            var chosen = DarklightLadyDodge.TryStep(new Vector2(2f, .4f), Vector2.zero, Vector2.right,
                1f, 1.2f, Clear, out var step);
            Assert.That(chosen, Is.True);
            Assert.That(step.y, Is.EqualTo(-1f).Within(.001f));
        }

        [Test]
        public void RefusesToMoveWhenBothSidesAreWalls()
        {
            var chosen = DarklightLadyDodge.TryStep(new Vector2(2f, 0f), Vector2.zero, Vector2.right,
                1f, 1.2f, Blocked, out var step);
            Assert.That(chosen, Is.False);
            Assert.That(step, Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void IgnoresAShotWithNoDirection()
        {
            Assert.That(DarklightLadyDodge.TryStep(Vector2.zero, Vector2.zero, Vector2.zero, 1f, 1.2f, Open, out _), Is.False);
        }

        [Test]
        public void StepLengthIsTheConfiguredReach()
        {
            Assert.That(DarklightLadyDodge.TryStep(Vector2.zero, Vector2.zero, Vector2.up, 1f, 3f,
                (from, to) => Mathf.Abs(Vector2.Distance(from, to) - 3f) < .001f, out _), Is.True);
        }
    }
}
