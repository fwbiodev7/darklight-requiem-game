using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;

namespace Darklight.Tests.EndToEnd
{
    // Candidate driver. Runtime validation is mandatory; failures must never be bypassed.
    public static class DarklightCampaignEndToEnd
    {
        public static IEnumerator Run(DarklightEndToEndOptions options, Action<DarklightEndToEndEvent> onEvent)
        {
            if (options == null) throw new ArgumentNullException(nameof(options));
            if (!DarklightProgress.HasIsolatedTestStorage) throw new InvalidOperationException("E2E requires isolated save storage before scene creation.");
            if (options.StopAfterChapter < 1 || options.StopAfterChapter > 10 ||
                options.StopAfterCheckpoint < 1 || options.StopAfterCheckpoint > 4)
                throw new ArgumentOutOfRangeException(nameof(options));
            if (DarklightProgress.Load() != null) throw new InvalidOperationException("E2E must start with a fresh isolated profile.");
            float began = Time.realtimeSinceStartup, readyDeadline = began + 40f;
            while (DarklightCampaign.Instance == null || DarklightCombatLab.Instance == null ||
                !DarklightCombatLab.Instance.Ready || DarklightCampaign.Instance.Map == null)
            {
                if (Time.realtimeSinceStartup > readyDeadline) throw new TimeoutException("Campaign main scene did not become ready.");
                yield return null;
            }
            var game = DarklightCampaign.Instance;
            var lab = DarklightCombatLab.Instance;
            var health = lab.Player.GetComponent<HealthSystem>();
            var completed = new HashSet<int>();
            var transitions = new HashSet<int>();
            var pendingCaptures = new List<string>();
            using (var player = new DarklightEndToEndPlayer(lab))
            {
                void Emit(string kind, string step, string message)
                {
                    onEvent?.Invoke(new DarklightEndToEndEvent {
                        kind = kind, step = step, message = message,
                        chapter = game.Progress.chapter, checkpoint = game.Progress.checkpoint,
                        elapsedSeconds = Time.realtimeSinceStartup - began, playerPosition = player.Position
                    });
                    if (options.CaptureScreenshots && !string.IsNullOrEmpty(options.EvidenceDirectory) &&
                        (kind == "checkpoint_earned" || kind == "phase_entered" || kind == "completed"))
                    {
                        Directory.CreateDirectory(options.EvidenceDirectory);
                        pendingCaptures.Add(Path.Combine(options.EvidenceDirectory,
                            "phase-" + (game.Progress.chapter + 1).ToString("00") + "-cp-" + game.Progress.checkpoint + "-" + kind + ".png"));
                    }
                }

                Emit("started", "new-game-menu", "Fresh isolated profile; all progression will be driven by virtual input.");
                yield return player.Click("NOVO JOGO");
                yield return player.Click("NORMAL");
                if (player.ButtonLabel("INICIAR CAMPANHA") != null) yield return player.Click("INICIAR CAMPANHA");
                float loadDeadline = Time.realtimeSinceStartup + 30;
                while (game.PhaseLoading)
                {
                    player.Frame(Vector2.zero);
                    if (Time.realtimeSinceStartup > loadDeadline) throw new TimeoutException("New Game loading did not finish.");
                    yield return null;
                }
                if (game.Progress.chapter != 0 || game.Progress.checkpoint != 0 || game.Progress.completed)
                    throw new InvalidOperationException("New Game did not produce chapter0/checkpoint0.");
                Emit("phase_entered", "phase-01", "New Game completed through visible menu buttons.");

                int observedChapter = 0, observedCheckpoint = 0, ritualIndex = 0;
                bool clueRead = false;
                string pending = null;
                float pendingAt = 0, actionAt = 0, defenseAt = 0, potionAt = 0, assistAt = 0, formAt = 0;
                float checkpointAt = Time.realtimeSinceStartup, modalAt = checkpointAt;
                int attackPattern = 0;
                while (true)
                {
                    if (pendingCaptures.Count > 0)
                    {
                        player.Frame(Vector2.zero);
                        yield return FlushCaptures(pendingCaptures);
                    }
                    float now = Time.realtimeSinceStartup;
                    if (now - began > options.TotalTimeoutSeconds) throw new TimeoutException("Full campaign total deadline exceeded.");
                    if (health.IsDead) throw new InvalidOperationException("Player died; E2E failed without state reset or forced resurrection.");
                    if (game.Progress.chapter != observedChapter)
                    {
                        if (game.Progress.chapter != observedChapter + 1 || !completed.Contains(observedChapter))
                            throw new InvalidOperationException("Unexpected chapter jump or transition before earned completion.");
                        transitions.Add(observedChapter);
                        observedChapter = game.Progress.chapter; observedCheckpoint = 0;
                        checkpointAt = now; ritualIndex = 0; clueRead = false; pending = null;
                        player.ResetNavigation();
                        Emit("phase_entered", "phase-" + (observedChapter + 1).ToString("00"), "Previous portal advanced the campaign.");
                    }
                    if (game.Progress.checkpoint != observedCheckpoint)
                    {
                        if (game.Progress.checkpoint < observedCheckpoint || game.Progress.checkpoint > observedCheckpoint + 1)
                            throw new InvalidOperationException("Checkpoint skipped or regressed.");
                        observedCheckpoint = game.Progress.checkpoint; checkpointAt = now;
                        player.ResetNavigation();
                        Emit("checkpoint_earned", "checkpoint-" + observedCheckpoint, game.Objective);
                        if (observedCheckpoint == 4) completed.Add(observedChapter);
                    }
                    if (game.Progress.completed)
                    {
                        if (observedChapter != 9 || game.Progress.ending <= 0 || completed.Count != 10 ||
                            transitions.Count != 9 || game.Progress.luciusFate == 0 ||
                            (game.Progress.expansionFlags & 15) != 15)
                            throw new InvalidOperationException("Ending reached without all ten earned phases, nine transitions, narrative flags and Lucius duel.");
                        player.Frame(Vector2.zero);
                        Emit("completed", "full-campaign", "Ten phases, nine portal transitions, ritual, narrative objectives, Nero purification, weapon trial and Lucius completed through input.");
                        yield return FlushCaptures(pendingCaptures);
                        yield break;
                    }
                    bool partial = options.StopAfterChapter != 10 || options.StopAfterCheckpoint != 4;
                    if (partial && observedChapter + 1 == options.StopAfterChapter &&
                        observedCheckpoint >= options.StopAfterCheckpoint && game.Active)
                    {
                        player.Frame(Vector2.zero);
                        Emit("checkpoint", "progressive-stop", "Requested partial gate reached; full campaign is NOT certified.");
                        yield break;
                    }
                    if (now - checkpointAt > options.StepTimeoutSeconds)
                        throw new TimeoutException("Objective stalled in phase " + (observedChapter + 1) + " checkpoint " + observedCheckpoint + ": " + game.Objective);

                    // Confirm interactions only from observable gameplay responses.
                    if (pending != null && now - pendingAt > .12f)
                    {
                        bool accepted = pending == "ritual_clue" ? player.IsDialogue :
                            pending.StartsWith("ritual_seal_", StringComparison.Ordinal) ?
                                RitualAccepted(pending) :
                            pending == "relic" ? game.Progress.relics[observedChapter] :
                            pending == "portal" ? game.PhaseLoading || player.ButtonLabel("AMANHECER") != null :
                            pending == "lucius_duel" ? player.IsDialogue || player.ButtonLabel("OUVIR MEU IRMAO") != null || game.CurrentBoss?.IsLucius == true :
                            pending == "purify_kael" ? (game.Progress.expansionFlags & 4) != 0 :
                            pending == "narrative" ? player.IsDialogue : false;
                        if (accepted)
                        {
                            if (pending == "ritual_clue") clueRead = true;
                            if (pending.StartsWith("ritual_seal_", StringComparison.Ordinal)) ritualIndex++;
                            Emit("interaction", pending, "Accepted by observable gameplay response.");
                            pending = null; player.ResetNavigation();
                        }
                        else if (now - pendingAt > 6f) throw new TimeoutException("Interaction did not respond: " + pending);
                    }

                    if (game.PhaseLoading || game.Transforming) { player.Frame(Vector2.zero); yield return null; continue; }
                    if (!game.Active)
                    {
                        player.Frame(Vector2.zero);
                        if (player.IsDialogue)
                        {
                            if (now >= actionAt) { player.Frame(Vector2.zero, GamepadButton.South); actionAt = now + .22f; }
                        }
                        else if (player.ButtonLabel("OUVIR MEU IRMAO") != null) yield return player.Click("OUVIR MEU IRMAO");
                        else if (player.ButtonLabel("CONTINUAR") != null) yield return player.Click("CONTINUAR");
                        else if (player.ButtonLabel("AMANHECER") != null) yield return player.Click("AMANHECER");
                        else if (now - modalAt > 20f) throw new TimeoutException("Unknown blocking menu or transition.");
                        yield return null; continue;
                    }
                    modalAt = now;
                    if (pending != null) { player.Frame(Vector2.zero); yield return null; continue; }

                    DarklightEnemy targetEnemy = null, readyNero = null, threateningEnemy = null;
                    DarklightAttackWarning visibleThreat = null;
                    float threatProgress = -1;
                    float nearest = float.MaxValue;
                    foreach (var enemy in game.MapEnemies)
                    {
                        if (enemy == null || !enemy.gameObject.activeInHierarchy || enemy.Health.IsDead || enemy.Resolved) continue;
                        if (enemy.PurificationReady) { readyNero = enemy; continue; }
                        float distance = Vector2.SqrMagnitude(enemy.body.position - player.Position);
                        if (distance < nearest) { nearest = distance; targetEnemy = enemy; }
                        var telegraph = enemy.GetComponentInChildren<DarklightAttackWarning>();
                        if (telegraph != null && telegraph.Visible &&
                            distance < (telegraph.Radius + .6f) * (telegraph.Radius + .6f))
                        {
                            float progress = VisibleTelegraphProgress(telegraph);
                            if (progress > threatProgress)
                            { threatProgress = progress; visibleThreat = telegraph; threateningEnemy = enemy; }
                        }
                    }
                    if (targetEnemy != null && readyNero == null)
                    {
                        Vector2 delta = targetEnemy.body.position - player.Position;
                        float distance = delta.magnitude;
                        if (health.HealthPercent < .42f && game.Progress.potions > 0 && now >= potionAt)
                        { player.Frame(delta.normalized * .4f, potion: 1); potionAt = now + 2; }
                        else if (now >= assistAt)
                        { player.Frame(delta.normalized * .4f, GamepadButton.RightShoulder); assistAt = now + 20; }
                        else if (game.Form == 0 && game.Energy >= 100 && now >= formAt && lab.Player.Model.State == CombatState.Neutral)
                        { player.Frame(Vector2.zero, transform: 1); formAt = now + 25; }
                        else if (observedChapter == 9 && observedCheckpoint == 2 &&
                            game.WeaponTrialCount == 1 && (game.Progress.missionWeaponHits & (1 << (int)game.Weapons.Equipped.id)) != 0 && now >= actionAt)
                        { player.Frame(Vector2.zero, GamepadButton.LeftStick); actionAt = now + .4f; }
                        else
                        {
                            bool danger = visibleThreat != null;
                            if (danger)
                            {
                                Vector2 towardThreat = threateningEnemy.body.position - player.Position;
                                bool evade = visibleThreat.Threat != DarklightThreat.Parryable;
                                Vector2 escape = visibleThreat.Threat == DarklightThreat.Area ? -towardThreat.normalized :
                                    new Vector2(-towardThreat.y, towardThreat.x).normalized;
                                if (!DarklightNavigation.Clear(player.Position, player.Position + escape))
                                    escape = new Vector2(-towardThreat.y, towardThreat.x).normalized;
                                if (!DarklightNavigation.Clear(player.Position, player.Position + escape)) escape = -escape;
                                bool react = threatProgress >= (evade ? .65f : .76f) && now >= defenseAt;
                                player.Frame(evade ? escape : towardThreat.normalized * .4f,
                                    react ? (evade ? GamepadButton.East : GamepadButton.LeftShoulder) : (GamepadButton?)null);
                                if (react) defenseAt = now + (evade ? .64f : .28f);
                                // Do not queue fresh attacks into an observed windup. Recovery still obeys the real combat model.
                            }
                            else
                            {
                                float range = lab.Player.Model.Loadout.lights[0].range * .7f;
                                if (distance > range && !danger)
                                    player.ApproachCombat(targetEnemy, range, text => Emit("combat_navigation", "attack-position", text));
                                else if (now >= actionAt)
                                {
                                    attackPattern++;
                                    var button = lab.Player.Model.SkillRemaining <= 0 && attackPattern % 8 == 0 ? GamepadButton.RightStick :
                                        attackPattern % 5 == 0 ? GamepadButton.North : GamepadButton.West;
                                    player.Frame(delta.normalized * .4f, button); actionAt = now + .18f;
                                }
                                else player.Frame(delta.normalized * .4f);
                            }
                        }
                        yield return null; continue;
                    }

                    string interaction = null;
                    Vector2 goal;
                    if (readyNero != null) { interaction = "purify_kael"; goal = readyNero.body.position; }
                    else if (!game.Progress.relics[observedChapter]) { interaction = "relic"; goal = game.Map.SafeSpawn(game.Map.Relic); }
                    else if (observedChapter == 0 && observedCheckpoint == 3 && ritualIndex < 3)
                    {
                        interaction = clueRead ? "ritual_seal_" + ritualIndex : "ritual_clue";
                        var marker = GameObject.Find(interaction);
                        if (marker == null) throw new InvalidOperationException("Missing live ritual marker: " + interaction);
                        goal = marker.transform.position;
                    }
                    else if (observedCheckpoint == 4)
                    {
                        interaction = observedChapter == 9 && game.Progress.luciusFate == 0 ? "lucius_duel" : "portal";
                        goal = interaction == "portal" && game.CampaignPortalVisible ? game.CampaignPortalPoint : game.Map.SafeSpawn(game.Map.Arenas[3]);
                    }
                    else
                    {
                        goal = game.Map.SafeSpawn(game.Map.Arenas[observedCheckpoint]);
                        if (game.TryGetInteraction(out var narrative) && narrative.Id == "narrative")
                        { interaction = narrative.Id; goal = narrative.Point; }
                    }
                    if (interaction != null && game.TryGetInteraction(out var available) && available.Id == interaction && now >= actionAt)
                    {
                        player.Frame(Vector2.zero, GamepadButton.South);
                        pending = interaction; pendingAt = now; actionAt = now + .35f;
                    }
                    else player.Navigate(goal, interaction == null ? .18f : .12f);
                    yield return null;
                }
            }
        }

        static bool RitualAccepted(string id)
        {
            var marker = GameObject.Find(id);
            if (marker == null || !marker.activeInHierarchy) return true;
            var sprite = marker.GetComponent<SpriteRenderer>();
            return sprite != null && sprite.color.g > .9f && sprite.color.r < .8f;
        }

        static float VisibleTelegraphProgress(DarklightAttackWarning telegraph)
        {
            // Existing warning artwork exposes progress as alpha .42 -> .76. Read the rendered cue, never a private timer.
            var visual = telegraph.GetComponent<SpriteRenderer>();
            return visual == null ? 0 : Mathf.Clamp01((visual.color.a - .42f) / .34f);
        }

        static IEnumerator FlushCaptures(List<string> paths)
        {
            if (paths.Count == 0) yield break;
            yield return new WaitForEndOfFrame();
            Texture2D image = ScreenCapture.CaptureScreenshotAsTexture();
            if (image == null)
            {
                // A hidden standalone player may not have a screen backbuffer.
                DarklightNativeCapture.Screen(paths[0]);
                for (int i = 1; i < paths.Count; i++) File.Copy(paths[0], paths[i], true);
                paths.Clear();
                yield break;
            }
            try
            {
                byte[] png = image.EncodeToPNG();
                if (png == null || png.Length == 0) throw new IOException("Rendered screenshot PNG was empty.");
                foreach (string path in paths) File.WriteAllBytes(path, png);
                paths.Clear();
            }
            finally { UnityEngine.Object.Destroy(image); }
        }
    }
}

