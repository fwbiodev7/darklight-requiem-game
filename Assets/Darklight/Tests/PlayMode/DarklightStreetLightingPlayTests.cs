using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Darklight.Tests
{
    /// <summary>
    /// "Rua das Cinzas" burned lamps were reported as broken because the standalone check counted
    /// only the remaster's own rig. These assertions measure the map that actually renders: the
    /// approved modular lamp rig, lit where Fabius stands, inside its light budget.
    /// </summary>
    public sealed class DarklightStreetLightingPlayTests
    {
        DarklightCampaign game;
        DarklightCombatLab lab;

        [UnitySetUp]
        public IEnumerator LoadCampaign()
        {
            DarklightAutomation.Silent = true;
            yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");
            yield return null;
            game = DarklightCampaign.Instance;
            lab = DarklightCombatLab.Instance;
            game.PreviewChapter(0);
            game.Progress.checkpoint = 0;
            typeof(DarklightCampaign).GetMethod("LoadMap", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(game, new object[] { 0 });
            typeof(DarklightCampaign).GetMethod("Close", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(game, null);
            yield return null;
            yield return null;
        }

        [TearDown]
        public void TearDown() => DarklightTestCleanup.ResetCampaignAndStorage();

        static List<Light2D> PointLights(bool enabledOnly)
        {
            var found = new List<Light2D>();
            foreach (var light in Object.FindObjectsByType<Light2D>(FindObjectsInactive.Exclude))
                if (light != null && light.lightType == Light2D.LightType.Point && (!enabledOnly || light.enabled))
                    found.Add(light);
            return found;
        }

        [UnityTest]
        public IEnumerator TheStreetLoadsWithItsFullLampRig()
        {
            yield return null;
            var all = PointLights(false);
            Assert.That(all.Count, Is.GreaterThanOrEqualTo(30),
                "The approved map carries 35 authored sources; a handful missing means the rig never instantiated.");
        }

        [UnityTest]
        public IEnumerator ExactlyOneAmbientLightLightsTheStreet()
        {
            yield return null;
            int globals = 0;
            foreach (var light in Object.FindObjectsByType<Light2D>(FindObjectsInactive.Exclude))
                if (light != null && light.enabled && light.lightType == Light2D.LightType.Global) globals++;
            Assert.That(globals, Is.EqualTo(1), "Two ambient lights wash the scene out; zero leaves it black.");
        }

        [UnityTest]
        public IEnumerator LampsAreLitWhereFabiusStands()
        {
            Vector2 position = lab.Player.transform.position;
            float deadline = Time.realtimeSinceStartup + 2f;
            int lit = 0;
            while (Time.realtimeSinceStartup < deadline && lit == 0)
            {
                yield return null;
                lit = 0;
                foreach (var light in PointLights(true))
                    if (Vector2.Distance(light.transform.position, position) <= 12f) lit++;
            }
            Assert.That(lit, Is.GreaterThanOrEqualTo(1),
                "The street around the player must be lit by at least one real point light.");
        }

        [UnityTest]
        public IEnumerator TheLightBudgetStaysBoundedInsteadOfTurningEverythingOn()
        {
            yield return null;
            int all = PointLights(false).Count;
            int lit = PointLights(true).Count;
            Assert.That(lit, Is.GreaterThan(0), "A lit street is the whole point of the rig.");
            Assert.That(lit, Is.LessThan(all),
                "Every source at once would cost the frame time the remaster was built to protect.");
        }

        [UnityTest]
        public IEnumerator LampsChangeAsThePlayerWalksToAnotherCheckpoint()
        {
            var fromSpawn = new HashSet<Light2D>(PointLights(true));
            Vector2 destination = game.Map.SafeSpawn(game.Map.Checkpoints[game.Map.Checkpoints.Length - 1], .4f);
            var body = lab.Player.GetComponent<Rigidbody2D>();
            body.position = destination;
            lab.Player.transform.position = destination;
            Physics2D.SyncTransforms();
            float deadline = Time.realtimeSinceStartup + 3f;
            bool changed = false;
            while (Time.realtimeSinceStartup < deadline && !changed)
            {
                yield return null;
                foreach (var light in PointLights(true))
                    if (!fromSpawn.Contains(light)) { changed = true; break; }
            }
            Assert.That(changed, Is.True,
                "The selection must follow the camera, otherwise half the map stays dark forever.");
        }
    }
}
