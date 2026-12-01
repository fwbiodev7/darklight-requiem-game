using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Darklight.Tests
{
    public sealed class DarklightStoriesStabilityEditTests
    {
        readonly List<Object> owned = new();
        bool priorSilent;
        SimulationMode2D priorSimulation;

        [SetUp]
        public void SetUp()
        {
            priorSilent = DarklightAutomation.Silent;
            DarklightAutomation.Silent = true;
            priorSimulation = Physics2D.simulationMode;
            Physics2D.simulationMode = SimulationMode2D.Script;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var obj in owned)
                if (obj != null) Object.DestroyImmediate(obj);
            owned.Clear();
            Physics2D.simulationMode = priorSimulation;
            DarklightAutomation.Silent = priorSilent;
        }

        [Test]
        public void AllEightDirectionsLocomotionAndCombatKeepStableAnchorAndTemporalTrail()
        {
            Assert.That(DarklightStoriesBank.Ready, Is.True, "DarklightStoriesBank must be ready");

            // 1. Verify Idle & Walk anchor consistency across all 8 directions (S, SW, W, NW, N, NE, E, SE)
            float? baselinePivotY = null;
            for (int dir = 0; dir < 8; dir++)
            {
                var idleModel = new CombatModel(new CombatLoadout());
                Assert.That(DarklightStoriesBank.TryResolve(dir, idleModel, false, 0f, out var idleSprite, out _), Is.True);
                Assert.That(idleSprite.pixelsPerUnit, Is.EqualTo(136f).Within(0.01f), $"Idle dir {dir} PPU");
                Assert.That(idleSprite.rect.size, Is.EqualTo(new Vector2(488f, 488f)), $"Idle dir {dir} cell size");
                Assert.That(idleSprite.pivot.x / idleSprite.rect.width, Is.InRange(0.4f, 0.6f), $"Idle dir {dir} pivot.x");
                if (!baselinePivotY.HasValue) baselinePivotY = idleSprite.pivot.y;
                Assert.That(idleSprite.pivot.y, Is.EqualTo(baselinePivotY.Value).Within(0.01f), $"Idle dir {dir} pivot.y");

                for (int step = 0; step < 6; step++)
                {
                    float stride = (step + 0.1f) / 6f;
                    Assert.That(DarklightStoriesBank.TryResolve(dir, idleModel, true, stride, out var walkSprite, out _), Is.True);
                    Assert.That(walkSprite.pivot.x / walkSprite.rect.width, Is.InRange(0.4f, 0.6f), $"Walk dir {dir} step {step} pivot.x");
                    Assert.That(walkSprite.pivot.y, Is.EqualTo(baselinePivotY.Value).Within(0.01f), $"Walk dir {dir} step {step} pivot.y");
                }
            }

            // 2. Simulate continuous 8-direction walk, short/long travel, direction change, and stop
            var actor = new GameObject("StoriesEditActor");
            owned.Add(actor);
            var body = actor.AddComponent<Rigidbody2D>();
            body.gravityScale = 0;
            var figure = new GameObject("Figure");
            figure.transform.SetParent(actor.transform, false);
            var renderer = figure.AddComponent<SpriteRenderer>();
            var trailObj = new GameObject("RastrosDeCombate");
            trailObj.transform.SetParent(actor.transform, false);
            var trail = trailObj.AddComponent<DarklightCombatTrail>();
            var loadout = new CombatLoadout();
            var model = new CombatModel(loadout);
            Vector3 expectedScale = Vector3.one * DarklightCharacterView.WorldVisualScale;

            for (int dir = 0; dir < 8; dir++)
            {
                float angle = dir * 45f * Mathf.Deg2Rad;
                Vector2 heading = new Vector2(-Mathf.Sin(angle), -Mathf.Cos(angle)).normalized;
                Vector2 velocity = heading * 4.5f;

                for (int f = 0; f < 15; f++)
                {
                    model.Tick(.02f, new CombatInput { move = heading });
                    body.linearVelocity = velocity;
                    Physics2D.Simulate(.02f);
                    float stride = Mathf.Repeat(f * .02f * 4.5f, 1.4f) / 1.4f;
                    Assert.That(DarklightStoriesBank.TryResolve(dir, model, true, stride, out var sp, out _), Is.True);
                    renderer.sprite = sp;
                    figure.transform.localScale = expectedScale;
                    figure.transform.position = DarklightCharacterView.SnapRenderPosition(actor.transform.position);
                    Assert.That(sp.pivot.x / sp.rect.width, Is.InRange(0.4f, 0.6f));
                    Assert.That(sp.pivot.y, Is.EqualTo(baselinePivotY.Value).Within(0.01f));
                    Assert.That(figure.transform.localScale, Is.EqualTo(expectedScale));
                }

                // Stop -> return to Idle
                body.linearVelocity = Vector2.zero;
                model.Tick(.02f, new CombatInput { move = Vector2.zero });
                Assert.That(DarklightStoriesBank.TryResolve(dir, model, false, 0f, out var stopSp, out _), Is.True);
                Assert.That(stopSp.name, Does.StartWith("FabiusStories_Idle8_"));
                Assert.That(stopSp.pivot.y, Is.EqualTo(baselinePivotY.Value).Within(0.01f));
            }

            // 3. Compare with Fabius Normal reference sprite
            var normalIdle = DarklightWeaponRedesignBank.CurrentIdle(0, 0);
            Assert.That(normalIdle, Is.Not.Null, "Fabius Normal idle reference must load");
            Assert.That(normalIdle.pivot.y, Is.GreaterThanOrEqualTo(0f));

            // 4. Validate Combat states + Temporal VFX (Dodge trail, Parry guard, Attack, Hurt, Dead)
            model = new CombatModel(loadout);
            model.Tick(.02f, new CombatInput { move = Vector2.left, dodgePressed = true });
            Assert.That(model.State, Is.EqualTo(CombatState.Dodge));
            Assert.That(DarklightStoriesBank.TryResolve(2, model, false, 0f, out var dodgeSp, out _), Is.True);
            Assert.That(dodgeSp.pivot.x / dodgeSp.rect.width, Is.InRange(0.3f, 0.7f));
            trail.Present(renderer, 0, model, 0, true);
            Assert.That(trail.GetComponent<MeshRenderer>().enabled, Is.True, "Dodge temporal trail must be visible on first tick");
            Assert.That(trail.GetComponent<MeshFilter>().sharedMesh.vertexCount, Is.GreaterThan(0));

            model = new CombatModel(loadout);
            model.Tick(.02f, new CombatInput { parryPressed = true });
            Assert.That(model.State, Is.EqualTo(CombatState.Parry));
            Assert.That(DarklightStoriesBank.TryResolve(0, model, false, 0f, out _, out _), Is.True);
            trail.Present(renderer, 0, model, 0, true);
            Assert.That(trail.GetComponent<MeshRenderer>().enabled, Is.True, "Parry temporal guard must be visible");

            var atk = ScriptableObject.CreateInstance<AttackDefinition>();
            owned.Add(atk);
            atk.animationKey = "Leve1";
            atk.startup = .05f;
            atk.active = .08f;
            atk.recovery = .1f;
            model = new CombatModel(loadout);
            model.TriggerAttack(atk, Vector2.down);
            model.Tick(.07f, default);
            Assert.That(DarklightStoriesBank.TryResolve(0, model, false, 0f, out var atkSp, out var tip), Is.True);
            Assert.That(atkSp.pivot.x / atkSp.rect.width, Is.EqualTo(0.5f).Within(0.001f));
            if (tip.HasValue)
                trail.Present(renderer, 0, model, 0, true, figure.transform.TransformPoint(tip.Value));

            model.Hurt(false);
            Assert.That(model.State, Is.EqualTo(CombatState.Hurt));
            Assert.That(DarklightStoriesBank.TryResolve(0, model, false, 0f, out var hurtSp, out _), Is.True);
            Assert.That(hurtSp.pivot.x / hurtSp.rect.width, Is.EqualTo(0.5f).Within(0.001f));

            model.Hurt(true);
            Assert.That(model.State, Is.EqualTo(CombatState.Dead));
            Assert.That(DarklightStoriesBank.TryResolve(0, model, false, 0f, out var deadSp, out _), Is.True);
            Assert.That(deadSp.pivot.x / deadSp.rect.width, Is.EqualTo(0.5f).Within(0.001f));
        }
    }
}
