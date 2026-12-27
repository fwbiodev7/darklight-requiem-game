using NUnit.Framework;
using UnityEngine;

namespace Darklight.Tests
{
    public sealed class DarklightThunderHammerTests
    {
        CombatLoadout hammer;
        [SetUp] public void SetUp() => hammer = DarklightDivineHammerProfile.Create();
        [TearDown] public void TearDown() => Object.DestroyImmediate(hammer.heavy);

        [Test] public void CosmeticProfileHasOneMeleeStrikeAndNoInventorySlot()
        {
            Assert.That(hammer.weapon, Is.LessThan(0));
            Assert.That(hammer.lights, Has.Length.EqualTo(1));
            Assert.That(hammer.lights[0], Is.SameAs(hammer.heavy));
            Assert.That(hammer.heavy.kind, Is.EqualTo(StrikeKind.Heavy));
            Assert.That(hammer.heavy.Duration, Is.EqualTo(.8f).Within(.0001f));
            Assert.That(hammer.heavy.hitPulses, Is.EqualTo(1));
            Assert.That(hammer.heavy.hitShape, Is.EqualTo(HitShape.Sector));
            Assert.That(hammer.heavy.launch || hammer.heavy.blink || hammer.heavy.pullTarget, Is.False);
            Assert.That(new[] { hammer.charged, hammer.counter, hammer.skill, hammer.aerial,
                hammer.weaponSpecial, hammer.pauseBranch, hammer.heavyBranch, hammer.airFinisher }, Is.All.Null);
        }

        [TestCase(false)] [TestCase(true)]
        public void BothButtonsStartTheSameHeavyImmediatelyEvenWhenHeld(bool heavyButton)
        {
            var model = new CombatModel(hammer);
            model.Tick(.01f, new CombatInput { lightPressed = !heavyButton, heavyPressed = heavyButton,
                lightHeld = !heavyButton, heavyHeld = heavyButton });
            Assert.That(model.State, Is.EqualTo(CombatState.Attack));
            Assert.That(model.Attack, Is.SameAs(hammer.heavy));
            Assert.That(model.ComboCount, Is.Zero);
        }

        [TestCase(false)] [TestCase(true)]
        public void StartupAndRecoveryPressesDoNotQueueOrChain(bool heavyButton)
        {
            var model = new CombatModel(hammer);
            model.Tick(.01f, new CombatInput { lightPressed = true });
            var press = new CombatInput { lightPressed = !heavyButton, heavyPressed = heavyButton };
            model.Tick(.2f, press);
            model.Tick(.25f, press);
            model.Tick(.36f, press);
            model.Tick(.02f, new CombatInput { lightHeld = true, heavyHeld = true });
            Assert.That(model.State, Is.EqualTo(CombatState.Neutral));
            Assert.That(model.AttackSerial, Is.EqualTo(1));
            Assert.That(model.ComboCount, Is.Zero);
            model.Tick(.01f, press);
            Assert.That(model.AttackSerial, Is.EqualTo(2), "A fresh press after recovery starts another isolated strike");
        }

        [Test] public void AttackClockKeepsOriginalSpeedAndNeverAdoptsTransformation()
        {
            var model = new CombatModel(hammer) { FormStyle = 2 };
            model.Tick(.01f, new CombatInput { heavyPressed = true }, 4);
            model.Tick(.2f, default, 4);
            Assert.That(model.StateTime, Is.EqualTo(.2f).Within(.0001f));
            Assert.That(model.FormStyle, Is.Zero);
            Assert.That(model.ActiveThisTick, Is.False);
        }

        [Test] public void SpecialInputsAndExternalFollowupsCannotReplaceHammer()
        {
            var model = new CombatModel(hammer);
            model.Tick(.01f, new CombatInput { skillPressed = true, aerialPressed = true, weaponSpecialPressed = true });
            Assert.That(model.State, Is.EqualTo(CombatState.Neutral));
            var other = ScriptableObject.CreateInstance<AttackDefinition>();
            try
            {
                model.TriggerAttack(other);
                Assert.That(model.State, Is.EqualTo(CombatState.Neutral));
                Assert.That(model.TryAirFollowup(other, default), Is.False);
                Assert.That(model.TriggerSwitchStrike(other), Is.False);
                Assert.That(model.TryWeaponFollowup(hammer.heavy, other), Is.False);
            }
            finally { Object.DestroyImmediate(other); }
        }

        [Test] public void OneContactPulseCannotHitTheSameTargetTwice()
        {
            var model = new CombatModel(hammer);
            model.Tick(.01f, new CombatInput { heavyPressed = true });
            model.Tick(.3f, default);
            var target = new object();
            Assert.That(model.RegisterPulseHit(target, 0), Is.True);
            Assert.That(model.RegisterPulseHit(target, 0), Is.False);
        }

        [Test] public void HeldDefenseBlocksFrontalHitsAndReleasesNormally()
        {
            var model = new CombatModel(hammer);
            model.Tick(.01f, new CombatInput { parryPressed = true, aim = Vector2.right });
            model.Tick(.5f, new CombatInput { parryHeld = true, aim = Vector2.right });
            Assert.That(model.State, Is.EqualTo(CombatState.Parry));
            Assert.That(model.Defend(Vector2.right), Is.True);
            Assert.That(model.Defend(Vector2.left), Is.False);
            Assert.That(model.Defend(Vector2.right, true), Is.False);
            model.Tick(.01f, default);
            Assert.That(model.State, Is.EqualTo(CombatState.Neutral));
        }

        [Test] public void DodgeUsesSimpleMovementAndInvulnerabilityThenEnds()
        {
            var model = new CombatModel(hammer);
            model.Tick(.01f, new CombatInput { dodgePressed = true, move = Vector2.right });
            model.Tick(.1f, default);
            Assert.That(model.State, Is.EqualTo(CombatState.Dodge));
            Assert.That(model.Invulnerable, Is.True);
            Assert.That(model.Motion, Is.EqualTo(Vector2.right * 2.8f));
            model.Tick(.14f, default);
            Assert.That(model.State, Is.EqualTo(CombatState.Neutral));
            Assert.That(model.Motion, Is.EqualTo(Vector2.zero));
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void ExistingWeaponSlotsKeepTheirLightChainChargingAndAttackSpeed(int slot)
        {
            var light = ScriptableObject.CreateInstance<AttackDefinition>();
            var heavy = ScriptableObject.CreateInstance<AttackDefinition>();
            try
            {
                light.kind = StrikeKind.Light; heavy.kind = StrikeKind.Heavy;
                var loadout = new CombatLoadout { weapon = slot, lights = new[] { light }, heavy = heavy, charged = heavy };
                var model = new CombatModel(loadout);
                Assert.That(model.HammerSkin, Is.False);
                model.Tick(.01f, new CombatInput { lightPressed = true });
                Assert.That(model.Attack, Is.SameAs(light));
                Assert.That(model.ComboCount, Is.EqualTo(1));
                model.Tick(.02f, default, 2);
                Assert.That(model.StateTime, Is.EqualTo(.04f).Within(.0001f));
                model = new CombatModel(loadout);
                model.Tick(.01f, new CombatInput { heavyPressed = true, heavyHeld = true });
                Assert.That(model.State, Is.EqualTo(CombatState.Charging));
                model.Tick(.01f, new CombatInput { heavyReleased = true });
                Assert.That(model.Attack, Is.SameAs(heavy));
            }
            finally { Object.DestroyImmediate(light); Object.DestroyImmediate(heavy); }
        }
    }
}
