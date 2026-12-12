using Aurora.Core;
using UnityEngine.InputSystem;

namespace Aurora.Input
{
    internal sealed class MechanismActionsAdapter : IMechanismActions
    {
        private readonly AuroraInputActions.MechanismActions _actions;

        public MechanismActionsAdapter(AuroraInputActions.MechanismActions actions)
        {
            _actions = actions;
        }

        public InputAction Direction => _actions.Direction;
        public InputAction Confirm => _actions.Confirm;
        public InputAction Cancel => _actions.Cancel;
    }
}
