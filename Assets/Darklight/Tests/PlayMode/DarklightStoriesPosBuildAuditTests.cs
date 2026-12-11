#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Darklight.Tests
{
    public sealed class DarklightStoriesPosBuildAuditTests
    {
        static readonly string[] Directions = { "S", "SW", "W", "NW", "N", "NE", "E", "SE" };

        [Test]
        public void ArcaneBurstGeometryMatchesVisualReachAndDeduplicates()
        {
            var attack = ScriptableObject.CreateInstance<AttackDefinition>();
            try
            {
                attack.kind = StrikeKind.Light;
                attack.range = 1.25f;
                attack.width = .75f;
                attack.hitPulses = 1;
                Vector2 origin = new Vector2(0f, 0f) + DarklightArcaneBurstGeometry.PalmFloorOffset(Vector2.right);
                float scale = DarklightArcaneBurstGeometry.Scale(attack, 0);
                DarklightArcaneBurstGeometry.Sample(origin, Vector2.right, scale, false, 1f, out Vector2 endCenter, out Vector2 endSize);
                float visualMaxX = endCenter.x + endSize.x * .5f;

                // Target inside visual burst beyond old 1.25m range must be hit by swept burst.
                Vector2 farTarget = new Vector2(visualMaxX - .1f, 0f);
                Assert.That(farTarget.x, Is.GreaterThan(attack.range));
                Assert.That(DarklightArcaneBurstGeometry.SweptContains(origin, Vector2.right, scale, false, 0f, 1f, farTarget, 0f), Is.True);

                // Target outside lateral width or behind must miss.
                Assert.That(DarklightArcaneBurstGeometry.SweptContains(origin, Vector2.right, scale, false, 0f, 1f,
                    new Vector2(endCenter.x, endSize.y * .5f + .2f), 0f), Is.False);
                Assert.That(DarklightArcaneBurstGeometry.SweptContains(origin, Vector2.right, scale, false, 0f, 1f,
                    new Vector2(-1f, 0f), 0f), Is.False);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(attack);
            }
        }

        [Test]
        public void KatanaBladeSweepCoversHitMissBoundaryAndSampleJump()
        {
            Vector2 b0 = new Vector2(0f, 0f), t0 = new Vector2(0f, 1.4f);
            Vector2 b1 = new Vector2(0f, 0f), t1 = new Vector2(1.4f, 0f);

            // Hit along swept arc (even when jumping from vertical to horizontal in one frame).
            Assert.That(DarklightBladeGeometry.SweptSegmentContains(b0, t0, b1, t1, new Vector2(.7f, .7f)), Is.True);
            // Boundary hit within blade radius.
            Assert.That(DarklightBladeGeometry.SweptSegmentContains(b0, t0, b1, t1, new Vector2(1.55f, 0f), .28f), Is.True);
            // Miss outside reach.
            Assert.That(DarklightBladeGeometry.SweptSegmentContains(b0, t0, b1, t1, new Vector2(2.2f, 0f), .28f), Is.False);
        }

        [UnityTest]
        public IEnumerator RuaDasCinzasAuditsFormsWeaponsDirectionsAndArcaneReach() => AuditCampaign();

        [UnityTest]
        public IEnumerator RuaDasCinzasShowsRupturaArcanaWalkSouthAndEast() => AuditCampaign(1);

        [UnityTest]
        public IEnumerator RuaDasCinzasShowsNormalArcaneWalkSouthAndEast() => AuditCampaign(0);

        static IEnumerator AuditCampaign(int? focusedForm = null)
        {
            Assert.That(SystemInfo.graphicsDeviceType, Is.EqualTo(GraphicsDeviceType.Direct3D11));
            string output = DarklightTestOutput.GetDirectory("stories-pos-build-20261205");
            string savePath = Path.GetFullPath(Path.Combine(Application.dataPath, "../work/stories-pos-build-20261205", Guid.NewGuid() + ".json"));
            using var saves = DarklightProgress.IsolateStorageForTests(savePath);
            float oldVolume = AudioListener.volume;
            bool oldPause = AudioListener.pause, oldSilent = DarklightAutomation.Silent;
            int oldRate = Time.captureFramerate;
            var oldBackground = InputSystem.settings.backgroundBehavior;
            var oldInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            Gamepad pad = null;
            try
            {
                AudioListener.volume = 0;
                AudioListener.pause = true;
                DarklightAutomation.Silent = true;
                Time.captureFramerate = 60;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");
                yield return null;
                yield return null;

                var game = DarklightCampaign.Instance;
                var lab = DarklightCombatLab.Instance;
                Assert.That(lab?.Player, Is.Not.Null);
                game.PreviewCampaign();
                yield return null;
                game.SelectSkin(0, false);
                Assert.That(game.TryEquipCosmetic(1), Is.True);
                foreach (var enemy in game.MapEnemies)
                    if (enemy != null) enemy.enabled = false;

                var player = lab.Player;
                var body = player.GetComponent<Rigidbody2D>();
                var art = player.GetComponentInChildren<SpriteRenderer>();
                var camera = lab.WorldCamera;
                Vector2 start = game.Map.SafeSpawn(game.Map.Spawn);
                camera.GetComponent<DarklightLabCamera>().enabled = false;
                camera.transform.position = (Vector3)start + Vector3.forward * camera.transform.position.z;
                pad = InputSystem.AddDevice<Gamepad>();
                game.Progress.formsUnlocked = 3;
                lab.SetPaused(false);

                int arcaneWalkAuthored = 0;
                int arcaneWalkSafeHold = 0;
                for (int form = 0; form <= 2; form++)
                {
                    if (focusedForm.HasValue && form != focusedForm.Value) continue;
                    if (form == 0)
                    {
                        if (game.PresentedForm != 0)
                        {
                            game.Progress.preferredForm = 0;
                            game.Blood.Set(100);
                            game.TryTransformPlayer();
                            for (int f = 0; f < 300 && game.Transforming; f++) yield return null;
                        }
                    }
                    else
                    {
                        game.Progress.preferredForm = form;
                        game.Blood.Set(100);
                        if (game.PresentedForm != form)
                        {
                            if (game.PresentedForm != 0)
                            {
                                game.TryTransformPlayer();
                                for (int f = 0; f < 300 && game.Transforming; f++) yield return null;
                            }
                            Assert.That(game.TryTransformPlayer(), Is.True);
                            for (int f = 0; f < 300 && game.Transforming; f++) yield return null;
                        }
                    }
                    Assert.That(game.PresentedForm, Is.EqualTo(form));

                    // Verify Katana (0) and Punhos Arcanos (2) across 8 directions
                    game.Progress.weaponUnlocks |= 4;
                    foreach (int weapon in new[] { 0, 2 })
                    {
                        if (focusedForm.HasValue && weapon != 2) continue;
                        game.Progress.equippedWeapon = weapon;
                        game.Weapons.Restore();
                        Assert.That((int)game.Weapons.Equipped.id, Is.EqualTo(weapon));
                        player.ResetModel();
                        body.position = start;
                        player.transform.position = start;
                        Physics2D.SyncTransforms();

                        for (int dir = 0; dir < 8; dir++)
                        {
                            Vector2 aim = Quaternion.Euler(0, 0, -45 * dir) * Vector2.down;
                            string direction = Directions[dir];
                            bool newWalk = weapon == 2 && form < 2 && (direction == "E" || direction == "S");
                            if (focusedForm.HasValue && !newWalk) continue;
                            string formPrefix = form == 1 ? "RupturaArcana_" : "";
                            string atlasName = "FabiusStoriesV3_" + formPrefix + "ArcaneWalk_" + direction;
                            var newWalkPoses = newWalk ? new HashSet<Sprite>() : null;
                            bool sawWalk = false;
                            if (newWalk)
                            {
                                body.position = start;
                                player.transform.position = start;
                                Physics2D.SyncTransforms();
                            }
                            // Walk 10 frames so FixedUpdate + TrackStoriesWalk engage, then stop 12 frames to verify Idle return.
                            for (int f = 0; f < 22; f++)
                            {
                                InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = f < 10 ? aim : Vector2.zero });
                                yield return null;
                                if (f >= 4 && f < 10 && art.sprite != null &&
                                    (art.sprite.name.Contains("ArcaneWalk_") || art.sprite.name.Contains("_Walk_")))
                                    sawWalk = true;
                                if (newWalk && f < 10 && art.sprite != null &&
                                    art.sprite.name.StartsWith(atlasName + "_", StringComparison.Ordinal) &&
                                    newWalkPoses.Add(art.sprite) && newWalkPoses.Count == 2)
                                    DarklightNativeCapture.Screen(Path.Combine(output, $"form{form}-arcane-walk-{direction}.png"), true);
                            }
                            if (newWalk)
                            {
                                Assert.That(newWalkPoses.Count, Is.GreaterThanOrEqualTo(2), $"{atlasName} did not animate its own atlas.");
                                Assert.That(DarklightStoriesBank.TryArcaneIdle(dir, out var idle, form), Is.True);
                                Assert.That(art.sprite, Is.SameAs(idle), $"{atlasName} must return to arcane idle.");
                            }
                            Assert.That(art.sprite, Is.Not.Null, $"Null sprite at form={form} weapon={weapon} dir={Directions[dir]}");
                            Assert.That(art.sprite.texture.name, Does.StartWith("FabiusStoriesV3_"),
                                $"Incompatible fallback sprite {art.sprite.name} at form={form} weapon={weapon} dir={Directions[dir]}");
                            if (weapon == 2)
                            {
                                Assert.That(art.sprite.name, Does.Not.Contain("_Walk_"),
                                    $"Katana walk leaked into Arcane weapon at form={form} dir={Directions[dir]}: {art.sprite.name}");
                                if (sawWalk) arcaneWalkAuthored++;
                                else arcaneWalkSafeHold++;
                            }
                        }

                        // Capture one representative attack in S for each form x weapon
                        player.ResetModel();
                        body.position = start;
                        player.transform.position = start;
                        Physics2D.SyncTransforms();
                        bool captured = false;
                        for (int f = 0; f < 28; f++)
                        {
                            var st = new GamepadState { leftStick = f < 2 ? Vector2.down : Vector2.zero };
                            if (f == 2) st = st.WithButton(GamepadButton.West);
                            InputSystem.QueueStateEvent(pad, st);
                            yield return null;
                            if (!captured && player.Model.State == CombatState.Attack && player.Model.ActiveThisTick)
                            {
                                DarklightNativeCapture.Screen(Path.Combine(output, $"form{form}-weapon{weapon}-S.png"), true);
                                captured = true;
                            }
                        }
                        InputSystem.QueueStateEvent(pad, new GamepadState());
                        yield return null;
                        Assert.That(captured, Is.True, $"Failed to capture attack for form={form} weapon={weapon}");
                    }
                }

                if (focusedForm.HasValue)
                {
                    Assert.That(arcaneWalkAuthored, Is.EqualTo(2));
                    Assert.That(arcaneWalkSafeHold, Is.Zero);
                    yield break;
                }
                Debug.Log($"[Audit] ArcaneWalk authored={arcaneWalkAuthored}/24, safeHold={arcaneWalkSafeHold}/24, missingLogged={DarklightStoriesBank.MissingArcaneAssets.Count}");
                Assert.That(arcaneWalkAuthored, Is.EqualTo(6));
                Assert.That(arcaneWalkSafeHold, Is.EqualTo(18));
                Assert.That(DarklightStoriesBank.MissingArcaneAssets.Count, Is.EqualTo(18));
            }
            finally
            {
                if (pad != null) InputSystem.RemoveDevice(pad);
                InputSystem.settings.backgroundBehavior = oldBackground;
                InputSystem.settings.editorInputBehaviorInPlayMode = oldInput;
                Time.captureFramerate = oldRate;
                AudioListener.volume = oldVolume;
                AudioListener.pause = oldPause;
                DarklightAutomation.Silent = oldSilent;
            }
        }
    }
}
#endif
