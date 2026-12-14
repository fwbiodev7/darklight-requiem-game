using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Darklight.Tests
{
    public sealed class DarklightGraphicEvolutionTests
    {
        [UnityTest]
        public IEnumerator GraphicEvolutionLoadsAllTenProfilesAndCapturesVerticalSlice()
        {
            DarklightAutomation.Silent = true;
            yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");
            yield return null;

            DarklightGraphicEvolution.EnsureLoaded();
            Assert.That(DarklightGraphicEvolution.IdentityLut, Is.Not.Null);
            for (int i = 0; i < 10; i++)
            {
                var prof = DarklightGraphicEvolution.ProfileForRegion(i);
                Assert.That(prof, Is.Not.Null, $"Missing profile {i}");
                var lut = DarklightGraphicEvolution.GetLut(prof.lut);
                Assert.That(lut, Is.Not.Null, $"Missing LUT for region {i}");
                Assert.That(lut.filterMode, Is.EqualTo(FilterMode.Bilinear));
            }

            var game = DarklightCampaign.Instance;
            var lab = DarklightCombatLab.Instance;
            var cam = lab.WorldCamera;
            var rt = new RenderTexture(1280, 720, 24);
            var shot = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            string outDir = Path.Combine(Application.dataPath, "..", "outputs", "ge3-preview");
            Directory.CreateDirectory(outDir);

            void Snap(string fileName)
            {
                var prevT = cam.targetTexture;
                var prevA = RenderTexture.active;
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                shot.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                shot.Apply();
                cam.targetTexture = prevT;
                RenderTexture.active = prevA;
                File.WriteAllBytes(Path.Combine(outDir, fileName), shot.EncodeToPNG());
            }

            try
            {
                // Vertical slice: Rua das Cinzas (region 0) before & after
                game.PreviewChapter(0);
                typeof(DarklightCampaign).GetMethod("LoadMap", BindingFlags.NonPublic | BindingFlags.Instance)
                    .Invoke(game, new object[] { 0 });
                typeof(DarklightCampaign).GetMethod("Close", BindingFlags.NonPublic | BindingFlags.Instance)
                    .Invoke(game, null);
                yield return null;

                var atmos = DarklightAtmosphereController.Current;
                Assert.That(atmos, Is.Not.Null);
                atmos.SetAllRegionsEnabled(true);

                atmos.SetEffectsEnabled(false);
                yield return null;
                Snap("rua_das_cinzas_before.png");

                atmos.SetEffectsEnabled(true);
                atmos.ApplyRegion(0);
                yield return null;
                yield return null;
                Snap("rua_das_cinzas_after.png");

                // Test 3 quality levels & disable/re-enable
                var remaster = game.GetComponent<DarklightRemaster>();
                foreach (int q in new[] { 1, 2, 3 })
                {
                    remaster.SetQuality(q, false);
                    yield return null;
                    Assert.That(atmos.ActiveParticleCount, Is.LessThanOrEqualTo(atmos.MaxParticles));
                }

                // Capture all 10 phases
                for (int r = 0; r < 10; r++)
                {
                    game.PreviewChapter(r);
                    typeof(DarklightCampaign).GetMethod("LoadMap", BindingFlags.NonPublic | BindingFlags.Instance)
                        .Invoke(game, new object[] { r });
                    typeof(DarklightCampaign).GetMethod("Close", BindingFlags.NonPublic | BindingFlags.Instance)
                        .Invoke(game, null);
                    yield return null;
                    yield return null;
                    Snap($"phase_{r + 1:00}.png");
                }

                atmos.SetEffectsEnabled(false);
                yield return null;
                Assert.That(atmos.ActiveParticleCount, Is.Zero);
            }
            finally
            {
                Object.Destroy(shot);
                rt.Release();
                Object.Destroy(rt);
                DarklightTestCleanup.ResetCampaignAndStorage();
            }
        }
    }
}
