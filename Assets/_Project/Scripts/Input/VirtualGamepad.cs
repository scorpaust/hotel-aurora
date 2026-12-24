#nullable enable

using System;
using Aurora.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Aurora.Input
{
    /// <summary>
    /// ITouchPad as an Input System device fed with whole states (F4-07). Not OnScreenControl: that is one
    /// component per button on a Canvas, and this pad is drawn with UI Toolkit. The device exists from the first touch on.
    /// </summary>
    internal sealed class VirtualGamepad : ITouchPad, IDisposable
    {
        private const string Name = "AuroraTouchPad";

        private readonly Action _woken;
        private GamepadState _state;
        private GamepadState _sent;

        public VirtualGamepad(Action woken) => _woken = woken;

        public Gamepad? Device { get; private set; }

        /// <summary>By name (the Input System numbers a second one), so no service takes the pad of another for a real gamepad.</summary>
        public static bool Is(InputDevice device) => device.name.StartsWith(Name, StringComparison.Ordinal);

        public void Wake()
        {
            if (Device is not { added: true })
            {
                Device = InputSystem.AddDevice<Gamepad>(Name);
                _sent = default;
            }

            _woken();
        }

        public void SetMove(Vector2 value) => _state.leftStick = value;

        public void SetAim(Vector2 value) => _state.rightStick = value;

        public void SetPressed(string path, bool pressed)
        {
            const string prefix = "<Gamepad>/";
            if (!path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return;
            switch (path[prefix.Length..])
            {
                case "leftTrigger":
                    _state.leftTrigger = pressed ? 1f : 0f;
                    break;
                case "rightTrigger":
                    _state.rightTrigger = pressed ? 1f : 0f;
                    break;
                case var name when ButtonOf(name) is { } button:
                    _state = _state.WithButton(button, pressed);
                    break;
            }
        }

        private static GamepadButton? ButtonOf(string name) => name switch
        {
            "buttonSouth" => GamepadButton.South,
            "buttonEast" => GamepadButton.East,
            "buttonWest" => GamepadButton.West,
            "buttonNorth" => GamepadButton.North,
            "leftShoulder" => GamepadButton.LeftShoulder,
            "rightShoulder" => GamepadButton.RightShoulder,
            "leftStickPress" => GamepadButton.LeftStick,
            "rightStickPress" => GamepadButton.RightStick,
            "start" => GamepadButton.Start,
            "select" => GamepadButton.Select,
            "dpad/up" => GamepadButton.DpadUp,
            "dpad/down" => GamepadButton.DpadDown,
            "dpad/left" => GamepadButton.DpadLeft,
            "dpad/right" => GamepadButton.DpadRight,
            _ => null
        };

        public void Release() => _state = default;

        public void Send()
        {
            if (Device is not { added: true } || Same(_state, _sent))
                return;
            _sent = _state;
            InputSystem.QueueStateEvent(Device, _state);
        }

        private static bool Same(in GamepadState a, in GamepadState b) =>
            a.buttons == b.buttons && a.leftStick == b.leftStick && a.rightStick == b.rightStick &&
            a.leftTrigger == b.leftTrigger && a.rightTrigger == b.rightTrigger;

        public void Dispose()
        {
            if (Device is { added: true })
                InputSystem.RemoveDevice(Device);
            Device = null;
        }
    }
}
