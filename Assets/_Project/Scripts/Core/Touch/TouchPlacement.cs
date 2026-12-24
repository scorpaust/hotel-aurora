#nullable enable

using UnityEngine;

namespace Aurora.Core
{
    /// <summary>Where the player put one piece: a point of the safe area (0–1, from the top left, before swapping sides) and its size.</summary>
    public readonly struct TouchPlacement
    {
        public const float MinSize = 0.8f;
        public const float MaxSize = 1.6f;

        public TouchPlacement(Vector2 position, float size)
        {
            Position = new Vector2(Mathf.Clamp01(position.x), Mathf.Clamp01(position.y));
            Size = Mathf.Clamp(size, MinSize, MaxSize);
        }

        public Vector2 Position { get; }
        public float Size { get; }
    }
}
