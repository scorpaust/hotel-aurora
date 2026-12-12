#nullable enable

using UnityEngine.InputSystem;

namespace Aurora.Core
{
    /// <summary>The "Mechanism" action map: active only while Tomás is disassembling something (F1-05).</summary>
    public interface IMechanismActions
    {
        InputAction Direction { get; }
        InputAction Confirm { get; }
        InputAction Cancel { get; }
    }
}
