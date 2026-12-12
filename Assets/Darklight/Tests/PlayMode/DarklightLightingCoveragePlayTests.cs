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
    /// Every chapter must be lit where the player stands, with exactly one ambient light and a
    /// bounded lamp budget. Only chapter 1 had a receipt; a chapter that loads dark is a shipped
    /// defect nobody would notice until a player reached it.
    /// </summary>
    public sealed class DarklightLightingCoveragePlayTests
    {
        const int Chapters = 10;
        DarklightCampaign game;
        DarklightCombatLab lab;

        [UnitySetUp]
        public IEnumerator LoadCampaign()
        {
            DarklightAutomation.Silent = true;
            yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");
            yield return null;
            yield return null;
            game = DarklightCampaign.Instance;
            lab = DarklightCombatLab.Instance;
        }

        [TearDown]
        public void TearDown() => DarklightTestCleanup.ResetCampaignAndStorage();

        void Enter(int chapter)
        {
            game.PreviewChapter(chapter);
            game.Progress.checkpoint = 0;
            typeof(DarklightCampaign).GetMethod("LoadMap", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(game, new object[] { chapter });
            typeof(DarklightCampaign).GetMethod("Close", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(game, null);
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator EveryChapterLightsTheGroundThePlayerStandsOn()
        {
            var dark = new List<string>();
            var ambient = new List<string>();
            var unbounded = new List<string>();
            for (int chapter = 0; chapter < Chapters; chapter++)
            {
                Enter(chapter);
                yield return null;
                yield return null;
                Vector2 position = lab.Player.transform.position;
                float deadline = Time.realtimeSinceStartup + 2.5f;
                int lit = 0, globals = 0, total = 0;
                while (Time.realtimeSinceStartup < deadline)
                {
                    lit = 0; globals = 0; total = 0;
                    foreach (var light in Object.FindObjectsByType<Light2D>(FindObjectsInactive.Exclude))
                    {
                        if (light == null || !light.enabled) continue;
                        if (light.lightType == Light2D.LightType.Global) globals++;
                        if (light.lightType != Light2D.LightType.Point) continue;
                        total++;
                        if (Vector2.Distance(light.transform.position, position) <= 12f) lit++;
                    }
                    if (lit > 0) break;
                    yield return null;
                }
                if (lit == 0) dark.Add($"chapter {chapter + 1}: no lit lamp within 12 m of {position}");
                if (globals != 1) ambient.Add($"chapter {chapter + 1}: {globals} ambient lights enabled");
                if (total > 4 && lit >= total) unbounded.Add($"chapter {chapter + 1}: all {total} lamps lit at once");
            }
            Assert.That(dark, Is.Empty, "Chapters where the player stands in the dark:\n" + string.Join("\n", dark));
            Assert.That(ambient, Is.Empty, "Chapters without exactly one ambient light:\n" + string.Join("\n", ambient));
            Assert.That(unbounded, Is.Empty, "Chapters that ignore the light budget:\n" + string.Join("\n", unbounded));
        }
    }
}
