#nullable enable

using Aurora.Core;
using UnityEngine;

namespace Aurora.Gameplay
{
    /// <summary>
    /// Feeds the CycleTool action into the inventory's active tool (F1-05 spec item 3). One
    /// cycle per press/notch: holding the d-pad or the Z/X keys does not spin through the
    /// whole belt — the axis has to go back to rest before it cycles again.
    /// </summary>
    public sealed class ToolBelt : MonoBehaviour
    {
        private const float DeadZone = 0.1f;

        private IInputService? _input;
        private IInventoryService? _inventory;
        private int _lastSign;

        private void Update()
        {
            if (_input == null)
            {
                if (!Services.TryGet<IInputService>(out var input))
                    return;
                _input = input;
            }

            if (_inventory == null)
            {
                if (!Services.TryGet<IInventoryService>(out var inventory))
                    return;
                _inventory = inventory;
            }

            if (!Services.TryGet<IGameStateService>(out var gameState) ||
                (gameState.CurrentState != GameState.Playing && gameState.CurrentState != GameState.Chase))
            {
                _lastSign = 0;
                return;
            }

            var value = _input.Gameplay.CycleTool.ReadValue<float>();
            var sign = value > DeadZone ? 1 : value < -DeadZone ? -1 : 0;

            if (sign != 0 && sign != _lastSign)
                _inventory.CycleTool(sign);

            _lastSign = sign;
        }
    }
}
