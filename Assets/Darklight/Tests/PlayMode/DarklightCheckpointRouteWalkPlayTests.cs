using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Darklight.Tests.EndToEnd;

namespace Darklight.Tests
{
    /// <summary>
    /// The standalone E2E once reported "Movement input stuck" while walking from the second seal to
    /// the third arena in phase 2. Editor reproduction walked the whole chapter without stalling, so
    /// the defect is state dependent; this test keeps the exact route under contract for every
    /// chapter, driven by the same virtual input the E2E uses, and fails on the first stall.
    /// </summary>
    public sealed class DarklightCheckpointRouteWalkPlayTests
    {
        const int Chapters = 10;
        DarklightCampaign game;
        DarklightCombatLab lab;
        readonly Vector3[] corners = new Vector3[4];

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

        void Enter(int chapter, int checkpoint)
        {
            game.PreviewChapter(chapter);
            game.Progress.checkpoint = checkpoint;
            typeof(DarklightCampaign).GetMethod("LoadMap", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(game, new object[] { chapter });
            typeof(DarklightCampaign).GetMethod("Close", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(game, null);
        }

        static void Place(DarklightFighter player, Vector2 point)
        {
            player.ResetModel();
            player.GetComponent<Rigidbody2D>().position = point;
            player.transform.position = point;
            Physics2D.SyncTransforms();
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator EveryChapterWalksFromTheSecondSealToTheFinalArena()
        {
            var stalled = new List<string>();
            for (int chapter = 0; chapter < Chapters; chapter++)
            {
                Enter(chapter, 2);
                yield return null;
                yield return null;
                var start = game.Map.SafeSpawn(game.Map.Arenas[2]);
                var arena = game.Map.Arenas[3];
                // Stop just short of the arena so its encounter (or boss intro) cannot pause input.
                var goal = game.Map.SafeSpawn(Vector2.Lerp(start, arena, .72f));
                Place(lab.Player, start);
                using (var player = new DarklightEndToEndPlayer(lab))
                {
                    string failure = null;
                    float deadline = Time.realtimeSinceStartup + 30f;
                    float travelled = 0f;
                    while (Time.realtimeSinceStartup < deadline)
                    {
                        bool arrived = false;
                        try { arrived = player.Navigate(goal, .8f); }
                        catch (System.Exception error) { failure = error.Message; }
                        travelled = Mathf.Max(travelled, Vector2.Distance(player.Position, start));
                        if (arrived || failure != null) break;
                        yield return null;
                    }
                    // The contract is "movement never stops", not "every narrative gate lets the
                    // walk finish": the final chapter legitimately takes over with its duel.
                    if (failure != null) stalled.Add("chapter " + (chapter + 1) + ": " + failure);
                    else if (travelled < 4f)
                        stalled.Add("chapter " + (chapter + 1) + ": only " + travelled.ToString("0.0") + " m in 30 s");
                }
            }
            Assert.That(stalled, Is.Empty, "Movement stalled on the checkpoint route:\n" + string.Join("\n", stalled));
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator AnEnemyBodyNeverStopsThePlayer()
        {
            Enter(0, 2);
            yield return null;
            yield return null;
            var here = game.Map.SafeSpawn(game.Map.Arenas[2]);
            Place(lab.Player, here);
            var playerCollider = lab.Player.GetComponent<Collider2D>();
            Assert.That(playerCollider, Is.Not.Null);
            var spawn = typeof(DarklightCampaign).GetMethod("Spawn", BindingFlags.NonPublic | BindingFlags.Instance);
            var blocker = (DarklightEnemy)null;
            var spawned = (DarklightEnemy)null;
            for (int attempt = 0; attempt < 8 && spawned == null; attempt++)
            {
                var point = here + Vector2.right * (.6f + attempt * .2f);
                spawn.Invoke(game, new object[] { RequiemEnemyKind.Armored, point, false });
                foreach (var enemy in game.MapEnemies)
                    if (enemy != null && Vector2.Distance(enemy.body.position, point) < 1.2f) spawned = enemy;
            }
            Assert.That(spawned, Is.Not.Null, "The test enemy never spawned.");
            // Freeze the brain, keep the body: this measures whether a body in the way blocks feet,
            // not whether an attack or knockback stops the player.
            spawned.enabled = false;
            blocker = spawned;
            var enemyCollider = blocker.GetComponent<Collider2D>();
            Assert.That(Physics2D.GetIgnoreCollision(enemyCollider, playerCollider), Is.True,
                "An enemy body collides with the player's feet, so a pack can pin him.");
            var before = lab.Player.transform.position;
            float worst = 0f;
            using (var driver = new DarklightEndToEndPlayer(lab))
            {
                for (int frame = 0; frame < 90; frame++)
                {
                    driver.Frame(Vector2.right);
                    yield return null;
                    worst = Mathf.Max(worst, Vector2.Distance(lab.Player.transform.position, before));
                }
            }
            Assert.That(worst, Is.GreaterThan(.6f),
                "The player could not move past a body standing in his path (" + worst.ToString("0.00") + " m).");
        }
    }
}
