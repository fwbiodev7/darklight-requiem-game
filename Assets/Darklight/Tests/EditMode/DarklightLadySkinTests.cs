using System;
using System.Reflection;
using Darklight;
using NUnit.Framework;
using UnityEngine;

namespace Darklight.Tests
{
    /// <summary>
    /// Skins are cosmetic bodies. The infrastructure must be complete before the art arrives:
    /// an incomplete skin stays unselectable and every missing frame falls back to the approved
    /// Lady drawings instead of punching a hole in the silhouette.
    /// </summary>
    public sealed class DarklightLadySkinTests
    {
        [TestCase(0)]
        [TestCase(1)]
        public void BowTracksMovingTargetAtReleaseInEightDirections(int skin)
        {
            var host = new GameObject("MovingBowTarget", typeof(SpriteRenderer));
            var attack = ScriptableObject.CreateInstance<AttackDefinition>();
            try
            {
                attack.startup = .2f;
                attack.active = .1f;
                attack.recovery = .3f;
                var renderer = host.GetComponent<SpriteRenderer>();
                var type = typeof(DarklightCampaign).Assembly.GetType("Darklight.DarklightLadyPresentation", true);
                var view = Construct(type, renderer, skin);
                var model = new CombatModel(null);
                model.TriggerAttack(attack, Vector2.down);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4f;
                    var axis = new Vector2(-Mathf.Sin(a), -Mathf.Cos(a));
                    var target = axis * 5f + Vector2.up * .62f;
                    var from = (Vector2)type.GetMethod("AimAt").Invoke(view, new object[] {target, model.AttackSerial, true});
                    type.GetMethod("Present").Invoke(view, new object[] {Vector2.zero, Vector2.zero, model, attack, .016f});
                    Assert.That(renderer.sprite.name, Does.StartWith($"{DarklightLadySkins.Prefix(skin)}_Shot_{DarklightCastArtContract.AllDirections[i]}_"));
                    Assert.That(Vector2.Angle(target-from, axis), Is.LessThanOrEqualTo(22.5f));
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(host); UnityEngine.Object.DestroyImmediate(attack); }
        }

        [Test]
        public void ArcherRecoilAndTacticalDodgeReachTheRenderedSprite()
        {
            var host = new GameObject("LadyActionFixture", typeof(SpriteRenderer));
            try
            {
                var renderer = host.GetComponent<SpriteRenderer>();
                var type = typeof(DarklightCampaign).Assembly.GetType("Darklight.DarklightLadyPresentation", true);
                var presentation = Construct(type, renderer, DarklightLadySkins.Requiem);
                var present = type.GetMethod("Present");
                var model = new CombatModel(null);
                type.GetMethod("SetDodge").Invoke(presentation, new object[] { true, Vector2.down });
                present.Invoke(presentation, new object[] { Vector2.zero, Vector2.zero, model, null, .04f });
                Assert.That(renderer.sprite, Is.Not.Null);
                Assert.That(renderer.sprite.name, Is.EqualTo("Lady_Dodge_S_0"));
                present.Invoke(presentation, new object[] { Vector2.zero, Vector2.zero, model, null, .04f });
                Assert.That(renderer.sprite.name, Is.EqualTo("Lady_Dodge_S_1"), "The visual clock must advance during the tactical side step.");
                model.Hurt(false, .65f);
                present.Invoke(presentation, new object[] { Vector2.zero, Vector2.zero, model, null, .04f });
                Assert.That(renderer.sprite.name, Is.EqualTo("Lady_Hurt_S_0"), "Damage reaction takes priority over a latched dodge.");
            }
            finally { UnityEngine.Object.DestroyImmediate(host); }
        }

        [TestCase(0f, false, 0)]
        [TestCase(.39f, false, 4)]
        [TestCase(.4f, true, 5)]
        [TestCase(.49f, false, 5)]
        [TestCase(.51f, false, 6)]
        [TestCase(.71f, false, 7)]
        public void EightFrameBowReleasesOnTheGameplayImpact(float elapsed, bool active, int expected)
        {
            var model = new CombatModel(null);
            typeof(CombatModel).GetProperty(nameof(CombatModel.StateTime)).SetValue(model, elapsed);
            typeof(CombatModel).GetProperty(nameof(CombatModel.ActiveThisTick)).SetValue(model, active);
            var attack = ScriptableObject.CreateInstance<AttackDefinition>();
            try
            {
                attack.startup = .4f;
                attack.active = .1f;
                attack.recovery = .4f;
                var type = typeof(DarklightCampaign).Assembly.GetType("Darklight.DarklightLadyPresentation", true);
                var phase = type.GetMethod("ShotPhase", BindingFlags.Static | BindingFlags.NonPublic);
                Assert.That(phase.Invoke(null, new object[] { model, attack, 8 }), Is.EqualTo(expected));
            }
            finally { UnityEngine.Object.DestroyImmediate(attack); }
        }

        [Test]
        public void TheApprovedBodyIsAlwaysComplete()
        {
            Assert.That(DarklightLadySkins.Missing(DarklightLadySkins.Requiem), Is.EqualTo(0));
            Assert.That(DarklightLadySkins.Ready(DarklightLadySkins.Requiem), Is.True);
        }

        [Test]
        public void AnAuthoredBodyKeepsItsResourcesUnderItsOwnFolder()
        {
            Assert.That(DarklightLadySkins.SupportRoot(DarklightLadySkins.Requiem),
                Is.EqualTo("Darklight/OfficialCast/LadySupport"));
            Assert.That(DarklightLadySkins.SupportRoot(DarklightLadySkins.Sylvie),
                Is.EqualTo("Darklight/OfficialCast/SylvieSupport"));
            Assert.That(DarklightLadySkins.Prefix(DarklightLadySkins.Sylvie), Is.EqualTo("Sylvie"));
            Assert.That(DarklightLadySkins.MasterPath(DarklightLadySkins.Requiem),
                Is.EqualTo("Darklight/OfficialCast/Lady"));
        }

        [Test]
        public void SylvieUsesOnlyFourDirectionalCycles()
        {
            var clips = DarklightCastArtContract.Skins();
            CollectionAssert.AreEquivalent(new[] { "Walk", "Shot", "Hurt", "Defeat" },
                Array.ConvertAll(clips, clip => clip.action));
            foreach (var clip in clips)
            {
                CollectionAssert.AreEqual(new[] { "S", "SW", "W", "NW", "N", "NE", "E", "SE" }, clip.directions);
                Assert.That(clip.frames, Is.EqualTo(clip.action == "Defeat" ? 5 : 8));
            }
            var report = DarklightCastArtContract.Verify(clips);
            Assert.That(report.checkedFrames + report.missing.Count, Is.EqualTo(232));
            Assert.That(report.complete, Is.True, report.ToString());
            Assert.That(DarklightLadySkins.Ready(DarklightLadySkins.Sylvie), Is.True);
            Assert.That(DarklightLadySkins.ForCosmetic(0, 0), Is.Zero);
            Assert.That(DarklightLadySkins.ForCosmetic(1, 0),
                Is.EqualTo(DarklightLadySkins.Ready(DarklightLadySkins.Sylvie) ? 1 : 0));
        }

        [Test]
        public void AnUnavailableSkinNeverOverridesTheStoredPreference()
        {
            int previous = PlayerPrefs.GetInt(DarklightLadySkins.PreferenceKey, DarklightLadySkins.Requiem);
            try
            {
                PlayerPrefs.SetInt(DarklightLadySkins.PreferenceKey, DarklightLadySkins.Sylvie);
                bool ready = DarklightLadySkins.Ready(DarklightLadySkins.Sylvie);
                Assert.That(DarklightLadySkins.ReadPreference(),
                    Is.EqualTo(ready ? DarklightLadySkins.Sylvie : DarklightLadySkins.Requiem));
                if (!ready)
                    Assert.That(DarklightLadySkins.Persist(DarklightLadySkins.Sylvie), Is.False,
                        "Persisting an unrenderable skin must report failure, not silently store it.");
            }
            finally
            {
                PlayerPrefs.SetInt(DarklightLadySkins.PreferenceKey, previous);
                PlayerPrefs.Save();
            }
        }

        [Test]
        public void AMissingSkinFrameFallsBackToTheApprovedWholeFigure()
        {
            var host = new GameObject("LadySkinFixture", typeof(SpriteRenderer));
            try
            {
                var type = typeof(DarklightCampaign).Assembly.GetType("Darklight.DarklightLadyPresentation", true);
                var approved = Construct(type, host.GetComponent<SpriteRenderer>(), DarklightLadySkins.Requiem);
                var candidate = Construct(type, host.GetComponent<SpriteRenderer>(), DarklightLadySkins.Sylvie);
                var frame = type.GetMethod("Frame", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(frame, Is.Not.Null, "Frame lookup must exist for validation tooling.");
                bool ready = DarklightLadySkins.Ready(DarklightLadySkins.Sylvie);
                int compared = 0;
                for (int action = 0; action < 2; action++)
                    for (int direction = 0; direction < 8; direction++)
                        for (int index = 0; index < 8; index++)
                        {
                            var expected = (Sprite)frame.Invoke(approved, new object[] { action, direction, index });
                            var actual = (Sprite)frame.Invoke(candidate, new object[] { action, direction, index });
                            if (!ready)
                                Assert.That(actual, Is.SameAs(expected),
                                    $"Frame {action}/{direction}/{index} must fall back to the approved body.");
                            if (ready)
                                Assert.That(actual?.name, Is.EqualTo($"Sylvie_{(action == 0 ? "Walk" : "Shot")}_{DarklightCastArtContract.AllDirections[direction]}_{index}"));
                            compared++;
                        }
                Assert.That(compared, Is.EqualTo(128), "The whole verified grid must resolve, never a partial sheet.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
            }
        }

        static object Construct(Type type, SpriteRenderer renderer, int skin)
        {
            var constructor = type.GetConstructor(new[] { typeof(SpriteRenderer), typeof(Vector2), typeof(int) });
            Assert.That(constructor, Is.Not.Null, "The skin-aware constructor must exist.");
            return constructor.Invoke(new object[] { renderer, Vector2.zero, skin });
        }
    }
}
