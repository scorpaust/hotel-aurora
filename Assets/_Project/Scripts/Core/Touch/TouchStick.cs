#nullable enable

using UnityEngine;

namespace Aurora.Core
{
    /// <summary>
    /// The dial that walks (F4-07): the further from its centre the faster, and past the rim he runs. Leaving the
    /// run takes a little more than reaching it, so a thumb on the edge does not flicker between the two.
    /// </summary>
    public sealed class TouchStick
    {
        private const float Full = 0.7f;
        private const float RunFrom = 1.15f;
        private const float RunUntil = 1f;

        /// <summary>x right, y up, up to 1.</summary>
        public Vector2 Value { get; private set; }
        public bool Runs { get; private set; }

        /// <param name="offset">Finger from the centre, in radii of the dial, y down as on the screen.</param>
        public void Move(Vector2 offset)
        {
            var distance = offset.magnitude;
            Value = Vector2.ClampMagnitude(new Vector2(offset.x, -offset.y) / Full, 1f);
            Runs = distance > (Runs ? RunUntil : RunFrom);
        }

        public void Release()
        {
            Value = Vector2.zero;
            Runs = false;
        }
    }
}
