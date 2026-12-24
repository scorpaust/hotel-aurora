#nullable enable

using Aurora.Core;
using UnityEngine.InputSystem;

namespace Aurora.UI
{
    /// <summary>The right key or button to show now (F4-02): the player's own, on the device last used.</summary>
    public static class InputPrompts
    {
        /// <summary>Changes whenever prompts have to be drawn again: another device or other keys.</summary>
        public static int Version => Services.TryGet<IInputService>(out var input) ? input.Bindings.Version * 8 + (int)input.CurrentDevice : -1;

        public static InputDeviceKind Device =>
            Services.TryGet<IInputService>(out var input) ? input.CurrentDevice : InputDeviceKind.KeyboardMouse;

        private static bool IsGamepad => Device != InputDeviceKind.KeyboardMouse;

        public static bool IsTouch => Device == InputDeviceKind.Touch;

        public static ControlGlyph For(RebindControl control) => IsTouch ? ControlGlyph.OnScreen(control) : For(control, IsGamepad, Device);

        public static ControlGlyph For(RebindControl control, bool gamepad, InputDeviceKind device) =>
            ControlGlyph.For(Services.TryGet<IInputService>(out var input) ? input.Bindings.PathOf(control, gamepad) : string.Empty, device);

        /// <summary>The ones of the menus never change, only with the device.</summary>
        public static string MenuConfirm => IsTouch ? UiText.Get("ui.touch.tap") : Name("<Keyboard>/enter", "<Gamepad>/buttonSouth");
        public static string MenuBack => Name("<Keyboard>/escape", "<Gamepad>/buttonEast");
        public static string MenuPrevious => Name("<Keyboard>/z", "<Gamepad>/leftShoulder");
        public static string MenuNext => Name("<Keyboard>/x", "<Gamepad>/rightShoulder");
        public static string MenuReset => Name("<Keyboard>/delete", "<Gamepad>/buttonNorth");

        public static ControlGlyph CutsceneSkip => IsTouch ? ControlGlyph.Finger : ControlGlyph.For(IsGamepad ? "<Gamepad>/buttonSouth" : "<Keyboard>/space", Device);

        /// <summary>Giving up on a mechanism: Esc, or whatever the gamepad has it on now.</summary>
        public static string MechanismCancel
        {
            get
            {
                if (IsTouch)
                    return UiText.Get("ui.touch.cross");
                if (!IsGamepad || !Services.TryGet<IInputService>(out var input))
                    return Name("<Keyboard>/escape", "<Gamepad>/buttonEast");
                return ControlGlyph.For(GamepadPath(input.Mechanism.Cancel), Device).Name;
            }
        }

        /// <summary>The gamepad button an action is on now.</summary>
        public static string GamepadPath(InputAction action)
        {
            foreach (var binding in action.bindings)
            {
                if (binding.effectivePath is { Length: > 0 } path && path.StartsWith("<Gamepad>"))
                    return path;
            }

            return "<Gamepad>/buttonEast";
        }

        private static string Name(string keyboard, string gamepad) => ControlGlyph.For(IsGamepad ? gamepad : keyboard, Device).Name;
    }
}
