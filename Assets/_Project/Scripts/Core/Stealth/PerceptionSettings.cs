#nullable enable

using System;
using UnityEngine;

namespace Aurora.Core
{
    /// <summary>
    /// Tunable numbers of an enemy's senses (F3-01). Defaults are the director's starting values,
    /// to be tuned by playing. Lives on EnemyDefinition.
    /// </summary>
    [Serializable]
    public sealed class PerceptionSettings
    {
        [Header("Sight")]
        [Tooltip("Must stay shorter than half the camera width minus 0.5: never seen from off screen.")]
        [SerializeField] private float _sightRange = 5f;
        [SerializeField, Range(5f, 90f)] private float _sightHalfAngle = 35f;
        [SerializeField] private float _eyeHeight = 1.4f;
        [SerializeField] private float _contactDistance = 0.6f;

        [Header("Suspicion meter")]
        [SerializeField] private float _gainPerSecond = 1.2f;
        [SerializeField] private float _decayDelaySeconds = 1.5f;
        [SerializeField] private float _decayPerSecond = 0.2f;
        [SerializeField] private float _suspiciousAt = 0.3f;
        [SerializeField] private float _searchingAt = 0.6f;
        [Tooltip("Always at least this long readably suspicious before Alert (except contact).")]
        [SerializeField] private float _minSuspiciousBeforeAlert = 0.4f;

        [Header("Noise")]
        [SerializeField] private float _quietNoiseBump = 0.3f;
        [SerializeField] private float _quietNoiseCap = 0.55f;
        [Tooltip("A gasp this close is Alert; farther it only sends the enemy searching.")]
        [SerializeField] private float _gaspAlertDistance = 1.5f;

        [Header("States (seconds)")]
        [SerializeField] private float _suspiciousMinSeconds = 2.5f;
        [SerializeField] private float _searchMaxSeconds = 10f;
        [Tooltip("Until F3-02 there is no chase: an alert enemy stares this long, then searches.")]
        [SerializeField] private float _alertHoldSeconds = 3f;

        public float SightRange => _sightRange;
        public float SightHalfAngle => _sightHalfAngle;
        public float EyeHeight => _eyeHeight;
        public float ContactDistance => _contactDistance;
        public float GainPerSecond => _gainPerSecond;
        public float DecayDelaySeconds => _decayDelaySeconds;
        public float DecayPerSecond => _decayPerSecond;
        public float SuspiciousAt => _suspiciousAt;
        public float SearchingAt => _searchingAt;
        public float MinSuspiciousBeforeAlert => _minSuspiciousBeforeAlert;
        public float QuietNoiseBump => _quietNoiseBump;
        public float QuietNoiseCap => _quietNoiseCap;
        public float GaspAlertDistance => _gaspAlertDistance;
        public float SuspiciousMinSeconds => _suspiciousMinSeconds;
        public float SearchMaxSeconds => _searchMaxSeconds;
        public float AlertHoldSeconds => _alertHoldSeconds;
    }
}
