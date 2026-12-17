using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Darklight.Tests
{
    public sealed class DarklightUltimateLokiCombatTests
    {
        static readonly Vector2[] EightDirections =
        {
            Vector2.down, new Vector2(-1, -1).normalized, Vector2.left, new Vector2(-1, 1).normalized,
            Vector2.up, new Vector2(1, 1).normalized, Vector2.right, new Vector2(1, -1).normalized
        };

        static void EquipWeapon(DarklightCampaign game, DarklightFighter fighter, int weapon)
        {
            game.Progress.equippedWeapon = weapon;
            var wc = fighter.GetComponent<DarklightWeaponController>();
            if (wc != null)
                typeof(DarklightWeaponController).GetProperty("Equipped")?.SetValue(wc, game.weaponDefinitions[weapon]);
            fighter.loadout = game.weaponDefinitions[weapon].loadout;
            fighter.ResetModel();
        }

        [UnityTest]
        public IEnumerator UltimateLokiSpeedAndFourAttacksWorkAcrossEightDirections()
        {
            DarklightAutomation.Silent = true;
            yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");
            yield return null;

            var game = DarklightCampaign.Instance;
            var lab = DarklightCombatLab.Instance;
            game.PreviewChapter(0);
            typeof(DarklightCampaign).GetMethod("LoadMap", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(game, new object[] { 0 });
            typeof(DarklightCampaign).GetMethod("Close", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(game, null);
            yield return null;

            var fighter = lab.Player.GetComponent<DarklightFighter>();

            foreach (int weapon in new[] { 0, DarklightRuinFistsProfile.WeaponIndex })
            {
                EquipWeapon(game, fighter, weapon);
                var model = fighter.Model;
                model.FormStyle = 2;

                model.Tick(0.01f, new CombatInput { lightPressed = true }, 1f);
                Assert.That(model.State, Is.EqualTo(CombatState.Attack));
                Assert.That(model.Attack.kind, Is.EqualTo(StrikeKind.Light));
                model.StoriesSkin = false;
                Assert.That(DarklightFighter.UltimateLokiSpeedMultiplier(model), Is.EqualTo(1f));
                model.StoriesSkin = true;
                Assert.That(DarklightFighter.UltimateLokiSpeedMultiplier(model), Is.EqualTo(1.35f).Within(.001f));
                fighter.ResetModel();
                model = fighter.Model;
                model.FormStyle = 2;

                model.Tick(0.01f, new CombatInput { heavyPressed = true }, 1f);
                model.Tick(0.01f, new CombatInput { heavyReleased = true }, 1f);
                Assert.That(model.State, Is.EqualTo(CombatState.Attack));
                Assert.That(model.Attack.kind, Is.EqualTo(StrikeKind.Heavy));
                model.StoriesSkin = false;
                Assert.That(DarklightFighter.UltimateLokiSpeedMultiplier(model), Is.EqualTo(1f));
                model.StoriesSkin = true;
                Assert.That(DarklightFighter.UltimateLokiSpeedMultiplier(model), Is.EqualTo(.80f).Within(.001f));
                fighter.ResetModel();
            }

            EquipWeapon(game, fighter, 0);
            var baseModel = fighter.Model;
            baseModel.FormStyle = 0;
            baseModel.Tick(0.01f, new CombatInput { lightPressed = true }, 1f);
            Assert.That(DarklightFighter.UltimateLokiSpeedMultiplier(baseModel), Is.EqualTo(1f).Within(.001f));
            fighter.ResetModel();

            foreach (var dir in EightDirections)
            {
                var dirModel = fighter.Model;
                dirModel.FormStyle = 2;
                dirModel.Tick(0.01f, new CombatInput { move = dir, lightPressed = true }, 1f);
                Assert.That(dirModel.State, Is.EqualTo(CombatState.Attack));
                fighter.ResetModel();
            }

            DarklightTestCleanup.ResetCampaignAndStorage();
        }

        [UnityTest]
        public IEnumerator CaptureUltimateLokiFourAttacksFrames()
        {
            DarklightAutomation.Silent = true;
            yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");
            yield return null;

            var game = DarklightCampaign.Instance;
            var lab = DarklightCombatLab.Instance;
            game.PreviewChapter(0);
            typeof(DarklightCampaign).GetMethod("LoadMap", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(game, new object[] { 0 });
            typeof(DarklightCampaign).GetMethod("Close", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(game, null);
            yield return null;

            game.TryEquipCosmetic(1);
            game.Progress.formsUnlocked = 3;
            game.Progress.preferredForm = 2;
            typeof(DarklightCampaign).GetProperty("Energy").SetValue(game, 100f);
            game.TryTransformPlayer();
            float deadline = Time.realtimeSinceStartup + 4f;
            while (game.Transforming && Time.realtimeSinceStartup < deadline) yield return null;

            var fighter = lab.Player.GetComponent<DarklightFighter>();
            var model = fighter.Model;
            yield return null;
            Assert.That(model.LightChainSuppressed, Is.False);

            var dummy = new GameObject("LokiTargetDummy");
            Vector2 playerPos = game.Map.Spawn + Vector2.up * 1.4f;
            fighter.GetComponent<Rigidbody2D>().position = playerPos;
            fighter.transform.position = playerPos;
            dummy.transform.position = playerPos + Vector2.right * 1.15f;
            dummy.AddComponent<Rigidbody2D>().gravityScale = 0;
            dummy.AddComponent<CircleCollider2D>().radius = .35f;
            dummy.AddComponent<HealthSystem>().SetMaxHealth(9999f, false);
            dummy.AddComponent<DarklightCombatant>();
            Physics2D.SyncTransforms();

            fighter.enabled = false;
            string rootOut = Path.Combine(Application.dataPath, "..", "outputs", "loki-gifs");
            var cases = new (string name, int weapon, bool heavy)[]
            {
                ("sword_light", 0, false),
                ("sword_heavy", 0, true),
                ("fists_light", DarklightRuinFistsProfile.WeaponIndex, false),
                ("fists_heavy", DarklightRuinFistsProfile.WeaponIndex, true)
            };

            var cam = lab.WorldCamera;
            var view = fighter.GetComponent<DarklightCharacterView>();
            var resolveStrike = typeof(DarklightFighter).GetMethod("ResolveStrike", BindingFlags.NonPublic | BindingFlags.Instance);
            var rt = new RenderTexture(640, 360, 24);
            var shot = new Texture2D(640, 360, TextureFormat.RGB24, false);

            try
            {
                foreach (var (name, weapon, heavy) in cases)
                {
                    string dirPath = Path.Combine(rootOut, name);
                    Directory.CreateDirectory(dirPath);
                    EquipWeapon(game, fighter, weapon);
                    model = fighter.Model;
                    model.FormStyle = 2;
                    cam.transform.position = new Vector3(playerPos.x + .4f, playerPos.y + .4f, -10f);

                    float mult = heavy ? .80f : 1.35f;
                    if (heavy)
                    {
                        model.Tick(0.01f, new CombatInput { aim = Vector2.right, heavyPressed = true }, 1f);
                        model.Tick(0.01f, new CombatInput { aim = Vector2.right, heavyReleased = true }, 1f);
                    }
                    else
                    {
                        model.Tick(0.01f, new CombatInput { aim = Vector2.right, lightPressed = true }, 1f);
                    }

                    for (int f = 0; f < 16; f++)
                    {
                        model.Tick(0.035f, new CombatInput { aim = Vector2.right }, mult);
                        if (model.ActiveThisTick) resolveStrike?.Invoke(fighter, new object[] { game });
                        view.Present(model, Vector2.zero);
                        yield return null;
                        var prevTarget = cam.targetTexture;
                        var prevActive = RenderTexture.active;
                        cam.targetTexture = rt;
                        cam.Render();
                        RenderTexture.active = rt;
                        shot.ReadPixels(new Rect(0, 0, 640, 360), 0, 0);
                        shot.Apply();
                        cam.targetTexture = prevTarget;
                        RenderTexture.active = prevActive;
                        File.WriteAllBytes(Path.Combine(dirPath, $"frame_{f:00}.png"), shot.EncodeToPNG());
                    }
                }
            }
            finally
            {
                fighter.enabled = true;
                Object.Destroy(shot);
                rt.Release();
                Object.Destroy(rt);
                Object.Destroy(dummy);
                DarklightTestCleanup.ResetCampaignAndStorage();
            }
        }
    }
}
