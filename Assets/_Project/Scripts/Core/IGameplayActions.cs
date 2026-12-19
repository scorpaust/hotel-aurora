#nullable enable

using UnityEngine.InputSystem;

namespace Aurora.Core
{
    public interface IGameplayActions
    {
        InputAction Move { get; }
        InputAction Run { get; }
        InputAction Crouch { get; }
        InputAction Interact { get; }
        InputAction InteractHold { get; }
        InputAction Lantern { get; }
        InputAction LanternFocus { get; }
        InputAction LanternAim { get; }
        InputAction UseTool { get; }
        InputAction CycleTool { get; }
        InputAction CallBeatriz { get; }
        InputAction Pause { get; }
        InputAction Backpack { get; }
        InputAction GuestBook { get; }
        InputAction DebugMenu { get; }
    }
}
