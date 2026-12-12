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
        public void ReadinessAndTheMissingCountAlwaysAgree()
        {
            Assert.That(DarklightLadySkins.Ready(DarklightLadySkins.Sylvie),
                Is.EqualTo(DarklightLadySkins.Missing(DarklightLadySkins.Sylvie) == 0));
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
                        for (int index = 0; index < 5; index++)
                        {
                            var expected = (Sprite)frame.Invoke(approved, new object[] { action, direction, index });
                            var actual = (Sprite)frame.Invoke(candidate, new object[] { action, direction, index });
                            if (!ready)
                                Assert.That(actual, Is.SameAs(expected),
                                    $"Frame {action}/{direction}/{index} must fall back to the approved body.");
                            compared++;
                        }
                Assert.That(compared, Is.EqualTo(80), "The whole verified grid must resolve, never a partial sheet.");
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
