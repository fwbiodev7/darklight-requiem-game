using NUnit.Framework;
using UnityEngine;

namespace Darklight.Tests
{
    public sealed class DarklightTemporalTrailTests
    {
        GameObject actor;
        GameObject effect;
        SpriteRenderer sprite;
        DarklightCombatTrail trail;
        CombatModel model;
        AttackDefinition attack;

        [SetUp]
        public void SetUp()
        {
            actor = new GameObject("Temporal test actor");
            sprite = actor.AddComponent<SpriteRenderer>();
            effect = new GameObject("Temporal test effect");
            trail = effect.AddComponent<DarklightCombatTrail>();
            model = new CombatModel(new CombatLoadout());
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(effect.GetComponent<MeshFilter>()?.sharedMesh);
            Object.DestroyImmediate(effect);
            Object.DestroyImmediate(actor);
            if (attack != null) Object.DestroyImmediate(attack);
        }

        void BeginSwordAttack(Vector2 direction)
        {
            if (attack == null)
            {
                attack = ScriptableObject.CreateInstance<AttackDefinition>();
                attack.kind = StrikeKind.Light;
                attack.startup = .1f;
                attack.active = .1f;
                attack.recovery = .2f;
            }
            model = new CombatModel(new CombatLoadout { lights = new[] { attack } });
            model.TriggerAttack(attack, direction);
        }

        int PresentSword(Vector3? tip)
        {
            trail.Present(sprite, 0, model, 1, true, tip);
            var mesh = effect.GetComponent<MeshFilter>().sharedMesh;
            Assert.That(effect.GetComponent<MeshRenderer>().enabled, Is.EqualTo(mesh.vertexCount > 0));
            return mesh.vertexCount;
        }

        [Test]
        public void BladeTrailEndsAtRecoveryInEightDirections()
        {
            for (int dir = 0; dir < 8; dir++)
            {
                Vector2 direction = Quaternion.Euler(0, 0, dir * 45) * Vector2.down;
                BeginSwordAttack(direction);
                Assert.That(PresentSword(-direction), Is.Zero, $"Windup dir {dir}");
                model.Tick(.15f, default);
                Assert.That(PresentSword(direction), Is.GreaterThan(12), $"Contact dir {dir}");
                model.Tick(.12f, default);
                Assert.That(model.ActiveThisTick, Is.True, $"Last contact dir {dir}");
                Assert.That(PresentSword(direction), Is.GreaterThan(0));
                model.Tick(.01f, default);
                Assert.That(model.State, Is.EqualTo(CombatState.Attack));
                Assert.That(model.ActiveThisTick, Is.False);
                Assert.That(PresentSword(direction), Is.Zero, $"Recovery dir {dir}");
            }
        }

        [Test]
        public void BladeTrailCannotBridgeAMissingAnchorOrASuccessiveAttack()
        {
            BeginSwordAttack(Vector2.down);
            PresentSword(Vector3.left);
            model.Tick(.12f, default);
            Assert.That(PresentSword(Vector3.right), Is.GreaterThan(12));
            Assert.That(PresentSword(null), Is.Zero);
            Assert.That(PresentSword(Vector3.up), Is.EqualTo(12));

            model.Hurt();
            trail.Present(sprite, 0, model, 1, true, Vector3.up);
            model.Tick(.19f, default);
            model.TriggerAttack(attack, Vector2.right);
            model.Tick(.12f, default);
            Assert.That(PresentSword(Vector3.left), Is.EqualTo(12));
        }

        [Test]
        public void SweepRetainsTheContactFromATickThatEndsTheAttack()
        {
            BeginSwordAttack(Vector2.down);
            Assert.That(PresentSword(Vector3.left), Is.Zero);
            model.Tick(.5f, default);
            Assert.That(model.State, Is.EqualTo(CombatState.Neutral));
            Assert.That(model.ActiveThisTick, Is.True);
            Assert.That(PresentSword(Vector3.right), Is.GreaterThan(12));
            model.Tick(.01f, default);
            Assert.That(PresentSword(Vector3.right), Is.Zero);
        }

        [Test]
        public void GuardUsesExistingMeshInEightDirectionsAndClearsWhenDisabled()
        {
            Mesh previous = null;
            for (int i = 0; i < 8; i++)
            {
                model = new CombatModel(new CombatLoadout());
                Vector2 direction = Quaternion.Euler(0, 0, 45 * i) * Vector2.down;
                model.Tick(.02f, new CombatInput { move = direction, parryPressed = true });
                Assert.That(model.State, Is.EqualTo(CombatState.Parry));
                trail.Present(sprite, 0, model, 0, true);
                var renderer = effect.GetComponent<MeshRenderer>();
                var mesh = effect.GetComponent<MeshFilter>().sharedMesh;
                Assert.That(renderer.enabled, Is.True);
                Assert.That(mesh.vertexCount, Is.InRange(100, 2048));
                if (previous != null) Assert.That(mesh, Is.SameAs(previous));
                previous = mesh;
            }
            trail.Present(sprite, 0, model, 0);
            Assert.That(effect.GetComponent<MeshRenderer>().enabled, Is.False);
        }

        [Test]
        public void GuardContactAddsFilamentsWithoutChangingCombatState()
        {
            model.Tick(.02f, new CombatInput { parryPressed = true });
            trail.Present(sprite, 0, model, 0, true);
            var mesh = effect.GetComponent<MeshFilter>().sharedMesh;
            int before = mesh.vertexCount;
            trail.QueueTemporalParry(new Vector2(.18f, .36f), Vector2.up);
            trail.Present(sprite, 0, model, 0, true);
            Assert.That(mesh.vertexCount, Is.GreaterThan(before));
            Assert.That(model.StateTime, Is.EqualTo(0));
            Assert.That(model.PerfectParry, Is.True);
        }

        [Test]
        public void DodgeStartsVisibleTrailOnFirstTickAndTracksEightDirections()
        {
            for (int i = 0; i < 8; i++)
            {
                model = new CombatModel(new CombatLoadout());
                Vector2 direction = Quaternion.Euler(0, 0, 45 * i) * Vector2.down;
                model.Tick(.02f, new CombatInput { move = direction, dodgePressed = true });
                Assert.That(model.State, Is.EqualTo(CombatState.Dodge));
                trail.Present(sprite, 0, model, 0, true);
                var renderer = effect.GetComponent<MeshRenderer>();
                var mesh = effect.GetComponent<MeshFilter>().sharedMesh;
                Assert.That(renderer.enabled, Is.True, $"Dodge trail must be visible on first frame for dir {i}");
                Assert.That(mesh.vertexCount, Is.GreaterThan(0), $"Dodge trail mesh must have vertices on first frame for dir {i}");
            }
        }
    }
}
