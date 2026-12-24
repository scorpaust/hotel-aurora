#nullable enable

namespace Aurora.Core
{
    public enum InputDeviceKind
    {
        KeyboardMouse,
        Xbox,
        PlayStation,
        SteamDeck,
        GenericGamepad,

        /// <summary>The on-screen pad, and fingers on the menus (F4-07).</summary>
        Touch
    }
}
