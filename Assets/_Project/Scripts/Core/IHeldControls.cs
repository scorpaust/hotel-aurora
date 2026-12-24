#nullable enable

namespace Aurora.Core
{
    /// <summary>The controls that are held, or toggled if the player prefers (F4-02): gameplay only sees on or off.</summary>
    public interface IHeldControls
    {
        bool Run { get; }
        bool Crouch { get; }
        bool LanternFocus { get; }

        /// <summary>A toggled focus must not come back by itself after the lantern goes off or overheats.</summary>
        void ReleaseLanternFocus();

        /// <summary>Another life begins (a save loaded, the main menu): nothing toggled stays on.</summary>
        void ReleaseAll();
    }
}
