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
    }
}
