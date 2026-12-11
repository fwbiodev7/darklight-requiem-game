using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Darklight.Tests
{
    public sealed class DarklightIntegralMapPlayTests
    {
        [TearDown] public void TearDown() => DarklightTestCleanup.ResetCampaignAndStorage();
        [UnityTest]
        public IEnumerator CampaignLoadsTheTenIntegralMapsAndKeepsTheirRoutes()
        {
            DarklightAutomation.Silent = true;
            AudioListener.volume = 0;
            string save = Path.Combine(Application.dataPath, "../work/integral-map-tests", Guid.NewGuid() + ".json");
            using (DarklightProgress.IsolateStorageForTests(save))
            {
                yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");
                yield return null;
                var campaign = DarklightCampaign.Instance;
                Assert.That(campaign, Is.Not.Null);
                var path = new List<Vector2>();

                for (int chapter = 0; chapter < 10; chapter++)
                {
                    campaign.PreviewChapter(chapter);
                    yield return null;
                    yield return null;
                    Physics2D.SyncTransforms();

                    string context = $"Fase {chapter + 1:00}";
                    var map = campaign.Map;
                    Assert.That(map.Approved, Is.True, context);
                    var scenery = GameObject.Find("MapaIlustradoAprovado");
                    Assert.That(scenery, Is.Not.Null, context);
                    var modules = map.Art.floorDetails.Where(detail => detail.baseLayer).ToArray();
                    Assert.That(modules.Length, Is.EqualTo(6), context);
                    Assert.That(modules.Sum(d => d.width * d.height), Is.EqualTo(map.Art.width * map.Art.height), context);

                    foreach (var module in modules)
                    {
                        var node = scenery.transform.Find(module.asset);
                        Assert.That(node, Is.Not.Null, $"{context}, {module.asset}");
                        var renderer = node.GetComponent<SpriteRenderer>();
                        Assert.That(renderer, Is.Not.Null, $"{context}, {module.asset}");
                        Assert.That(renderer.sprite, Is.Not.Null, $"{context}, {module.asset}");
                        Assert.That(renderer.sortingOrder, Is.EqualTo(-199), $"{context}, {module.asset}");
                        Assert.That(renderer.sprite.rect.width, Is.EqualTo(module.width * 2), $"{context}, {module.asset}");
                        Assert.That(renderer.sprite.rect.height, Is.EqualTo(module.height * 2), $"{context}, {module.asset}");
                        Assert.That(renderer.sprite.texture.filterMode, Is.EqualTo(FilterMode.Point), $"{context}, {module.asset}");
                        Assert.That(renderer.sprite.texture.mipmapCount, Is.EqualTo(1), $"{context}, {module.asset}");
                        Vector2 center = map.Art.World(new Vector2(module.x + module.width * .5f,
                                                                   module.y + module.height * .5f));
                        Assert.That(Vector2.Distance(node.localPosition, center), Is.LessThan(.001f), $"{context}, {module.asset}");
                    }

                    int elevated = scenery.GetComponentsInChildren<DarklightMapOcclusion>(true).Length;
                    Assert.That(elevated, Is.EqualTo(map.Art.foreground.Length), context);
                    Vector2 spawn = map.SafeSpawn(map.Spawn);
                    var navigation = DarklightNavigation.Instance;
                    Assert.That(navigation, Is.Not.Null, context);
                    var anchors = map.Arenas.Concat(map.Checkpoints).Concat(new[] { map.Ally, map.Relic, map.Portal });
                    foreach (Vector2 anchor in anchors)
                    {
                        Vector2 target = map.SafeSpawn(anchor);
                        Assert.That(map.Art.Contains(target), Is.True, $"{context}, destino {anchor}");
                        path.Clear();
                        Assert.That(navigation.FindPath(spawn, target, path), Is.True, $"{context}, ida até {anchor}");
                        path.Clear();
                        Assert.That(navigation.FindPath(target, spawn, path), Is.True, $"{context}, volta de {anchor}");
                    }
                }
            }
        }

        [UnityTest]
        public IEnumerator CampaignCollisionMatchesTheTenApprovedPlans()
        {
            const int step = 4;
            string export = Environment.GetEnvironmentVariable("DARKLIGHT_COLLISION_QA_DIR");
            if (!string.IsNullOrEmpty(export)) Directory.CreateDirectory(export);
            DarklightAutomation.Silent = true;
            AudioListener.volume = 0;
            string save = Path.Combine(Application.dataPath, "../work/integral-map-tests", Guid.NewGuid() + ".json");
            var issues = new List<string>();
            using (DarklightProgress.IsolateStorageForTests(save))
            {
                yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");
                yield return null;
                var campaign = DarklightCampaign.Instance;
                Assert.That(campaign, Is.Not.Null);
                for (int chapter = 0; chapter < 10; chapter++)
                {
                    campaign.PreviewChapter(chapter);
                    yield return null;
                    yield return null;
                    Physics2D.SyncTransforms();

                    var art = campaign.Map.Art;
                    string context = $"Fase {chapter + 1:00}";
                    var scenery = GameObject.Find("MapaIlustradoAprovado");
                    Assert.That(scenery, Is.Not.Null, context);
                    var geometry = scenery.transform.parent.Find("Colisão vetorial aprovada");
                    Assert.That(geometry, Is.Not.Null, context);
                    var collider = geometry.GetComponent<CompositeCollider2D>();
                    Assert.That(collider, Is.Not.Null, context);
                    Assert.That(collider.isActiveAndEnabled && !collider.isTrigger &&
                                collider.attachedRigidbody.bodyType == RigidbodyType2D.Static &&
                                collider.geometryType == CompositeCollider2D.GeometryType.Polygons &&
                                collider.pathCount > 0, Is.True, context);

                    int width = Mathf.CeilToInt(art.width / (float)step);
                    int height = Mathf.CeilToInt(art.height / (float)step);
                    var mask = string.IsNullOrEmpty(export) ? null : new Color32[width * height];
                    var examples = new List<string>();
                    var overlapping = new List<Collider2D>();
                    int blocked = 0, edge = 0, seams = 0, mismatches = 0;
                    for (int y = 0; y < height; y++)
                    for (int x = 0; x < width; x++)
                    {
                        var pixel = new Vector2(Mathf.Min(x * step + 2, art.width - .5f),
                                                Mathf.Min(y * step + 2, art.height - .5f));
                        Vector2 point = art.World(pixel);
                        bool expected = !art.Contains(point);
                        Vector2 sample = geometry.TransformPoint(point);
                        bool solid = collider.OverlapPoint(sample);
                        if (!solid && expected && IsPointQuerySeam(collider, sample, .02f / art.pixelsPerUnit, overlapping))
                        {
                            solid = true;
                            seams++;
                        }
                        if (solid) blocked++;
                        if (mask != null) mask[(height - 1 - y) * width + x] = solid
                            ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 255);
                        if (expected == solid) continue;
                        if (WithinOneSourcePixelOfEdge(pixel, art))
                        {
                            edge++;
                            continue;
                        }
                        mismatches++;
                        if (examples.Count < 6) examples.Add($"{pixel.x},{pixel.y} (sólido={solid})");
                    }
                    Assert.That(blocked, Is.InRange(1, width * height - 1), context);
                    if (mismatches > 0) issues.Add($"{context}: {mismatches} fora da borda em {string.Join("; ", examples)}");
                    Debug.Log($"DARKLIGHT COLLISION QA {chapter + 1:00}: {width * height} amostras, {blocked} sólidas, {edge} na borda, {seams} em emendas numéricas, {mismatches} divergências.");
                    if (mask != null)
                    {
                        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                        try
                        {
                            texture.SetPixels32(mask);
                            texture.Apply();
                            File.WriteAllBytes(Path.Combine(export, $"colisao-fase-{chapter + 1:00}.png"), texture.EncodeToPNG());
                        }
                        finally { UnityEngine.Object.Destroy(texture); }
                    }
                }
            }
            Assert.That(issues, Is.Empty, string.Join("\n", issues));
        }

        static bool IsPointQuerySeam(CompositeCollider2D collider, Vector2 sample, float probe, List<Collider2D> overlaps)
        {
            // Box2D can exclude an exact point on an internal seam while both sides are solid.
            // Confirm a thin physical overlap with this composite before counting the sample as solid.
            Vector2 horizontal = Vector2.right * probe;
            Vector2 vertical = Vector2.up * probe;
            bool solidAcrossSeam = (collider.OverlapPoint(sample - horizontal) && collider.OverlapPoint(sample + horizontal)) ||
                                   (collider.OverlapPoint(sample - vertical) && collider.OverlapPoint(sample + vertical));
            if (!solidAcrossSeam) return false;
            overlaps.Clear();
            Physics2D.OverlapCircle(sample, probe, ContactFilter2D.noFilter, overlaps);
            return overlaps.Contains(collider);
        }

        static bool WithinOneSourcePixelOfEdge(Vector2 pixel, DarklightMapArt art)
        {
            foreach (var shape in art.walk.Concat(art.blocked))
            {
                var points = shape.points;
                for (int current = 0, previous = points.Length - 1; current < points.Length; previous = current++)
                {
                    Vector2 start = points[previous];
                    Vector2 segment = points[current] - start;
                    if (segment.sqrMagnitude <= Mathf.Epsilon) continue;
                    float along = Mathf.Clamp01(Vector2.Dot(pixel - start, segment) / segment.sqrMagnitude);
                    if ((pixel - start - segment * along).sqrMagnitude <= 1f) return true;
                }
            }
            return false;
        }
    }
}
