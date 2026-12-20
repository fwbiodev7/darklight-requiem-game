using System;
using System.Collections;
using System.IO;
using System.Globalization;
using System.Text;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Darklight.Tests
{
    public sealed class DarklightClimateReferenceTests
    {
        [TearDown] public void TearDown() => DarklightTestCleanup.ResetCampaignAndStorage();
        [UnityTest]
        public IEnumerator ReferenceWeatherUsesTheApprovedFloorsAndLeavesCharactersUntinted()
        {
            DarklightAutomation.Silent = true;
            AudioListener.volume = 0;
            string output = Environment.GetEnvironmentVariable("DARKLIGHT_WEATHER_EVIDENCE");
            if (!string.IsNullOrEmpty(output)) Directory.CreateDirectory(output);
            var timings = new StringBuilder("fase,clima,quadros,mediana_ms,p95_ms\n");
            string save = Path.Combine(Application.dataPath, "../work/weather-tests", Guid.NewGuid() + ".json");
            using (DarklightProgress.IsolateStorageForTests(save))
            {
                yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");
                yield return null;
                var campaign = DarklightCampaign.Instance;
                var lab = DarklightCombatLab.Instance;
                var remaster = campaign.GetComponent<DarklightRemaster>();
                int quality = DarklightRemaster.QualityLevel;
                bool previousFlashes = campaign.ReducedFlashes;
                campaign.ReducedFlashes = false;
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
                        var style = lab.PixelHUD.canvas.GetComponentsInChildren<RectTransform>(true).Single(r => r.name == "EstiloDoCombate");
                        Assert.That(style.gameObject.activeSelf, Is.False, "Exploration HUD hides the inactive combo panel");
                        string file = Path.Combine(output ?? "", $"editor-fase-{chapter + 1:00}");
                        if (!string.IsNullOrEmpty(output))
                            Capture1080(lab, file + "-sem-clima.png", (chapter + 1).ToString(), false, timings);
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
                            Assert.That(renderers.Any(r => r.enabled && r.sprite != null &&
                                (r.sprite.name == "Sol filtrado pela copa" || r.sprite.name == "sun_rays")), Is.True);
                        if (chapter == 8)
                            Assert.That(renderers.Any(r => r.enabled && r.sprite != null &&
                                (r.sprite.name == "Cristal de frio" || r.sprite.name == "spectral_shard_01" || r.sprite.name.StartsWith("spectral_shard") || r.name.StartsWith("ChuvaOuVento"))), Is.True);
                        if (!string.IsNullOrEmpty(output))
                            Capture1080(lab, file + "-com-clima.png", (chapter + 1).ToString(), true, timings);

                        var moving = renderers.First(r => r.enabled && (chapter == 4 ? r.name.StartsWith("NevoaBaixa") :
                            r.sprite != null && (chapter == 8 ? (r.sprite.name == "Cristal de frio" || r.sprite.name.StartsWith("spectral_shard") || r.name.StartsWith("ChuvaOuVento"))
                                : (r.name.StartsWith("ChuvaOuVento") || r.sprite.name.StartsWith("Chuva em degraus") || r.sprite.name.StartsWith("rain_")))));
                        Vector3 initialPosition = moving.transform.position;
                        float originalOpacity = moving.color.a;
                        var light = renderers.First(r => r.enabled && r.name.StartsWith("LuarFrioIndependente"));
                        float originalLight = light.color.a;
                        lab.SetPaused(false);
                        for (int frame = 0; frame < 4; frame++)
                        {
                            yield return new WaitForSecondsRealtime(.16f);
                            if (!string.IsNullOrEmpty(output)) Capture1080(lab, file + $"-movimento-{frame:00}.png");
                        }
                        Assert.That(Vector3.Distance(initialPosition, moving.transform.position), Is.GreaterThan(.001f), $"Movimento climático da fase {chapter + 1}");
                        Assert.That(Mathf.Abs(light.color.a - originalLight), Is.GreaterThan(.00001f));
                        if (chapter == 0) Assert.That(Mathf.Abs(moving.color.a - originalOpacity), Is.GreaterThan(.00001f));
                        atmosphere.SetIntensity(1, false);
                        yield return null;
                        Assert.That(actor.color, Is.EqualTo(original));
                        Assert.That(actor.sprite.texture.filterMode, Is.EqualTo(FilterMode.Point));
                        Assert.That(renderers.Where(r => r.enabled && r.name.StartsWith("NevoaBaixa")).All(r => r.sortingOrder < actor.sortingOrder), Is.True);
                        atmosphere.SetEffectsEnabled(false);
                        Assert.That(renderers.Any(r => r.enabled), Is.False);
                        lab.SetPaused(false);
                    }
                }
                finally
                {
                    if (DarklightAtmosphereController.Current != null) DarklightAtmosphereController.Current.SetEffectsEnabled(true);
                    if (remaster != null) remaster.SetQuality(quality, false);
                    if (campaign != null) campaign.ReducedFlashes = previousFlashes;
                    if (lab != null) lab.SetPaused(false);
                }
            }
            if (!string.IsNullOrEmpty(output))
            {
                File.WriteAllText(Path.Combine(output, "desempenho-render.csv"), timings.ToString());
                File.WriteAllText(Path.Combine(output, "condicoes.txt"),
                    $"Unity {Application.unityVersion} | {SystemInfo.processorType} | {SystemInfo.graphicsDeviceName} | {SystemInfo.graphicsDeviceType}\n" +
                    "Renderização real do mundo e HUD em 1920x1080, câmera fixa por par, Editor batch. " +
                    "Tempo de cada render síncrono inclui a espera pela GPU. Sem equivalência a FPS de combate.");
            }
        }

        [UnityTest,Timeout(240000)]
        public IEnumerator TenMapsRestoreWeatherWithoutChangingActors()
        {
            DarklightAutomation.Silent=true;
            AudioListener.volume=0;
            string output=Environment.GetEnvironmentVariable("DARKLIGHT_WEATHER_EVIDENCE");
            if(!string.IsNullOrEmpty(output))Directory.CreateDirectory(output);
            string save=Path.Combine(Application.dataPath,"../work/weather-tests",Guid.NewGuid()+".json");
            using(DarklightProgress.IsolateStorageForTests(save))
            {
                yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");
                yield return null;
                var game=DarklightCampaign.Instance;
                var lab=DarklightCombatLab.Instance;
                var remaster=game.GetComponent<DarklightRemaster>();
                int quality=DarklightRemaster.QualityLevel;
                try
                {
                    remaster.SetQuality(2,false);
                    for(int i=0;i<10;i++)
                    {
                        game.PreviewChapter(i);
                        yield return null;
                        yield return null;
                        var sky=DarklightAtmosphereController.Current;
                        lab.SetPaused(true);
                        var actor=lab.Player.GetComponentInChildren<SpriteRenderer>();
                        var original=actor.color;
                        var layers=sky.transform.Find("AtmosferaFriaSemColisao").GetComponentsInChildren<SpriteRenderer>(true);
                        sky.SetEffectsEnabled(false);
                        yield return null;
                        Assert.That(layers.Any(x=>x.enabled),Is.False,"off "+i);
                        if(!string.IsNullOrEmpty(output)) Capture1080(lab,Path.Combine(output,$"map-{i+1:00}-off.png"));
                        sky.SetIntensity(DarklightAtmosphereController.DefaultIntensity,false);
                        sky.SetEffectsEnabled(true);
                        yield return null;
                        yield return null;
                        Assert.That(layers.Any(x=>x.enabled),Is.True,"on "+i);
                        Assert.That(actor.color,Is.EqualTo(original),"actor "+i);
                        if(!string.IsNullOrEmpty(output)) Capture1080(lab,Path.Combine(output,$"map-{i+1:00}-on.png"));
                        sky.SetIntensity(0,false);
                        yield return null;
                        Assert.That(layers.Any(x=>x.enabled),Is.False,"zero "+i);
                        sky.SetIntensity(DarklightAtmosphereController.DefaultIntensity,false);
                        lab.SetPaused(false);
                    }
                }
                finally
                {
                    if(remaster!=null)remaster.SetQuality(quality,false);
                    lab.SetPaused(false);
                }
            }
        }

        static void Capture1080(DarklightCombatLab lab, string path, string phase = null,
            bool enabled = false, StringBuilder timings = null)
        {
            const int width = 1920, height = 1080;
            var camera = lab.WorldCamera;
            var previousWorld = camera.targetTexture;
            var previousActive = RenderTexture.active;
            var worldImage = lab.PixelHUD.worldImage;
            var previousTexture = worldImage.texture;
            var target = new RenderTexture(width, height, 24) { filterMode = FilterMode.Point, antiAliasing = 1 };
            var png = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                Assert.That(target.Create(), Is.True);
                camera.targetTexture = target;
                worldImage.texture = target;
                using (var capture = new DarklightNativeCapture.FrameSession(width, height))
                {
                    capture.RenderFrame();
                    RenderTexture.active = capture.Target;
                    png.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                    png.Apply();
                    File.WriteAllBytes(path, png.EncodeToPNG());
                    if (timings == null) return;
                    var stopwatch = new System.Diagnostics.Stopwatch();
                    var elapsed = new double[80];
                    for (int warmup = 0; warmup < 3; warmup++) { capture.RenderFrame(); capture.FlushGpu(); }
                    for (int frame = 0; frame < elapsed.Length; frame++)
                    {
                        stopwatch.Restart();
                        capture.RenderFrame();
                        capture.FlushGpu();
                        elapsed[frame] = stopwatch.Elapsed.TotalMilliseconds;
                    }
                    Array.Sort(elapsed);
                    var format = CultureInfo.InvariantCulture;
                    timings.AppendLine($"{phase},{enabled},{elapsed.Length},{elapsed[elapsed.Length / 2].ToString("F3", format)},{elapsed[(int)Math.Ceiling(.95 * elapsed.Length) - 1].ToString("F3", format)}");
                }
            }
            finally
            {
                camera.targetTexture = previousWorld;
                worldImage.texture = previousTexture;
                RenderTexture.active = previousActive;
                target.Release();
                UnityEngine.Object.Destroy(target);
                UnityEngine.Object.Destroy(png);
            }
        }
    }
}
