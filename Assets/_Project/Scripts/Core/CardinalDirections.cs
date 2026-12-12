#nullable enable

using UnityEngine;

namespace Aurora.Core
{
    /// <summary>
    /// Turns an analog/composite Vector2 (stick, d-pad, WASD) into one of four discrete
    /// directions, so menus and disassemble sequences can react to "a press" of a direction.
    /// </summary>
    public static class CardinalDirections
    {
        public const float DefaultThreshold = 0.6f;

        public static CardinalDirection FromVector(Vector2 value, float threshold = DefaultThreshold)
        {
            if (value.sqrMagnitude < threshold * threshold)
                return CardinalDirection.None;

            if (Mathf.Abs(value.x) >= Mathf.Abs(value.y))
                return value.x > 0f ? CardinalDirection.Right : CardinalDirection.Left;

            return value.y > 0f ? CardinalDirection.Up : CardinalDirection.Down;
        }
    }
}
