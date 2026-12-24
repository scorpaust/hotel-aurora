#nullable enable

using UnityEngine;

namespace Aurora.Narrative
{
    /// <summary>
    /// Skipping takes a deliberate hold (F4-04). A button already down when the scene starts (the one
    /// that ended the conversation, say) does not count until it is let go. Pure.
    /// </summary>
    public sealed class HoldToSkip
    {
        public const float Seconds = 1f;

        private bool _released;
        private float _held;

        public float Progress => Mathf.Clamp01(_held / Seconds);

        public void Reset()
        {
            _released = false;
            _held = 0f;
        }

        /// <summary>True once it has been held long enough.</summary>
        public bool Tick(bool pressed, float deltaTime)
        {
            if (!pressed)
            {
                _released = true;
                _held = 0f;
                return false;
            }

            if (_released)
                _held += deltaTime;
            return _held >= Seconds;
        }
    }
}
