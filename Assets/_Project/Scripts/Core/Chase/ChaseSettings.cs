#nullable enable

using System;
using UnityEngine;

namespace Aurora.Core
{
    /// <summary>
    /// Tunable numbers of one chase (F3-02). Defaults are the director's starting values: the
    /// chaser is a little slower than Tomás running (4.5), eases off when it is about to catch
    /// him ("almost caught") and only catches up hard while it is off screen.
    /// </summary>
    [Serializable]
    public sealed class ChaseSettings
    {
        [Header("Speeds (units/second)")]
        [SerializeField] private float _baseSpeed = 4.1f;
        [Tooltip("Speed when the chaser is at NearDistance or closer: the near-miss.")]
        [SerializeField] private float _nearSpeed = 3.6f;
        [Tooltip("Top speed while catching up, only used while the chaser is off screen.")]
        [SerializeField] private float _catchUpSpeed = 5.4f;
        [Tooltip("Speed while Tomás is busy with a tool on an obstacle.")]
        [SerializeField] private float _mechanismSpeed = 2.5f;
        [SerializeField] private float _acceleration = 4f;

        [Header("Distances (units, along the floor)")]
        [SerializeField] private float _nearDistance = 2f;
        [Tooltip("Beyond this the chaser is 'far' and may catch up when off screen.")]
        [SerializeField] private float _farDistance = 5f;
        [Tooltip("Extra distance over which catch-up ramps from base to top speed.")]
        [SerializeField] private float _catchUpRamp = 3f;
        [SerializeField] private float _catchDistance = 0.6f;

        [Header("Start")]
        [SerializeField] private float _startBehind = 4.5f; // on screen at the start, with the camera leading the way
        [SerializeField] private float _startDelaySeconds = 1f;

        [Header("Tolerant mode (accessibility)")]
        [Tooltip("Every speed is multiplied by this (15 % slower).")]
        [SerializeField, Range(0.5f, 1f)] private float _tolerantSpeedFactor = 0.85f;
        [Tooltip("Added to NearDistance: the chaser eases off sooner.")]
        [SerializeField] private float _tolerantExtraNear = 1f;
        [Tooltip("Catch distance in tolerant mode.")]
        [SerializeField] private float _tolerantCatchDistance = 0.45f;
        [Tooltip("Obstacle delays are multiplied by this.")]
        [SerializeField] private float _tolerantObstacleFactor = 1.5f;

        public float BaseSpeed => _baseSpeed;
        public float NearSpeed => _nearSpeed;
        public float CatchUpSpeed => _catchUpSpeed;
        public float MechanismSpeed => _mechanismSpeed;
        public float Acceleration => _acceleration;
        public float NearDistance => _nearDistance;
        public float FarDistance => _farDistance;
        public float CatchUpRamp => _catchUpRamp;
        public float CatchDistance => _catchDistance;
        public float StartBehind => _startBehind;
        public float StartDelaySeconds => _startDelaySeconds;
        public float TolerantSpeedFactor => _tolerantSpeedFactor;
        public float TolerantExtraNear => _tolerantExtraNear;
        public float TolerantCatchDistance => _tolerantCatchDistance;
        public float TolerantObstacleFactor => _tolerantObstacleFactor;
    }
}
