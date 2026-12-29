using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;

namespace Darklight
{
    [StructLayout(LayoutKind.Explicit, Size = 52)]
    public struct DarklightMobileState : IInputStateTypeInfo
    {
        public FourCC format => new FourCC('D', 'L', 'M', 'B');
        [InputControl(layout = "Vector2")] [FieldOffset(0)] public Vector2 move;
        [InputControl(layout = "Vector2")] [FieldOffset(8)] public Vector2 aim;
        [InputControl(layout = "Vector2")] [FieldOffset(16)] public Vector2 navigate;
        [InputControl(layout = "Vector2")] [FieldOffset(24)] public Vector2 mapPan;
        [InputControl(layout = "Vector2")] [FieldOffset(32)] public Vector2 mapCursor;
        [InputControl(layout = "Axis")] [FieldOffset(40)] public float mapObjective;
        [InputControl(name = "button0", layout = "Button", bit = 0)]
        [InputControl(name = "button1", layout = "Button", bit = 1)]
        [InputControl(name = "button2", layout = "Button", bit = 2)]
        [InputControl(name = "button3", layout = "Button", bit = 3)]
        [InputControl(name = "button4", layout = "Button", bit = 4)]
        [InputControl(name = "button5", layout = "Button", bit = 5)]
        [InputControl(name = "button6", layout = "Button", bit = 6)]
        [InputControl(name = "button7", layout = "Button", bit = 7)]
        [InputControl(name = "button8", layout = "Button", bit = 8)]
        [InputControl(name = "button9", layout = "Button", bit = 9)]
        [InputControl(name = "button10", layout = "Button", bit = 10)]
        [InputControl(name = "button11", layout = "Button", bit = 11)]
        [InputControl(name = "button12", layout = "Button", bit = 12)]
        [InputControl(name = "button13", layout = "Button", bit = 13)]
        [InputControl(name = "button14", layout = "Button", bit = 14)]
        [InputControl(name = "button15", layout = "Button", bit = 15)]
        [InputControl(name = "button16", layout = "Button", bit = 16)]
        [InputControl(name = "button17", layout = "Button", bit = 17)]
        [InputControl(name = "button18", layout = "Button", bit = 18)]
        [InputControl(name = "button19", layout = "Button", bit = 19)]
        [InputControl(name = "button20", layout = "Button", bit = 20)]
        [InputControl(name = "button21", layout = "Button", bit = 21)]
        [InputControl(name = "button22", layout = "Button", bit = 22)]
        [InputControl(name = "button23", layout = "Button", bit = 23)]
        [InputControl(name = "button24", layout = "Button", bit = 24)]
        [InputControl(name = "button25", layout = "Button", bit = 25)]
        [InputControl(name = "button26", layout = "Button", bit = 26)]
        [InputControl(name = "button27", layout = "Button", bit = 27)]
        [InputControl(name = "button28", layout = "Button", bit = 28)]
        [InputControl(name = "button29", layout = "Button", bit = 29)]
        [InputControl(name = "button30", layout = "Button", bit = 30)]
        [InputControl(name = "button31", layout = "Button", bit = 31)]
        [FieldOffset(44)] public uint buttons0;
        [InputControl(name = "button32", layout = "Button", bit = 0)]
        [InputControl(name = "button33", layout = "Button", bit = 1)]
        [InputControl(name = "button34", layout = "Button", bit = 2)]
        [InputControl(name = "button35", layout = "Button", bit = 3)]
        [InputControl(name = "button36", layout = "Button", bit = 4)]
        [InputControl(name = "button37", layout = "Button", bit = 5)]
        [InputControl(name = "button38", layout = "Button", bit = 6)]
        [InputControl(name = "button39", layout = "Button", bit = 7)]
        [InputControl(name = "button40", layout = "Button", bit = 8)]
        [InputControl(name = "button41", layout = "Button", bit = 9)]
        [InputControl(name = "button42", layout = "Button", bit = 10)]
        [InputControl(name = "button43", layout = "Button", bit = 11)]
        [InputControl(name = "button44", layout = "Button", bit = 12)]
        [InputControl(name = "button45", layout = "Button", bit = 13)]
        [InputControl(name = "button46", layout = "Button", bit = 14)]
        [InputControl(name = "button47", layout = "Button", bit = 15)]
        [InputControl(name = "button48", layout = "Button", bit = 16)]
        [InputControl(name = "button49", layout = "Button", bit = 17)]
        [InputControl(name = "button50", layout = "Button", bit = 18)]
        [InputControl(name = "button51", layout = "Button", bit = 19)]
        [InputControl(name = "button52", layout = "Button", bit = 20)]
        [InputControl(name = "button53", layout = "Button", bit = 21)]
        [InputControl(name = "button54", layout = "Button", bit = 22)]
        [InputControl(name = "button55", layout = "Button", bit = 23)]
        [InputControl(name = "button56", layout = "Button", bit = 24)]
        [InputControl(name = "button57", layout = "Button", bit = 25)]
        [InputControl(name = "button58", layout = "Button", bit = 26)]
        [InputControl(name = "button59", layout = "Button", bit = 27)]
        [InputControl(name = "button60", layout = "Button", bit = 28)]
        [InputControl(name = "button61", layout = "Button", bit = 29)]
        [InputControl(name = "button62", layout = "Button", bit = 30)]
        [InputControl(name = "button63", layout = "Button", bit = 31)]
        [FieldOffset(48)] public uint buttons1;
    }

    [InputControlLayout(stateType = typeof(DarklightMobileState))]
    public sealed class DarklightMobileDevice : InputDevice { }

    /// <summary>Per-finger touch injection into the existing InputActions, never emulating keyboard/gamepad.</summary>
    public sealed class DarklightMobileInput : IDisposable
    {
        public static DarklightMobileInput Current { get; private set; }
        public const string BindingGroup = "DarklightTouch";
        readonly Dictionary<string, int> buttons = new(StringComparer.Ordinal);
        readonly Dictionary<int, HashSet<string>> fingers = new();
        readonly Dictionary<int, Vector2> movement = new(), aiming = new(), navigation = new(), pan = new(), cursor = new();
        readonly InputActionMap gameplay;
        DarklightMobileDevice device;
        bool disposed;
        Vector2 assistedAim;
        public bool HasDevice => device != null && device.added;

        public DarklightMobileInput(InputActionMap gameplay, InputActionMap ui)
        {
            this.gameplay = gameplay;
            int index = 0;
            foreach (var map in new[] { gameplay, ui })
                foreach (var action in map.actions)
                {
                    string key = map == ui ? "UI/" + action.name : action.name;
                    string control = action.name switch {
                        "Move" => "move", "Aim" => "aim", "Navigate" => "navigate",
                        "MapPan" => "mapPan", "MapCursor" => "mapCursor", "MapObjective" => "mapObjective", _ => null };
                    if (control == null && action.type == InputActionType.Button && action.name != "KeyboardActivity")
                    {
                        if (index >= 64) throw new InvalidOperationException("Touch button capacity exceeded.");
                        buttons.Add(key, index); control = "button" + index++;
                    }
                    if (control != null)
                        action.AddBinding("<DarklightMobileDevice>/" + control, groups: BindingGroup);
                }
            Current = this;
        }

        public void Press(string action, int pointerId)
        {
            if (disposed) return;
            if (action == null) throw new ArgumentNullException(nameof(action));
            if (!action.StartsWith("UI/", StringComparison.Ordinal) && !gameplay.enabled) return;
            if (!buttons.ContainsKey(action) && action != "UI/MapObjectiveNext" && action != "UI/MapObjectivePrevious")
                throw new ArgumentException("Unknown touch action: " + action, nameof(action));
            if (!fingers.TryGetValue(pointerId, out var held)) fingers[pointerId] = held = new HashSet<string>();
            if (held.Add(action)) Publish();
        }
        public void Release(int pointerId)
        {
            if (disposed) return;
            bool changed = fingers.Remove(pointerId);
            changed |= movement.Remove(pointerId); changed |= aiming.Remove(pointerId);
            changed |= navigation.Remove(pointerId); changed |= pan.Remove(pointerId); changed |= cursor.Remove(pointerId);
            if (changed) Publish();
        }
        public void SetAssistedAim(Vector2 value)
        {
            value=EightDirections(value);if(disposed||assistedAim==value)return;
            assistedAim=value;if(HasDevice)Publish();
        }
        public void SetMove(int pointerId, Vector2 value) { if (gameplay.enabled) Set(movement, pointerId, EightDirections(value)); }
        public void SetAim(int pointerId, Vector2 value) { if (gameplay.enabled) Set(aiming, pointerId, EightDirections(value)); }
        public void SetNavigate(int pointerId, Vector2 value) => Set(navigation, pointerId, EightDirections(value));
        public void SetMapPan(int pointerId, Vector2 value) => Set(pan, pointerId, Vector2.ClampMagnitude(value, 1));
        public void SetMapCursor(int pointerId, Vector2 value) => Set(cursor, pointerId, Vector2.ClampMagnitude(value, 1));
        void Set(Dictionary<int, Vector2> channel, int pointerId, Vector2 value)
        {
            if (disposed) return;
            if (channel.TryGetValue(pointerId, out var old) && old == value) return;
            channel[pointerId] = value; Publish();
        }
        public static Vector2 EightDirections(Vector2 value)
        {
            if (value.sqrMagnitude < .04f) return Vector2.zero;
            float angle = Mathf.Round(Mathf.Atan2(value.y, value.x) / (Mathf.PI / 4)) * (Mathf.PI / 4);
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }
        static Vector2 Combined(Dictionary<int, Vector2> channel)
        {
            Vector2 value = Vector2.zero;
            foreach (var v in channel.Values) value += v;
            return Vector2.ClampMagnitude(value, 1);
        }
        void Publish()
        {
            if (!HasDevice)
            {
                InputSystem.RegisterLayout<DarklightMobileDevice>();
                device = InputSystem.AddDevice<DarklightMobileDevice>();
            }
            var state = new DarklightMobileState { move = EightDirections(Combined(movement)), aim = EightDirections(Combined(aiming)),
                navigate = EightDirections(Combined(navigation)), mapPan = Combined(pan), mapCursor = Combined(cursor) };
            foreach (var held in fingers.Values)
                foreach (string action in held)
                    if (action == "UI/MapObjectiveNext") state.mapObjective += 1;
                    else if (action == "UI/MapObjectivePrevious") state.mapObjective -= 1;
                    else if (buttons.TryGetValue(action, out int bit))
                    {
                        if (bit < 32) state.buttons0 |= 1u << bit;
                        else state.buttons1 |= 1u << (bit - 32);
                    }
            if(state.aim==Vector2.zero&&assistedAim!=Vector2.zero)
            {
                // Assist only committed touch attacks; preserve neutral facing, movement and desktop input.
                foreach(var held in fingers.Values)
                    if(held.Contains("Light")||held.Contains("Heavy")||held.Contains("Skill")||held.Contains("WeaponSpecial")||held.Contains("Aerial"))
                    {state.aim=assistedAim;break;}
            }
            state.mapObjective = Mathf.Clamp(state.mapObjective, -1, 1);
            InputSystem.QueueStateEvent(device, state);
        }
        public void ClearGameplay()
        {
            if (disposed || !HasDevice) return;
            foreach (var held in fingers.Values) held.RemoveWhere(action => !action.StartsWith("UI/", StringComparison.Ordinal));
            movement.Clear(); aiming.Clear(); assistedAim=Vector2.zero; Publish();
        }
        public void ReleaseAll()
        {
            assistedAim=Vector2.zero;fingers.Clear(); movement.Clear(); aiming.Clear(); navigation.Clear(); pan.Clear(); cursor.Clear();
            if (!disposed && HasDevice) Publish();
        }
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (HasDevice) InputSystem.RemoveDevice(device);
            device = null;
            if (Current == this) Current = null;
        }
    }
}
