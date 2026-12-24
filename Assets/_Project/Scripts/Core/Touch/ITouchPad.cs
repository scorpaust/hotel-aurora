#nullable enable

using UnityEngine;

namespace Aurora.Core
{
    /// <summary>
    /// The gamepad that does not exist (F4-07): the on-screen pad fills it in, and the rest of the game sees
    /// a gamepad like any other. Buttons go by control path, the player's own ones included.
    /// </summary>
    public interface ITouchPad
    {
        /// <summary>The screen was touched: from now on the prompts speak of touch.</summary>
        void Wake();

        void SetMove(Vector2 value);
        void SetAim(Vector2 value);
        void SetPressed(string path, bool pressed);

        /// <summary>Lets go of everything.</summary>
        void Release();

        /// <summary>Sends what changed, all at once. Once per frame.</summary>
        void Send();
    }
}
