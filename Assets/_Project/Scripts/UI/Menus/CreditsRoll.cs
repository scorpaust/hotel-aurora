#nullable enable

using UnityEngine;

namespace Aurora.UI
{
    /// <summary>Where the credits are (F4-06): they rise on their own and stop on the last line. The player hurries them, or goes back, which also keeps them still to be read.</summary>
    public sealed class CreditsRoll
    {
        private const float HurryFactor = 8f;

        private readonly float _speed;
        private float _start;
        private float _hold;
        private bool _still;

        public CreditsRoll(float speed) => _speed = speed;

        /// <summary>How far the text has risen; negative while it is still below the view.</summary>
        public float Offset { get; private set; }

        public void Restart(float start, float holdSeconds)
        {
            _start = start;
            _hold = holdSeconds;
            _still = false;
            Offset = start;
        }

        /// <param name="direction">1 hurries, -1 goes back, 0 leaves them alone.</param>
        /// <param name="end">The offset that leaves the last line in view.</param>
        public void Tick(float deltaTime, int direction, float end)
        {
            if (direction != 0)
                _hold = 0f;
            _hold -= deltaTime;
            if (_hold > 0f || (_still && direction == 0))
                return;
            if (direction == 0)
                Rise(_speed * deltaTime, end);
            else
                Move(direction * HurryFactor * _speed * deltaTime, end);
        }

        /// <summary>By the player's hand: back leaves them still, forward sets them going again.</summary>
        public void Move(float distance, float end)
        {
            _still = distance < 0f;
            Rise(distance, end);
        }

        private void Rise(float distance, float end) => Offset = Mathf.Clamp(Offset + distance, _start, Mathf.Max(_start, end));
    }
}
