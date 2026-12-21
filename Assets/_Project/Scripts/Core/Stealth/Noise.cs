#nullable enable

using UnityEngine;

namespace Aurora.Core
{
    /// <summary>A sound Tomás (or the world) makes (F3-01), heard by every enemy within Radius.</summary>
    public readonly struct Noise
    {
        public Noise(Vector2 position, float radius, NoiseKind kind)
        {
            Position = position;
            Radius = radius;
            Kind = kind;
        }

        public Vector2 Position { get; }
        public float Radius { get; }
        public NoiseKind Kind { get; }
    }
}
