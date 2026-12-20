#nullable enable

using UnityEngine;

namespace Aurora.Core
{
    /// <summary>
    /// An enemy's awareness of Tomás (F3-01, codespec §5.17). Pure, so the states can be tested
    /// with made-up stimuli. A suspicion meter (0–1) rises while he is seen and maps to the states
    /// (Suspicious 0.3, Searching 0.6, Alert 1); it only falls after a short delay. States step
    /// down on their own timers. Fairness rules: there is always a readable moment of suspicion
    /// before Alert, and noise alone never makes an enemy Alert from afar.
    /// </summary>
    public sealed class Perception
    {
        private readonly PerceptionSettings _settings;
        private float _sinceStimulus;
        private float _stateSeconds;
        private float _suspiciousSeconds;

        public Perception(PerceptionSettings settings) => _settings = settings;

        public AwarenessState State { get; private set; }
        public float Suspicion01 { get; private set; }
        public Vector2 LastKnownPosition { get; private set; }

        /// <summary>True when the last Tick or stimulus changed the state, for the enemy to react once.</summary>
        public bool StateChanged { get; private set; }

        public float StateSeconds => _stateSeconds;

        /// <param name="visibility">Tomás as seen now: 0 out of sight, else StealthVisibility × DistanceFactor.</param>
        public void Tick(float deltaTime, float visibility, Vector2 playerPosition)
        {
            var before = State;
            _sinceStimulus += deltaTime;
            _stateSeconds += deltaTime;
            if (State >= AwarenessState.Suspicious)
                _suspiciousSeconds += deltaTime;

            if (visibility > 0f)
            {
                Suspicion01 = Mathf.Min(1f, Suspicion01 + _settings.GainPerSecond * visibility * deltaTime);
                LastKnownPosition = playerPosition;
                _sinceStimulus = 0f;
            }
            else if (_sinceStimulus > _settings.DecayDelaySeconds && State != AwarenessState.Alert)
            {
                Suspicion01 = Mathf.Max(0f, Suspicion01 - _settings.DecayPerSecond * deltaTime);
            }

            // Never straight to Alert: a readable moment of suspicion first.
            if (Suspicion01 >= 1f && State != AwarenessState.Alert && _suspiciousSeconds < _settings.MinSuspiciousBeforeAlert)
                Suspicion01 = 0.999f;

            RaiseFromMeter();
            StepDown();
            StateChanged = State != before;
        }

        public void Hear(in Noise noise, float distanceToEnemy)
        {
            var before = State;
            LastKnownPosition = noise.Position;
            _sinceStimulus = 0f;

            switch (noise.Kind)
            {
                case NoiseKind.Quiet:
                    Suspicion01 = Mathf.Max(Suspicion01, Mathf.Min(Suspicion01 + _settings.QuietNoiseBump, _settings.QuietNoiseCap));
                    break;
                case NoiseKind.Loud:
                    Suspicion01 = Mathf.Max(Suspicion01, _settings.SearchingAt);
                    break;
                case NoiseKind.Gasp when distanceToEnemy <= _settings.GaspAlertDistance:
                    Discover(noise.Position);
                    return;
                case NoiseKind.Gasp:
                    Suspicion01 = Mathf.Max(Suspicion01, _settings.SearchingAt);
                    break;
            }

            if (State == AwarenessState.Searching)
                _stateSeconds = 0f; // a new clue restarts the search
            RaiseFromMeter();
            StateChanged = State != before;
        }

        /// <summary>Found him: bumped into him, caught him in a hiding spot, heard him gasp next to it.</summary>
        public void Discover(Vector2 position)
        {
            var before = State;
            LastKnownPosition = position;
            Suspicion01 = 1f;
            _sinceStimulus = 0f;
            SetState(AwarenessState.Alert);
            StateChanged = State != before;
        }

        private void RaiseFromMeter()
        {
            var target = Suspicion01 >= 1f ? AwarenessState.Alert
                : Suspicion01 >= _settings.SearchingAt ? AwarenessState.Searching
                : Suspicion01 >= _settings.SuspiciousAt ? AwarenessState.Suspicious
                : AwarenessState.Idle;
            if (target > State)
                SetState(target);
        }

        private void StepDown()
        {
            switch (State)
            {
                case AwarenessState.Alert when _sinceStimulus >= _settings.AlertHoldSeconds:
                    Suspicion01 = _settings.SearchingAt;
                    SetState(AwarenessState.Searching);
                    break;
                case AwarenessState.Searching when _stateSeconds >= _settings.SearchMaxSeconds:
                    Suspicion01 = Mathf.Min(Suspicion01, _settings.SuspiciousAt);
                    SetState(AwarenessState.Suspicious);
                    break;
                case AwarenessState.Suspicious when _stateSeconds >= _settings.SuspiciousMinSeconds && Suspicion01 < _settings.SuspiciousAt:
                    Suspicion01 = 0f;
                    SetState(AwarenessState.Idle);
                    break;
            }
        }

        private void SetState(AwarenessState state)
        {
            State = state;
            _stateSeconds = 0f;
            if (state == AwarenessState.Idle)
                _suspiciousSeconds = 0f;
        }
    }
}
