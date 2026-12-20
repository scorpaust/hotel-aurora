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

        /// <summary>A room's own camera width (orthographic size); 0 = the camera's default.</summary>
        void SetRoomSize(float orthographicSize);
    }
}
