#nullable enable

using UnityEngine;

namespace Aurora.Core
{
    /// <summary>
    /// Aims the lantern by dragging (F4-07), with the rule the mouse has (codespec.md §5.9): what counts is how
    /// far the finger moved, never where it is, and up is up whichever way Tomás faces. Comes out as the
    /// direction of a stick, so the lantern sees a gamepad.
    /// </summary>
    public sealed class TouchAim
    {
        public const float MaxTilt = 70f;
        private const float DegreesPerMm = 4f;

        /// <summary>Degrees above the horizon.</summary>
        public float Tilt { get; private set; }

        /// <param name="upwards">Millimetres the finger went up.</param>
        public void Drag(float upwards, float sensitivity) =>
            Tilt = Mathf.Clamp(Tilt + upwards * DegreesPerMm * sensitivity, -MaxTilt, MaxTilt);

        public Vector2 Direction(bool facingRight)
        {
            var radians = Tilt * Mathf.Deg2Rad;
            return new Vector2(facingRight ? Mathf.Cos(radians) : -Mathf.Cos(radians), Mathf.Sin(radians));
        }
    }
}
