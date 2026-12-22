using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Darklight.Tests
{
    public sealed class DarklightHdPixel064Tests
    {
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
        public void Map08HdPixelLab_OnlyTargetsChapter7()
        {
            var root = new GameObject("MapLabTest").transform;
            try
            {
                var map = new DarklightMapDefinition
                {
                    Bounds = new Rect(-10, -10, 20, 20),
                    Art = new DarklightMapArt()
                };
                DarklightMap08DepthPilot.Enabled = true;
                DarklightMap08DepthPilot.HdPixelEvolutionEnabled = true;

                DarklightMap08DepthPilot.Attach(root, 0, map);
                var map01 = root.Find("DepthLayer_Map01");
                Assert.That(map01, Is.Not.Null);
                Assert.That(map01.Find("GothicEclipseShaftHD"), Is.Null, "Non-lab maps must preserve 0.6.3 look.");

                DarklightMap08DepthPilot.Attach(root, 7, map);
                var map08 = root.Find("DepthLayer_Map08");
                Assert.That(map08, Is.Not.Null);
                Assert.That(map08.Find("GothicEclipseShaftHD"), Is.Not.Null, "Map 08 lab must spawn directional eclipse shaft.");
                Assert.That(map08.Find("AbyssMistMidHD"), Is.Not.Null, "Map 08 lab must spawn layered mid mist.");
                Assert.That(map08.Find("ObsidianReflectionHD"), Is.Not.Null, "Map 08 lab must spawn obsidian glint.");
            }
            finally
            {
                Object.DestroyImmediate(root.gameObject);
            }
        }
    }
}
