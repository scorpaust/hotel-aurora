#nullable enable

using System;
using System.Collections.Generic;
using Aurora.Core;
using UnityEngine.InputSystem;

namespace Aurora.UI
{
    /// <summary>
    /// How a key or button looks on the device in hand (F4-02): its outline, and either a symbol or what is
    /// printed on it. The same button is "A" on Xbox, a cross on PlayStation. No artwork: PromptGlyph draws it.
    /// </summary>
    public readonly struct ControlGlyph
    {
        private ControlGlyph(GlyphShape shape, GlyphSymbol symbol, string text, string nameKey)
        {
            Shape = shape;
            Symbol = symbol;
            Text = text;
            NameKey = nameKey;
        }

        public GlyphShape Shape { get; }
        public GlyphSymbol Symbol { get; }

        /// <summary>What is printed on it; empty if it has a symbol or its name is a phrase.</summary>
        public string Text { get; }

        /// <summary>Key of its name in the player's language, for what has no printed name.</summary>
        public string NameKey { get; }

        /// <summary>Its name inside a sentence.</summary>
        public string Name => NameKey.Length > 0 ? UiText.Get(NameKey) : Text;

        /// <summary>The same object the on-screen pad has for it (F4-07).</summary>
        public static ControlGlyph OnScreen(RebindControl control) => control == RebindControl.Interact
            ? new ControlGlyph(GlyphShape.Keyhole, GlyphSymbol.None, string.Empty, "ui.touch.keyhole")
            : new ControlGlyph(GlyphShape.None, GlyphSymbol.None, string.Empty, NameOf(control));

        /// <summary>Anywhere on the screen.</summary>
        public static ControlGlyph Finger => new(GlyphShape.Finger, GlyphSymbol.None, string.Empty, string.Empty);

        private static string NameOf(RebindControl control) => control switch
        {
            RebindControl.Lantern => "ui.controls.lantern",
            RebindControl.Focus => "ui.controls.focus",
            RebindControl.Beatriz => "ui.controls.beatriz",
            RebindControl.Backpack => "ui.controls.backpack",
            RebindControl.Pause => "ui.controls.pause",
            RebindControl.Run => "ui.controls.run",
            RebindControl.Crouch => "ui.controls.crouch",
            _ => "ui.options.no_key"
        };

        private static readonly Dictionary<string, GlyphSymbol> Arrows = new(StringComparer.OrdinalIgnoreCase)
        {
            ["upArrow"] = GlyphSymbol.Up, ["downArrow"] = GlyphSymbol.Down, ["leftArrow"] = GlyphSymbol.Left, ["rightArrow"] = GlyphSymbol.Right,
            ["dpad/up"] = GlyphSymbol.Up, ["dpad/down"] = GlyphSymbol.Down, ["dpad/left"] = GlyphSymbol.Left, ["dpad/right"] = GlyphSymbol.Right
        };

        /// <summary>Printed the same on (nearly) every keyboard, whatever the system calls them.</summary>
        private static readonly Dictionary<string, string> Printed = new(StringComparer.OrdinalIgnoreCase)
        {
            ["leftShift"] = "Shift", ["leftCtrl"] = "Ctrl", ["leftAlt"] = "Alt", ["rightAlt"] = "AltGr", ["escape"] = "Esc", ["tab"] = "Tab",
            ["enter"] = "Enter", ["backspace"] = "Backspace", ["capsLock"] = "Caps", ["delete"] = "Del", ["insert"] = "Ins",
            ["pageUp"] = "PgUp", ["pageDown"] = "PgDn", ["home"] = "Home", ["end"] = "End"
        };

        public static ControlGlyph For(string path, InputDeviceKind device)
        {
            if (string.IsNullOrEmpty(path))
                return new ControlGlyph(GlyphShape.None, GlyphSymbol.None, string.Empty, "ui.options.no_key");
            var slash = path.IndexOf('/');
            var control = slash < 0 ? path : path[(slash + 1)..];
            if (path.StartsWith("<Mouse>", StringComparison.OrdinalIgnoreCase))
                return ForMouse(control);
            if (path.StartsWith("<Gamepad>", StringComparison.OrdinalIgnoreCase))
                return ForGamepad(control, device);
            if (Arrows.TryGetValue(control, out var arrow))
                return new ControlGlyph(GlyphShape.Key, arrow, string.Empty, ArrowKey(arrow));
            return control.ToLowerInvariant() switch
            {
                "space" => new ControlGlyph(GlyphShape.Key, GlyphSymbol.None, string.Empty, "ui.key.space"),
                "rightshift" => new ControlGlyph(GlyphShape.Key, GlyphSymbol.None, string.Empty, "ui.key.right_shift"),
                "rightctrl" => new ControlGlyph(GlyphShape.Key, GlyphSymbol.None, string.Empty, "ui.key.right_ctrl"),
                _ => new ControlGlyph(GlyphShape.Key, GlyphSymbol.None, PrintedOn(path, control), string.Empty)
            };
        }

        /// <summary>From the player's own keyboard layout: the key next to Tab is "A" on a French one.</summary>
        private static string PrintedOn(string path, string control)
        {
            if (Printed.TryGetValue(control, out var text))
                return text;
            var name = InputSystem.FindControl(path)?.displayName;
            if (string.IsNullOrWhiteSpace(name))
                name = InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice);
            return name!.Length == 1 ? name.ToUpperInvariant() : name;
        }

        private static ControlGlyph ForMouse(string control) => control switch
        {
            "leftButton" => new ControlGlyph(GlyphShape.Mouse, GlyphSymbol.MouseLeft, string.Empty, "ui.key.mouse_left"),
            "rightButton" => new ControlGlyph(GlyphShape.Mouse, GlyphSymbol.MouseRight, string.Empty, "ui.key.mouse_right"),
            "middleButton" => new ControlGlyph(GlyphShape.Mouse, GlyphSymbol.MouseMiddle, string.Empty, "ui.key.mouse_middle"),
            "forwardButton" => new ControlGlyph(GlyphShape.Key, GlyphSymbol.None, string.Empty, "ui.key.mouse_forward"),
            "backButton" => new ControlGlyph(GlyphShape.Key, GlyphSymbol.None, string.Empty, "ui.key.mouse_back"),
            _ => new ControlGlyph(GlyphShape.Mouse, GlyphSymbol.MouseWheel, string.Empty, "ui.key.mouse_wheel")
        };

        private static ControlGlyph ForGamepad(string control, InputDeviceKind device)
        {
            var playStation = device == InputDeviceKind.PlayStation;
            var numbered = playStation || device == InputDeviceKind.SteamDeck; // L1/L2 rather than LB/LT
            if (Arrows.TryGetValue(control, out var arrow))
                return new ControlGlyph(GlyphShape.Key, arrow, string.Empty, ArrowKey(arrow));
            return control switch
            {
                "buttonSouth" => playStation ? Symbol(GlyphSymbol.Cross, "ui.key.ps_cross") : Round("A"),
                "buttonEast" => playStation ? Symbol(GlyphSymbol.Circle, "ui.key.ps_circle") : Round("B"),
                "buttonWest" => playStation ? Symbol(GlyphSymbol.Square, "ui.key.ps_square") : Round("X"),
                "buttonNorth" => playStation ? Symbol(GlyphSymbol.Triangle, "ui.key.ps_triangle") : Round("Y"),
                "leftShoulder" => Shoulder(numbered ? "L1" : "LB"),
                "rightShoulder" => Shoulder(numbered ? "R1" : "RB"),
                "leftTrigger" => Shoulder(numbered ? "L2" : "LT"),
                "rightTrigger" => Shoulder(numbered ? "R2" : "RT"),
                "leftStickPress" => Round("L3"),
                "rightStickPress" => Round("R3"),
                "leftStick" => new ControlGlyph(GlyphShape.Round, GlyphSymbol.None, "L", "ui.key.left_stick"),
                "start" => playStation ? Shoulder("Options") : new ControlGlyph(GlyphShape.Shoulder, GlyphSymbol.None, string.Empty, "ui.key.start"),
                "select" => playStation ? Shoulder("Create") : new ControlGlyph(GlyphShape.Shoulder, GlyphSymbol.None, string.Empty, "ui.key.select"),
                _ => Shoulder(InputControlPath.ToHumanReadableString("<Gamepad>/" + control, InputControlPath.HumanReadableStringOptions.OmitDevice))
            };

            static ControlGlyph Round(string text) => new(GlyphShape.Round, GlyphSymbol.None, text, string.Empty);
            static ControlGlyph Shoulder(string text) => new(GlyphShape.Shoulder, GlyphSymbol.None, text, string.Empty);
            static ControlGlyph Symbol(GlyphSymbol symbol, string key) => new(GlyphShape.Round, symbol, string.Empty, key);
        }

        private static string ArrowKey(GlyphSymbol arrow) => arrow switch
        {
            GlyphSymbol.Up => "mechanism.step.up",
            GlyphSymbol.Down => "mechanism.step.down",
            GlyphSymbol.Left => "mechanism.step.left",
            _ => "mechanism.step.right"
        };
    }
}
