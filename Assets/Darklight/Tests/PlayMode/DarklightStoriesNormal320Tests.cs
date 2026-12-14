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
                var dodgeModel = new CombatModel(loadout);
                dodgeModel.Tick(0.01f, new CombatInput { dodgePressed = true }, 1f);
                Assert.That(DarklightStoriesBank.TryResolve(d, dodgeModel, false, 0f, out var dodgeSprite, out _), Is.True, $"Dodge {suffix}");
                Assert.That(dodgeSprite.name, Does.StartWith($"FabiusStoriesV3_Dodge_{suffix}_"), $"Dodge sprite name for {suffix}");
                Assert.That(dodgeSprite.texture.filterMode, Is.EqualTo(FilterMode.Point));
            }

            DarklightTestCleanup.ResetCampaignAndStorage();
        }
    }
}
