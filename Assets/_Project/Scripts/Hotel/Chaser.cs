#nullable enable

using System;
using System.Collections.Generic;
using Aurora.Core;
using Aurora.Gameplay;
using UnityEngine;

namespace Aurora.Hotel
{
    /// <summary>
    /// A generic pursuer (F3-02): runs along the corridor after Tomás with the rubber band of
    /// ChaseElastic, stops in front of a blocking ChaseObstacle until it forces its way through,
    /// and catches him at the catch distance. Moves only while the game is in Chase, so a caught
    /// screen, a pause or a menu freezes it. When Tomás goes through a door it comes through after
    /// him: same gap (within limits), a moment later. Driven by a ChaseSequence; no AI of its own.
    /// </summary>
    public sealed class Chaser : MonoBehaviour
    {
        private static readonly int IsMovingParam = Animator.StringToHash("IsMoving");
        private const float StopBeforeObstacle = 0.45f;
        private const float DoorMinGap = 3f;

        [SerializeField] private Transform? _visual;
        [SerializeField] private Animator? _animator;

        [Header("Sound")]
        [SerializeField] private AudioSource? _stepsAudio;
        [SerializeField] private AudioClip[] _stepClips = Array.Empty<AudioClip>();
        [Tooltip("Seconds between steps at base speed; faster when it runs faster.")]
        [SerializeField] private float _stepInterval = 0.42f;
        [SerializeField] private AudioSource? _breathAudio;

        [Header("Doors")]
        [Tooltip("Seconds it takes to come through a door after Tomás.")]
        [SerializeField] private float _doorDelaySeconds = 0.8f;

        private ChaseSettings _settings = new();
        private IReadOnlyList<ChaseObstacle> _obstacles = Array.Empty<ChaseObstacle>();
        private Camera? _camera;
        private bool _tolerant;
        private float _direction = 1f;
        private float _lastGap;
        private bool _running;
        private float _startWait;
        private ChaseObstacle? _blockedBy;
        private float _blockedTimer;
        private float _stepTimer;
        private int _stepIndex;
        private Vector2 _visualBaseScale = Vector2.one;

        /// <summary>Raised once when it reaches Tomás; the sequence takes over from there.</summary>
        public event Action? CaughtPlayer;

        /// <summary>Raised when it forces its way through an obstacle.</summary>
        public event Action<ChaseObstacle>? BrokeThrough;

        public float Speed { get; private set; }
        public bool IsRunning => _running;
        public bool IsHeldUp => _blockedBy != null;

        /// <summary>Gap to Tomás along the floor (units); positive while he is ahead.</summary>
        public float GapToPlayer =>
            PlayerController.Current is { } player ? player.transform.position.x - transform.position.x : float.PositiveInfinity;

        private void Awake()
        {
            if (_visual != null)
                _visualBaseScale = new Vector2(Mathf.Abs(_visual.localScale.x), _visual.localScale.y);
        }

        private void OnEnable() => PlayerController.Warped += FollowThroughDoor;

        private void OnDisable() => PlayerController.Warped -= FollowThroughDoor;

        /// <summary>
        /// Tomás went through a door (or was put somewhere else): come in behind him with the same gap,
        /// never closer than 3 u nor farther than the start distance, after a short delay.
        /// </summary>
        private void FollowThroughDoor()
        {
            // Only a real room change (a door puts the game in Transition); any other warp is not a door.
            if (!_running || PlayerController.Current is not { } player ||
                !Services.TryGet<IGameStateService>(out var gameState) || gameState.CurrentState != GameState.Transition)
                return;
            var gap = Mathf.Clamp(Mathf.Abs(_lastGap), DoorMinGap, Mathf.Max(DoorMinGap, _settings.StartBehind));
            transform.position = new Vector3(player.transform.position.x - _direction * gap, transform.position.y, transform.position.z);
            _lastGap = _direction * gap;
            _startWait = Mathf.Max(_startWait, _doorDelaySeconds);
            _blockedBy = null;
            Speed = 0f;
        }

        /// <summary>Starts (or restarts) the run from <paramref name="start"/>, waiting the start delay first.</summary>
        /// <param name="direction">+1 escaping to the right, -1 to the left.</param>
        public void Begin(ChaseSettings settings, bool tolerant, IReadOnlyList<ChaseObstacle> obstacles, float direction, Vector2 start)
        {
            _settings = settings;
            _tolerant = tolerant;
            _obstacles = obstacles;
            _direction = direction < 0f ? -1f : 1f;
            transform.position = new Vector3(start.x, start.y, transform.position.z);
            _lastGap = _direction * settings.StartBehind;
            _startWait = settings.StartDelaySeconds;
            _blockedBy = null;
            Speed = 0f;
            _running = true;
            gameObject.SetActive(true);
            if (_breathAudio != null && !_breathAudio.isPlaying)
                _breathAudio.Play();
            Animate(false);
        }

        public void Stop()
        {
            _running = false;
            Speed = 0f;
            _blockedBy = null;
            if (_breathAudio != null)
                _breathAudio.Stop();
            Animate(false);
        }

        private void Update()
        {
            if (!_running || PlayerController.Current is not { } player)
                return;
            if (!Services.TryGet<IGameStateService>(out var gameState) || gameState.CurrentState != GameState.Chase)
                return;

            var dt = Time.deltaTime;
            var gap = player.transform.position.x - transform.position.x;
            _lastGap = gap;
            var distance = Mathf.Abs(gap);
            // Walking into it counts even while it waits to start.
            if (!player.IsHidden && ChaseElastic.IsCaught(_settings, distance, _tolerant))
            {
                Stop();
                CaughtPlayer?.Invoke();
                return;
            }

            if (_startWait > 0f)
            {
                _startWait -= dt;
                return;
            }

            if (_blockedBy != null)
            {
                _blockedTimer -= dt;
                if (_blockedTimer > 0f)
                    return;

                var obstacle = _blockedBy;
                _blockedBy = null;
                obstacle.BreakThrough();
                BrokeThrough?.Invoke(obstacle);
            }

            var busy = Services.TryGet<IInputService>(out var input) && input.CurrentContext == InputContext.Mechanism;
            var target = ChaseElastic.TargetSpeed(_settings, distance, IsOnScreen(), busy, _tolerant);
            Speed = ChaseElastic.Step(_settings, Speed, target, dt);

            var direction = Mathf.Sign(gap);
            var x = transform.position.x + direction * Speed * dt;
            // Obstacles only hold it up while it runs the way of the escape (they face that way).
            if (direction == _direction && NextBlocking(transform.position.x) is { } obstacleAhead &&
                (x - (obstacleAhead.X - _direction * StopBeforeObstacle)) * _direction >= 0f)
            {
                x = obstacleAhead.X - _direction * StopBeforeObstacle;
                _blockedBy = obstacleAhead;
                _blockedTimer = ChaseElastic.ObstacleDelay(_settings, obstacleAhead.DelaySeconds, _tolerant);
                Speed = 0f;
            }

            transform.position = new Vector3(x, transform.position.y, transform.position.z);
            Face(direction);
            Animate(Speed > 0.05f);
            Step(dt);
        }

        private ChaseObstacle? NextBlocking(float fromX)
        {
            ChaseObstacle? nearest = null;
            for (var i = 0; i < _obstacles.Count; i++)
            {
                var obstacle = _obstacles[i];
                if (obstacle == null || !obstacle.IsBlocking || (obstacle.X - fromX) * _direction < 0f)
                    continue;
                if (nearest == null || (obstacle.X - nearest.X) * _direction < 0f)
                    nearest = obstacle;
            }

            return nearest;
        }

        private bool IsOnScreen()
        {
            _camera = ActiveCameraResolver.Resolve(_camera);
            if (_camera == null)
                return true;
            var viewport = _camera.WorldToViewportPoint(transform.position);
            return viewport.x >= 0f && viewport.x <= 1f;
        }

        private void Face(float direction)
        {
            if (_visual == null || direction == 0f)
                return;
            _visual.localScale = new Vector3(direction > 0f ? _visualBaseScale.x : -_visualBaseScale.x, _visualBaseScale.y, 1f);
        }

        private void Animate(bool moving)
        {
            if (_animator != null && _animator.isActiveAndEnabled && _animator.runtimeAnimatorController != null)
                _animator.SetBool(IsMovingParam, moving);
        }

        private void Step(float dt)
        {
            if (Speed <= 0.05f || _stepsAudio == null || _stepClips.Length == 0)
                return;

            _stepTimer -= dt * (Speed / Mathf.Max(0.1f, _settings.BaseSpeed));
            if (_stepTimer > 0f)
                return;

            _stepTimer = _stepInterval;
            _stepsAudio.pitch = UnityEngine.Random.Range(0.95f, 1.05f);
            _stepsAudio.PlayOneShot(_stepClips[_stepIndex]);
            ThreatSounds.ReportAt(transform.position);
            _stepIndex = (_stepIndex + 1) % _stepClips.Length;
        }

        /// <summary>Editor tooling and tests only.</summary>
        public void Configure(Transform? visual, Animator? animator, AudioSource? stepsAudio, AudioClip[] stepClips, AudioSource? breathAudio)
        {
            _visual = visual;
            _animator = animator;
            _stepsAudio = stepsAudio;
            _stepClips = stepClips;
            _breathAudio = breathAudio;
        }
    }
}
