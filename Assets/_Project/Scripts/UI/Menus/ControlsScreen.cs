#nullable enable

using System;
using System.Collections.Generic;
using Aurora.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Aurora.UI
{
    /// <summary>
    /// Changing the keys and buttons (F4-02): two columns of controls, each with its keyboard/mouse key and
    /// its gamepad button. Choosing one waits for the new key; a key in use offers to swap. Applied and saved at once.
    /// </summary>
    public sealed class ControlsScreen : MenuScreen
    {
        private const string ListeningClass = "binding--listening";
        private const string ChangedClass = "binding--changed";
        private const string FixedClass = "binding--fixed";

        /// <summary>The key just chosen must not also move or choose something here.</summary>
        private const float QuietSeconds = 0.25f;

        private static readonly RebindControl[] Controls = (RebindControl[])Enum.GetValues(typeof(RebindControl));

        private readonly struct Cell
        {
            public Cell(RebindControl control, bool gamepad, VisualElement element, PromptGlyph glyph)
            {
                Control = control;
                Gamepad = gamepad;
                Element = element;
                Glyph = glyph;
            }

            public RebindControl Control { get; }
            public bool Gamepad { get; }
            public VisualElement Element { get; }
            public PromptGlyph Glyph { get; }
        }

        private readonly List<Cell> _cells = new();
        private Label _hint = null!;
        private string _messageKey = string.Empty;
        private int _drawn = -1;
        private float _quietUntil;

        protected override string ContainerName => "controls";
        protected override int Columns => 4;
        protected override bool ReadsNavigation => !IsListening && Time.unscaledTime >= _quietUntil;

        public bool IsListening { get; private set; }

        private static IInputBindings? Bindings => Services.TryGet<IInputService>(out var input) ? input.Bindings : null;

        /// <summary>Position in the grid of the cell of a control (tests and tooling).</summary>
        public int IndexOf(RebindControl control, bool gamepad) => _cells.FindIndex(c => c.Control == control && c.Gamepad == gamepad) is var i && i >= 0
            ? _entryOfCell[i] : -1;

        private readonly List<int> _entryOfCell = new();

        protected override void Build()
        {
            _cells.Clear();
            _entryOfCell.Clear();
            _hint = Container.Q<Label>("controls-hint");
            _hint.userData = string.Empty;
            var columns = new[] { Container.Q<VisualElement>("controls-left"), Container.Q<VisualElement>("controls-right") };
            var rows = (Controls.Length + 1) / 2;
            foreach (var column in columns)
            {
                column.Clear();
                var head = new VisualElement { pickingMode = PickingMode.Ignore };
                head.AddToClassList("binding-row");
                head.Add(KeyLabel("ui.controls.action", "binding-row__name", "binding-row__head"));
                head.Add(KeyLabel("ui.controls.keyboard", "binding-row__head", "binding-row__device"));
                head.Add(KeyLabel("ui.controls.gamepad", "binding-row__head", "binding-row__device"));
                column.Add(head);
            }

            // Entries go row by row across both columns, so the grid moves the way it looks.
            for (var row = 0; row < rows; row++)
            {
                for (var column = 0; column < 2; column++)
                {
                    var index = row + column * rows;
                    if (index < Controls.Length)
                    {
                        AddRow(columns[column], Controls[index]);
                        continue;
                    }

                    var nothing = new VisualElement();
                    Add(new MenuEntry(nothing, available: () => false));
                    Add(new MenuEntry(nothing, available: () => false));
                }
            }

            Add(new MenuEntry(Container.Q<VisualElement>("controls-reset"), AskResetAll));
            Add(new MenuEntry(Container.Q<VisualElement>("controls-back"), Hide, isBack: true));
        }

        private void AddRow(VisualElement column, RebindControl control)
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.AddToClassList("binding-row");
            row.Add(KeyLabel(NameKey(control), "binding-row__name"));
            foreach (var gamepad in new[] { false, true })
            {
                var glyph = new PromptGlyph();
                var element = new VisualElement();
                element.AddToClassList("binding");
                element.Add(glyph);
                row.Add(element);
                var cell = new Cell(control, gamepad, element, glyph);
                _cells.Add(cell);
                _entryOfCell.Add(Items.Count);
                Add(new MenuEntry(element, () => Listen(cell), available: () => Bindings?.CanRebind(control, gamepad) ?? false));
            }

            column.Add(row);
        }

        public static string NameKey(RebindControl control) => control switch
        {
            RebindControl.MoveUp => "ui.controls.up",
            RebindControl.MoveDown => "ui.controls.down",
            RebindControl.MoveLeft => "ui.controls.left",
            RebindControl.MoveRight => "ui.controls.right",
            RebindControl.Run => "ui.controls.run",
            RebindControl.Crouch => "ui.controls.crouch",
            RebindControl.Interact => "ui.controls.interact",
            RebindControl.Lantern => "ui.controls.lantern",
            RebindControl.Focus => "ui.controls.focus",
            RebindControl.ToolPrevious => "ui.controls.tool_previous",
            RebindControl.ToolNext => "ui.controls.tool_next",
            RebindControl.Beatriz => "ui.controls.beatriz",
            RebindControl.Backpack => "ui.controls.backpack",
            RebindControl.GuestBook => "ui.controls.book",
            _ => "ui.controls.pause"
        };

        protected override void Update()
        {
            base.Update();
            if (IsVisible && _drawn != InputPrompts.Version)
                Refresh();
        }

        protected override void Refresh()
        {
            _drawn = InputPrompts.Version;
            if (Bindings is not { } bindings)
                return;
            // Someone on the keyboard still sees the buttons of a gamepad: Xbox's names, the commonest.
            var pad = InputPrompts.Device is InputDeviceKind.KeyboardMouse or InputDeviceKind.Touch ? InputDeviceKind.GenericGamepad : InputPrompts.Device;
            foreach (var cell in _cells)
            {
                cell.Glyph.Show(InputPrompts.For(cell.Control, cell.Gamepad, cell.Gamepad ? pad : InputDeviceKind.KeyboardMouse));
                cell.Element.EnableInClassList(FixedClass, !bindings.CanRebind(cell.Control, cell.Gamepad));
                cell.Element.EnableInClassList(ChangedClass, !bindings.IsDefault(cell.Control, cell.Gamepad));
            }

            DrawHint();
        }

        private void DrawHint() => _hint.text = _messageKey.Length > 0
            ? UiText.Get(_messageKey)
            : InputPrompts.IsTouch ? UiText.Get("ui.controls.hint.touch")
            : UiText.Format("ui.controls.hint", InputPrompts.MenuConfirm, InputPrompts.MenuReset);

        private void Say(string key)
        {
            _messageKey = key;
            DrawHint();
        }

        public override void FocusFirst()
        {
            Say(string.Empty);
            base.FocusFirst();
        }

        private void Listen(Cell cell)
        {
            if (Bindings is not { } bindings || IsListening)
                return;
            IsListening = true;
            cell.Element.AddToClassList(ListeningClass);
            Say(cell.Gamepad ? "ui.controls.press_button" : "ui.controls.press_key");
            bindings.Listen(cell.Gamepad, path => Heard(cell, path));
        }

        private void Heard(Cell cell, string? path)
        {
            StopListening();
            if (path != null)
                Propose(cell, path);
        }

        /// <summary>Gives the control that key; if another one has it, asks before they swap.</summary>
        private void Propose(Cell cell, string path)
        {
            if (Bindings is not { } bindings)
                return;
            switch (bindings.Check(cell.Control, cell.Gamepad, path, out var owner))
            {
                case BindingCheck.Free:
                    bindings.Assign(cell.Control, cell.Gamepad, path);
                    break;
                case BindingCheck.Taken:
                    var device = cell.Gamepad && InputPrompts.Device is InputDeviceKind.KeyboardMouse or InputDeviceKind.Touch ? InputDeviceKind.GenericGamepad : InputPrompts.Device;
                    var question = UiText.Format("ui.controls.taken", ControlGlyph.For(path, device).Name, UiText.Get(NameKey(owner)), UiText.Get(NameKey(cell.Control)));
                    Find<ConfirmScreen>()?.AskText(question, "ui.controls.swap", () => bindings.Assign(cell.Control, cell.Gamepad, path));
                    break;
                case BindingCheck.Reserved:
                    Say("ui.controls.reserved");
                    break;
            }
        }

        private void StopListening()
        {
            IsListening = false;
            foreach (var cell in _cells)
                cell.Element.RemoveFromClassList(ListeningClass);
            _quietUntil = Time.unscaledTime + QuietSeconds;
            WaitForNeutral();
            WaitForRelease();
            Say(string.Empty);
        }

        protected override void ReadExtraInput(IUiActions ui)
        {
            if (!ui.ResetItem.WasPressedThisFrame())
                return;
            var index = _entryOfCell.IndexOf(SelectedIndex);
            if (index < 0)
                return;
            var cell = _cells[index];
            if (Bindings is not { } bindings || bindings.IsDefault(cell.Control, cell.Gamepad))
                return;
            MenuSounds.PlayConfirm();
            Propose(cell, bindings.DefaultPathOf(cell.Control, cell.Gamepad));
        }

        private static void AskResetAll() => Find<ConfirmScreen>()?.Ask("ui.confirm.controls", "ui.confirm.reset.yes", () => Bindings?.ResetAll());

        protected override void OnHidden()
        {
            if (IsListening)
            {
                Bindings?.StopListening();
                StopListening();
            }

            base.OnHidden();
        }
    }
}
