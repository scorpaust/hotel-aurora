#nullable enable

namespace Aurora.UI
{
    /// <summary>The outline of a prompt (F4-02): what kind of thing to press.</summary>
    public enum GlyphShape
    {
        None,
        Key,
        Round,
        Shoulder,
        Mouse,

        /// <summary>The keyhole of the on-screen pad (F4-07).</summary>
        Keyhole,

        /// <summary>A finger on the screen, wherever it is.</summary>
        Finger
    }
}
