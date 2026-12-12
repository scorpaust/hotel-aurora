#nullable enable

using UnityEngine;

namespace Aurora.Core
{
    /// <summary>
    /// Reports a direction once, on the frame it is entered — holding a stick or key does not
    /// repeat it. The input has to go back to neutral (or change direction) to fire again.
    /// </summary>
    public sealed class DirectionEdgeDetector
    {
        private CardinalDirection _last = CardinalDirection.None;

        public CardinalDirection Update(Vector2 value, float threshold = CardinalDirections.DefaultThreshold)
        {
            var current = CardinalDirections.FromVector(value, threshold);
            var fired = current != _last ? current : CardinalDirection.None;
            _last = current;
            return fired;
        }

        public void Reset() => _last = CardinalDirection.None;
    }
}
