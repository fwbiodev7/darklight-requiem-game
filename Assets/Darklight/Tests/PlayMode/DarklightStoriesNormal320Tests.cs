using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Darklight.Tests
{
    public sealed class DarklightStoriesNormal320Tests
    {
        static readonly string[] Dirs = { "S", "SW", "W", "NW", "N", "NE", "E", "SE" };

        static readonly Vector2[] DirectionVectors =
        {
            Vector2.down, new(-1, -1), Vector2.left, new(-1, 1),
            Vector2.up, new(1, 1), Vector2.right, new(1, -1)
        };

        [UnityTest]
        public IEnumerator ArcaneFistsPlayDirectionalReactionsAndKeepTheirOwnParry()
        {
            DarklightAutomation.Silent = true;
            yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");
            yield return null;

            Assert.That(DarklightStoriesBank.Ready, Is.True);
            var loadout = DarklightCampaign.Instance.weaponDefinitions[DarklightRuinFistsProfile.WeaponIndex].loadout;
            foreach (int form in new[] { 0, 2 })
            {
                string prefix = form == 0 ? "FabiusStoriesV3_" : "FabiusStoriesV3_UltimateLoki_Actions_";
                for (int direction = 0; direction < Dirs.Length; direction++)
                {
                    AssertArcaneReactions(loadout, form, direction, prefix);

                    var parry = new CombatModel(loadout);
                    parry.Tick(.01f, new CombatInput { parryPressed = true });
                    Assert.That(DarklightStoriesBank.TryResolveArcaneAttack(direction, parry, out var sprite, out _, form), Is.True);
                    if (direction is 0 or 6)
                        Assert.That(sprite.texture.name, Does.Contain("ArcaneParry_" + Dirs[direction]));
                    else
                        Assert.That(sprite.name, Does.StartWith(prefix + "Parry_" + Dirs[direction] + "_"));
                }
            }

            // The authored legacy form only has the complete reaction set toward east.
            AssertArcaneReactions(loadout, 1, 6, "FabiusStoriesV3_RupturaArcana_Actions_");
            var absent = new CombatModel(loadout);
            absent.Hurt(true);
            Assert.That(DarklightStoriesBank.TryResolveArcaneAttack(4, absent, out _, out _, 1), Is.False);
            DarklightTestCleanup.ResetCampaignAndStorage();
        }

        static void AssertArcaneReactions(CombatLoadout loadout, int form, int direction, string prefix)
        {
            var dodge = new CombatModel(loadout);
            // Supply an opposite facing direction. The clip must follow actual dodge motion.
            dodge.Tick(.01f, new CombatInput { move = DirectionVectors[direction], dodgePressed = true });
            AssertArcaneReaction(dodge, form, (direction + 4) % Dirs.Length, prefix + "Dodge_" + Dirs[direction], .12f);

            var hurt = new CombatModel(loadout);
            hurt.Hurt(false, .18f);
            AssertArcaneReaction(hurt, form, direction, prefix + "Hurt_" + Dirs[direction], .12f);

            var dead = new CombatModel(loadout);
            dead.Hurt(true);
            AssertArcaneReaction(dead, form, direction, prefix + "Dead_" + Dirs[direction], .45f);
        }

        static void AssertArcaneReaction(CombatModel model, int form, int direction, string prefix, float elapsed)
        {
            Assert.That(DarklightStoriesBank.TryResolveArcaneAttack(direction, model, out var first, out var hand, form), Is.True, prefix);
            Assert.That(first.name, Does.StartWith(prefix + "_"));
            Assert.That(hand, Is.Null, "A shared reaction must not inject a sword trail origin.");
            bool dead = model.State == CombatState.Dead;
            if (!dead) model.Tick(elapsed, default);
            Assert.That(DarklightStoriesBank.TryResolveArcaneAttack(direction, model, out var later, out _, form,
                dead ? elapsed : 0), Is.True, prefix);
            Assert.That(later.name, Does.StartWith(prefix + "_"));
            Assert.That(later, Is.Not.SameAs(first), prefix);
        }

        [UnityTest]
        public IEnumerator NormalStoriesLoadsLightHeavyAndDodgeInAllEightDirections()
        {
            DarklightAutomation.Silent = true;
            yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");
            yield return null;

            Assert.That(DarklightStoriesBank.Ready, Is.True);
            var loadout = DarklightCampaign.Instance.weaponDefinitions[0].loadout;

            for (int d = 0; d < Dirs.Length; d++)
            {
                string suffix = Dirs[d];

                // Light attack
                var lightModel = new CombatModel(loadout);
                lightModel.Tick(0.01f, new CombatInput { lightPressed = true }, 1f);
                Assert.That(DarklightStoriesBank.TryResolve(d, lightModel, false, 0f, out var lightSprite, out _), Is.True, $"Light {suffix}");
                Assert.That(lightSprite.name, Does.StartWith($"FabiusStoriesV3_Leve1_{suffix}_"), $"Light sprite name for {suffix}");
                Assert.That(lightSprite.texture.filterMode, Is.EqualTo(FilterMode.Point));
                Assert.That(lightSprite.texture.mipmapCount, Is.EqualTo(1));

                // Heavy attack
                var heavyModel = new CombatModel(loadout);
                heavyModel.Tick(0.01f, new CombatInput { heavyPressed = true }, 1f);
                heavyModel.Tick(0.01f, new CombatInput { heavyReleased = true }, 1f);
                Assert.That(DarklightStoriesBank.TryResolve(d, heavyModel, false, 0f, out var heavySprite, out _), Is.True, $"Heavy {suffix}");
                Assert.That(heavySprite.name, Does.StartWith($"FabiusStoriesV3_Pesado_{suffix}_"), $"Heavy sprite name for {suffix}");
                Assert.That(heavySprite.texture.filterMode, Is.EqualTo(FilterMode.Point));

                // Dodge
                Vector2 dirVec = new Vector2[] { Vector2.down, new(-1, -1), Vector2.left, new(-1, 1), Vector2.up, new(1, 1), Vector2.right, new(1, -1) }[d].normalized;
                var dodgeModel = new CombatModel(loadout);
                dodgeModel.Tick(0.01f, new CombatInput { move = dirVec, dodgePressed = true }, 1f);
                Assert.That(DarklightStoriesBank.TryResolve(d, dodgeModel, false, 0f, out var dodgeSprite, out _), Is.True, $"Dodge {suffix}");
                Assert.That(dodgeSprite.name, Does.StartWith($"FabiusStoriesV3_Dodge_{suffix}_"), $"Dodge sprite name for {suffix}");
                Assert.That(dodgeSprite.texture.filterMode, Is.EqualTo(FilterMode.Point));

                // Parry (Normal 8-dir 8-frame)
                var parryModel = new CombatModel(loadout);
                parryModel.Tick(0.01f, new CombatInput { parryPressed = true }, 1f);
                Assert.That(DarklightStoriesBank.TryResolve(d, parryModel, false, 0f, out var parrySprite, out _), Is.True, $"Parry {suffix}");
                Assert.That(parrySprite.name, Does.StartWith($"FabiusStoriesV3_Parry_{suffix}_"), $"Parry sprite name for {suffix}");

                // Hurt (Normal 8-dir 8-frame)
                var hurtModel = new CombatModel(loadout);
                hurtModel.Hurt(false, 0.18f);
                Assert.That(DarklightStoriesBank.TryResolve(d, hurtModel, false, 0f, out var hurtSprite, out _), Is.True, $"Hurt {suffix}");
                Assert.That(hurtSprite.name, Does.StartWith($"FabiusStoriesV3_Hurt_{suffix}_"), $"Hurt sprite name for {suffix}");

                // Dead (Normal 8-dir 8-frame)
                var deadModel = new CombatModel(loadout);
                deadModel.Hurt(true);
                Assert.That(DarklightStoriesBank.TryResolve(d, deadModel, false, 0f, out var deadSprite, out _), Is.True, $"Dead {suffix}");
                Assert.That(deadSprite.name, Does.StartWith($"FabiusStoriesV3_Dead_{suffix}_"), $"Dead sprite name for {suffix}");

                // Ultimate Loki reactions (8/8 directions: Dodge, Parry, Hurt, Dead)
                Assert.That(DarklightStoriesBank.TryResolveFormAction(2, d, dodgeModel, out var lokiDodge, out _, 0f), Is.True, $"Loki Dodge {suffix}");
                Assert.That(lokiDodge.name, Does.StartWith($"FabiusStoriesV3_UltimateLoki_Actions_Dodge_{suffix}_"), $"Loki Dodge name for {suffix}");
                Assert.That(DarklightStoriesBank.TryResolveFormAction(2, d, parryModel, out var lokiParry, out _, 0f), Is.True, $"Loki Parry {suffix}");
                Assert.That(lokiParry.name, Does.StartWith($"FabiusStoriesV3_UltimateLoki_Actions_Parry_{suffix}_"), $"Loki Parry name for {suffix}");
                Assert.That(DarklightStoriesBank.TryResolveFormAction(2, d, hurtModel, out var lokiHurt, out _, 0f), Is.True, $"Loki Hurt {suffix}");
                Assert.That(lokiHurt.name, Does.StartWith($"FabiusStoriesV3_UltimateLoki_Actions_Hurt_{suffix}_"), $"Loki Hurt name for {suffix}");
                Assert.That(DarklightStoriesBank.TryResolveFormAction(2, d, deadModel, out var lokiDead, out _, 0f), Is.True, $"Loki Dead {suffix}");
                Assert.That(lokiDead.name, Does.StartWith($"FabiusStoriesV3_UltimateLoki_Actions_Dead_{suffix}_"), $"Loki Dead name for {suffix}");
            }

            DarklightTestCleanup.ResetCampaignAndStorage();
        }
    }
}
