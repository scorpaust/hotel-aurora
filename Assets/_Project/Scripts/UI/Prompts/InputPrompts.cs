#nullable enable

using Aurora.Core;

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

        public static ControlGlyph For(RebindControl control) => For(control, IsGamepad, Device);

        public static ControlGlyph For(RebindControl control, bool gamepad, InputDeviceKind device) =>
            ControlGlyph.For(Services.TryGet<IInputService>(out var input) ? input.Bindings.PathOf(control, gamepad) : string.Empty, device);

        /// <summary>The ones of the menus never change, only with the device.</summary>
        public static string MenuConfirm => Name("<Keyboard>/enter", "<Gamepad>/buttonSouth");
        public static string MenuBack => Name("<Keyboard>/escape", "<Gamepad>/buttonEast");
        public static string MenuPrevious => Name("<Keyboard>/z", "<Gamepad>/leftShoulder");
        public static string MenuNext => Name("<Keyboard>/x", "<Gamepad>/rightShoulder");
        public static string MenuReset => Name("<Keyboard>/delete", "<Gamepad>/buttonNorth");

        public static ControlGlyph CutsceneSkip => ControlGlyph.For(IsGamepad ? "<Gamepad>/buttonSouth" : "<Keyboard>/space", Device);

        /// <summary>Giving up on a mechanism: Esc, or whatever the gamepad has it on now.</summary>
        public static string MechanismCancel
        {
            get
            {
                if (!IsGamepad || !Services.TryGet<IInputService>(out var input))
                    return Name("<Keyboard>/escape", "<Gamepad>/buttonEast");
                foreach (var binding in input.Mechanism.Cancel.bindings)
                {
                    if (binding.effectivePath is { Length: > 0 } path && path.StartsWith("<Gamepad>"))
                        return ControlGlyph.For(path, Device).Name;
                }

                return Name("<Keyboard>/escape", "<Gamepad>/buttonEast");
            }
        }

        private static string Name(string keyboard, string gamepad) => ControlGlyph.For(IsGamepad ? gamepad : keyboard, Device).Name;
    }
}
