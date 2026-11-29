using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Darklight.Tests
{
    public sealed class DarklightClimateReferenceTests
    {
        [UnityTest]
        public IEnumerator ReferenceWeatherUsesTheApprovedFloorsAndLeavesCharactersUntinted()
        {
            DarklightAutomation.Silent = true;
            AudioListener.volume = 0;
            string output = Environment.GetEnvironmentVariable("DARKLIGHT_WEATHER_EVIDENCE");
            if (!string.IsNullOrEmpty(output)) Directory.CreateDirectory(output);
            string save = Path.Combine(Application.dataPath, "../work/weather-tests", Guid.NewGuid() + ".json");
            using (DarklightProgress.IsolateStorageForTests(save))
            {
                yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");
                yield return null;
                var campaign = DarklightCampaign.Instance;
                var lab = DarklightCombatLab.Instance;
                var remaster = campaign.GetComponent<DarklightRemaster>();
                int quality = DarklightRemaster.QualityLevel;
                try
                {
                    foreach (int chapter in new[] { 0, 4, 8 })
                    {
                        campaign.PreviewChapter(chapter);
                        yield return null;
                        remaster.SetQuality(2, false);
                        var atmosphere = DarklightAtmosphereController.Current;
                        atmosphere.SetIntensity(DarklightAtmosphereController.DefaultIntensity, false);
                        atmosphere.SetEffectsEnabled(false);
                        yield return null;
                        lab.SetPaused(true);
                        var actor = lab.Player.GetComponentInChildren<SpriteRenderer>();
                        Color original = actor.color;
                        string file = Path.Combine(output ?? "", $"editor-fase-{chapter + 1:00}");
                        if (!string.IsNullOrEmpty(output)) DarklightNativeCapture.Screen(file + "-sem-clima.png", true);
                        atmosphere.SetEffectsEnabled(true);
                        yield return null;
                        yield return null;
                        var effects = atmosphere.transform.Find("AtmosferaFriaSemColisao");
                        var renderers = effects.GetComponentsInChildren<SpriteRenderer>(true);
                        Assert.That(renderers.Count(r => r.enabled && r.name.StartsWith("DarkFantasyFilter_")), Is.AtLeast(6));
                        Assert.That(atmosphere.ActiveFogLayerCount, Is.EqualTo(3));
                        Assert.That(atmosphere.ActiveRainPlaneCount, Is.EqualTo(chapter == 0 ? 3 : 0));
                        Assert.That(atmosphere.ActiveParticleCount, Is.InRange(1, atmosphere.MaxParticles));
                        Assert.That(actor.color, Is.EqualTo(original));
                        if (chapter == 0)
                            Assert.That(renderers.Count(r => r.enabled && r.sprite != null && r.sprite.name.StartsWith("Impacto da chuva")), Is.GreaterThan(0));
                        if (chapter == 4)
                            Assert.That(renderers.Any(r => r.enabled && r.sprite != null && r.sprite.name == "Sol filtrado pela copa"), Is.True);
                        if (!string.IsNullOrEmpty(output)) DarklightNativeCapture.Screen(file + "-com-clima.png", true);
                        atmosphere.SetEffectsEnabled(false);
                        Assert.That(renderers.Any(r => r.enabled), Is.False);
                        lab.SetPaused(false);
                    }
                }
                finally
                {
                    if (DarklightAtmosphereController.Current != null) DarklightAtmosphereController.Current.SetEffectsEnabled(true);
                    if (remaster != null) remaster.SetQuality(quality, false);
                    if (lab != null) lab.SetPaused(false);
                }
            }
        }
    }
}
