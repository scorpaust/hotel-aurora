#nullable enable

using System;
using System.Collections.Generic;
using Aurora.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Aurora.Input
{
    /// <summary>
    /// IInputBindings over the project's actions (F4-02). Each control has one binding per device that the
    /// player can move. Around it, recomputed after every change and never the player's concern:
    /// - followers: the same key in conversations and mechanisms (Interact also advances and confirms, the
    ///   walking keys also choose), where whatever was on that key trades places with it;
    /// - second keys of the original layout (C also crouches): off while another control uses them.
    /// </summary>
    internal sealed class InputBindings : IInputBindings, IDisposable
    {
        private const string Keyboard = "KeyboardMouse";
        private const string Gamepad = "Gamepad";
        private const float ListenSeconds = 8f;

        /// <summary>
        /// Always the same, so nobody gets locked out: Esc and Start pause, arrows and stick walk. The
        /// rest belong to the system, the browser or the development menu.
        /// </summary>
        private static readonly string[] Reserved =
        {
            "<Keyboard>/escape", "<Keyboard>/upArrow", "<Keyboard>/downArrow", "<Keyboard>/leftArrow", "<Keyboard>/rightArrow",
            "<Keyboard>/f5", "<Keyboard>/f9", "<Keyboard>/f11", "<Keyboard>/f12", "<Keyboard>/leftMeta", "<Keyboard>/rightMeta",
            "<Keyboard>/contextMenu", "<Keyboard>/printScreen", "<Gamepad>/start"
        };

        private readonly struct Target
        {
            public Target(InputAction action, int index)
            {
                Action = action;
                Index = index;
            }

            public InputAction Action { get; }
            public int Index { get; }
            public string Path => Action.bindings[Index].effectivePath ?? string.Empty;
            public string DefaultPath => Action.bindings[Index].path ?? string.Empty;

            public void Set(string path)
            {
                if (path == DefaultPath)
                    Clear();
                else if (path != Path)
                    Action.ApplyBindingOverride(Index, path);
            }

            public void Clear()
            {
                if (Action.bindings[Index].hasOverrides)
                    Action.RemoveBindingOverride(Index);
            }

            public bool Is(Target other) => Action == other.Action && Index == other.Index;
        }

        private sealed class Slot
        {
            public Slot(Target? main, string fixedPath, params Target[] followers)
            {
                Main = main;
                FixedPath = fixedPath;
                Followers = followers;
            }

            public Target? Main { get; }

            /// <summary>What it is on when the player cannot change it.</summary>
            public string FixedPath { get; }
            public Target[] Followers { get; }
            public string Path => Main?.Path ?? FixedPath;
        }

        private static readonly RebindControl[] Controls = (RebindControl[])Enum.GetValues(typeof(RebindControl));

        private readonly AuroraInputActions _actions;
        private readonly Slot[] _keyboard;
        private readonly Slot[] _gamepad;
        private InputActionRebindingExtensions.RebindingOperation? _operation;

        public int Version { get; private set; }
        public event Action? Changed;
        public bool IsListening => _operation != null;

        public InputBindings(AuroraInputActions actions)
        {
            _actions = actions;
            var game = actions.Gameplay;
            var talk = actions.Dialogue;
            var tool = actions.Mechanism;
            _keyboard = new[]
            {
                Key(game.Move, "Up", On(talk.ChooseUp, Keyboard), On(tool.Direction, Keyboard, "Up")),
                Key(game.Move, "Down", On(talk.ChooseDown, Keyboard), On(tool.Direction, Keyboard, "Down")),
                Key(game.Move, "Left", On(tool.Direction, Keyboard, "Left")),
                Key(game.Move, "Right", On(tool.Direction, Keyboard, "Right")),
                Key(game.Run),
                Key(game.Crouch),
                Key(game.Interact, null, On(game.InteractHold, Keyboard), On(talk.Advance, Keyboard), On(tool.Confirm, Keyboard)),
                Key(game.Lantern),
                Key(game.LanternFocus),
                Key(game.CycleTool, "Negative"),
                Key(game.CycleTool, "Positive"),
                Key(game.CallBeatriz),
                Key(game.Backpack),
                Key(game.GuestBook),
                Key(game.Pause)
            };
            _gamepad = new[]
            {
                Fixed("<Gamepad>/leftStick"),
                Fixed("<Gamepad>/leftStick"),
                Fixed("<Gamepad>/leftStick"),
                Fixed("<Gamepad>/leftStick"),
                Button(game.Run),
                Button(game.Crouch),
                Button(game.Interact, On(game.InteractHold, Gamepad), On(talk.Advance, Gamepad), On(tool.Confirm, Gamepad)),
                Button(game.Lantern),
                Button(game.LanternFocus),
                Fixed("<Gamepad>/dpad/left"),
                Fixed("<Gamepad>/dpad/right"),
                Button(game.CallBeatriz),
                Button(game.Backpack),
                Fixed(string.Empty), // the book opens from the backpack
                Fixed("<Gamepad>/start")
            };

            static Slot Key(InputAction action, string? part = null, params Target[] followers) =>
                new(On(action, Keyboard, part), string.Empty, followers);
            static Slot Button(InputAction action, params Target[] followers) => new(On(action, Gamepad), string.Empty, followers);
            static Slot Fixed(string path) => new(null, path);
        }

        /// <summary>The first binding of the action on that device (or that part of its first composite).</summary>
        private static Target On(InputAction action, string group, string? part = null)
        {
            var bindings = action.bindings;
            for (var i = 0; i < bindings.Count; i++)
            {
                var binding = bindings[i];
                if (!binding.isComposite && IsIn(binding, group) &&
                    (part == null ? !binding.isPartOfComposite : binding.isPartOfComposite && string.Equals(binding.name, part, StringComparison.OrdinalIgnoreCase)))
                    return new Target(action, i);
            }

            throw new InvalidOperationException($"{action.name} has no {part ?? "plain"} binding for {group}.");
        }

        private static bool IsIn(InputBinding binding, string group) => (binding.groups ?? string.Empty).Contains(group);

        private Slot[] Slots(bool gamepad) => gamepad ? _gamepad : _keyboard;

        public string PathOf(RebindControl control, bool gamepad) => Slots(gamepad)[(int)control].Path;

        public string DefaultPathOf(RebindControl control, bool gamepad)
        {
            var slot = Slots(gamepad)[(int)control];
            return slot.Main is { } main ? main.DefaultPath : slot.FixedPath;
        }

        public bool CanRebind(RebindControl control, bool gamepad) => Slots(gamepad)[(int)control].Main != null;

        public bool IsDefault(RebindControl control, bool gamepad) =>
            Slots(gamepad)[(int)control].Main is not { } main || Same(main.Path, main.DefaultPath);

        private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

        public BindingCheck Check(RebindControl control, bool gamepad, string path, out RebindControl owner)
        {
            owner = control;
            // Also what only one make of gamepad has (a touchpad): with any other, the control would be on nothing.
            if (Array.Exists(Reserved, reserved => Same(reserved, path)) || gamepad && !path.StartsWith("<Gamepad>/", StringComparison.OrdinalIgnoreCase))
                return BindingCheck.Reserved;
            var slots = Slots(gamepad);
            foreach (var other in Controls)
            {
                if (!Same(slots[(int)other].Path, path))
                    continue;
                owner = other;
                return other == control ? BindingCheck.Same : slots[(int)other].Main == null ? BindingCheck.Reserved : BindingCheck.Taken;
            }

            return BindingCheck.Free;
        }

        public void Assign(RebindControl control, bool gamepad, string path)
        {
            if (!Move(control, gamepad, path))
                return;
            Settle();
            Notify();
        }

        private bool Move(RebindControl control, bool gamepad, string path)
        {
            var slots = Slots(gamepad);
            if (slots[(int)control].Main is not { } main || string.IsNullOrEmpty(path))
                return false;
            var check = Check(control, gamepad, path, out var owner);
            if (check is BindingCheck.Reserved or BindingCheck.Same)
                return false;
            if (check == BindingCheck.Taken)
                slots[(int)owner].Main!.Value.Set(main.Path);
            main.Set(path);
            return true;
        }

        public void Reset(RebindControl control, bool gamepad)
        {
            if (Slots(gamepad)[(int)control].Main is { } main)
                Assign(control, gamepad, main.DefaultPath);
        }

        public void ResetAll()
        {
            _actions.RemoveAllBindingOverrides();
            Notify();
        }

        /// <summary>Second keys and the other maps, worked out again from where the controls are now.</summary>
        private void Settle()
        {
            foreach (var (slots, group) in new[] { (_keyboard, Keyboard), (_gamepad, Gamepad) })
            {
                foreach (var slot in slots)
                {
                    foreach (var follower in slot.Followers)
                        follower.Set(slot.Path);
                }

                foreach (var second in Others(_actions.Gameplay.Get(), group, slots))
                {
                    var taken = Array.Exists(slots, slot => slot.Main is { } main && main.Action != second.Action && Same(main.Path, second.DefaultPath));
                    second.Set(taken ? string.Empty : second.DefaultPath);
                }

                TradePlaces(_actions.Dialogue.Get(), group, slots);
                TradePlaces(_actions.Mechanism.Get(), group, slots);
            }
        }

        /// <summary>Interact now on the button that skips a conversation: skipping goes to the one Interact left.</summary>
        private static void TradePlaces(InputActionMap map, string group, Slot[] slots)
        {
            var followers = new List<Target>();
            foreach (var slot in slots)
            {
                foreach (var follower in slot.Followers)
                {
                    if (follower.Action.actionMap == map)
                        followers.Add(follower);
                }
            }

            foreach (var other in Others(map, group, slots))
            {
                var path = other.DefaultPath;
                var index = followers.FindIndex(f => f.Action != other.Action && Same(f.Path, path));
                if (index >= 0)
                {
                    var freed = followers[index].DefaultPath;
                    path = followers.Exists(f => Same(f.Path, freed)) ? string.Empty : freed;
                }

                other.Set(path);
            }
        }

        /// <summary>The bindings of a map on that device that no control owns.</summary>
        private static List<Target> Others(InputActionMap map, string group, Slot[] slots)
        {
            var others = new List<Target>();
            foreach (var action in map.actions)
            {
                for (var i = 0; i < action.bindings.Count; i++)
                {
                    var target = new Target(action, i);
                    if (action.bindings[i].isComposite || !IsIn(action.bindings[i], group) ||
                        Array.Exists(slots, slot => slot.Main is { } main && main.Is(target) || Array.Exists(slot.Followers, f => f.Is(target))))
                        continue;
                    others.Add(target);
                }
            }

            return others;
        }

        private void Notify()
        {
            Version++;
            Changed?.Invoke();
        }

        public void Listen(bool gamepad, Action<string?> picked)
        {
            StopListening();
            // The key is not suppressed: the menus must know it is still down, to wait until it is let go.
            string? path = null;
            var operation = new InputActionRebindingExtensions.RebindingOperation();
            operation.WithExpectedControlType("Button")
                .WithCancelingThrough("<Keyboard>/escape")
                .WithMagnitudeHavingToBeGreaterThan(0.4f)
                .OnMatchWaitForAnother(0.05f)
                .WithTimeout(ListenSeconds)
                .OnApplyBinding((_, found) => path = found)
                .OnComplete(_ => Finish())
                .OnCancel(_ => Finish());
            if (gamepad)
            {
                // Sticks and d-pad keep their jobs; the PlayStation triggers are also buttons, under a name only they have.
                operation.WithControlsHavingToMatchPath("<Gamepad>")
                    .WithControlsExcluding("<Gamepad>/leftStick").WithControlsExcluding("<Gamepad>/rightStick").WithControlsExcluding("<Gamepad>/dpad")
                    .WithControlsExcluding("<Gamepad>/leftTriggerButton").WithControlsExcluding("<Gamepad>/rightTriggerButton");
            }
            else
            {
                operation.WithControlsHavingToMatchPath("<Keyboard>").WithControlsHavingToMatchPath("<Mouse>")
                    .WithControlsExcluding("<Keyboard>/anyKey").WithControlsExcluding("<Mouse>/scroll")
                    .WithControlsExcluding("<Mouse>/position").WithControlsExcluding("<Mouse>/delta")
                    .WithControlsExcluding("<Mouse>/press").WithControlsExcluding("<Mouse>/clickCount");
            }

            _operation = operation;
            operation.Start();

            void Finish()
            {
                if (_operation != operation)
                    return;
                _operation = null;
                operation.Dispose();
                picked(path == "<Gamepad>/start" ? null : path);
            }
        }

        public void StopListening()
        {
            var operation = _operation;
            _operation = null;
            if (operation == null)
                return;
            operation.Cancel();
            operation.Dispose();
        }

        public string Save() => _actions.SaveBindingOverridesAsJson();

        public void Load(string json)
        {
            try
            {
                _actions.LoadBindingOverridesFromJson(json);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[InputBindings] The saved controls could not be read; back to the original ones. {e.Message}");
                _actions.RemoveAllBindingOverrides();
            }

            if (!IsUsable(_keyboard) || !IsUsable(_gamepad))
                _actions.RemoveAllBindingOverrides();
            Settle();
            Notify();
        }

        /// <summary>A file changed by hand could leave a control on nothing, or two on the same key.</summary>
        private static bool IsUsable(Slot[] slots)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            return Array.TrueForAll(slots, slot => slot.Main is not { } main ||
                main.Path.Length > 0 && seen.Add(main.Path) && !Array.Exists(Reserved, reserved => Same(reserved, main.Path)));
        }

        public void Dispose() => StopListening();
    }
}
