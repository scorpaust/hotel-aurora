#nullable enable

using Aurora.Core;
using Aurora.Gameplay;
using UnityEngine;

namespace Aurora.Hotel
{
    /// <summary>
    /// A patrolling enemy that sees and hears (F3-01, codespec §5.17). Senses feed a Perception;
    /// this class only moves, turns and gives the player readable signals at every state change.
    /// Sight needs a clear line (never through walls) and stays shorter than half the camera, so
    /// nobody is seen from off screen. Until F3-02 an alert enemy only stares, then searches.
    /// </summary>
    public sealed class StealthEnemy : MonoBehaviour, INoiseListener
    {
        private static readonly int IsMovingParam = Animator.StringToHash("IsMoving");

        [SerializeField] private EnemyDefinition? _definition;
        [SerializeField] private Transform[] _patrolPoints = System.Array.Empty<Transform>();
        [SerializeField] private float _waitAtPointSeconds = 2f;
        [SerializeField] private LayerMask _wallMask;
        [SerializeField] private LayerMask _hidingSpotMask;

        [Header("Searching")]
        [SerializeField] private float _knownSpotSearchRadius = 4f;
        [SerializeField] private float _checkSpotSeconds = 1.5f;
        [SerializeField] private float _lookAroundTurnSeconds = 1f;

        [Header("Look and sound")]
        [SerializeField] private Transform? _visual;
        [SerializeField] private Animator? _animator;
        [SerializeField] private AudioSource? _audio;
        [SerializeField] private AudioClip? _suspiciousClip;
        [SerializeField] private AudioClip? _alertClip;
        [SerializeField] private GameEvent? _alerted;

        private readonly Collider2D[] _spotBuffer = new Collider2D[8];
        private ContactFilter2D _spotFilter;
        private Perception _perception = null!;
        private PerceptionSettings _settings = null!;
        private NoiseSystem? _noise;
        private bool _registered;
        private bool _facingRight = true;
        private int _targetPoint;
        private float _wait;
        private HidingSpot? _checking;
        private HidingSpot? _lastChecked;
        private float _checkTimer;
        private float _lookTimer;
        private int _looksLeft;
        private bool _arrived;
        private bool _sawPlayerLastTick;
        private float _beamCooldown;
        private Vector2 _visualBaseScale = Vector2.one;

        public string Id => _definition != null ? _definition.Id : name;
        public AwarenessState State => _perception.State;
        public float Suspicion01 => _perception.Suspicion01;
        public bool FacingRight => _facingRight;
        // Feet, not eyes: "near" for the breath rule is measured along the floor.
        public Vector2 ListeningPosition => transform.position;
        private Vector2 Eye => (Vector2)transform.position + Vector2.up * _settings.EyeHeight;
        private float MoveSpeed => _definition != null ? _definition.MoveSpeed : 1.4f;
        private float SearchSpeed => _definition != null ? _definition.SearchSpeed : 1.8f;

        private void Awake()
        {
            _settings = _definition != null ? _definition.Perception : new PerceptionSettings();
            _perception = new Perception(_settings);
            _spotFilter = new ContactFilter2D { useTriggers = true };
            _spotFilter.SetLayerMask(_hidingSpotMask);
            if (_visual != null)
                _visualBaseScale = new Vector2(Mathf.Abs(_visual.localScale.x), _visual.localScale.y);
        }

        private static readonly System.Collections.Generic.List<StealthEnemy> Instances = new();

        /// <summary>F3-03: the hotel director keeps danger away from a suspicious enemy.</summary>
        public static System.Collections.Generic.IReadOnlyList<StealthEnemy> All => Instances;

        private void OnEnable() => Instances.Add(this);

        private void OnDisable()
        {
            Instances.Remove(this);
            _noise?.Unregister(this);
            _registered = false;
        }

        private void Update()
        {
            if (!_registered && Services.TryGet<NoiseSystem>(out var noise))
            {
                _noise = noise;
                noise.Register(this);
                _registered = true;
            }

            // Tomás cannot move in a cutscene: nobody finds him meanwhile.
            if (Services.TryGet<IGameStateService>(out var gameState) && gameState.CurrentState == GameState.Cutscene)
                return;

            var dt = Time.deltaTime;
            var player = PlayerController.Current;
            var stealth = PlayerStealth.Current;
            Vector2 playerPosition = player != null ? player.transform.position : Vector2.zero;

            var visibility = See(player, stealth);
            NoticeHidingInView(player);
            NoticeBeam(stealth, playerPosition, dt);

            _perception.Tick(dt, visibility, playerPosition);
            if (player != null && !player.IsHidden &&
                ((Vector2)transform.position - playerPosition).magnitude <= _settings.ContactDistance)
                _perception.Discover(playerPosition); // bumped into him: the only Alert without warning

            if (_perception.StateChanged)
                React();

            Act(dt, playerPosition);
            _sawPlayerLastTick = visibility > 0f;
        }

        public void Hear(in Noise noise)
        {
            var distance = (ListeningPosition - noise.Position).magnitude; // along the floor, like "near" for the breath
            // A wall in the way halves how far a sound carries.
            if (distance > noise.Radius * 0.5f && Physics2D.Linecast(noise.Position, Eye, _wallMask).collider != null)
                return;

            _perception.Hear(noise, distance);
            if (_perception.StateChanged)
                React();
        }

        private float See(PlayerController? player, PlayerStealth? stealth)
        {
            if (player == null || stealth == null || stealth.Visibility <= 0f)
                return 0f;

            Vector2 feet = player.transform.position;
            var center = feet + Vector2.up * 0.4f;
            var toPlayer = center - Eye;
            var distance = toPlayer.magnitude;
            if (distance > _settings.SightRange)
                return 0f;

            var forward = _facingRight ? Vector2.right : Vector2.left;
            if (Vector2.Angle(forward, toPlayer) > _settings.SightHalfAngle)
                return 0f;

            var blocked = Physics2D.Linecast(Eye, center, _wallMask).collider != null;
            if (blocked && (player.IsCrouching || Physics2D.Linecast(Eye, feet + Vector2.up * 0.8f, _wallMask).collider != null))
                return 0f;

            return stealth.Visibility * StealthVisibility.DistanceFactor(distance, _settings.SightRange);
        }

        /// <summary>Saw him get in: that spot is known from now on, and it is where he went.</summary>
        private void NoticeHidingInView(PlayerController? player)
        {
            if (!_sawPlayerLastTick || player == null || player.HiddenIn == null)
                return;

            player.HiddenIn.MarkKnownBy(Id);
            _perception.Hear(new Noise(player.HiddenIn.transform.position, 0f, NoiseKind.Loud), 0f);
        }

        /// <summary>The lantern beam on him from behind: he turns towards it, never Alert on its own.</summary>
        private void NoticeBeam(PlayerStealth? stealth, Vector2 playerPosition, float dt)
        {
            _beamCooldown -= dt;
            if (stealth == null || !stealth.IsLanternLit || _beamCooldown > 0f || !stealth.LanternCone.Contains(Eye))
                return;

            _beamCooldown = 1f;
            _perception.Hear(new Noise(playerPosition, 0f, NoiseKind.Quiet), (Eye - playerPosition).magnitude);
        }

        private void React()
        {
            _arrived = false;
            _checking = null;
            switch (_perception.State)
            {
                case AwarenessState.Suspicious:
                case AwarenessState.Searching:
                    Play(_suspiciousClip);
                    break;
                case AwarenessState.Alert:
                    Play(_alertClip);
                    _alerted?.Raise();
                    break;
                case AwarenessState.Idle:
                    _lastChecked = null;
                    break;
            }
        }

        private void Act(float dt, Vector2 playerPosition)
        {
            var moving = false;
            switch (_perception.State)
            {
                case AwarenessState.Idle:
                    moving = Patrol(dt);
                    break;
                case AwarenessState.Suspicious:
                    Face(_perception.LastKnownPosition.x);
                    break;
                case AwarenessState.Searching:
                    moving = Search(dt);
                    break;
                case AwarenessState.Alert:
                    Face(playerPosition.x);
                    break;
            }

            ApplyVisual(moving);
        }

        private bool Patrol(float dt)
        {
            if (_checking != null)
                return CheckSpot(dt);

            if (_patrolPoints.Length == 0)
                return false;

            if (_wait > 0f)
            {
                _wait -= dt;
                return false;
            }

            var target = _patrolPoints[_targetPoint].position.x;
            if (MoveTowards(target, MoveSpeed, dt))
            {
                _wait = _waitAtPointSeconds;
                _targetPoint = (_targetPoint + 1) % _patrolPoints.Length;
                _lastChecked = null;
                return false;
            }

            // Every time it passes a spot it knows, it stops and looks in.
            var spot = FindSpot(transform.position, 0.4f, knownOnly: true);
            if (spot != null && spot != _lastChecked)
                StartCheck(spot);
            return true;
        }

        private bool Search(float dt)
        {
            if (_checking != null)
                return CheckSpot(dt);

            if (!_arrived)
            {
                if (!MoveTowards(_perception.LastKnownPosition.x, SearchSpeed, dt))
                    return true;

                _arrived = true;
                _looksLeft = 4;
                _lookTimer = _lookAroundTurnSeconds;
                // A sound from a hiding spot, or a spot it knows nearby: look in it first.
                var spot = FindSpot(_perception.LastKnownPosition, 0.8f, knownOnly: false)
                           ?? FindSpot(_perception.LastKnownPosition, _knownSpotSearchRadius, knownOnly: true);
                if (spot != null && spot != _lastChecked)
                {
                    _arrived = false;
                    StartCheck(spot);
                    return false;
                }
            }

            if (_looksLeft > 0)
            {
                _lookTimer -= dt;
                if (_lookTimer <= 0f)
                {
                    _lookTimer = _lookAroundTurnSeconds;
                    _looksLeft--;
                    _facingRight = !_facingRight;
                }
            }

            return false;
        }

        private void StartCheck(HidingSpot spot)
        {
            _checking = spot;
            _checkTimer = _checkSpotSeconds;
        }

        private bool CheckSpot(float dt)
        {
            var spot = _checking!;
            if (!MoveTowards(spot.transform.position.x, _perception.State == AwarenessState.Idle ? MoveSpeed : SearchSpeed, dt))
                return true;

            _checkTimer -= dt;
            if (_checkTimer > 0f)
                return false;

            _checking = null;
            _lastChecked = spot;
            // A held breath gets him past the check (the director's fairness rule).
            if (spot.IsFullyInside && !spot.IsHoldingBreath)
                _perception.Discover(spot.transform.position);
            return false;
        }

        private HidingSpot? FindSpot(Vector2 around, float radius, bool knownOnly)
        {
            var count = Physics2D.OverlapCircle(around, radius, _spotFilter, _spotBuffer);
            HidingSpot? best = null;
            var bestDistance = float.MaxValue;
            for (var i = 0; i < count; i++)
            {
                if (!_spotBuffer[i].TryGetComponent<HidingSpot>(out var spot) || (knownOnly && !spot.IsKnownBy(Id)))
                    continue;

                var distance = ((Vector2)spot.transform.position - around).sqrMagnitude;
                if (distance < bestDistance)
                {
                    best = spot;
                    bestDistance = distance;
                }
            }

            return best;
        }

        /// <returns>True once there.</returns>
        private bool MoveTowards(float x, float speed, float dt)
        {
            var position = transform.position;
            var dx = x - position.x;
            if (Mathf.Abs(dx) <= 0.05f)
                return true;

            Face(x);
            position.x = Mathf.MoveTowards(position.x, x, speed * dt);
            transform.position = position;
            return false;
        }

        private void Face(float x)
        {
            var dx = x - transform.position.x;
            if (Mathf.Abs(dx) > 0.05f)
                _facingRight = dx > 0f;
        }

        private void ApplyVisual(bool moving)
        {
            if (_animator != null && _animator.runtimeAnimatorController != null)
                _animator.SetBool(IsMovingParam, moving);

            if (_visual == null)
                return;

            _visual.localScale = new Vector3(_facingRight ? _visualBaseScale.x : -_visualBaseScale.x, _visualBaseScale.y, 1f);
            // The meter shows in the body, not on the HUD: it leans in as suspicion grows.
            var lean = _perception.State == AwarenessState.Idle ? 0f : Mathf.Lerp(4f, 12f, _perception.Suspicion01);
            _visual.localRotation = Quaternion.Euler(0f, 0f, _facingRight ? -lean : lean);
        }

        private void Play(AudioClip? clip)
        {
            if (_audio == null || clip == null)
                return;
            _audio.PlayOneShot(clip);
            ThreatSounds.ReportAt(transform.position);
        }

        /// <summary>Editor tooling and tests only.</summary>
        public void Configure(EnemyDefinition definition, Transform[] patrolPoints, LayerMask wallMask, LayerMask hidingSpotMask, Transform? visual, Animator? animator)
        {
            _definition = definition;
            _patrolPoints = patrolPoints;
            _wallMask = wallMask;
            _hidingSpotMask = hidingSpotMask;
            _visual = visual;
            _animator = animator;
        }

        /// <summary>Editor tooling only.</summary>
        public void ConfigureSounds(AudioSource audio, AudioClip? suspicious, AudioClip? alert, GameEvent? alerted)
        {
            _audio = audio;
            _suspiciousClip = suspicious;
            _alertClip = alert;
            _alerted = alerted;
        }

        private void OnDrawGizmosSelected()
        {
            var settings = _definition != null ? _definition.Perception : new PerceptionSettings();
            Vector2 eye = (Vector2)transform.position + Vector2.up * settings.EyeHeight;
            var forward = Application.isPlaying ? (_facingRight ? Vector2.right : Vector2.left) : Vector2.right;
            Gizmos.color = new Color(1f, 0.9f, 0.6f, 0.8f);
            var a = (Vector2)(Quaternion.Euler(0f, 0f, settings.SightHalfAngle) * forward) * settings.SightRange;
            var b = (Vector2)(Quaternion.Euler(0f, 0f, -settings.SightHalfAngle) * forward) * settings.SightRange;
            Gizmos.DrawLine(eye, eye + a);
            Gizmos.DrawLine(eye, eye + b);
            Gizmos.DrawLine(eye + a, eye + b);
            Gizmos.color = new Color(0.6f, 0.8f, 1f, 0.5f);
            Gizmos.DrawWireSphere(eye, settings.ContactDistance);
        }
    }
}
