using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Darklight.Tests
{
    /// <summary>
    /// Runtime collision and trigger audit for every region. The authored data can be valid on paper
    /// and still build nothing: these tests load each chapter for real and walk the landmarks the
    /// campaign teleports to, so a wall across a checkpoint or a missing composite collider fails here.
    /// </summary>
    public sealed class DarklightMapCollisionPlayTests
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
            game = DarklightCampaign.Instance;
            lab = DarklightCombatLab.Instance;
        }

        [TearDown]
        public void TearDown() => DarklightTestCleanup.ResetCampaignAndStorage();

        IEnumerator LoadRegion(int chapter)
        {
            game.PreviewChapter(chapter);
            game.Progress.checkpoint = 0;
            typeof(DarklightCampaign).GetMethod("LoadMap", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(game, new object[] { chapter });
            typeof(DarklightCampaign).GetMethod("Close", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(game, null);
            yield return null;
            yield return new WaitForFixedUpdate();
            yield return null;
        }

        static int SolidCollidersUnder(Transform root)
        {
            int count = 0;
            foreach (var collider in root.GetComponentsInChildren<Collider2D>())
                if (collider != null && !collider.isTrigger && collider.enabled &&
                    collider.GetComponentInParent<DarklightCombatant>() == null) count++;
            return count;
        }

        static bool OverlapsSolid(Transform root, Vector2 point, float radius)
        {
            foreach (var collider in Physics2D.OverlapCircleAll(point, radius))
            {
                if (collider == null || collider.isTrigger || !collider.enabled) continue;
                if (collider.GetComponentInParent<DarklightCombatant>() != null) continue;
                if (!collider.transform.IsChildOf(root)) continue;
                return true;
            }
            return false;
        }

        static bool Reachable(Vector2 from, Vector2 to)
        {
            if (DarklightNavigation.Clear(from, to)) return true;
            var route = new List<Vector2>();
            var navigation = DarklightNavigation.Instance;
            return navigation != null && navigation.FindPath(from, to, route) && route.Count > 0;
        }

        [UnityTest]
        public IEnumerator EveryRegionBuildsSolidGeometryAndAClearSpawn()
        {
            for (int chapter = 0; chapter < Chapters; chapter++)
            {
                yield return LoadRegion(chapter);
                Assert.That(game.Map, Is.Not.Null, $"Chapter {chapter} did not load a map.");
                var root = GameObject.Find(game.LevelRootName)?.transform;
                Assert.That(root, Is.Not.Null, $"Chapter {chapter} has no level root ({game.LevelRootName}).");
                Assert.That(SolidCollidersUnder(root), Is.GreaterThan(0),
                    $"Chapter {chapter} built no solid collider: the player would walk through scenery.");
                Assert.That(OverlapsSolid(root, game.Map.Spawn, .28f), Is.False,
                    $"Chapter {chapter} spawns the player inside geometry.");
                Assert.That(OverlapsSolid(root, game.Map.SafeSpawn(game.Map.Arenas[3], .4f), .24f), Is.False,
                    $"Chapter {chapter} arena 3 has no free floor for the combat rig.");
            }
        }

        [UnityTest]
        public IEnumerator EveryLandmarkOfEveryRegionIsReachableFromTheSpawn()
        {
            var failures = new List<string>();
            for (int chapter = 0; chapter < Chapters; chapter++)
            {
                yield return LoadRegion(chapter);
                var map = game.Map;
                Assert.That(map, Is.Not.Null, $"Chapter {chapter} did not load a map.");
                Vector2 spawn = map.Spawn;
                for (int checkpoint = 0; checkpoint < map.Checkpoints.Length; checkpoint++)
                    if (!Reachable(spawn, map.Checkpoints[checkpoint]))
                        failures.Add($"capítulo {chapter + 1}: checkpoint {checkpoint} sem rota a partir do spawn");
                for (int arena = 0; arena < map.Arenas.Length; arena++)
                    if (!Reachable(spawn, map.Arenas[arena]))
                        failures.Add($"capítulo {chapter + 1}: arena {arena} sem rota a partir do spawn");
                if (!Reachable(spawn, map.Relic))
                    failures.Add($"capítulo {chapter + 1}: relíquia inalcançável");
                // The ally point is a dialogue anchor rather than a path node, but Fabius still has
                // to be able to stand next to it, otherwise the conversation never opens.
                if (!Reachable(spawn, map.Ally))
                    failures.Add($"capítulo {chapter + 1}: âncora do aliado inalcançável");
            }
            Assert.That(failures, Is.Empty, "Pontos de progressão bloqueados:\n" + string.Join("\n", failures));
        }

        [UnityTest]
        public IEnumerator NoTriggerOverlapsWhereThePlayerSpawnsOrRespawns()
        {
            var failures = new List<string>();
            for (int chapter = 0; chapter < Chapters; chapter++)
            {
                yield return LoadRegion(chapter);
                var map = game.Map;
                Assert.That(map, Is.Not.Null);
                var probes = new List<(string label, Vector2 point)>
                {
                    ("spawn", map.Spawn), ("aliança", map.Ally), ("relíquia", map.Relic),
                    ("portal", map.Portal), ("arena 4", map.Arenas[map.Arenas.Length - 1])
                };
                for (int checkpoint = 0; checkpoint < map.Checkpoints.Length; checkpoint++)
                    probes.Add(($"checkpoint {checkpoint}", map.Checkpoints[checkpoint]));
                foreach (var (label, point) in probes)
                {
                    foreach (var collider in Physics2D.OverlapCircleAll(point, .3f))
                    {
                        if (collider == null || !collider.isTrigger || !collider.enabled) continue;
                        if (collider.GetComponentInParent<DarklightCombatant>() != null) continue;
                        failures.Add($"capítulo {chapter + 1}: gatilho {collider.name} cobre {label} em {point}");
                    }
                }
            }
            Assert.That(failures, Is.Empty,
                "Um gatilho no ponto de spawn dispararia sozinho:\n" + string.Join("\n", failures));
        }

        [UnityTest]
        public IEnumerator DistritoDoVinilHousesAndRoofsAreSolidAndImpassable()
        {
            yield return LoadRegion(1);
            var root = GameObject.Find(game.LevelRootName)?.transform;
            Assert.That(root, Is.Not.Null);
            var art = game.Map.Art;
            var solids = new (string label, Vector2 px)[]
            {
                ("Casa/telhado noroeste", new Vector2(300, 310)),
                ("Prédio gótico nordeste", new Vector2(1340, 355)),
                ("Casa/telhado leste", new Vector2(1340, 535)),
                ("Loja oeste", new Vector2(212, 560)),
                ("Fileira de discos sudoeste", new Vector2(472, 735)),
                ("Fileira de discos sudeste", new Vector2(1002, 745))
            };
            foreach (var (label, px) in solids)
            {
                Vector2 world = art.World(px);
                Assert.That(OverlapsSolid(root, world, .15f), Is.True, $"{label} ({px}) deve ser sólida.");
                Assert.That(Reachable(game.Map.Spawn, world), Is.False, $"{label} ({px}) não pode ser alcançável.");
            }
            // Verify diagonal/cardinal approach into top-left house cannot penetrate.
            var playerBody = lab.Player.GetComponent<Rigidbody2D>();
            Vector2 outside = art.World(new Vector2(560, 310));
            playerBody.position = outside;
            Physics2D.SyncTransforms();
            DarklightNavigation.SafeStep(playerBody, art.World(new Vector2(300, 310)) - outside);
            Assert.That(OverlapsSolid(root, playerBody.position, .12f), Is.False);
            Assert.That(art.Pixel(playerBody.position).x, Is.GreaterThan(505f),
                "Jogador não deve atravessar a parede leste da casa noroeste.");

            // Map 01 top-right roof edge regression check
            yield return LoadRegion(0);
            root = GameObject.Find(game.LevelRootName)?.transform;
            Vector2 roofEdge = game.Map.Art.World(new Vector2(1336, 160));
            Assert.That(OverlapsSolid(root, roofEdge, .12f), Is.True, "Borda do telhado nordeste da Rua das Cinzas deve ser sólida.");
        }
    }
}
