#nullable enable

namespace Aurora.Core
{
    /// <summary>The pieces of the on-screen pad (F4-07). Saved by name: rename with care.</summary>
    public enum TouchControl
    {
        Stick,
        Interact,
        Focus,
        Lantern,
        Crouch,
        Tool,
        Beatriz,
        Pause,
        Backpack,

        /// <summary>Gives up on a mechanism.</summary>
        Cancel,

        /// <summary>Skips a conversation.</summary>
        Skip
    }
}
