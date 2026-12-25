using System;
using Aurora.Core;
using UnityEngine.InputSystem;

namespace Aurora.Input
{
    public sealed class InputService : IInputService, IDisposable
    {
        private readonly AuroraInputActions _actions;
        private readonly GameplayActionsAdapter _gameplay;
        private readonly UiActionsAdapter _ui;
        private readonly DialogueActionsAdapter _dialogue;
        private readonly CutsceneActionsAdapter _cutscene;
        private readonly MechanismActionsAdapter _mechanism;
        private readonly InputBindings _bindings;
        private readonly HeldControls _held;
        private readonly VirtualGamepad _touch;

        public IGameplayActions Gameplay => _gameplay;
        public IUiActions UI => _ui;
        public IDialogueActions Dialogue => _dialogue;
        public ICutsceneActions Cutscene => _cutscene;
        public IMechanismActions Mechanism => _mechanism;

        public IInputBindings Bindings => _bindings;
        public IHeldControls Held => _held;
        public ITouchPad Touch => _touch;

        public InputContext CurrentContext { get; private set; }
        public InputDeviceKind CurrentDevice { get; private set; }

        public event Action<InputDeviceKind> DeviceChanged;

        public InputService()
        {
            _actions = new AuroraInputActions();
            _gameplay = new GameplayActionsAdapter(_actions.Gameplay);
            _ui = new UiActionsAdapter(_actions.UI);
            _dialogue = new DialogueActionsAdapter(_actions.Dialogue);
            _cutscene = new CutsceneActionsAdapter(_actions.Cutscene);
            _mechanism = new MechanismActionsAdapter(_actions.Mechanism);
            _bindings = new InputBindings(_actions);
            _held = new HeldControls(_gameplay);
            _touch = new VirtualGamepad(() => ChangeDevice(InputDeviceKind.Touch));

            CurrentDevice = InputDeviceKind.KeyboardMouse;

            InputSystem.onActionChange += OnActionChange;

            SetContext(InputContext.Gameplay);
        }

        public void SetContext(InputContext context)
        {
            _actions.Gameplay.Disable();
            _actions.UI.Disable();
            _actions.Dialogue.Disable();
            _actions.Cutscene.Disable();
            _actions.Mechanism.Disable();

            switch (context)
            {
                case InputContext.Gameplay:
                    _actions.Gameplay.Enable();
                    break;
                case InputContext.UI:
                    _held.ReleaseAll();
                    _actions.UI.Enable();
                    break;
                case InputContext.Dialogue:
                    _held.ReleaseLanternFocus(); // it would go on heating with no way to stop it
                    _actions.Dialogue.Enable();
                    break;
                case InputContext.Cutscene:
                    _held.ReleaseLanternFocus();
                    _actions.Cutscene.Enable();
                    break;
                case InputContext.Pause:
                    _actions.Gameplay.Enable();
                    _actions.UI.Enable();
                    break;
                case InputContext.Mechanism:
                    _held.ReleaseLanternFocus();
                    _actions.Mechanism.Enable();
                    break;
            }

            _held.OnContextChanged(context);
            CurrentContext = context;
        }

        public void Dispose()
        {
            InputSystem.onActionChange -= OnActionChange;
            _bindings.Dispose();
            _touch.Dispose();

            _actions.Gameplay.Disable();
            _actions.UI.Disable();
            _actions.Dialogue.Disable();
            _actions.Cutscene.Disable();
            _actions.Mechanism.Disable();
            _actions.Dispose();
        }

        private void OnActionChange(object obj, InputActionChange change)
        {
            if (change != InputActionChange.ActionPerformed || obj is not InputAction action)
                return;

            var device = action.activeControl?.device;
            if (device == null)
                return;

            var kind = ClassifyDevice(device);
            if (kind != null)
                ChangeDevice(kind.Value);
        }

        private void ChangeDevice(InputDeviceKind kind)
        {
            if (kind == CurrentDevice)
                return;
            CurrentDevice = kind;
            DeviceChanged?.Invoke(kind);
        }

        private static InputDeviceKind? ClassifyDevice(InputDevice device)
        {
            // Only a finger on the glass makes touch current (Wake): the pad's own releases arrive after another device took over.
            if (VirtualGamepad.Is(device))
                return null;

            if (device is Keyboard || device is Mouse)
                return InputDeviceKind.KeyboardMouse;

            if (device is Gamepad)
            {
                if (InputSystem.IsFirstLayoutBasedOnSecond(device.layout, "DualShockGamepad"))
                    return InputDeviceKind.PlayStation;

                var name = device.displayName ?? string.Empty;

                if (name.IndexOf("Steam Deck", StringComparison.OrdinalIgnoreCase) >= 0)
                    return InputDeviceKind.SteamDeck;
                if (name.IndexOf("DualShock", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    name.IndexOf("DualSense", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    name.IndexOf("PlayStation", StringComparison.OrdinalIgnoreCase) >= 0)
                    return InputDeviceKind.PlayStation;
                if (name.IndexOf("Xbox", StringComparison.OrdinalIgnoreCase) >= 0)
                    return InputDeviceKind.Xbox;

                return InputDeviceKind.GenericGamepad;
            }

            return null;
        }
    }
}
