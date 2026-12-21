#nullable enable

namespace Aurora.Core
{
    /// <summary>
    /// Holding the breath in a hiding spot (F3-01, agreed with the user; numbers from the
    /// director). With an enemy within reach (3 units) Tomás can hold it for up to 4 s. Letting go
    /// while the enemy is within 1.5 units, or running out of breath with it still there, is a gasp.
    /// After letting go he needs a moment before holding again.
    /// </summary>
    public sealed class BreathHold
    {
        private readonly float _maxSeconds;
        private readonly float _canHoldDistance;
        private readonly float _gaspDistance;
        private readonly float _recoverySeconds;
        private float _recovery;

        public BreathHold(float maxSeconds = 4f, float canHoldDistance = 3f, float gaspDistance = 1.5f, float recoverySeconds = 1.5f)
        {
            _maxSeconds = maxSeconds;
            _canHoldDistance = canHoldDistance;
            _gaspDistance = gaspDistance;
            _recoverySeconds = recoverySeconds;
        }

        public bool IsHolding { get; private set; }
        public float HeldSeconds { get; private set; }
        public float Remaining01 => IsHolding ? 1f - HeldSeconds / _maxSeconds : 1f;

        /// <summary>From 3 s the breath is running out (shaking, a strained sound).</summary>
        public bool IsStraining => IsHolding && HeldSeconds >= _maxSeconds - 1f;

        /// <summary>Within this distance, breathing normally can be heard.</summary>
        public float AudibleDistance => _gaspDistance;

        public BreathResult Tick(float deltaTime, bool holdPressed, float enemyDistance)
        {
            if (!IsHolding)
            {
                _recovery = System.Math.Max(0f, _recovery - deltaTime);
                if (holdPressed && _recovery <= 0f && enemyDistance <= _canHoldDistance)
                {
                    IsHolding = true;
                    HeldSeconds = 0f;
                    return BreathResult.Started;
                }

                return BreathResult.None;
            }

            HeldSeconds += deltaTime;
            if (holdPressed && HeldSeconds < _maxSeconds)
                return BreathResult.None;

            IsHolding = false;
            HeldSeconds = 0f;
            _recovery = _recoverySeconds;
            return enemyDistance <= _gaspDistance ? BreathResult.Gasp : BreathResult.ReleasedSafely;
        }

        public void Reset()
        {
            IsHolding = false;
            HeldSeconds = 0f;
            _recovery = 0f;
        }
    }
}
