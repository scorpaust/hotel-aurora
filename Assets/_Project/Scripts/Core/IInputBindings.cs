#nullable enable

using System;

namespace Aurora.Core
{
    /// <summary>
    /// The player's own keys and buttons (F4-02). Keyboard/mouse and gamepad are kept apart, and no two
    /// controls ever share a key: taking one that is in use swaps the two.
    /// </summary>
    public interface IInputBindings
    {
        /// <summary>Goes up with every change, so prompts know when to redraw.</summary>
        int Version { get; }

        event Action? Changed;

        /// <summary>The control path in use now ("&lt;Keyboard&gt;/e"); empty if this device has none.</summary>
        string PathOf(RebindControl control, bool gamepad);

        /// <summary>False for what is fixed on this device (walking with the stick) or not there at all.</summary>
        bool CanRebind(RebindControl control, bool gamepad);

        /// <summary>The original one.</summary>
        string DefaultPathOf(RebindControl control, bool gamepad);

        bool IsDefault(RebindControl control, bool gamepad);

        BindingCheck Check(RebindControl control, bool gamepad, string path, out RebindControl owner);

        /// <summary>Gives it the path; whoever had it gets this control's old one.</summary>
        void Assign(RebindControl control, bool gamepad, string path);

        void Reset(RebindControl control, bool gamepad);
        void ResetAll();

        bool IsListening { get; }

        /// <summary>Waits for the next key or button of that device; null if it was cancelled (Esc, Start or time).</summary>
        void Listen(bool gamepad, Action<string?> picked);

        void StopListening();

        string Save();

        /// <summary>Anything unreadable is ignored: the game always starts with working controls.</summary>
        void Load(string json);
    }
}
