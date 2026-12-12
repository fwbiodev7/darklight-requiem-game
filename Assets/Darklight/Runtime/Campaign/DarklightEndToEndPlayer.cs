using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.UI;

namespace Darklight.Tests.EndToEnd
{
    // Test controller only: never writes actor position, health or campaign state.
    public sealed class DarklightEndToEndPlayer : IDisposable
    {
        readonly DarklightCombatLab lab;
        readonly Gamepad pad;
        readonly Mouse mouse;
        readonly ReadOnlyArray<InputDevice>? previousDevices;
        readonly List<InputDevice> suppressedHardware = new List<InputDevice>();
        readonly List<Vector2> route = new List<Vector2>();
        readonly List<Vector2> combatRoute = new List<Vector2>();
        static readonly float[] EscapeAngles = { 0, 30, -30, 60, -60, 90, -90, 120, -120, 150, -150, 180 };
        readonly Collider2D[] combatStandingHits = new Collider2D[64];
        DarklightEnemy combatTarget;
        Vector2 combatPoint;
        int combatWaypoint;
        float combatRepathAt, combatUnreachableAt = -1, combatNoticeAt;
        bool combatHasPoint;
        Vector2 destination, lastSample;
        int waypoint;
        float repathAt, motionSampleAt, lastMotionAt;
        bool hasDestination;
        bool disposed;

        public Vector2 Position => lab.Player.transform.position;
        // Optional diagnostic sink: never feeds input or state back into gameplay.
        public static Action<string> Trace;
        public DarklightEndToEndPlayer(DarklightCombatLab lab)
        {
            this.lab = lab ?? throw new ArgumentNullException(nameof(lab));
            previousDevices = lab.Input.Asset.devices;
            try
            {
                // Process-local isolation only: hardware still works in Windows and other apps.
                // The game also checks Keyboard.current/Gamepad.all directly for emergency pause.
                foreach (var device in InputSystem.devices)
                    if (device.enabled && (device is Gamepad || device is Keyboard || device is Mouse))
                        suppressedHardware.Add(device);
                foreach (var device in suppressedHardware) InputSystem.DisableDevice(device);
                pad = InputSystem.AddDevice<Gamepad>();
                mouse = InputSystem.AddDevice<Mouse>();
                lab.Input.Asset.devices = new InputDevice[] { pad, mouse };
                lastSample = Position;
                motionSampleAt = lastMotionAt = Time.realtimeSinceStartup;
            }
            catch { Dispose(); throw; }
        }

        public void Frame(Vector2 movement, GamepadButton? button = null, float potion = 0, float transform = 0)
        {
            var state = new GamepadState();
            SetMovement(ref state, Vector2.ClampMagnitude(movement, 1));
            if (button.HasValue) SetAction(ref state, SemanticAction(button.Value));
            if (potion > .5f) SetAction(ref state, lab.Input.Action("Potion"));
            if (transform > .5f) SetAction(ref state, lab.Input.Action("Transform"));
            InputSystem.QueueStateEvent(pad, state);
        }

        InputAction SemanticAction(GamepadButton command)
        {
            switch (command)
            {
                case GamepadButton.West: return lab.Input.Action("Light");
                case GamepadButton.North: return lab.Input.Action("Heavy");
                case GamepadButton.East: return lab.Input.Action("Dodge");
                case GamepadButton.LeftShoulder: return lab.Input.Action("Parry");
                case GamepadButton.RightShoulder: return lab.Input.Action("LadyAssist");
                case GamepadButton.LeftStick: return lab.Input.Action("WeaponNext");
                case GamepadButton.RightStick: return lab.Input.Action("Skill");
                case GamepadButton.South:
                    return IsDialogue ? lab.Input.Menu("DialogueAdvance") : lab.Input.Action("Interact");
                default: throw new NotSupportedException("Unmapped E2E semantic command: " + command);
            }
        }

        void SetMovement(ref GamepadState state, Vector2 movement)
        {
            foreach (var control in lab.Input.Action("Move").controls)
            {
                if (control.device != pad) continue;
                if (control == pad.leftStick) { state.leftStick = movement; return; }
                if (control == pad.rightStick) { state.rightStick = movement; return; }
                if (control == pad.dpad)
                {
                    if (movement.y > .2f) state = state.WithButton(GamepadButton.DpadUp);
                    if (movement.y < -.2f) state = state.WithButton(GamepadButton.DpadDown);
                    if (movement.x > .2f) state = state.WithButton(GamepadButton.DpadRight);
                    if (movement.x < -.2f) state = state.WithButton(GamepadButton.DpadLeft);
                    return;
                }
            }
            throw new NotSupportedException("Move has no supported virtual gamepad binding; user preferences were preserved.");
        }

        void SetAction(ref GamepadState state, InputAction action)
        {
            foreach (var control in action.controls)
            {
                if (control.device != pad) continue;
                if (control == pad.leftTrigger) { state.leftTrigger = 1; return; }
                if (control == pad.rightTrigger) { state.rightTrigger = 1; return; }
                GamepadButton? button = control == pad.buttonSouth ? GamepadButton.South :
                    control == pad.buttonNorth ? GamepadButton.North : control == pad.buttonWest ? GamepadButton.West :
                    control == pad.buttonEast ? GamepadButton.East : control == pad.leftShoulder ? GamepadButton.LeftShoulder :
                    control == pad.rightShoulder ? GamepadButton.RightShoulder : control == pad.leftStickButton ? GamepadButton.LeftStick :
                    control == pad.rightStickButton ? GamepadButton.RightStick : control == pad.startButton ? GamepadButton.Start :
                    control == pad.selectButton ? GamepadButton.Select : control == pad.dpad.up ? GamepadButton.DpadUp :
                    control == pad.dpad.down ? GamepadButton.DpadDown : control == pad.dpad.left ? GamepadButton.DpadLeft :
                    control == pad.dpad.right ? GamepadButton.DpadRight : (GamepadButton?)null;
                if (button.HasValue) { state = state.WithButton(button.Value); return; }
                if (control == pad.rightStick.up) { state.rightStick.y = 1; return; }
                if (control == pad.rightStick.down) { state.rightStick.y = -1; return; }
                if (control == pad.rightStick.left) { state.rightStick.x = -1; return; }
                if (control == pad.rightStick.right) { state.rightStick.x = 1; return; }
                if (control == pad.leftStick.up) { state.leftStick.y = 1; return; }
                if (control == pad.leftStick.down) { state.leftStick.y = -1; return; }
                if (control == pad.leftStick.left) { state.leftStick.x = -1; return; }
                if (control == pad.leftStick.right) { state.leftStick.x = 1; return; }
            }
            throw new NotSupportedException(action.name + " has no supported virtual gamepad binding; user preferences were preserved.");
        }

        public bool IsDialogue
        {
            get
            {
                var node = lab.PixelHUD.transform.Find("HUD640x360/Menus/Dialogo");
                return node != null && node.gameObject.activeInHierarchy;
            }
        }

        public Text ButtonLabel(string exact)
        {
            foreach (var text in lab.PixelHUD.GetComponentsInChildren<Text>())
                if (text.name == "Rotulo" && text.transform.parent.name.StartsWith("Botao", StringComparison.Ordinal) &&
                    text.gameObject.activeInHierarchy && text.text == exact)
                    return text;
            return null;
        }

        public IEnumerator Click(string exact)
        {
            Frame(Vector2.zero);
            var label = ButtonLabel(exact);
            if (label == null) throw new InvalidOperationException("Visible menu button missing: " + exact);
            var canvas = label.GetComponentInParent<Canvas>();
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            Vector2 point = RectTransformUtility.WorldToScreenPoint(camera, label.rectTransform.TransformPoint(label.rectTransform.rect.center));
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
            yield return null;
            // Hover can change row geometry; re-read the rendered label before pressing.
            label = ButtonLabel(exact);
            if (label == null) throw new InvalidOperationException("Menu button disappeared before click: " + exact);
            point = RectTransformUtility.WorldToScreenPoint(camera, label.rectTransform.TransformPoint(label.rectTransform.rect.center));
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point, buttons = 1 });
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(-100, -100) });
            yield return null;
        }

        public bool Navigate(Vector2 target, float tolerance = .18f)
        {
            Vector2 here = Position;
            if (Vector2.Distance(here, target) <= tolerance) { Frame(Vector2.zero); return true; }
            float now = Time.realtimeSinceStartup;
            if (!hasDestination || Vector2.Distance(destination, target) > .45f)
            {
                destination = target; hasDestination = true; repathAt = 0;
                lastSample = here; lastMotionAt = motionSampleAt = now;
            }
            if (now >= repathAt || waypoint >= route.Count)
            {
                var navigation = DarklightNavigation.Instance;
                if (navigation == null || !navigation.FindPath(here, target, route))
                    throw new InvalidOperationException("No physical path from " + here + " to " + target);
                waypoint = 0; repathAt = now + 1.2f;
            }
            while (waypoint < route.Count && Vector2.Distance(here, route[waypoint]) < .15f) waypoint++;
            Vector2 toward = (waypoint < route.Count ? route[waypoint] : target) - here;
            Frame(toward.normalized * Mathf.Clamp(toward.magnitude * 2, .34f, 1));
            if (now - motionSampleAt > .5f)
            {
                if (Vector2.Distance(here, lastSample) > .06f) lastMotionAt = now;
                Trace?.Invoke("nav here=" + here + " target=" + target + " waypoint=" + waypoint + "/" + route.Count +
                    " moved=" + Vector2.Distance(here, lastSample).ToString("0.000") +
                    " since=" + (now - lastMotionAt).ToString("0.0") + " state=" + lab.Player.Model.State +
                    " delta=" + lab.CombatDelta.ToString("0.000") + " paused=" + lab.Paused +
                    " active=" + (DarklightCampaign.Instance != null && DarklightCampaign.Instance.Active) +
                    " solid=" + SolidAt(here));
                lastSample = here; motionSampleAt = now;
            }
            if (now - lastMotionAt > 10f)
                throw new TimeoutException("Movement input stuck at " + here + " toward " + target);
            return false;
        }

        static readonly Collider2D[] traceHits = new Collider2D[32];
        static string SolidAt(Vector2 point)
        {
            var count = 0;
            string names = null;
            int found = Physics2D.OverlapCircle(point + Vector2.up * .14f, .45f,
                new ContactFilter2D { useTriggers = false, useLayerMask = false }, traceHits);
            for (int i = 0; i < found && i < traceHits.Length; i++)
            {
                var hit = traceHits[i];
                if (hit == null || hit.isTrigger || hit.GetComponentInParent<DarklightCombatant>() != null) continue;
                count++;
                if (names == null) names = hit.name; else if (names.Length < 60) names += "+" + hit.name;
            }
            return count + (names == null ? "" : ":" + names);
        }

        public void ApproachCombat(DarklightEnemy enemy, float attackRange, Action<string> diagnostic)
        {
            if (enemy == null) throw new ArgumentNullException(nameof(enemy));
            float now = Time.realtimeSinceStartup;
            Vector2 here = Position, enemyPoint = enemy.body.position;
            if (combatTarget != enemy)
            {
                combatTarget = enemy; combatRepathAt = 0; combatHasPoint = false;
                combatUnreachableAt = -1; combatNoticeAt = 0;
            }
            var map = DarklightCampaign.Instance.Map;
            var navigation = DarklightNavigation.Instance;
            var body = lab.Player.GetComponent<Rigidbody2D>();
            if (navigation == null) throw new InvalidOperationException("Combat navigation is missing.");
            if (now >= combatRepathAt)
            {
                bool found = DarklightEndToEndCombatApproach.TrySelect(here.x, here.y, enemyPoint.x, enemyPoint.y, attackRange,
                    (x, y) =>
                    {
                        Vector2 point = new Vector2(x, y);
                        if (!StandingRoom(map, point)) return false;
                        var collider = enemy.GetComponent<Collider2D>();
                        Vector2 contact = collider == null ? enemyPoint : Vector2.Lerp(collider.ClosestPoint(point), enemyPoint, .35f);
                        if (!DarklightNavigation.Clear(point,contact,.02f)) return false;
                        combatRoute.Clear();
                        if (DarklightNavigation.DirectBodyTravel(body,point))
                        {
                            combatRoute.Add(point);
                            return true;
                        }
                        if (navigation.FindPath(here,point,combatRoute)) return true;
                        // The probe circle is centered on the map root, not on the actor's offset collider.
                        // Join the path from a point the in-game collider can physically reach.
                        foreach (float angle in EscapeAngles)
                        {
                            Vector2 seed=here+(Vector2)(Quaternion.Euler(0,0,angle)*(point-here).normalized)*.62f;
                            if (!StandingRoom(map,seed)||!DarklightNavigation.DirectBodyTravel(body,seed)
                                ||!navigation.FindPath(seed,point,combatRoute)) continue;
                            combatRoute.Insert(0,seed);
                            return true;
                        }
                        return false;
                    }, out float chosenX, out float chosenY);
                combatHasPoint = found; combatRepathAt = now + .55f; combatWaypoint = 0;
                if (found)
                {
                    combatPoint = new Vector2(chosenX, chosenY);
                    combatUnreachableAt = -1;
                }
            }
            if (combatHasPoint)
            {
                while (combatWaypoint < combatRoute.Count && Vector2.Distance(here, combatRoute[combatWaypoint]) < .15f) combatWaypoint++;
                Vector2 toward = (combatWaypoint < combatRoute.Count ? combatRoute[combatWaypoint] : combatPoint) - here;
                Frame(toward.sqrMagnitude < .01f ? Vector2.zero : toward.normalized * Mathf.Clamp(toward.magnitude * 2, .34f, 1));
                return;
            }

            if (combatUnreachableAt < 0) combatUnreachableAt = now;
            Vector2 direction = (enemyPoint - here).normalized;
            bool safeStep = false;
            foreach (float angle in EscapeAngles)
            {
                Vector2 candidate=Quaternion.Euler(0,0,angle)*direction;
                Vector2 probe=here+candidate*.48f;
                if (!StandingRoom(map,probe)||!DarklightNavigation.DirectBodyTravel(body,probe)) continue;
                direction=candidate;
                safeStep=true;
                break;
            }
            // Local movement is still accepted/rejected by the real fighter and physics.
            // This fallback is combat-only; Navigate for portals/objectives remains fail-fast.
            Frame(safeStep ? direction * .6f : Vector2.zero);
            if (now >= combatNoticeAt)
            {
                diagnostic?.Invoke("No attack-ring route yet; " + (safeStep ? "safe local Move input" : "waiting for moving target") +
                    "; player=" + here + "; enemy=" + enemyPoint + "; kind=" + enemy.kind + "; range=" + attackRange);
                combatNoticeAt = now + 3;
            }
            if (now - combatUnreachableAt > 15f)
                throw new TimeoutException("No reachable combat attack position after 15s; player=" + here + "; enemy=" + enemyPoint + "; kind=" + enemy.kind);
        }

        bool StandingRoom(DarklightMapDefinition map, Vector2 point)
        {
            if (map.Art != null ? !map.Art.Contains(point) : !map.Bounds.Contains(point)) return false;
            int count = Physics2D.OverlapCircle(point, .32f,
                new ContactFilter2D { useTriggers = false, useLayerMask = false }, combatStandingHits);
            if (count == combatStandingHits.Length) return false;
            for (int i = 0; i < count; i++)
                if (combatStandingHits[i].GetComponentInParent<DarklightCombatant>() == null) return false;
            return true;
        }

        public void ResetNavigation()
        {
            hasDestination = false; route.Clear(); combatTarget = null;
            combatHasPoint = false; combatRoute.Clear(); combatUnreachableAt = -1;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            try { if (lab != null && lab.Input != null) lab.Input.Asset.devices = previousDevices; }
            finally
            {
                try { if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse); }
                finally
                {
                    try { if (pad != null && pad.added) InputSystem.RemoveDevice(pad); }
                    finally
                    {
                        var failures = new List<Exception>();
                        foreach (var device in suppressedHardware)
                            try { if (device.added && !device.enabled) InputSystem.EnableDevice(device); }
                            catch (Exception error) { failures.Add(error); }
                        if (failures.Count != 0) throw new AggregateException("Physical input restoration failed.", failures);
                    }
                }
            }
        }
    }
}
