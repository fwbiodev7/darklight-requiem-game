using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Darklight.Tests
{
    public sealed class DarklightMobileInputTests : InputTestFixture
    {
        DarklightInput input;
        string savedBindings; bool hadBindings;
        public override void Setup()
        {
            base.Setup();
            hadBindings = PlayerPrefs.HasKey("Darklight.Bindings");
            savedBindings = PlayerPrefs.GetString("Darklight.Bindings");
            PlayerPrefs.DeleteKey("Darklight.Bindings");
            input = new DarklightInput();
        }
        public override void TearDown()
        {
            input.Dispose();
            if (hadBindings) PlayerPrefs.SetString("Darklight.Bindings", savedBindings);
            else PlayerPrefs.DeleteKey("Darklight.Bindings");
            base.TearDown();
        }
        void Pump() => InputSystem.Update();

        [Test] public void DesktopInitializationDoesNotCreateAVirtualDevice()
        {
            Assert.That(input.Mobile.HasDevice, Is.False);
            Assert.That(DarklightMobileInput.Current, Is.SameAs(input.Mobile));
            foreach (var slot in input.Slots("Light", false))
                Assert.That(slot.binding.groups, Is.Not.EqualTo(DarklightMobileInput.BindingGroup));
        }

        [TestCase(1,0,1,0)] [TestCase(1,1,1,1)] [TestCase(0,1,0,1)] [TestCase(-1,1,-1,1)]
        [TestCase(-1,0,-1,0)] [TestCase(-1,-1,-1,-1)] [TestCase(0,-1,0,-1)] [TestCase(1,-1,1,-1)]
        public void MovementFeedsEightUnitDirections(float x,float y,float ex,float ey)
        {
            input.Mobile.SetMove(1,new Vector2(x,y)); Pump();
            Vector2 expected = new Vector2(ex,ey).normalized;
            Assert.That(Vector2.Distance(input.Read(default,null,default).move,expected), Is.LessThan(.001f));
        }

        [Test] public void DeadzoneAndIndependentAimFeedCombatWithoutMovingTheActor()
        {
            input.Mobile.SetMove(1,new Vector2(.05f,.05f));
            input.Mobile.SetAim(2,Vector2.left); Pump();
            var combat = input.Read(default,null,default);
            Assert.That(combat.move, Is.EqualTo(Vector2.zero));
            Assert.That(Vector2.Distance(combat.aim,Vector2.left), Is.LessThan(.001f));
        }

        [Test] public void MoveHeavyAndGuardSupportThreeFingersAndIndependentRelease()
        {
            input.Mobile.SetMove(1,Vector2.up);
            input.Mobile.Press("Heavy",2); input.Mobile.Press("Parry",3); Pump();
            var combat = input.Read(default,null,default);
            Assert.That(combat.move.y, Is.GreaterThan(.99f));
            Assert.That(combat.heavyPressed && combat.heavyHeld && combat.parryHeld, Is.True);
            input.Mobile.Release(2); Pump(); combat = input.Read(default,null,default);
            Assert.That(combat.heavyReleased, Is.True);
            Assert.That(combat.heavyHeld, Is.False);
            Assert.That(combat.parryHeld, Is.True);
            Assert.That(combat.move.y, Is.GreaterThan(.99f));
        }

        [Test] public void ReleasingOneOfTwoFingersDoesNotReleaseSharedButton()
        {
            input.Mobile.Press("Light",1); input.Mobile.Press("Light",2); Pump();
            input.Mobile.Release(1); Pump();
            Assert.That(input.Action("Light").IsPressed(), Is.True);
            Assert.That(input.Action("Light").WasReleasedThisFrame(), Is.False);
            input.Mobile.Release(2); Pump();
            Assert.That(input.Action("Light").IsPressed(), Is.False);
            Assert.That(input.Action("Light").WasReleasedThisFrame(), Is.True);
        }

        [TestCase("Interact")] [TestCase("Transform")] [TestCase("Potion")] [TestCase("WeaponNext")]
        [TestCase("Vampire")] [TestCase("VampireNext")] [TestCase("LadyAssist")]
        public void TouchCommandsReachExistingCampaignActions(string action)
        {
            input.Mobile.Press(action,1); Pump();
            Assert.That(input.Action(action).WasPressedThisFrame(), Is.True);
            input.Mobile.Release(1); Pump();
            Assert.That(input.Action(action).WasReleasedThisFrame(), Is.True);
        }

        [Test] public void DisabledGameplayClearsHeldButtonsWhileMenusRemainUsable()
        {
            input.Mobile.Press("Heavy",1); input.Mobile.SetMove(2,Vector2.right); Pump();
            input.SetGameplay(false); Pump();
            input.Mobile.Press("Light",3);
            input.Mobile.Press("UI/Submit",4);
            input.Mobile.SetNavigate(5,Vector2.down); Pump();
            Assert.That(input.Menu("Submit").WasPressedThisFrame(), Is.True);
            Assert.That(input.Menu("Navigate").ReadValue<Vector2>().y, Is.LessThan(-.99f));
            input.SetGameplay(true); Pump();
            Assert.That(input.Action("Heavy").IsPressed(), Is.False);
            Assert.That(input.Action("Light").IsPressed(), Is.False);
            Assert.That(input.Action("Move").ReadValue<Vector2>(), Is.EqualTo(Vector2.zero));
        }

        [TestCase("Pause")] [TestCase("Cancel")] [TestCase("DialogueAdvance")] [TestCase("Map")]
        public void MenuTouchUsesExistingUiActions(string action)
        {
            input.SetGameplay(false);
            input.Mobile.Press("UI/"+action,1); Pump();
            Assert.That(input.Menu(action).WasPressedThisFrame(), Is.True);
        }

        [Test] public void MapGesturesAndObjectiveButtonsUseExistingAxes()
        {
            input.Mobile.SetMapPan(1,Vector2.left);
            input.Mobile.SetMapCursor(2,Vector2.up);
            input.Mobile.Press("UI/MapObjectiveNext",3); Pump();
            Assert.That(input.Menu("MapPan").ReadValue<Vector2>().x, Is.LessThan(-.99f));
            Assert.That(input.Menu("MapCursor").ReadValue<Vector2>().y, Is.GreaterThan(.99f));
            Assert.That(input.Menu("MapObjective").ReadValue<float>(), Is.EqualTo(1));
            input.Mobile.Release(3); input.Mobile.Press("UI/MapObjectivePrevious",4); Pump();
            Assert.That(input.Menu("MapObjective").ReadValue<float>(), Is.EqualTo(-1));
        }

        [Test] public void ReleaseAllCancelsAllFingersAndDisposeRemovesOnlyTouchDevice()
        {
            input.Mobile.Press("Heavy",1); input.Mobile.Press("UI/Submit",2);
            input.Mobile.SetMove(3,Vector2.right); Pump();
            input.Mobile.ReleaseAll(); Pump();
            Assert.That(input.Action("Heavy").IsPressed(), Is.False);
            Assert.That(input.Menu("Submit").IsPressed(), Is.False);
            Assert.That(input.Action("Move").ReadValue<Vector2>(), Is.EqualTo(Vector2.zero));
            input.Mobile.Dispose();
            Assert.That(input.Mobile.HasDevice, Is.False);
            Assert.That(DarklightMobileInput.Current, Is.Null);
        }

        [Test] public void AssistanceOnlyAffectsTouchAttacksAndExplicitAimWins()
        {
            input.Mobile.SetAssistedAim(Vector2.left);input.Mobile.SetMove(1,Vector2.up);Pump();
            Assert.That(input.Action("Aim").ReadValue<Vector2>(),Is.EqualTo(Vector2.zero));
            input.Mobile.Press("Heavy",2);Pump();Assert.That(input.Action("Aim").ReadValue<Vector2>().x,Is.LessThan(-.99f));
            input.Mobile.SetAim(3,Vector2.right);Pump();Assert.That(input.Action("Aim").ReadValue<Vector2>().x,Is.GreaterThan(.99f));
            input.Mobile.ReleaseAll();Pump();Assert.That(input.Action("Aim").ReadValue<Vector2>(),Is.EqualTo(Vector2.zero));
            input.Mobile.Press("Heavy",2);Pump();Assert.That(input.Action("Aim").ReadValue<Vector2>(),Is.EqualTo(Vector2.zero));
        }

        [Test] public void ExistingKeyboardBindingStillDrivesCombatAlongsideTouch()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                input.Action("Dodge").RemoveAllBindingOverrides();
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Space));
                input.Mobile.Press("Parry",1); Pump();
                var combat=input.Read(default,null,default);
                Assert.That(combat.dodgePressed && combat.parryHeld, Is.True);
            }
            finally { InputSystem.RemoveDevice(keyboard); }
        }
    }
}
