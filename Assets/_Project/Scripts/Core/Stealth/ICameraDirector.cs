#nullable enable

using UnityEngine;

namespace Aurora.Core
{
    /// <summary>
    /// Lets gameplay ask for a framing without knowing the camera (F3-01): a hiding spot zooms in a
    /// little and peeks to the sides. Implemented in Aurora.Hotel over Cinemachine.
    /// </summary>
    public interface ICameraDirector
    {
        /// <param name="zoom">Below 1 frames tighter (0.85 = 15% closer).</param>
        /// <param name="offset">World offset of the framing from Tomás.</param>
        void SetFocus(float zoom, Vector2 offset);

        void ClearFocus();

        /// <summary>
        /// How much of the room must be visible on each side of Tomás (units); 0 = the camera's
        /// default. The camera widens for narrow screens (16:10, a small browser window), so an
        /// enemy's sight always fits on screen.
        /// </summary>
        void SetRoomMinHalfWidth(float halfWidth);

        /// <summary>F3-03: a short tremor that fades out. Callers skip it with "reduce camera shake".</summary>
        void Shake(float amplitude, float seconds);
    }
}
