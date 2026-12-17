using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Darklight.Tests
{
    /// <summary>
    /// The archer ally used to deal instant damage with a decorative flash. These tests hold the
    /// replacement to its contract in a real scene: the arrow travels, walls stop it, it lands once,
    /// and it never reaches the player or another companion. Enemy shots keep hitting the player.
    /// </summary>
    public sealed class DarklightLadyArrowPlayTests
    {
        const float Damage = 7f;
        const float Speed = 11f;
        static readonly Vector2[] Lanes =
        {
            Vector2.right, Vector2.left, Vector2.up, Vector2.down,
            new Vector2(1f, 1f).normalized, new Vector2(-1f, 1f).normalized,
            new Vector2(1f, -1f).normalized, new Vector2(-1f, -1f).normalized
        };
        DarklightCampaign game;
        DarklightCombatLab lab;
        Collider2D[] playerColliders;
        Vector2 focus;

        [UnitySetUp]
        public IEnumerator LoadCampaign()
        {
            DarklightAutomation.Silent = true;
            yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");
            yield return null;
            game = DarklightCampaign.Instance;
            lab = DarklightCombatLab.Instance;
            game.PreviewChapter(0);
            game.Progress.checkpoint = 3;
            Call(game, "LoadMap", 0);
            Call(game, "Close");
            yield return null;
            Place(lab.Player.gameObject, game.Map.SafeSpawn(game.Map.Arenas[3], .4f));
            focus = lab.Player.transform.position;
            playerColliders = lab.Player.GetComponentsInChildren<Collider2D>();
            // The player steps out of the way: the arrow's own rules are what these tests measure.
            foreach (var collider in playerColliders) collider.enabled = false;
            Physics2D.SyncTransforms();
            yield return new WaitForFixedUpdate();
        }

        [TearDown]
        public void TearDown()
        {
            if (playerColliders != null)
                foreach (var collider in playerColliders) if (collider != null) collider.enabled = true;
            DarklightProjectile.ClearPool();
            DarklightTestCleanup.ResetCampaignAndStorage();
        }

        static void Call(object target, string name, params object[] args) =>
            typeof(DarklightCampaign).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(target, args);

        static void Place(GameObject actor, Vector2 point)
        {
            var body = actor.GetComponent<Rigidbody2D>();
            if (body != null) body.position = point;
            actor.transform.position = point;
            Physics2D.SyncTransforms();
        }

        /// <summary>Finds a genuinely open lane around the player instead of assuming the arena layout.</summary>
        bool OpenLane(out Vector2 origin, out Vector2 target)
        {
            foreach (var direction in Lanes)
            {
                Vector2 start = focus - direction * 1.5f;
                Vector2 end = focus + direction * 2.5f;
                if (!DarklightNavigation.Clear(start, end)) continue;
                origin = start;
                target = end;
                return true;
            }
            origin = focus + new Vector2(-1.5f, 0f);
            target = focus + new Vector2(2.5f, 0f);
            return false;
        }

        /// <summary>A hostile body with no AI: it can only be damaged, never dodge or fight back.</summary>
        GameObject Hostile(Vector2 point)
        {
            var host = new GameObject("ArrowFixtureHostile");
            host.transform.position = point;
            host.AddComponent<Rigidbody2D>().gravityScale = 0;
            host.AddComponent<CircleCollider2D>().radius = .3f;
            host.AddComponent<HealthSystem>().SetMaxHealth(200f, false);
            host.AddComponent<DarklightCombatant>();
            Physics2D.SyncTransforms();
            return host;
        }

        /// <summary>
        /// A companion as the projectile's faction rule sees it: the marker component is exactly
        /// what keeps an ally shot from hitting a friend.
        /// </summary>
        GameObject Companion(Vector2 point)
        {
            var host = new GameObject("ArrowFixtureCompanion");
            host.transform.position = point;
            host.AddComponent<Rigidbody2D>().gravityScale = 0;
            host.AddComponent<CircleCollider2D>().radius = .3f;
            host.AddComponent<HealthSystem>().SetMaxHealth(200f, false);
            host.AddComponent<DarklightCombatant>();
            host.AddComponent<DarklightCampaignAlly>();
            Physics2D.SyncTransforms();
            return host;
        }

        static void EnablePlayer(Collider2D[] colliders, bool state)
        {
            foreach (var collider in colliders) if (collider != null) collider.enabled = state;
            Physics2D.SyncTransforms();
        }

        [UnityTest]
        public IEnumerator AllyArrowTravelsAndLandsExactlyOnce()
        {
            Assert.That(OpenLane(out Vector2 origin, out Vector2 target), Is.True,
                "No open lane around the arena spawn; the fixture would measure the wall, not the arrow.");
            var hostile = Hostile(target);
            try
            {
                var health = hostile.GetComponent<HealthSystem>();
                Vector2 heading = (target - origin).normalized;
                DarklightProjectile.Spawn(game, origin, heading, Damage, Speed, DarklightProjectileStyle.Bullet, fromAlly: true);
                Assert.That(DarklightProjectile.ActiveCount, Is.EqualTo(1), "The shot must exist as a travelling body.");

                var shot = FirstActiveProjectile();
                Assert.That(shot, Is.Not.Null);
                Vector2 first = shot.transform.position;
                for (int frame = 0; frame < 4; frame++)
                {
                    yield return null;
                    Assert.That(health.CurrentHealth, Is.EqualTo(200f).Within(.001f),
                        "Damage may only land on contact, never at the release frame.");
                }
                shot = FirstActiveProjectile();
                Assert.That(shot, Is.Not.Null, "A 4 m shot at 11 m/s cannot be over in four frames.");
                float advanced = Vector2.Dot((Vector2)shot.transform.position - first, heading);
                Assert.That(advanced, Is.GreaterThan(.3f), "The arrow must travel along its heading.");
                float drift = Mathf.Abs(Vector2.Dot((Vector2)shot.transform.position - first,
                    new Vector2(-heading.y, heading.x)));
                Assert.That(drift, Is.LessThan(.01f), "The arrow must not drift off its line.");

                float deadline = Time.realtimeSinceStartup + 4f;
                while (Time.realtimeSinceStartup < deadline && health.CurrentHealth >= 200f - .01f) yield return null;

                Assert.That(health.CurrentHealth, Is.EqualTo(200f - Damage).Within(.001f), "One arrow, one hit.");
                for (int frame = 0; frame < 10; frame++)
                {
                    yield return null;
                    Assert.That(health.CurrentHealth, Is.EqualTo(200f - Damage).Within(.001f), "The shot must not hit twice.");
                }
                Assert.That(DarklightProjectile.ActiveCount, Is.EqualTo(0), "The arrow must retire on contact.");
            }
            finally { Object.Destroy(hostile); }
        }

        [UnityTest]
        public IEnumerator LadyArrowPassesThroughLuciusAndARecentlyReservedTarget()
        {
            Assert.That(OpenLane(out Vector2 origin, out Vector2 target), Is.True);
            Vector2 heading = (target - origin).normalized;
            Call(game, "Spawn", (RequiemEnemyKind)0, target, false);
            var eligible = game.MapEnemies[game.MapEnemies.Count - 1];
            Call(game, "Spawn", (RequiemEnemyKind)0, origin + heading * 2.5f, false);
            var reserved = game.MapEnemies[game.MapEnemies.Count - 1];
            var lucius = game.SpawnLucius(origin + heading * 1.25f);
            var fixtures = new[] { eligible, reserved, lucius };
            var otherColliders = new System.Collections.Generic.List<Collider2D>();
            try
            {
                foreach (var enemy in game.MapEnemies)
                {
                    if (enemy == eligible || enemy == reserved || enemy == lucius) continue;
                    foreach (var collider in enemy.GetComponentsInChildren<Collider2D>())
                    {
                        if (!collider.enabled) continue;
                        otherColliders.Add(collider);
                        collider.enabled = false;
                    }
                }
                for (int i = 0; i < fixtures.Length; i++)
                {
                    var fixture = fixtures[i];
                    fixture.body.constraints = RigidbodyConstraints2D.FreezeAll;
                    fixture.GetComponent<CircleCollider2D>().offset = Vector2.zero;
                    Place(fixture.gameObject, i == 0 ? target : origin + heading * (i == 1 ? 2.5f : 1.25f));
                }
                float eligibleHp = eligible.Health.CurrentHealth;
                float reservedHp = reserved.Health.CurrentHealth;
                float luciusHp = lucius.Health.CurrentHealth;
                Assert.That(reserved.Vulnerable, Is.False);
                DarklightProjectile.Spawn(game, origin, heading, Damage, Speed, DarklightProjectileStyle.Arrow, fromAlly: true);
                Assert.That(reserved.Control(.65f), Is.True, "An opening begins after the arrow leaves the bow.");

                float deadline = Time.realtimeSinceStartup + 4f;
                while (Time.realtimeSinceStartup < deadline && eligible.Health.CurrentHealth >= eligibleHp - .01f)
                    yield return null;

                Assert.That(lucius.Health.CurrentHealth, Is.EqualTo(luciusHp));
                Assert.That(reserved.Health.CurrentHealth, Is.EqualTo(reservedHp));
                Assert.That(eligible.Health.CurrentHealth, Is.EqualTo(eligibleHp - Damage).Within(.001f));
            }
            finally
            {
                foreach (var collider in otherColliders)
                    if (collider != null) collider.enabled = true;
                foreach (var fixture in fixtures) Object.Destroy(fixture.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator AllyArrowStopsAtTheFirstWall()
        {
            Assert.That(OpenLane(out Vector2 origin, out Vector2 target), Is.True,
                "No open lane around the arena spawn; the fixture would measure the wall, not the arrow.");
            var hostile = Hostile(target);
            var wall = new GameObject("ArrowFixtureWall");
            try
            {
                Vector2 heading = (target - origin).normalized;
                wall.transform.position = Vector2.Lerp(origin, target, .5f);
                var box = wall.AddComponent<BoxCollider2D>();
                box.size = new Vector2(Mathf.Abs(heading.x) > .5f ? .2f : 3f, Mathf.Abs(heading.x) > .5f ? 3f : .2f);
                Physics2D.SyncTransforms();
                var health = hostile.GetComponent<HealthSystem>();
                DarklightProjectile.Spawn(game, origin, heading, Damage, Speed, DarklightProjectileStyle.Bullet, fromAlly: true);
                float deadline = Time.realtimeSinceStartup + 3f;
                while (Time.realtimeSinceStartup < deadline && DarklightProjectile.ActiveCount > 0) yield return null;
                Assert.That(DarklightProjectile.ActiveCount, Is.EqualTo(0), "The arrow must stop at the wall.");
                Assert.That(health.CurrentHealth, Is.EqualTo(200f).Within(.001f),
                    "A target behind cover must not be hit; that is the point of a real projectile.");
            }
            finally
            {
                Object.Destroy(wall);
                Object.Destroy(hostile);
            }
        }

        [UnityTest]
        public IEnumerator AllyArrowNeverReachesThePlayer()
        {
            Assert.That(OpenLane(out Vector2 origin, out Vector2 target), Is.True);
            var health = lab.Player.GetComponent<HealthSystem>();
            float before = health.CurrentHealth;
            EnablePlayer(playerColliders, true);
            try
            {
                // Aim exactly through the player, who now stands in the middle of the lane.
                Vector2 heading = (target - origin).normalized;
                DarklightProjectile.Spawn(game, focus - heading * 1.5f, heading, Damage, Speed,
                    DarklightProjectileStyle.Bullet, fromAlly: true);
                for (int frame = 0; frame < 90 && DarklightProjectile.ActiveCount > 0; frame++) yield return null;
                Assert.That(health.CurrentHealth, Is.EqualTo(before).Within(.001f), "An ally arrow must never hurt Fabius.");
                Assert.That(DarklightProjectile.ActiveCount, Is.EqualTo(0), "Passing the player, the arrow must still retire.");
            }
            finally { EnablePlayer(playerColliders, false); }
        }

        [UnityTest]
        public IEnumerator AllyArrowNeverReachesAnotherCompanion()
        {
            Assert.That(OpenLane(out Vector2 origin, out Vector2 target), Is.True);
            var companion = Companion(target);
            try
            {
                var health = companion.GetComponent<HealthSystem>();
                DarklightProjectile.Spawn(game, origin, (target - origin).normalized, Damage, Speed,
                    DarklightProjectileStyle.Bullet, fromAlly: true);
                for (int frame = 0; frame < 90 && DarklightProjectile.ActiveCount > 0; frame++) yield return null;
                Assert.That(health.CurrentHealth, Is.EqualTo(200f).Within(.001f), "No friendly fire between companions.");
            }
            finally { Object.Destroy(companion); }
        }

        [UnityTest]
        public IEnumerator EnemyShotsStillReachThePlayer()
        {
            Assert.That(OpenLane(out Vector2 origin, out Vector2 target), Is.True);
            var health = lab.Player.GetComponent<HealthSystem>();
            float before = health.CurrentHealth;
            EnablePlayer(playerColliders, true);
            try
            {
                Vector2 heading = (target - origin).normalized;
                DarklightProjectile.Spawn(game, focus - heading * 1.5f, heading, 9f, Speed,
                    DarklightProjectileStyle.Bullet);
                float deadline = Time.realtimeSinceStartup + 3f;
                while (Time.realtimeSinceStartup < deadline && health.CurrentHealth >= before - .01f) yield return null;
                Assert.That(health.CurrentHealth, Is.LessThan(before), "Enemy shots keep the behaviour the QA validated.");
            }
            finally { EnablePlayer(playerColliders, false); }
        }

        [UnityTest]
        public IEnumerator TheLadyLaunchesThatArrowFromHerOwnReleaseFrame()
        {
            lab.Player.ResetModel();
            Place(lab.Player.gameObject, game.Map.SafeSpawn(game.Map.Arenas[3]));
            yield return null;
            Assert.That(game.MapEnemies, Is.Not.Empty, "The guardians must exist before the archer has anything to shoot.");
            Call(game, "CallLady");
            var ally = Object.FindFirstObjectByType<DarklightCampaignAlly>();
            Assert.That(ally, Is.Not.Null, "The Lady must answer the call.");

            float deadline = Time.realtimeSinceStartup + 15f;
            bool launched = false;
            string captureDirectory = System.Environment.GetEnvironmentVariable("DARKLIGHT_ART_QA_DIR");
            bool walkCaptured = false;
            while (Time.realtimeSinceStartup < deadline && !launched)
            {
                yield return null;
                launched = DarklightProjectile.ActiveCount > 0;
                if (captureDirectory != null && !walkCaptured)
                    walkCaptured = CaptureLadyPose(ally, "Walk", captureDirectory);
            }
            Assert.That(launched, Is.True, "Her release frame must spawn a travelling arrow, not instant damage.");
            if (captureDirectory != null)
                CaptureLadyPose(ally, "Shot", captureDirectory);
        }

        [UnityTest]
        public IEnumerator SylvieFollowsTheCosmeticAcrossReloadAndFiresWithoutReplacingTheAlly()
        {
            int old = game.EquippedCosmetic;
            try
            {
                Assert.That(game.TryEquipCosmetic(1), Is.True);
                Call(game, "LoadEquippedCosmetic");
                Assert.That(game.LadySkin, Is.EqualTo(DarklightLadySkins.Sylvie));
                Call(game, "LoadMap", 0);
                Call(game, "Close");
                yield return null;
                Assert.That(game.LadySkin, Is.EqualTo(DarklightLadySkins.Sylvie));
                yield return TheLadyLaunchesThatArrowFromHerOwnReleaseFrame();
                var ally = Object.FindFirstObjectByType<DarklightCampaignAlly>();
                Assert.That(ally, Is.Not.Null);
                var renderer = ally.GetComponentInChildren<SpriteRenderer>();
                Assert.That(renderer.sprite.name, Does.StartWith("Sylvie_Shot_"));
                Assert.That(ally.State, Is.Not.EqualTo(DarklightCampaignAlly.AllyState.Dodge));
                Assert.That(game.TryEquipCosmetic(0), Is.True);
                Assert.That(game.LadySkin, Is.EqualTo(DarklightLadySkins.ReadPreference()));
                Assert.That(Object.FindFirstObjectByType<DarklightCampaignAlly>(), Is.SameAs(ally));
            }
            finally { game.TryEquipCosmetic(old); }
        }

        bool CaptureLadyPose(DarklightCampaignAlly ally, string action, string directory)
        {
            var renderer = ally.GetComponentInChildren<SpriteRenderer>();
            if (renderer == null || renderer.sprite == null ||
                (!renderer.sprite.name.StartsWith($"Lady_{action}_", System.StringComparison.Ordinal) &&
                 !renderer.sprite.name.StartsWith($"Sylvie_{action}_", System.StringComparison.Ordinal)))
                return false;

            var camera = lab.WorldCamera;
            var previousPosition = camera.transform.position;
            var previousSize = camera.orthographicSize;
            var previousTarget = RenderTexture.active;
            var image = new Texture2D(640, 360, TextureFormat.RGB24, false);
            var target = RenderTexture.GetTemporary(image.width, image.height, 24);
            try
            {
                Vector3 center = renderer.bounds.center;
                camera.transform.position = new Vector3(center.x, center.y, previousPosition.z);
                camera.orthographicSize = 2.8f;
                DarklightNativeCapture.Render(camera, target);
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, image.width, image.height), 0, 0);
                image.Apply();
                Directory.CreateDirectory(directory);
                File.WriteAllBytes(Path.Combine(directory, renderer.sprite.name + ".png"), image.EncodeToPNG());
                return true;
            }
            finally
            {
                RenderTexture.active = previousTarget;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(image);
                camera.transform.position = previousPosition;
                camera.orthographicSize = previousSize;
            }
        }

        [UnityTest]
        public IEnumerator TriggersNeverStopAnArrow()
        {
            Assert.That(OpenLane(out Vector2 origin, out Vector2 target), Is.True);
            var hostile = Hostile(target);
            var trigger = new GameObject("ArrowFixtureTrigger");
            try
            {
                Vector2 heading = (target - origin).normalized;
                trigger.transform.position = Vector2.Lerp(origin, target, .5f);
                var box = trigger.AddComponent<BoxCollider2D>();
                box.isTrigger = true;
                box.size = new Vector2(3f, 3f);
                Physics2D.SyncTransforms();
                var health = hostile.GetComponent<HealthSystem>();
                DarklightProjectile.Spawn(game, origin, heading, Damage, Speed, DarklightProjectileStyle.Bullet, fromAlly: true);
                float deadline = Time.realtimeSinceStartup + 3f;
                while (Time.realtimeSinceStartup < deadline && health.CurrentHealth >= 200f - .01f) yield return null;
                Assert.That(health.CurrentHealth, Is.EqualTo(200f - Damage).Within(.001f),
                    "A trigger volume must not shield a target from a real arrow.");
            }
            finally
            {
                Object.Destroy(trigger);
                Object.Destroy(hostile);
            }
        }

        static DarklightProjectile FirstActiveProjectile()
        {
            foreach (var shot in Object.FindObjectsByType<DarklightProjectile>(FindObjectsInactive.Exclude))
                if (shot.gameObject.activeSelf) return shot;
            return null;
        }
    }
}
