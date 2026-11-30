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
