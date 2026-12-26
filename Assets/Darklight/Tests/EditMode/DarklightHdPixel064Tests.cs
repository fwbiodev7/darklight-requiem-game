using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Darklight.Tests
{
    public sealed class DarklightHdPixel064Tests
    {
        [Test]
        public void NextChapterClearsPreviousShaderPulses()
        {
            var old = new GameObject("Outgoing");
            var next = new GameObject("Incoming");
            try
            {
                old.AddComponent<DarklightWindController>().Configure(7);
                Shader.SetGlobalVector("_DLLokiEmerald", Vector4.one);
                Shader.SetGlobalVector("_DLImpactPulse", Vector4.one);
                next.AddComponent<DarklightWindController>().Configure(8);
                Assert.That(Shader.GetGlobalVector("_DLLokiEmerald"),Is.EqualTo(Vector4.zero));
                Assert.That(Shader.GetGlobalVector("_DLImpactPulse"),Is.EqualTo(Vector4.zero));
                Shader.SetGlobalVector("_DLImpactPulse", Vector4.one);
                Object.DestroyImmediate(old);
                Assert.That(Shader.GetGlobalVector("_DLImpactPulse"),Is.EqualTo(Vector4.one));
            }
            finally
            {
                if(old!=null)Object.DestroyImmediate(old);
                Object.DestroyImmediate(next);
            }
        }

        [Test]
        public void RemasterSpriteShaderCompiles()
        {
            var shader = Shader.Find("Darklight/Remaster/SpriteLit");
            Assert.That(shader, Is.Not.Null);
            foreach (var message in UnityEditor.ShaderUtil.GetShaderMessages(shader))
                Assert.That(message.severity.ToString(), Is.Not.EqualTo("Error"), message.message);
        }

        [Test]
        public void NormalMapRegistry_IndexesGeneratedMapsAndPreservesZeroOriginalOverwrite()
        {
            DarklightNormalMapRegistry.ClearCache();
            string manifestPath = Path.Combine(Application.dataPath, "Darklight/Resources/Darklight/NormalMaps/manifest.json");
            Assert.That(File.Exists(manifestPath), Is.True, "Normal map manifest must exist under Resources/Darklight/NormalMaps/");
            string json = File.ReadAllText(manifestPath);
            Assert.That(json, Does.Contain("\"allOk\": true"), "All generated normal maps must pass validation.");
            Assert.That(json, Does.Contain("\"complete_8dir\": true"), "8-direction ArcaneCast normal maps must be complete.");
            var mapTex = Resources.Load<Texture2D>(DarklightNormalMapRegistry.Root + "ApprovedMaps/08/Map_n");
            Assert.That(mapTex, Is.Not.Null, "Map 08 normal map must load from Resources.");
            Assert.That(mapTex.width, Is.EqualTo(1536));
            Assert.That(mapTex.height, Is.EqualTo(1024));
            Assert.That(DarklightNormalMapRegistry.MaxResidentStorySheets, Is.LessThanOrEqualTo(4), "Story normal sheet LRU must bound VRAM.");
            int unloaded = DarklightNormalMapRegistry.UnloadUnused();
            Assert.That(unloaded, Is.GreaterThanOrEqualTo(0));
            Assert.That(DarklightNormalMapRegistry.ResidentStoryCount, Is.EqualTo(0));
        }

        [Test]
        public void UltimateLokiColor_IsEmeraldDistinctFromCrimson()
        {
            Color emerald = DarklightRemaster.UltimateLokiEmerald;
            Assert.That(emerald.g, Is.GreaterThan(emerald.r * 2f), "Ultimate Loki aura light must be predominantly emerald.");
            Assert.That(emerald.g, Is.GreaterThan(emerald.b), "Ultimate Loki green channel must lead blue channel.");
        }

        [Test]
        public void ScalableGraphicsOptions_PersistAndRestoreDefaults()
        {
            string normalKey = "Darklight.NormalMaps";
            string hdKey = "Darklight.HdPixel";
            string strengthKey = "Darklight.NormalStrength";

            int prevNormal = PlayerPrefs.GetInt(normalKey, -1);
            int prevHd = PlayerPrefs.GetInt(hdKey, -1);
            int prevStrength = PlayerPrefs.GetInt(strengthKey, -1);

            var go = new GameObject("TestRemaster");
            var remaster = go.AddComponent<DarklightRemaster>();
            try
            {
                remaster.SetNormalMaps(false);
                Assert.That(DarklightRemaster.NormalMapsEnabled, Is.False);
                remaster.SetNormalMaps(true);
                Assert.That(DarklightRemaster.NormalMapsEnabled, Is.True);

                remaster.SetHdPixel(false);
                Assert.That(DarklightRemaster.HdPixelEnabled, Is.False);
                remaster.SetHdPixel(true);
                Assert.That(DarklightRemaster.HdPixelEnabled, Is.True);

                remaster.SetNormalStrength(120);
                Assert.That(DarklightRemaster.NormalStrengthPercent, Is.EqualTo(120));
                remaster.SetNormalStrength(999);
                Assert.That(DarklightRemaster.NormalStrengthPercent, Is.EqualTo(150));
            }
            finally
            {
                Object.DestroyImmediate(go);
                if (prevNormal >= 0) PlayerPrefs.SetInt(normalKey, prevNormal); else PlayerPrefs.DeleteKey(normalKey);
                if (prevHd >= 0) PlayerPrefs.SetInt(hdKey, prevHd); else PlayerPrefs.DeleteKey(hdKey);
                if (prevStrength >= 0) PlayerPrefs.SetInt(strengthKey, prevStrength); else PlayerPrefs.DeleteKey(strengthKey);
            }
        }

        [Test]
        public void GothicEclipse20_AllTenMapsHaveDistinctVisualProfilesAndDepthLayers()
        {
            Assert.That(DarklightGothicEclipseProfiles.Count, Is.EqualTo(10));
            var uniqueShafts = new HashSet<string>();
            var root = new GameObject("MapGlobalHD20Test").transform;
            try
            {
                DarklightMap08DepthPilot.Enabled = true;
                DarklightMap08DepthPilot.HdPixelEvolutionEnabled = true;

                for (int ch = 0; ch < 10; ch++)
                {
                    var p = DarklightGothicEclipseProfiles.ForChapter(ch);
                    Assert.That(p.RegionName, Is.Not.Empty);
                    uniqueShafts.Add($"{p.ShaftColor.r:F2},{p.ShaftColor.g:F2},{p.ShaftColor.b:F2},{p.ShaftAngle:F2}");

                    var mapDef = DarklightMapDefinition.ForChapter(ch);
                    DarklightMap08DepthPilot.Attach(root, ch, mapDef);
                    var host = root.Find($"DepthLayer_Map{ch + 1:00}");
                    Assert.That(host, Is.Not.Null, $"Map {ch + 1:00} must have depth host.");
                    Assert.That(host.Find("GothicEclipseShaftHD"), Is.Not.Null, $"Map {ch + 1:00} must have directional shaft.");
                    Assert.That(host.Find("AbyssMistMidHD"), Is.Not.Null, $"Map {ch + 1:00} must have layered mid mist.");
                    Assert.That(host.Find("IndirectBounceHD"), Is.Not.Null, $"Map {ch + 1:00} must have indirect bounce.");
                    Assert.That(host.GetComponent<DarklightWindController>(), Is.Not.Null, $"Map {ch + 1:00} must attach wind controller.");
                    if (p.HasWater || p.Wetness >= 0.45f)
                        Assert.That(host.Find("ReactiveWaterHD"), Is.Not.Null, $"Wet/water Map {ch + 1:00} must attach ReactiveWaterHD.");
                }

                Assert.That(uniqueShafts.Count, Is.EqualTo(10), "Each of the 10 maps must have a distinct directional lighting identity.");
            }
            finally
            {
                Object.DestroyImmediate(root.gameObject);
            }
        }

        [Test]
        public void MaterialClassifier_SeparatesKatanaFoliageClothMagicAndStone()
        {
            Assert.That(DarklightGothicEclipseProfiles.ClassifyMaterial("KatanaBlade"), Is.EqualTo(DarklightMaterialClass.Metal));
            Assert.That(DarklightGothicEclipseProfiles.ClassifyMaterial("ArvoreCopa"), Is.EqualTo(DarklightMaterialClass.Foliage));
            Assert.That(DarklightGothicEclipseProfiles.ClassifyMaterial("BandeiraSul"), Is.EqualTo(DarklightMaterialClass.Cloth));
            Assert.That(DarklightGothicEclipseProfiles.ClassifyMaterial("CristalEclipse"), Is.EqualTo(DarklightMaterialClass.Magic));
            Assert.That(DarklightGothicEclipseProfiles.ClassifyMaterial("MuroBasalto"), Is.EqualTo(DarklightMaterialClass.Stone));
        }

        [Test]
        public void WindController_ReactsToCombatAndUltimateLokiResonance()
        {
            var go = new GameObject("WindTest");
            var wind = go.AddComponent<DarklightWindController>();
            try
            {
                wind.Configure(7);
                DarklightWindController.PulseImpact(new Vector2(2f, -3f), 0.9f);
                Assert.That(wind.ActiveImpactStrength, Is.GreaterThan(0.5f));
                DarklightWindController.SetLokiResonance(new Vector2(1f, 1f), 1f);
                Assert.That(wind.ActiveLokiResonance, Is.EqualTo(1f));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
