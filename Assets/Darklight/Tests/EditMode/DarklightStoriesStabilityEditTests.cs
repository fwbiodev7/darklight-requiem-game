using System.Collections.Generic;
using System.Reflection;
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

        [TestCase(0, "S")]
        [TestCase(1, "SW")]
        [TestCase(2, "W")]
        [TestCase(3, "NW")]
        [TestCase(4, "N")]
        [TestCase(5, "NE")]
        [TestCase(6, "E")]
        [TestCase(7, "SE")]
        public void UltimateLokiUsesMysticWalkAndPhaseAlignedSpecial(int direction, string suffix)
        {
            Assert.That(DarklightStoriesBank.HasFormPilot(2), Is.True);
            Assert.That(DarklightStoriesBank.TryFormLocomotion(2, direction, false, 0, out var idle), Is.True);
            for (int frame = 0; frame < 8; frame++)
            {
                Assert.That(DarklightStoriesBank.TryFormLocomotion(2, direction, true, (frame + .5f) / 8, out var walk), Is.True);
                Assert.That(walk.name, Is.EqualTo($"FabiusStoriesV3_UltimateLoki_Walk_{suffix}_{frame}"));
                Assert.That(walk.pivot.y / walk.pixelsPerUnit, Is.EqualTo(idle.pivot.y / idle.pixelsPerUnit).Within(.01f));
                Assert.That(walk.texture.filterMode, Is.EqualTo(FilterMode.Point));
            }

            var special = ScriptableObject.CreateInstance<AttackDefinition>();
            owned.Add(special);
            special.kind = StrikeKind.WeaponSpecial;
            special.animationKey = "Pesado";
            special.startup = .16f;
            special.active = .22f;
            special.recovery = .30f;
            var model = new CombatModel(new CombatLoadout { weaponSpecial = special }) { FormStyle = 2 };
            model.Tick(.01f, new CombatInput { weaponSpecialPressed = true });
            for (int step = 0; step < 8; step++) model.Tick(.025f, default);
            Assert.That(model.Attack, Is.SameAs(special));
            Assert.That(DarklightStoriesBank.TryResolveFormAction(2, direction, model, out var impact, out _, 0), Is.True);
            Assert.That(impact.texture.name, Is.EqualTo($"FabiusStoriesV3_UltimateLoki_TimeSeverance_{suffix}"));
            Assert.That(impact.name, Does.EndWith("_4"));
        }

        [Test]
        public void ChargedReleaseKeepsTheMysticBodyThroughContactAndRecovery()
        {
            var charged = ScriptableObject.CreateInstance<AttackDefinition>();
            owned.Add(charged);
            charged.kind = StrikeKind.Charged;
            charged.chargeSeconds = .12f;
            charged.startup = .16f;
            charged.active = .22f;
            charged.recovery = .30f;
            for (int direction = 0; direction < 8; direction++)
            {
                var model = new CombatModel(new CombatLoadout { heavy = charged, charged = charged }) { FormStyle = 2 };
                model.Tick(.01f, new CombatInput { heavyPressed = true, heavyHeld = true });
                for (int t = 0; t < 8; t++) model.Tick(.025f, new CombatInput { heavyHeld = true });
                Assert.That(DarklightStoriesBank.TryResolveFormAction(2, direction, model, out var hold, out _, 0), Is.True);
                Assert.That(hold, Is.Not.Null);
                model.Tick(.01f, new CombatInput { heavyReleased = true });
                Assert.That(model.Attack, Is.SameAs(charged));
                bool impact = false;
                for (int t = 0; t < 40 && model.State == CombatState.Attack; t++)
                {
                    Assert.That(DarklightStoriesBank.TryResolveFormAction(2, direction, model, out var pose, out _, 0), Is.True);
                    Assert.That(pose.texture.name, Does.EndWith("TimeSeverance_" + DarklightCastArtContract.AllDirections[direction]));
                    if (model.ActiveThisTick) { impact = true; Assert.That(pose.name, Does.EndWith("_4")); }
                    model.Tick(.025f, default);
                }
                Assert.That(impact, Is.True);
                Assert.That(model.State, Is.EqualTo(CombatState.Neutral));
            }
        }

        [TestCase(0, "S")]
        [TestCase(1, "SW")]
        [TestCase(2, "W")]
        [TestCase(3, "NW")]
        [TestCase(4, "N")]
        [TestCase(5, "NE")]
        [TestCase(6, "E")]
        [TestCase(7, "SE")]
        public void UltimateLokiHeavyInputUsesMysticContactWithoutLightBladeFallback(int direction, string suffix)
        {
            var heavy = ScriptableObject.CreateInstance<AttackDefinition>();
            owned.Add(heavy);
            heavy.kind = StrikeKind.Heavy;
            heavy.animationKey = "Pesado";
            heavy.startup = .16f;
            heavy.active = .22f;
            heavy.recovery = .30f;
            var model = new CombatModel(new CombatLoadout { heavy = heavy }) { FormStyle = 2 };
            model.Tick(.01f, new CombatInput { heavyPressed = true, heavyHeld = true });
            Assert.That(model.State, Is.EqualTo(CombatState.Charging));
            model.Tick(.01f, new CombatInput { heavyReleased = true });
            for (int step = 0; step < 8; step++) model.Tick(.025f, default);

            Assert.That(model.Attack, Is.SameAs(heavy));
            Assert.That(DarklightStoriesBank.TryResolveFormAction(2, direction, model, out var impact, out _, 0), Is.True);
            Assert.That(impact.texture.name, Is.EqualTo($"FabiusStoriesV3_UltimateLoki_TimeSeverance_{suffix}"));
            Assert.That(impact.name, Does.EndWith("_4"));

            // The new clip has no authored blade segment; its Heavy profile owns the sweep.
            var segmentLookup = typeof(DarklightStoriesBank).GetMethod("TryGetActiveBladeSegment",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(segmentLookup, Is.Not.Null);
            var arguments = new object[] { 2, direction, model, Vector2.zero, Vector2.zero };
            Assert.That((bool)segmentLookup.Invoke(null, arguments), Is.False,
                "Mystic Heavy must not borrow the old Leve1 blade segment.");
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
                Assert.That(idleSprite.pixelsPerUnit, Is.EqualTo(idleSprite.name.StartsWith("FabiusStoriesV3_") ? 272f : 136f).Within(0.01f), $"Idle dir {dir} PPU");
                Assert.That(idleSprite.rect.size / idleSprite.pixelsPerUnit, Is.EqualTo(Vector2.one * (488f / 136f)), $"Idle dir {dir} cell size");
                Assert.That(idleSprite.pivot.x / idleSprite.rect.width, Is.InRange(0.4f, 0.6f), $"Idle dir {dir} pivot.x");
                if (!baselinePivotY.HasValue) baselinePivotY = idleSprite.pivot.y / idleSprite.pixelsPerUnit;
                Assert.That(idleSprite.pivot.y / idleSprite.pixelsPerUnit, Is.EqualTo(baselinePivotY.Value).Within(0.01f), $"Idle dir {dir} pivot.y");

                for (int step = 0; step < 6; step++)
                {
                    float stride = (step + 0.1f) / 6f;
                    Assert.That(DarklightStoriesBank.TryResolve(dir, idleModel, true, stride, out var walkSprite, out _), Is.True);
                    Assert.That(walkSprite.pivot.x / walkSprite.rect.width, Is.InRange(0.4f, 0.6f), $"Walk dir {dir} step {step} pivot.x");
                    Assert.That(walkSprite.pivot.y / walkSprite.pixelsPerUnit, Is.EqualTo(baselinePivotY.Value).Within(0.01f), $"Walk dir {dir} step {step} pivot.y");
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
                    Assert.That(sp.pivot.y / sp.pixelsPerUnit, Is.EqualTo(baselinePivotY.Value).Within(0.01f));
                    Assert.That(figure.transform.localScale, Is.EqualTo(expectedScale));
                }

                // Stop -> return to Idle
                body.linearVelocity = Vector2.zero;
                model.Tick(.02f, new CombatInput { move = Vector2.zero });
                Assert.That(DarklightStoriesBank.TryResolve(dir, model, false, 0f, out var stopSp, out _), Is.True);
                Assert.That(stopSp.name, Does.StartWith("FabiusStories_Idle8_").Or.StartWith("FabiusStoriesV3_Idle_"));
                Assert.That(stopSp.pivot.y / stopSp.pixelsPerUnit, Is.EqualTo(baselinePivotY.Value).Within(0.01f));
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

        [TestCase(1, "SW")]
        [TestCase(3, "NW")]
        [TestCase(5, "NE")]
        [TestCase(7, "SE")]
        public void LokiFistsIdleUsesTheGroundedDiagonalPose(int direction, string suffix)
        {
            Assert.That(DarklightStoriesBank.TryArcaneIdle(direction, out var pose, 2), Is.True);
            Assert.That(pose.texture.name, Is.EqualTo("FabiusStoriesV3_UltimateLoki_ArcaneCast_Charge_" + suffix));
            Assert.That(pose.name, Does.EndWith("_0"));
            Assert.That(pose.vertices.Length, Is.EqualTo(625));
            Assert.That(DarklightStoriesBank.TryFormLocomotion(2, direction, false, 0f, out var swordIdle), Is.True);
            Assert.That(pose.pivot, Is.EqualTo(swordIdle.pivot));
        }

        [TestCase(false, "SwordLight")]
        [TestCase(true, "ArcaneCast")]
        public void FinalContactFrameSurvivesAttackEndingOnTheSameTick(bool fists, string atlas)
        {
            var attack = ScriptableObject.CreateInstance<AttackDefinition>();
            owned.Add(attack);
            attack.kind = StrikeKind.Light;
            attack.animationKey = fists ? "Direto da Ru\u00edna" : "Leve1";
            attack.startup = .1f;
            attack.active = .08f;
            attack.recovery = .2f;
            var model = new CombatModel(new CombatLoadout { lights = new[] { attack }, weapon = fists ? 2 : 0 })
            { FormStyle = 2, StoriesSkin = true };
            model.Tick(.01f, new CombatInput { aim = Vector2.down, lightPressed = true });
            model.Tick(1f, default);
            Assert.That(model.State, Is.EqualTo(CombatState.Neutral));
            Assert.That(model.ActiveThisTick, Is.True);

            Assert.That(Resolve(model, out var sprite), Is.True);
            Assert.That(sprite.texture.name, Does.Contain(atlas));
            Assert.That(sprite.name, Does.EndWith("_4"));

            model.Tick(.01f, default);
            Assert.That(model.ActiveThisTick, Is.False);
            Assert.That(Resolve(model, out _), Is.False);

            bool Resolve(CombatModel tick, out Sprite pose) => fists
                ? DarklightStoriesBank.TryResolveArcaneAttack(0, tick, out pose, out _, 2)
                : DarklightStoriesBank.TryResolveFormAction(2, 0, tick, out pose, out _, 0);
        }
    }
}
