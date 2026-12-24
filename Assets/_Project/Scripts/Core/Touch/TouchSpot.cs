#nullable enable

using UnityEngine;

namespace Aurora.Core
{
    /// <summary>Where one piece of the pad stands, in screen pixels from the top left corner.</summary>
    public readonly struct TouchSpot
    {
        public TouchSpot(Vector2 center, float radius)
        {
            Center = center;
            Radius = radius;
        }

        public Vector2 Center { get; }
        public float Radius { get; }
    }
}
