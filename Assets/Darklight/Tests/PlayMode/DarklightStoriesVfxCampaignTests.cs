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
    public sealed class DarklightStoriesVfxCampaignTests
    {
        const int SequenceCaptureCount = 12;
        const int SequenceCaptureSpacingFrames = 1;

        [UnityTest]
        public IEnumerator RealCampaignShowsAuthoredSwordCutAndTemporalDodgeWithNativeCaptures()
        {
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Direct3D11)
                Assert.Ignore("Native campaign VFX captures require the D3D11 QA runner.");

            string output = DarklightTestOutput.GetDirectory("stories-vfx-campaign");
            string attackSequence = Path.Combine(output, "attack-sequence");
            string dodgeSequence = Path.Combine(output, "dodge-sequence");
            Directory.CreateDirectory(attackSequence);
            Directory.CreateDirectory(dodgeSequence);
            string storage = Path.GetFullPath(Path.Combine(Application.dataPath, "../work/stories-tests", Guid.NewGuid() + ".json"));
            using var isolated = DarklightProgress.IsolateStorageForTests(storage);
            float oldAudio = AudioListener.volume;
            bool oldPause = AudioListener.pause, oldSilent = DarklightAutomation.Silent;
            int oldRate = Time.captureFramerate;
            var oldBackground = InputSystem.settings.backgroundBehavior;
            var oldInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            Gamepad pad = null;
            DarklightStoriesPlayModeProbe probe = null;
            try
            {
                DarklightAutomation.Silent = true;
                AudioListener.volume = 0;
                AudioListener.pause = true;
                Time.captureFramerate = 60;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");
                yield return null;
                yield return null;
                var game = DarklightCampaign.Instance;
                var lab = DarklightCombatLab.Instance;
                Assert.That(game, Is.Not.Null);
                Assert.That(lab?.Player, Is.Not.Null);
                game.PreviewCampaign();
                yield return null;
                lab.SetPaused(true);
                game.SelectSkin(0, false);
                game.Progress.equippedWeapon = 0;
                game.Weapons.Restore();
                Assert.That(game.TryEquipCosmetic(1), Is.True);
                foreach (var enemy in game.MapEnemies)
                    if (enemy != null) enemy.enabled = false;

                var player = lab.Player;
                var body = player.GetComponent<Rigidbody2D>();
                var art = player.GetComponentInChildren<SpriteRenderer>();
                Vector2 start = SouthwardCorridor(game.Map);
                player.ResetModel();
                body.position = start;
                player.transform.position = start;
                Physics2D.SyncTransforms();
                lab.WorldCamera.GetComponent<DarklightLabCamera>().enabled = false;
                lab.WorldCamera.transform.position = (Vector3)(start + Vector2.down * .8f) + Vector3.forward * lab.WorldCamera.transform.position.z;
                pad = InputSystem.AddDevice<Gamepad>();
                probe = player.gameObject.AddComponent<DarklightStoriesPlayModeProbe>();
                probe.Renderer = art;
                bool attackCaptured = false, dodgeCaptured = false;
                bool attackSequenceActive = false, dodgeSequenceActive = false, parryCaptured = false;
                int attackSequenceCount = 0, dodgeSequenceCount = 0;
                int nextAttackCapture = -1, nextDodgeCapture = -1;
                Vector2 dodgeStart = default;
                void CaptureSequenceFrame(DarklightCombatTrail trail, MeshRenderer renderer, SpriteRenderer figure,
                    CombatModel model, Mesh mesh, string folder, string name, int index)
                {
                    string path = Path.Combine(folder, $"{name}-{index:D2}.png");
                    DarklightNativeCapture.Screen(path, true);
                    Assert.That(new FileInfo(path).Length, Is.GreaterThan(1024));
                    WriteCaptureBounds(path, lab.WorldCamera, trail, renderer, figure, model, mesh,
                        name, index, SequenceCaptureSpacingFrames);
                }
                probe.Sample = () =>
                {
                    var trail = player.GetComponentInChildren<DarklightCombatTrail>();
                    if (trail == null) return;
                    var renderer = trail.GetComponent<MeshRenderer>();
                    var mesh = trail.GetComponent<MeshFilter>()?.sharedMesh;
                    if (renderer == null || mesh == null) return;
                    bool visibleTrail = renderer.enabled && mesh.vertexCount > 60;
                    bool contact = !attackCaptured && player.Model.State == CombatState.Attack && player.Model.ActiveThisTick &&
                                   player.Model.StateTime >= player.Model.Attack.startup + player.Model.Attack.active * .5f;
                    bool dodge = !dodgeCaptured && visibleTrail && player.Model.State == CombatState.Dodge && player.Model.StateTime > .12f;
                    if (contact || dodge)
                    {
                        Assert.That(art.sprite.name, Does.StartWith(contact ? "FabiusStoriesV3_Leve1_S_" : "FabiusStoriesV3_Dodge_S_"));
                        Assert.That(art.color, Is.EqualTo(Color.white), "The green effect must not tint the figure.");
                        if (contact)
                        {
                            Assert.That(art.sprite.texture.name, Is.EqualTo("FabiusStoriesV3_NormalLight_S"));
                            Assert.That(renderer.enabled, Is.False, "The sword atlas already contains the cut.");
                            Assert.That(Array.Exists(ActivePngLayers(trail), layer =>
                                layer.gameObject.name is "StoriesCut" or "StoriesUltimateCut"), Is.False);
                        }
                        else
                        {
                            Assert.That(mesh.vertexCount, Is.LessThanOrEqualTo(2048));
                            Assert.That(renderer.sharedMaterial, Is.Not.Null);
                            Assert.That(renderer.sortingOrder, Is.EqualTo(art.sortingOrder + 1));
                            bool core = false;
                            foreach (Color color in mesh.colors)
                            {
                                Assert.That(color.g, Is.GreaterThanOrEqualTo(color.r));
                                Assert.That(color.g, Is.GreaterThanOrEqualTo(color.b));
                                core |= color.r > .85f && color.g > .95f;
                            }
                            Assert.That(core, Is.True);
                            Assert.That(Vector2.Dot(body.position - dodgeStart, Vector2.down), Is.GreaterThan(.2f));
                            AssertPngLayerIfAvailable(trail, "StoriesWake");
                        }
                        string path = Path.Combine(output, contact ? "attack-contact.png" : "dodge-travel.png");
                        DarklightNativeCapture.Screen(path, true);
                        Assert.That(new FileInfo(path).Length, Is.GreaterThan(1024));
                        WriteCaptureBounds(path, lab.WorldCamera, trail, renderer, art, player.Model, mesh);
                        if (contact)
                        {
                            attackCaptured = attackSequenceActive = true;
                            nextAttackCapture = Time.frameCount;
                        }
                        else
                        {
                            dodgeCaptured = dodgeSequenceActive = true;
                            nextDodgeCapture = Time.frameCount;
                        }
                    }

                    if (attackSequenceActive && attackSequenceCount < SequenceCaptureCount && Time.frameCount >= nextAttackCapture)
                    {
                        CaptureSequenceFrame(trail, renderer, art, player.Model, mesh, attackSequence, "attack", attackSequenceCount++);
                        nextAttackCapture = Time.frameCount + SequenceCaptureSpacingFrames;
                        attackSequenceActive = attackSequenceCount < SequenceCaptureCount;
                    }
                    if (dodgeSequenceActive && dodgeSequenceCount < SequenceCaptureCount && Time.frameCount >= nextDodgeCapture)
                    {
                        CaptureSequenceFrame(trail, renderer, art, player.Model, mesh, dodgeSequence, "dodge", dodgeSequenceCount++);
                        nextDodgeCapture = Time.frameCount + SequenceCaptureSpacingFrames;
                        dodgeSequenceActive = dodgeSequenceCount < SequenceCaptureCount;
                    }
                };
                yield return null;
                yield return null;
                lab.SetPaused(false);
                // Real input drives Fighter.Update, movement and CharacterView.LateUpdate.
                for (int frame = 0; frame < 70; frame++)
                {
                    var state = new GamepadState { rightStick = Vector2.down };
                    if (frame == 0) state = state.WithButton(GamepadButton.West);
                    InputSystem.QueueStateEvent(pad, state);
                    yield return null;
                }
                Assert.That(attackCaptured, Is.True, "Expected the authored Normal cut during the confirmed contact.");
                Assert.That(attackSequenceCount, Is.EqualTo(SequenceCaptureCount), "Expected 12 native attack frames through the cut and follow-through.");
                Assert.That(player.Model.State, Is.EqualTo(CombatState.Neutral));
                dodgeStart = body.position;
                for (int frame = 0; frame < 24; frame++)
                {
                    var state = new GamepadState { leftStick = Vector2.down, rightStick = Vector2.down };
                    if (frame == 0) state = state.WithButton(GamepadButton.East);
                    InputSystem.QueueStateEvent(pad, state);
                    yield return null;
                }
                Assert.That(dodgeCaptured, Is.True, "Expected a moving dodge wake through the campaign presenter.");
                Assert.That(dodgeSequenceCount, Is.EqualTo(SequenceCaptureCount), "Expected 12 native dodge frames through part of the wake dissipation.");
                probe.Sample = () =>
                {
                    if (parryCaptured || player.Model.State != CombatState.Parry || player.Model.StateTime < .08f) return;
                    var trail = player.GetComponentInChildren<DarklightCombatTrail>();
                    var renderer = trail != null ? trail.GetComponent<MeshRenderer>() : null;
                    var mesh = trail != null ? trail.GetComponent<MeshFilter>()?.sharedMesh : null;
                    if (trail == null || renderer == null || mesh == null) return;
                    string path = Path.Combine(output, "parry-guard.png");
                    DarklightNativeCapture.Screen(path, true);
                    Assert.That(new FileInfo(path).Length, Is.GreaterThan(1024));
                    WriteCaptureBounds(path, lab.WorldCamera, trail, renderer, art, player.Model, mesh,
                        "parry", 0, 0);
                    AssertPngLayerIfAvailable(trail, "StoriesGuard");
                    AssertPngLayerIfAvailable(trail, "StoriesImpact");
                    parryCaptured = true;
                };
                InputSystem.QueueStateEvent(pad, new GamepadState());
                player.Model.Tick(.016f, new CombatInput { parryPressed = true });
                for (int frame = 0; frame < 3; frame++) yield return null;
                player.GetComponent<DarklightCharacterView>().PresentTemporalContact(Vector2.down,
                    body.position + new Vector2(.55f, .35f));
                for (int frame = 0; frame < 4; frame++) yield return null;
                Assert.That(art.sprite.name, Does.StartWith("FabiusStoriesV3_Parry_S_"));
                Assert.That(parryCaptured, Is.True, "Expected one native defense capture through the campaign presenter.");
                probe.Sample = null;
                for (int frame = 0; frame < 25; frame++) yield return null;
                game.Progress.weaponUnlocks |= 4;
                game.Progress.equippedWeapon = 2;
                game.Weapons.Restore();
                Assert.That((int)game.Weapons.Equipped.id, Is.EqualTo(2));
                foreach (var cast in new[] { (aim: Vector2.right, suffix: "E", name: "east"),
                    (aim: Vector2.down, suffix: "S", name: "south") })
                {
                    player.ResetModel();
                    var arcaneObserved = new System.Collections.Generic.HashSet<string>();
                    bool arcaneCaptured = false, fadeCaptured = false, chargeCaptured = false;
                    float flightAlpha = 0;
                    probe.Sample = () =>
                    {
                        if (player.Model.State == CombatState.Attack)
                            arcaneObserved.Add($"{DarklightCombatProfiles.AttackAnimationKey(player.Model.Attack)} | {player.Model.Facing} | {art.sprite?.name}");
                        if (player.Model.State != CombatState.Attack ||
                            art.sprite == null || !art.sprite.name.StartsWith("FabiusStoriesV3_Arcane_Direto da Ruína_" + cast.suffix + "_")) return;
                        float contactTime = player.Model.StateTime - player.Model.Attack.startup;
                        var fx = player.GetComponentInChildren<DarklightCombatTrail>();
                        if (!chargeCaptured && contactTime < -.01f && contactTime > -.047f)
                        {
                            AssertPngLayer(fx, "StoriesArcaneGather");
                            DarklightNativeCapture.Screen(Path.Combine(output, cast.name == "east" ? "arcane-charge.png" : "arcane-south-charge.png"), true);
                            chargeCaptured = true;
                        }
                        if (!arcaneCaptured && player.Model.ActiveThisTick && contactTime > .028f)
                        {
                            var meshRenderer = fx.GetComponent<MeshRenderer>();
                            var mesh = fx.GetComponent<MeshFilter>().sharedMesh;
                            flightAlpha = ArcaneFlightAlpha(fx);
                            string path = Path.Combine(output, "arcane-" + cast.name + ".png");
                            DarklightNativeCapture.Screen(path, true);
                            WriteCaptureBounds(path, lab.WorldCamera, fx, meshRenderer, art, player.Model, mesh, "punhos", 0, 0);
                            arcaneCaptured = true;
                        }
                        if (arcaneCaptured && !fadeCaptured && contactTime > .14f && contactTime < .17f)
                        {
                            float fadeAlpha = ArcaneFlightAlpha(fx);
                            Assert.That(fadeAlpha, Is.GreaterThan(0f).And.LessThan(flightAlpha),
                                "The authored flight atlas must still render while its opacity decreases.");
                            DarklightNativeCapture.Screen(Path.Combine(output, cast.name == "east" ? "arcane-fade.png" : "arcane-south-fade.png"), true);
                            fadeCaptured = true;
                        }
                    };
                    for (int frame = 0; frame < 40; frame++)
                    {
                        var state = new GamepadState { leftStick = frame < 4 ? cast.aim : Vector2.zero };
                        if (frame == 4) state = state.WithButton(GamepadButton.West);
                        InputSystem.QueueStateEvent(pad, state);
                        yield return null;
                    }
                    Assert.That(arcaneCaptured, Is.True, $"The native fist attack must select the {cast.suffix} casting sprite. Observed " + string.Join("; ", arcaneObserved));
                    Assert.That(chargeCaptured && fadeCaptured, Is.True, "The burst must be preceded by a charge and followed by dissipating threads.");
                    probe.Sample = null;
                }
                game.Progress.equippedWeapon = 0;
                game.Weapons.Restore();
                game.Progress.formsUnlocked = 3;
                for (int form = 1; form <= 2; form++)
                {
                    game.Progress.preferredForm = form;
                    game.Blood.Set(100);
                    body.position = start;
                    player.transform.position = start;
                    Physics2D.SyncTransforms();
                    CombatModel originalModel = player.Model;
                    var loadout = originalModel.Loadout;
                    int serial = originalModel.AttackSerial;
                    InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = Vector2.down });
                    yield return null;
                    InputSystem.QueueStateEvent(pad, new GamepadState());
                    yield return null;
                    Assert.That(game.TryTransformPlayer(), Is.True);
                    Assert.That(game.Energy, Is.EqualTo(40));
                    string formName = form == 1 ? "RupturaArcana" : "UltimateLoki";
                    string auraName = form == 1 ? "StoriesRuptureAura" : "StoriesUltimateAura";
                    float midpoint = (form == 1 ? .85f : 1.35f) * .48f /
                        DarklightCampaign.TransformationEntryDuration(form);
                    for (int frame = 0; frame < 120 && game.TransformationProgress < midpoint; frame++)
                        yield return null;
                    yield return null;
                    Assert.That(game.Transforming, Is.True);
                    var fx = player.GetComponentInChildren<DarklightCombatTrail>();
                    AssertPngLayer(fx, form == 2 ? "StoriesUltimateBand" : "StoriesTransformBand");
                    AssertRevealPair(art, "FabiusStoriesV3_Idle_S", "FabiusStoriesV3_" + formName + "_Idle8_S");
                    Assert.That(game.TransformationMusic.Source.clip.name, Is.EqualTo(form == 1 ? "StoriesRuptureTheme" : "StoriesUltimateTheme"));
                    Assert.That(game.TransformationMusic.Source.isPlaying, Is.False, "The test runs with audio paused.");
                    DarklightNativeCapture.Screen(Path.Combine(output, formName + "-revelacao-S.png"), true);
                    for (int frame = 0; frame < 300 && game.Transforming; frame++) yield return null;
                    yield return null;
                    Assert.That(game.PresentedForm, Is.EqualTo(form));
                    Assert.That(player.Model, Is.SameAs(originalModel));
                    Assert.That(player.Model.Loadout, Is.SameAs(loadout));
                    Assert.That(player.Model.AttackSerial, Is.EqualTo(serial));
                    var characterView = player.GetComponent<DarklightCharacterView>();
                    for (int direction = 0; direction < 8; direction++)
                    {
                        var aim = Quaternion.Euler(0, 0, -45 * direction) * Vector2.down;
                        var presentationModel = new CombatModel(loadout);
                        presentationModel.Tick(.016f, new CombatInput { aim = aim });
                        characterView.Present(presentationModel, Vector2.zero);
                        Assert.That(art.sprite.name, Does.StartWith("FabiusStoriesV3_" + formName + "_Idle8_"));
                        Assert.That(art.sprite.pixelsPerUnit, Is.EqualTo(272));
                        Assert.That(art.transform.localScale, Is.EqualTo(Vector3.one * DarklightCharacterView.WorldVisualScale));
                    }
                    yield return null;
                    AssertPngLayerIfAvailable(fx, auraName);
                    Assert.That(art.transform.parent.Find("AsasEspectrais"), Is.Null);
                    DarklightNativeCapture.Screen(Path.Combine(output, formName + "-repouso.png"), true);
                    if (form == 2)
                    {
                        Vector2 east = SouthwardCorridor(game.Map, Vector2.right);
                        Vector3 cameraPosition = lab.WorldCamera.transform.position;
                        body.position = east;
                        player.transform.position = east;
                        Physics2D.SyncTransforms();
                        lab.WorldCamera.transform.position = (Vector3)(east + Vector2.right * .65f) +
                            Vector3.forward * cameraPosition.z;

                        var eastWalk = new System.Collections.Generic.HashSet<string>();
                        for (int frame = 0; frame < 38; frame++)
                        {
                            InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = Vector2.right });
                            yield return null;
                            if (frame < 3 || player.Model.Motion.sqrMagnitude < .01f) continue;
                            Assert.That(art.sprite.name, Does.StartWith("FabiusStoriesV3_UltimateLoki_Walk_E_"));
                            if (eastWalk.Add(art.sprite.name) && eastWalk.Count == 4)
                                DarklightNativeCapture.Screen(Path.Combine(output, "UltimateLoki-caminhada-E.png"), true);
                        }
                        Assert.That(eastWalk.Count, Is.EqualTo(8));
                        Assert.That(body.position.x - east.x, Is.GreaterThan(2f));
                        InputSystem.QueueStateEvent(pad, new GamepadState());
                        for (int frame = 0; frame < 4; frame++) yield return null;
                        Assert.That(art.sprite.name, Is.EqualTo("FabiusStoriesV3_UltimateLoki_Idle8_E"));
                        body.position = east;
                        player.transform.position = east;
                        Physics2D.SyncTransforms();
                        var eastCut = new System.Collections.Generic.HashSet<string>();
                        probe.Sample = () =>
                        {
                            string name = art.sprite?.name;
                            if (name != null && name.StartsWith("FabiusStoriesV3_UltimateLoki_Actions_Leve1_"))
                                eastCut.Add(name);
                        };
                        int eastSerial = player.Model.AttackSerial;
                        for (int frame = 0; frame < 28; frame++)
                        {
                            var state = new GamepadState { leftStick = frame < 4 ? Vector2.right : Vector2.zero };
                            if (frame == 4) state = state.WithButton(GamepadButton.West);
                            InputSystem.QueueStateEvent(pad, state);
                            yield return null;
                        }
                        Assert.That(eastCut, Is.Empty, "Ultimate Loki must never play the removed light poses.");
                        Assert.That(player.Model.AttackSerial, Is.EqualTo(eastSerial),
                            "Ultimate Loki answers with Time Severance and the special; its light chain is gone.");
                        probe.Sample = null;
                        lab.WorldCamera.transform.position = cameraPosition;
                        body.position = start;
                        player.transform.position = start;
                        Physics2D.SyncTransforms();
                    }
                    var walkSprites = new System.Collections.Generic.HashSet<Sprite>();
                    var walkStart = body.position;
                    for (int frame = 0; frame < 18; frame++)
                    {
                        InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = Vector2.down });
                        yield return null;
                        if (art.sprite != null && art.sprite.name.StartsWith("FabiusStoriesV3_" + formName + "_Walk_S_"))
                        {
                            if (walkSprites.Add(art.sprite) && walkSprites.Count == 3)
                                DarklightNativeCapture.Screen(Path.Combine(output, formName + "-caminhada-S.png"), true);
                        }
                    }
                    Assert.That(walkSprites.Count, Is.GreaterThanOrEqualTo(3), formName + " needs distinct authored walking poses in motion.");
                    Assert.That(Vector2.Dot(body.position - walkStart, Vector2.down), Is.GreaterThan(.15f));
                    InputSystem.QueueStateEvent(pad, new GamepadState());
                    for (int frame = 0; frame < 5; frame++) yield return null;
                    body.position = start;
                    player.transform.position = start;
                    Physics2D.SyncTransforms();
                    int priorAttack = player.Model.AttackSerial;
                    if (form != 2)
                    {
                        var cutPoses = new System.Collections.Generic.HashSet<Sprite>();
                        bool cutShown = false;
                        probe.Sample = () =>
                        {
                            if (player.Model.State != CombatState.Attack || art.sprite == null ||
                                !art.sprite.name.StartsWith("FabiusStoriesV3_" + formName + "_Actions_Leve1_S_")) return;
                            if (cutPoses.Add(art.sprite))
                                DarklightNativeCapture.Screen(Path.Combine(output, $"{formName}-katana-pose-{cutPoses.Count:D2}.png"), true);
                            if (cutShown || !player.Model.ActiveThisTick) return;
                            AssertPngLayerIfAvailable(fx, "StoriesCut");
                            AssertPngLayerIfAvailable(fx, auraName);
                            string cutPath = Path.Combine(output, formName + "-katana-S.png");
                            DarklightNativeCapture.Screen(cutPath, true);
                            var renderer = fx.GetComponent<MeshRenderer>();
                            WriteCaptureBounds(cutPath, lab.WorldCamera, fx, renderer, art, player.Model,
                                fx.GetComponent<MeshFilter>().sharedMesh, formName + "-katana", 0, 0);
                            cutShown = true;
                        };
                        for (int frame = 0; frame < 44; frame++)
                        {
                            var state = new GamepadState();
                            if (frame == 1) state = state.WithButton(GamepadButton.West);
                            InputSystem.QueueStateEvent(pad, state);
                            yield return null;
                        }
                        Assert.That(cutShown, Is.True, $"{formName} must show its authored cut at real combat contact.");
                        Assert.That(cutPoses.Count, Is.EqualTo(4));
                        Assert.That(player.Model.AttackSerial, Is.EqualTo(priorAttack + 1));
                    }
                    else
                    {
                        // Ultimate Loki has no light chain: the same press must leave the sweep untouched.
                        var strayLight = new System.Collections.Generic.HashSet<string>();
                        probe.Sample = () =>
                        {
                            string name = art.sprite?.name;
                            if (name != null && name.StartsWith("FabiusStoriesV3_" + formName + "_Actions_Leve1_"))
                                strayLight.Add(name);
                        };
                        for (int frame = 0; frame < 28; frame++)
                        {
                            var state = new GamepadState();
                            if (frame == 1) state = state.WithButton(GamepadButton.West);
                            InputSystem.QueueStateEvent(pad, state);
                            yield return null;
                        }
                        Assert.That(strayLight, Is.Empty, "Ultimate Loki must never play the removed light poses.");
                        Assert.That(player.Model.AttackSerial, Is.EqualTo(priorAttack),
                            "The light press must not start an attack in Ultimate Loki.");
                        Assert.That(player.Model.State, Is.EqualTo(CombatState.Neutral));
                        probe.Sample = null;
                    }

                    var dodgePoses = new System.Collections.Generic.HashSet<Sprite>();
                    bool wakeShown = false;
                    probe.Sample = () =>
                    {
                        if (player.Model.State != CombatState.Dodge || art.sprite == null ||
                            !art.sprite.name.StartsWith("FabiusStoriesV3_" + formName + "_Actions_Dodge_S_")) return;
                        if (dodgePoses.Add(art.sprite))
                            DarklightNativeCapture.Screen(Path.Combine(output, $"{formName}-esquiva-pose-{dodgePoses.Count:D2}.png"), true);
                        if (wakeShown || player.Model.StateTime < .10f) return;
                        AssertPngLayerIfAvailable(fx, "StoriesWake");
                        string dodgePath = Path.Combine(output, formName + "-esquiva-S.png");
                        DarklightNativeCapture.Screen(dodgePath, true);
                        var renderer = fx.GetComponent<MeshRenderer>();
                        WriteCaptureBounds(dodgePath, lab.WorldCamera, fx, renderer, art, player.Model,
                            fx.GetComponent<MeshFilter>().sharedMesh, formName + "-esquiva", 0, 0);
                        wakeShown = true;
                    };
                    Vector2 beforeDodge = body.position;
                    for (int frame = 0; frame < 35; frame++)
                    {
                        var state = new GamepadState { leftStick = frame < 2 ? Vector2.down : Vector2.zero };
                        if (frame == 1) state = state.WithButton(GamepadButton.East);
                        InputSystem.QueueStateEvent(pad, state);
                        yield return null;
                    }
                    Assert.That(wakeShown, Is.True, $"{formName} must show its authored dodge and horizontal wake.");
                    Assert.That(dodgePoses.Count, Is.EqualTo(4));
                    Assert.That(Vector2.Dot(body.position - beforeDodge, Vector2.down), Is.GreaterThan(.20f));
                    probe.Sample = null;
                    if (form == 2)
                    {
                        body.position = start;
                        player.transform.position = start;
                        Physics2D.SyncTransforms();
                        InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.LeftShoulder));
                        for (int frame = 0; frame < 11; frame++) yield return null;
                        Assert.That(art.sprite.name, Does.StartWith("FabiusStoriesV3_UltimateLoki_Actions_Parry_S_"));
                        DarklightNativeCapture.Screen(Path.Combine(output, "UltimateLoki-parry-S.png"), true);
                        InputSystem.QueueStateEvent(pad, new GamepadState());
                        for (int frame = 0; frame < 12; frame++) yield return null;

                        InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.North));
                        for (int frame = 0; frame < 19; frame++) yield return null;
                        Assert.That(art.sprite.name, Does.StartWith("FabiusStoriesV3_UltimateLoki_Actions_Charging_S_"));
                        DarklightNativeCapture.Screen(Path.Combine(output, "UltimateLoki-carga-S.png"), true);
                        InputSystem.QueueStateEvent(pad, new GamepadState());
                        for (int frame = 0; frame < 70; frame++) yield return null;

                        player.Model.Hurt();
                        yield return null;
                        Assert.That(art.sprite.name, Does.StartWith("FabiusStoriesV3_UltimateLoki_Actions_Hurt_S_"));
                        DarklightNativeCapture.Screen(Path.Combine(output, "UltimateLoki-dano-S.png"), true);
                        for (int frame = 0; frame < 16; frame++) yield return null;
                    }
                    Assert.That(game.TryTransformPlayer(), Is.True);
                    for (int frame = 0; frame < 18 && game.TransformationProgress < .24f / DarklightCampaign.TransformationExitDuration; frame++) yield return null;
                    yield return null;
                    AssertRevealPair(art, "FabiusStoriesV3_" + formName + "_Idle8_S", "FabiusStoriesV3_Idle_S");
                    AssertPngLayer(fx, form == 2 ? "StoriesUltimateBand" : "StoriesTransformBand");
                    DarklightNativeCapture.Screen(Path.Combine(output, formName + "-retorno-S.png"), true);
                    for (int frame = 0; frame < 90 && game.Transforming; frame++) yield return null;
                    yield return null;
                    Assert.That(game.PresentedForm, Is.Zero);
                    Assert.That(player.Model, Is.SameAs(originalModel));
                    Assert.That(art.sprite.name, Does.StartWith("FabiusStoriesV3_Idle_"));
                }
                // Sample both complementary masks in all eight directions in the
                // real campaign. South above also plays at its natural speed.
                var tickPresentation = typeof(DarklightCampaign).GetMethod(
                    "TickFormPresentation", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                Assert.That(tickPresentation, Is.Not.Null);
                string[] directions = { "S", "SW", "W", "NW", "N", "NE", "E", "SE" };
                for (int form = 1; form <= 2; form++)
                for (int i = 0; i < directions.Length; i++)
                {
                    player.Model.Tick(.016f, new CombatInput { aim = Quaternion.Euler(0, 0, -45 * i) * Vector2.down });
                    game.Progress.preferredForm = form;
                    game.Blood.Set(100);
                    string basePose = "FabiusStoriesV3_Idle_" + directions[i];
                    string specialPose = "FabiusStoriesV3_" + (form == 1 ? "RupturaArcana" : "UltimateLoki") +
                        "_Idle8_" + directions[i];
                    Assert.That(game.TryTransformPlayer(), Is.True);
                    tickPresentation.Invoke(game, new object[] { form == 1 ? .40f : .64f });
                    yield return null;
                    AssertRevealPair(art, basePose, specialPose);
                    tickPresentation.Invoke(game, new object[] { DarklightCampaign.TransformationEntryDuration(form) });
                    yield return null;
                    Assert.That(game.TryTransformPlayer(), Is.True);
                    tickPresentation.Invoke(game, new object[] { .25f });
                    yield return null;
                    AssertRevealPair(art, specialPose, basePose);
                    tickPresentation.Invoke(game, new object[] { DarklightCampaign.TransformationExitDuration });
                    yield return null;
                }
                player.Model.Tick(.016f, new CombatInput { aim = Vector2.down });
                player.Model.Hurt(false);
                yield return null;
                Assert.That(art.sprite.name, Does.StartWith("FabiusStoriesV3_Hurt_S_"));
                player.Model.Hurt(true);
                yield return null;
                Assert.That(art.sprite.name, Does.StartWith("FabiusStoriesV3_Dead_S_"));

                player.ResetModel();
                game.Progress.preferredForm = 2;
                game.Blood.Set(100);
                body.position = start;
                player.transform.position = start;
                Physics2D.SyncTransforms();
                Assert.That(game.TryTransformPlayer(), Is.True);
                for (int frame = 0; frame < 300 && game.Transforming; frame++) yield return null;
                yield return null;
                Assert.That(game.PresentedForm, Is.EqualTo(2));
                var health = player.GetComponent<HealthSystem>();
                health.TakeDamage(health.MaxHealth * 2);
                yield return null;
                Assert.That(health.IsDead, Is.True);
                Assert.That(player.Model.State, Is.EqualTo(CombatState.Dead));
                Assert.That(art.sprite.name, Does.StartWith("FabiusStoriesV3_UltimateLoki_Actions_Dead_S_"));
                yield return new WaitForSecondsRealtime(.36f);
                Assert.That(art.sprite.name, Is.EqualTo("FabiusStoriesV3_UltimateLoki_Actions_Dead_S_1"));
                DarklightNativeCapture.Screen(Path.Combine(output, "UltimateLoki-morte-S.png"), true);
            }
            finally
            {
                if (probe != null) probe.Sample = null;
                if (pad != null) InputSystem.RemoveDevice(pad);
                DarklightTestCleanup.ResetCampaignAndStorage();
                InputSystem.settings.backgroundBehavior = oldBackground;
                InputSystem.settings.editorInputBehaviorInPlayMode = oldInput;
                Time.captureFramerate = oldRate;
                AudioListener.volume = oldAudio;
                AudioListener.pause = oldPause;
                DarklightAutomation.Silent = oldSilent;
            }
        }

        [Serializable]
        sealed class CaptureBounds
        {
            public string png, graphicsApi, combatState, sequence;
            public string[] activePngLayers;
            public string measurement = "effectWorldBounds combines the procedural ribbon renderer and active PNG-backed mesh layers. proceduralMeshWorldBounds and authoredPngWorldBounds are separate full mesh envelopes, including transparent/fading pixels; compare the named PNG for visible size.";
            public int frame, widthPx, heightPx, vertices, sequenceIndex = -1, captureSpacingFrames, authoredPngLayerCount;
            public float combatClock, stateTime, cameraOrthographicSize, alphaMin, alphaMax, captureSpacingSeconds;
            public Vector3 characterLocalScale, effectWorldScale;
            public Bounds effectWorldBounds, proceduralMeshWorldBounds, authoredPngWorldBounds, characterSpriteWorldBounds;
            public Rect effectProjectedPx, proceduralMeshProjectedPx, authoredPngProjectedPx, characterSpriteProjectedPx;
            public string coordinates = "Pixels in the native-resolution capture, origin at bottom-left. For PNG top-left origin use yTop = heightPx - rect.yMax. Native capture scale is 1:1 with WorldCamera.targetTexture.";
        }

        static void WriteCaptureBounds(string png, Camera camera, DarklightCombatTrail trail, MeshRenderer effect,
            SpriteRenderer figure, CombatModel model, Mesh mesh, string sequence = "", int sequenceIndex = -1, int spacingFrames = 0)
        {
            float minAlpha = 1, maxAlpha = 0;
            foreach (Color color in mesh.colors)
            {
                minAlpha = Mathf.Min(minAlpha, color.a);
                maxAlpha = Mathf.Max(maxAlpha, color.a);
            }
            var activePngLayers = ActivePngLayers(trail);
            bool hasPngBounds = false, hasCombinedBounds = false;
            Bounds pngBounds = default, combinedBounds = default;
            var layerNames = new List<string>();
            foreach (var layer in activePngLayers)
            {
                if (layer == null) continue;
                if (!hasPngBounds) { pngBounds = layer.bounds; hasPngBounds = true; }
                else pngBounds.Encapsulate(layer.bounds);
                if (!hasCombinedBounds) { combinedBounds = layer.bounds; hasCombinedBounds = true; }
                else combinedBounds.Encapsulate(layer.bounds);
                layerNames.Add(layer.gameObject.name);
            }
            Bounds proceduralBounds = effect.bounds;
            if (effect.enabled)
            {
                if (!hasCombinedBounds) { combinedBounds = proceduralBounds; hasCombinedBounds = true; }
                else combinedBounds.Encapsulate(proceduralBounds);
            }
            var data = new CaptureBounds
            {
                png = Path.GetFileName(png), graphicsApi = SystemInfo.graphicsDeviceType.ToString(),
                combatState = model.State.ToString(), frame = Time.frameCount,
                sequence = sequence, sequenceIndex = sequenceIndex, captureSpacingFrames = spacingFrames,
                captureSpacingSeconds = spacingFrames / (float)Mathf.Max(1, Time.captureFramerate),
                widthPx = camera.targetTexture.width, heightPx = camera.targetTexture.height,
                vertices = mesh.vertexCount, combatClock = model.Clock, stateTime = model.StateTime,
                cameraOrthographicSize = camera.orthographicSize,
                characterLocalScale = figure.transform.localScale, effectWorldScale = effect.transform.lossyScale,
                effectWorldBounds = hasCombinedBounds ? combinedBounds : proceduralBounds,
                proceduralMeshWorldBounds = proceduralBounds,
                authoredPngWorldBounds = hasPngBounds ? pngBounds : default,
                authoredPngLayerCount = layerNames.Count, activePngLayers = layerNames.ToArray(),
                characterSpriteWorldBounds = figure.bounds,
                effectProjectedPx = ProjectBounds(camera, hasCombinedBounds ? combinedBounds : proceduralBounds),
                proceduralMeshProjectedPx = ProjectBounds(camera, proceduralBounds),
                authoredPngProjectedPx = hasPngBounds ? ProjectBounds(camera, pngBounds) : default,
                characterSpriteProjectedPx = ProjectBounds(camera, figure.bounds),
                alphaMin = minAlpha, alphaMax = maxAlpha
            };
            File.WriteAllText(Path.ChangeExtension(png, ".bounds.json"), JsonUtility.ToJson(data, true));
        }

        static MeshRenderer[] ActivePngLayers(DarklightCombatTrail trail)
        {
            var all = trail.GetComponentsInChildren<MeshRenderer>(true);
            var active = new List<MeshRenderer>();
            foreach (var renderer in all)
            {
                if (renderer == null || renderer == trail.GetComponent<MeshRenderer>() ||
                    !renderer.enabled || !renderer.gameObject.activeInHierarchy ||
                    !(renderer.sharedMaterial?.mainTexture is Texture2D)) continue;
                var mesh = renderer.GetComponent<MeshFilter>()?.sharedMesh;
                if (mesh == null || mesh.vertexCount <= 0) continue;
                if (renderer.transform.parent != null &&
                    renderer.transform.parent.name == "Stories authored magic")
                    active.Add(renderer);
            }
            return active.ToArray();
        }

        static void AssertRevealPair(SpriteRenderer body, string from, string to)
        {
            var upper = body.transform.Find("Stories reveal destination")?.GetComponent<SpriteRenderer>();
            Assert.That(upper, Is.Not.Null);
            Assert.That(upper.enabled, Is.True);
            Assert.That(body.sprite.name, Is.EqualTo(from));
            Assert.That(upper.sprite.name, Is.EqualTo(to));
            Assert.That(upper.sprite.pivot, Is.EqualTo(body.sprite.pivot));
            Assert.That(upper.sprite.pixelsPerUnit, Is.EqualTo(body.sprite.pixelsPerUnit));
            Assert.That(upper.transform.position, Is.EqualTo(body.transform.position));
            Assert.That(upper.transform.lossyScale, Is.EqualTo(body.transform.lossyScale));
            var block = new MaterialPropertyBlock();
            body.GetPropertyBlock(block);
            Vector4 lower = block.GetVector("_StoriesReveal");
            upper.GetPropertyBlock(block);
            Vector4 higher = block.GetVector("_StoriesReveal");
            Assert.That(lower.y, Is.EqualTo(-1));
            Assert.That(higher, Is.EqualTo(new Vector4(lower.x, 1, lower.z, lower.w)));
        }

        static float ArcaneFlightAlpha(DarklightCombatTrail trail) =>
            AssertPngLayer(trail, "StoriesArcaneFlight").GetComponent<MeshFilter>().sharedMesh.colors[0].a;

        static MeshRenderer AssertPngLayer(DarklightCombatTrail trail, string layerName)
        {
            var renderer = AssertPngLayerIfAvailable(trail, layerName);
            Assert.That(renderer, Is.Not.Null, $"Missing authored {layerName} layer.");
            return renderer;
        }

        static MeshRenderer AssertPngLayerIfAvailable(DarklightCombatTrail trail, string layerName)
        {
            var resourceFallback = Resources.Load<Texture2D>("Darklight/StoriesMagic/" + layerName);
            foreach (var renderer in trail.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer == null || renderer.gameObject.name != layerName) continue;
                Assert.That(renderer.sharedMaterial, Is.Not.Null, layerName + " PNG material");
                Assert.That(renderer.sharedMaterial.mainTexture, Is.TypeOf<Texture2D>(), layerName + " must use an authored PNG texture");
                Assert.That(renderer.sharedMaterial.mainTexture.name, Is.EqualTo(layerName));
                Assert.That(renderer.enabled && renderer.gameObject.activeInHierarchy, Is.True, layerName + " should be visible for this action");
                Assert.That(renderer.GetComponent<MeshFilter>()?.sharedMesh?.vertexCount ?? 0, Is.GreaterThan(0));
                return renderer;
            }
            if (resourceFallback != null)
                Assert.Fail($"Expected PNG-backed {layerName} renderer when its Resources texture exists.");
            return null;
        }

        static Rect ProjectBounds(Camera camera, Bounds bounds)
        {
            Vector2 min = new(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 max = new(float.NegativeInfinity, float.NegativeInfinity);
            for (int corner = 0; corner < 8; corner++)
            {
                Vector3 world = bounds.center + Vector3.Scale(bounds.extents,
                    new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1));
                Vector2 pixel = camera.WorldToScreenPoint(world);
                min = Vector2.Min(min, pixel);
                max = Vector2.Max(max, pixel);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        [UnityTest]
        public IEnumerator ArcaneSpecialRespectsAuthoredPulseWindows()
        {
            string save = Path.GetFullPath(Path.Combine(Application.dataPath, "../work/stories-tests", Guid.NewGuid() + ".json"));
            using var saves = DarklightProgress.IsolateStorageForTests(save);
            bool oldSilent = DarklightAutomation.Silent;
            bool oldPause = AudioListener.pause;
            int oldRate = Time.captureFramerate;
            var oldBackground = InputSystem.settings.backgroundBehavior;
            var oldInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            Gamepad pad = null;
            var targets = new List<GameObject>();
            try
            {
                DarklightAutomation.Silent = true;
                AudioListener.pause = true;
                Time.captureFramerate = 60;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");
                yield return null;
                yield return null;
                var game = DarklightCampaign.Instance;
                var lab = DarklightCombatLab.Instance;
                game.PreviewCampaign();
                yield return null;
                game.SelectSkin(0, false);
                Assert.That(game.TryEquipCosmetic(1), Is.True);
                game.Progress.weaponUnlocks |= 4;
                game.Progress.equippedWeapon = 2;
                game.Weapons.Restore();
                foreach (var enemy in game.MapEnemies)
                    if (enemy != null) enemy.enabled = false;

                var player = lab.Player;
                var body = player.GetComponent<Rigidbody2D>();
                Vector2 start = SouthwardCorridor(game.Map, Vector2.right);
                player.ResetModel();
                body.position = start;
                player.transform.position = start;
                var attack = player.Model.Loadout.weaponSpecial;
                Assert.That(attack.hitPulses, Is.EqualTo(3));

                HealthSystem SpawnTarget(string name, Vector2 offset)
                {
                    var target = new GameObject(name);
                    targets.Add(target);
                    target.transform.position = start + offset;
                    target.AddComponent<DarklightCombatant>();
                    var collider = target.AddComponent<CircleCollider2D>();
                    collider.radius = .1f;
                    collider.isTrigger = true;
                    var extraCollider = target.AddComponent<CircleCollider2D>();
                    extraCollider.radius = .12f;
                    extraCollider.isTrigger = true;
                    var health = target.GetComponent<HealthSystem>();
                    health.SetMaxHealth(300, false);
                    return health;
                }

                var inside = SpawnTarget("Alvo dentro da rajada", new Vector2(1.1f, 0));
                var distant = SpawnTarget("Alvo além do alcance antigo", new Vector2(2.5f, -.15f));
                var blocked = SpawnTarget("Alvo atrás da parede", new Vector2(2f, .3f));
                var outside = SpawnTarget("Alvo fora da rajada", new Vector2(3.9f, 0));
                var wall = new GameObject("Bloqueio lateral da rajada");
                targets.Add(wall);
                wall.transform.position = start + new Vector2(1.46f, .18f);
                wall.AddComponent<BoxCollider2D>().size = new Vector2(.12f, .10f);
                int hits = 0;
                float prematureContact = -1f;
                inside.OnDamageReceived += _ =>
                {
                    hits++;
                    float earliest = attack.startup + attack.active * (hits - 1) / attack.hitPulses;
                    if (player.Model.StateTime + .0001f < earliest && prematureContact < 0f)
                        prematureContact = player.Model.StateTime;
                };
                Physics2D.SyncTransforms();
                pad = InputSystem.AddDevice<Gamepad>();
                lab.SetPaused(false);
                for (int i = 0; i < 90; i++)
                {
                    var state = new GamepadState { leftStick = i < 5 ? Vector2.right : Vector2.zero };
                    if (i == 5) state = state.WithButton(GamepadButton.DpadDown);
                    InputSystem.QueueStateEvent(pad, state);
                    yield return null;
                }

                Assert.That(prematureContact, Is.LessThan(0f),
                    "The special must wait for each authored contact pulse instead of unlocking one on every rendered tick.");
                Assert.That(hits, Is.EqualTo(3), "Each authored pulse must hit once even with two colliders.");
                Assert.That(distant.CurrentHealth, Is.LessThan(distant.MaxHealth), "The advancing burst must reach beyond the initial hand strike.");
                Assert.That(blocked.CurrentHealth, Is.EqualTo(blocked.MaxHealth), "A wall must stop the advancing burst.");
                Assert.That(outside.CurrentHealth, Is.EqualTo(outside.MaxHealth), "A target beyond the visual envelope must miss.");
            }
            finally
            {
                foreach (var target in targets) UnityEngine.Object.Destroy(target);
                if (pad != null) InputSystem.RemoveDevice(pad);
                InputSystem.settings.backgroundBehavior = oldBackground;
                InputSystem.settings.editorInputBehaviorInPlayMode = oldInput;
                Time.captureFramerate = oldRate;
                AudioListener.pause = oldPause;
                DarklightAutomation.Silent = oldSilent;
            }
        }

        static Vector2 SouthwardCorridor(DarklightMapDefinition map, Vector2? heading = null)
        {
            for (int y = -12; y <= 12; y++)
                for (int x = -12; x <= 12; x++)
                {
                    Vector2 point = map.Spawn + new Vector2(x, y) * .5f;
                    bool clear = true;
                    for (int step = 0; step <= 17 && clear; step++)
                    {
                        Vector2 candidate = point + (heading ?? Vector2.down) * step * .25f;
                        clear = (map.SafeSpawn(candidate) - candidate).sqrMagnitude < .000001f;
                    }
                    if (clear) return point;
                }
            Assert.Fail("No clear rightward campaign corridor for the VFX test.");
            return map.Spawn;
        }
    }
}
#endif
