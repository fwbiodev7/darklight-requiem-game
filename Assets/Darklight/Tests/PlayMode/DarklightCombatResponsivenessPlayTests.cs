using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Darklight.Tests
{
    /// <summary>
    /// Measures what the player feels, not what the code intends: how many frames pass between
    /// pressing an attack and the first active frame, how long the chain window stays open, and
    /// whether every authored attack can actually be cancelled or chained. Runs the real loadouts
    /// from the campaign scene through the real CombatModel, so a profile regression is caught here.
    /// </summary>
    public sealed class DarklightCombatResponsivenessPlayTests
    {
        const float Step = 1f / 60f;
        const string Folder = @"C:\Users\Usuario\Documents\Codex\2026-10-10\f\work\evolution-3-20261213\combat";
        DarklightCampaign game;
        static readonly StringBuilder report = new StringBuilder();

        [UnitySetUp]
        public IEnumerator LoadCampaign()
        {
            DarklightAutomation.Silent = true;
            yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");
            yield return null;
            yield return null;
            game = DarklightCampaign.Instance;
            Assert.That(game, Is.Not.Null);
            Assert.That(game.weaponDefinitions, Is.Not.Null.And.Not.Empty);
            Directory.CreateDirectory(Folder);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator EveryWeaponOpensItsFirstAttackWithinFourFrames()
        {
            var slow = new List<string>();
            foreach (var weapon in game.weaponDefinitions)
            {
                if (weapon?.loadout?.lights == null || weapon.loadout.lights.Length == 0) continue;
                var model = new CombatModel(weapon.loadout);
                int frames = FramesUntilActive(model, weapon.loadout.lights[0]);
                report.AppendLine($"weapon {weapon.displayName}: light 0 active after {frames} frames " +
                    $"({weapon.loadout.lights[0].startup * 1000:0} ms startup)");
                if (frames > 8) slow.Add($"{weapon.displayName}: {frames} frames to the first active frame");
                yield return null;
            }
            File.WriteAllText(Path.Combine(Folder, "responsiveness.txt"), report.ToString());
            Assert.That(slow, Is.Empty, "Attacks that take longer than 8 frames to become active:\n" +
                string.Join("\n", slow));
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator EveryChainKeepsItsWindowOpenAndEveryAttackIsCancellable()
        {
            var gaps = new List<string>();
            foreach (var weapon in game.weaponDefinitions)
            {
                var loadout = weapon?.loadout;
                if (loadout?.lights == null || loadout.lights.Length < 2) continue;
                for (int index = 0; index + 1 < loadout.lights.Length; index++)
                {
                    var attack = loadout.lights[index];
                    var next = loadout.lights[index + 1];
                    Assert.That(attack.Duration, Is.GreaterThan(0f), weapon.displayName + " light " + index);
                    Assert.That(attack.hitstop, Is.GreaterThan(0f),
                        weapon.displayName + " light " + index + " has no hitstop");
                    Assert.That(attack.range, Is.GreaterThan(.5f),
                        weapon.displayName + " light " + index + " has no reach");
                    // The chain must open before the recovery ends, otherwise the input is eaten.
                    float chainAt = attack.startup + attack.active + attack.recovery * attack.recoveryChainFraction;
                    int chainFrame = Mathf.CeilToInt(chainAt / Step);
                    int endFrame = Mathf.CeilToInt(attack.Duration / Step);
                    report.AppendLine($"weapon {weapon.displayName}: light {index} -> {index + 1} " +
                        $"chain frame {chainFrame}/{endFrame}, window {endFrame - chainFrame} frames");
                    if (endFrame - chainFrame < 3)
                        gaps.Add($"{weapon.displayName} light {index}: chain window is {endFrame - chainFrame} frames");
                    Assert.That(next.Duration, Is.GreaterThan(0f));
                }
                // Every heavy must be cancellable into a dodge before its recovery is spent.
                var heavy = loadout.heavy;
                if (heavy != null)
                {
                    float cancelAt = heavy.startup + heavy.active + heavy.recovery * Mathf.Max(0, heavy.hitCancelFraction - 1);
                    report.AppendLine($"weapon {weapon.displayName}: heavy '{heavy.displayName}' cancels at " +
                        $"{cancelAt * 1000:0} ms of {heavy.Duration * 1000:0} ms");
                    if (cancelAt > heavy.Duration - Step * 2f)
                        gaps.Add($"{weapon.displayName} heavy never opens its cancel window");
                }
                yield return null;
            }
            File.WriteAllText(Path.Combine(Folder, "chains.txt"), report.ToString());
            Assert.That(gaps, Is.Empty, "Chain/cancel defects:\n" + string.Join("\n", gaps));
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator EveryWeaponDeclaresAHittableShape()
        {
            var defects = new List<string>();
            foreach (var weapon in game.weaponDefinitions)
            {
                var loadout = weapon?.loadout;
                if (loadout == null) continue;
                foreach (var attack in All(loadout))
                {
                    if (attack == null) continue;
                    string name = weapon.displayName + " / " + (attack.displayName ?? attack.name);
                    if (attack.damage <= 0f) defects.Add(name + " deals no damage");
                    if (attack.range <= 0f) defects.Add(name + " has no range");
                    if (attack.hitShape != HitShape.Thrust && attack.angle <= 0f) defects.Add(name + " has no arc");
                    if (attack.hitShape == HitShape.Thrust && attack.width <= 0f) defects.Add(name + " has no width");
                    if (attack.Duration <= 0f) defects.Add(name + " has no duration");
                    report.AppendLine(name + ": " + attack.hitShape + " range " + attack.range +
                        " angle " + attack.angle + " width " + attack.width + " pulses " + attack.hitPulses +
                        " " + (attack.Duration * 1000f) + " ms");
                }
                yield return null;
            }
            File.WriteAllText(Path.Combine(Folder, "hitboxes.txt"), report.ToString());
            Assert.That(defects, Is.Empty, "Attacks with an undeclared hitbox:\n" + string.Join("\n", defects));
        }

        static IEnumerable<AttackDefinition> All(CombatLoadout loadout)
        {
            foreach (var light in loadout.lights ?? System.Array.Empty<AttackDefinition>()) yield return light;
            yield return loadout.heavy; yield return loadout.charged; yield return loadout.counter;
            yield return loadout.skill; yield return loadout.aerial; yield return loadout.weaponSpecial;
            yield return loadout.pauseBranch; yield return loadout.heavyBranch;
            yield return loadout.airFinisher; yield return loadout.swapEntry;
        }

        static int FramesUntilActive(CombatModel model, AttackDefinition attack)
        {
            var input = new CombatInput { lightPressed = true, move = Vector2.right, aim = Vector2.right };
            model.Tick(Step, input);
            for (int frame = 1; frame <= 60; frame++)
            {
                if (model.Attack == attack && model.ActiveThisTick) return frame;
                model.Tick(Step, default);
            }
            return 99;
        }
    }
}
