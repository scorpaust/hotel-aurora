#nullable enable

using System;
using Aurora.Core;
using UnityEngine;

namespace Aurora.Gameplay
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(BoxCollider2D))]
    [RequireComponent(typeof(Animator))]
    public sealed class PlayerController : MonoBehaviour
    {
        private static readonly int SpeedParam = Animator.StringToHash("Speed");
        private static readonly int IsMovingParam = Animator.StringToHash("IsMoving");
        private static readonly int IsRunningParam = Animator.StringToHash("IsRunning");
        private static readonly int IsCrouchingParam = Animator.StringToHash("IsCrouching");
        private static readonly int OnStairsParam = Animator.StringToHash("OnStairs");
        private static readonly int IsPushingParam = Animator.StringToHash("IsPushing");

        // Keeps a small gap between the collider and whatever it casts against, so the next
        // cast never starts flush against a wall. Physics2D.queriesStartInColliders is off
        // project-wide (see Physics2DSettings), which means a cast whose origin already
        // touches a collider ignores it entirely — without this margin, a kinematic box that
        // comes to rest exactly against a thin (edge-only) collider, like a Tilemap wall, can
        // slip through on the very next cast.
        private const float SkinWidth = 0.02f;

        // How far Move's vertical axis has to be pushed to count as "wants to climb/leave a
        // stair" — matches spec item 5 ("Move vertical entra na escada"): touching a StairZone
        // alone must never hijack plain horizontal walking through its footprint.
        private const float StairIntentDeadzone = 0.3f;

        [SerializeField] private PlayerMovementConfig _config = null!;
        [SerializeField] private LayerMask _collisionMask;

        [Header("Crouch")]
        [Tooltip("Crouching collider height as a fraction of the standing height.")]
        [SerializeField] private float _crouchColliderHeightScale = 0.6f;

        private Rigidbody2D _rigidbody = null!;
        private BoxCollider2D _collider = null!;
        private Animator _animator = null!;
        private PlayerMotor _motor = null!;
        private IInputService? _input;

        private Vector2 _standingColliderSize;
        private Vector2 _standingColliderOffset;

        /// <summary>The StairZone the player's collider currently physically overlaps, if any — not necessarily being climbed.</summary>
        private StairZone? _overlappingStairZone;

        /// <summary>The StairZone currently being climbed (a subset of overlapping: requires vertical intent to engage).</summary>
        private StairZone? _activeStairZone;

        private bool _isPushing;

        /// <summary>The single active PlayerController, so Aurora.Hotel's room-transition
        /// service can warp Tomás without Aurora.Gameplay having to reference Aurora.Hotel.</summary>
        public static PlayerController? Current { get; private set; }

        /// <summary>Raised after a teleport, so the camera can cut to the new place instead of panning there.</summary>
        public static event Action? Warped;

        /// <summary>Used by PlayerInteractor to bias its detection circle in front of Tomás.</summary>
        public bool FacingRight => _motor.FacingRight;

        public bool IsMoving => _motor.IsMoving;
        public bool IsRunning => _motor.IsRunning;
        public bool IsCrouching => _motor.IsCrouching;

        /// <summary>The hiding spot Tomás is in (F3-01), or null.</summary>
        public HidingSpot? HiddenIn { get; private set; }
        public bool IsHidden => HiddenIn != null;

        /// <summary>F3-03: the stair being climbed now, if any, and how far up (0 bottom, 1 top).</summary>
        public StairZone? ClimbingStair => _activeStairZone;
        public float StairProgress => _motor.StairProgress;

        private float _slideSpeed;
        private float _staggerSeconds;
        private float _staggerRemaining;

        /// <summary>
        /// F3-03 folding stair: he slides to the bottom of the stair he is on, then staggers a moment
        /// without control. False if he is not on a stair.
        /// </summary>
        public bool SlideDownStairs(float speed, float staggerSeconds)
        {
            if (_activeStairZone == null)
                return false;
            _slideSpeed = Mathf.Max(0.1f, speed);
            _staggerSeconds = staggerSeconds;
            return true;
        }

        private SpriteRenderer[] _renderers = Array.Empty<SpriteRenderer>();
        private Vector2 _positionBeforeHiding;

        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody2D>();
            _collider = GetComponent<BoxCollider2D>();
            _animator = GetComponent<Animator>();
            _motor = new PlayerMotor(_config);

            _standingColliderSize = _collider.size;
            _standingColliderOffset = _collider.offset;
            _renderers = GetComponentsInChildren<SpriteRenderer>(true);
        }

        /// <summary>F3-01: in a hiding spot Tomás is out of sight and cannot move; he comes out where he went in.</summary>
        public void EnterHiding(HidingSpot spot)
        {
            HiddenIn = spot;
            TellAudio(hidden: true);
            _positionBeforeHiding = _rigidbody.position;
            _motor.Tick(0f, false, false, true, 0f);
        }

        /// <summary>Called by the hiding spot once he is fully inside.</summary>
        public void ConcealBody() => SetVisible(false);

        public void ExitHiding()
        {
            if (HiddenIn == null)
                return;

            HiddenIn = null;
            TellAudio(hidden: false);
            SetVisible(true);
            _rigidbody.position = _positionBeforeHiding;
        }

        private void SetVisible(bool visible)
        {
            foreach (var renderer in _renderers)
            {
                if (renderer != null)
                    renderer.enabled = visible;
            }
        }

        private void OnEnable() => Current = this;

        private static void TellAudio(bool hidden)
        {
            if (Services.TryGet<IAudioService>(out var audio))
                audio.Hidden = hidden;
        }

        private void OnDisable()
        {
            if (IsHidden)
                TellAudio(hidden: false);
            if (Current == this)
                Current = null;
        }

        /// <summary>Teleports the player, bypassing physics — used by room transitions and memory scenes.</summary>
        public void WarpTo(Vector2 position)
        {
            HiddenIn?.Leave(); // first: leaving puts him back where he got in
            _slideSpeed = 0f; // a warp ends any slide (load, memory scene, door)
            _rigidbody.position = position;
            transform.position = position;
            Warped?.Invoke();
        }

        private void Update()
        {
            if (_input == null && !Services.TryGet<IInputService>(out _input))
                return;

            if (!Services.TryGet<IGameStateService>(out var gameState))
                return;
            if (!IsControllable(gameState.CurrentState))
            {
                if (gameState.CurrentState == GameState.Cutscene)
                    StandStill();
                return;
            }

            if (IsHidden)
                return; // HidingSpot reads Move for peeking

            var move = _input.Gameplay.Move.ReadValue<Vector2>();

            if (_slideSpeed > 0f && _activeStairZone != null)
            {
                Slide(_activeStairZone);
                UpdateAnimator();
                return;
            }

            if (_staggerRemaining > 0f)
            {
                _staggerRemaining -= Time.deltaTime;
                move = Vector2.zero;
            }

            if (_activeStairZone != null)
            {
                TickOnStairs(_activeStairZone, move.x, move.y);
            }
            else if (_overlappingStairZone != null &&
                     (Mathf.Abs(move.y) > StairIntentDeadzone || WalksOntoSteps(_overlappingStairZone, move.x)))
            {
                _activeStairZone = _overlappingStairZone;
                _motor.EnterStairs(_activeStairZone.ProjectProgress(_rigidbody.position));
                TickOnStairs(_activeStairZone, move.x, move.y);
            }
            else
            {
                var runHeld = _input.Held.Run;
                var crouchHeld = _input.Held.Crouch;
                var interactHeld = _input.Gameplay.Interact.IsPressed();
                var canStand = CanStandUp();

                _motor.Tick(move.x, runHeld, crouchHeld, canStand, Time.deltaTime, gameState.CurrentState == GameState.Chase);

                ApplyColliderShape();
                ApplyMovement(interactHeld);
            }

            UpdateAnimator();
        }

        private static bool IsControllable(GameState state)
        {
            return state == GameState.Playing || state == GameState.Chase;
        }

        /// <summary>
        /// Checks only the headroom band standing would add above crouch height — not the
        /// whole standing box — so something at chest height in front of the player (like a
        /// Pushable) never gets mistaken for a low ceiling overhead.
        /// </summary>
        private bool CanStandUp()
        {
            var crouchHeight = _standingColliderSize.y * _crouchColliderHeightScale;
            var headroomHeight = _standingColliderSize.y - crouchHeight;
            if (headroomHeight <= 0f)
                return true;

            var standingBottom = _standingColliderOffset.y - _standingColliderSize.y / 2f;
            var headroomCenterY = standingBottom + crouchHeight + headroomHeight / 2f;

            var origin = _rigidbody.position + new Vector2(_standingColliderOffset.x, headroomCenterY);
            var size = new Vector2(_standingColliderSize.x, headroomHeight);
            return Physics2D.OverlapBox(origin, size, 0f, _collisionMask) == null;
        }

        private void ApplyColliderShape()
        {
            if (_motor.IsCrouching)
            {
                var crouchSize = new Vector2(_standingColliderSize.x, _standingColliderSize.y * _crouchColliderHeightScale);
                var crouchOffset = _standingColliderOffset - new Vector2(0f, (_standingColliderSize.y - crouchSize.y) / 2f);
                _collider.size = crouchSize;
                _collider.offset = crouchOffset;
            }
            else
            {
                _collider.size = _standingColliderSize;
                _collider.offset = _standingColliderOffset;
            }
        }

        private void ApplyMovement(bool interactHeld)
        {
            _isPushing = false;

            var delta = _motor.Velocity * Time.deltaTime;
            if (delta == Vector2.zero)
                return;

            var distance = delta.magnitude;
            var direction = delta.normalized;
            var origin = _rigidbody.position + _collider.offset;
            var hit = Physics2D.BoxCast(origin, _collider.size, 0f, direction, distance + SkinWidth, _collisionMask);

            if (hit.collider != null && interactHeld && !_motor.IsCrouching &&
                hit.collider.TryGetComponent<Pushable>(out var pushable))
            {
                var moved = pushable.Push(direction, distance / pushable.Mass);
                if (moved > 0f)
                {
                    _rigidbody.MovePosition(_rigidbody.position + direction * moved);
                    _isPushing = true;
                }

                return;
            }

            var allowedDistance = hit.collider != null ? Mathf.Max(0f, hit.distance - SkinWidth) : distance;
            if (allowedDistance > 0f)
                _rigidbody.MovePosition(_rigidbody.position + direction * allowedDistance);
        }

        private void Slide(StairZone zone)
        {
            _motor.TickOnStairs(-1f, _slideSpeed, zone.Length, Time.deltaTime);
            _rigidbody.MovePosition(zone.PositionAt(_motor.StairProgress));
            if (_motor.StairProgress > 0f)
                return;
            _slideSpeed = 0f;
            _staggerRemaining = _staggerSeconds;
            _activeStairZone = null;
            _motor.ExitStairs();
        }

        /// <summary>
        /// F3-03: a flight of steps (not a ladder) is taken just by walking into it from its bottom
        /// or its top, as in any side view — nobody presses Up to climb stairs.
        /// </summary>
        private bool WalksOntoSteps(StairZone zone, float moveX)
        {
            if (zone.Kind != StairKind.Steps || Mathf.Abs(moveX) <= StairIntentDeadzone)
                return false;
            var direction = Mathf.Sign(zone.Top.x - zone.Bottom.x);
            if (direction == 0f)
                return false;
            var progress = zone.ProjectProgress(_rigidbody.position);
            return (progress <= 0.15f && moveX * direction > 0f) || (progress >= 0.85f && moveX * direction < 0f);
        }

        private void TickOnStairs(StairZone zone, float moveX, float moveY)
        {
            _isPushing = false;

            if (zone.Kind == StairKind.Steps)
            {
                // Steps: walking along them climbs or descends; off at either end by walking on.
                var direction = Mathf.Sign(zone.Top.x - zone.Bottom.x);
                var climb = Mathf.Clamp(moveY + (Mathf.Abs(moveX) > StairIntentDeadzone ? moveX * direction : 0f), -1f, 1f);
                _motor.TickOnStairs(climb, zone.ClimbSpeed, zone.Length, Time.deltaTime);
                if ((_motor.StairProgress >= 1f && climb > 0f) || (_motor.StairProgress <= 0f && climb < 0f))
                {
                    _activeStairZone = null;
                    _motor.ExitStairs();
                    return;
                }

                _rigidbody.MovePosition(zone.PositionAt(_motor.StairProgress));
                return;
            }

            // Horizontal intent always means "let me off" — from anywhere on the stair, not
            // just exactly at an end. Climb progress rarely lands on exactly 0/1 (frame timing
            // varies), so gating sideways-exit on an exact clamp left the player stuck mid-climb,
            // unresponsive to A/D, whenever they let go of Up/Down without reaching the tip.
            if (Mathf.Abs(moveX) > StairIntentDeadzone)
            {
                _activeStairZone = null;
                _motor.ExitStairs();
                return;
            }

            _motor.TickOnStairs(moveY, zone.ClimbSpeed, zone.Length, Time.deltaTime);

            // Still pushing further past the top/bottom anchor also means the player wants off.
            var atTop = _motor.StairProgress >= 1f;
            var atBottom = _motor.StairProgress <= 0f;

            if ((atTop && moveY > 0f) || (atBottom && moveY < 0f))
            {
                _activeStairZone = null;
                _motor.ExitStairs();
                return;
            }

            _rigidbody.MovePosition(zone.PositionAt(_motor.StairProgress));
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.TryGetComponent<StairZone>(out var zone))
                _overlappingStairZone = zone;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!other.TryGetComponent<StairZone>(out var zone) || zone != _overlappingStairZone)
                return;

            _overlappingStairZone = null;

            if (_activeStairZone == zone)
            {
                _activeStairZone = null;
                _slideSpeed = 0f;
                _motor.ExitStairs();
            }
        }

        /// <summary>A cutscene catches him mid-step: without this he walks on the spot all through it.</summary>
        private void StandStill()
        {
            _animator.SetFloat(SpeedParam, 0f);
            _animator.SetBool(IsMovingParam, false);
            _animator.SetBool(IsRunningParam, false);
            _animator.SetBool(IsPushingParam, false);
        }

        private void UpdateAnimator()
        {
            _animator.SetFloat(SpeedParam, Mathf.Abs(_motor.Velocity.x));
            _animator.SetBool(IsMovingParam, _motor.IsMoving);
            _animator.SetBool(IsRunningParam, _motor.IsRunning);
            _animator.SetBool(IsCrouchingParam, _motor.IsCrouching);
            _animator.SetBool(OnStairsParam, _motor.IsOnStairs);
            _animator.SetBool(IsPushingParam, _isPushing);

            if (!_motor.IsOnStairs)
            {
                var scale = transform.localScale;
                scale.x = Mathf.Abs(scale.x) * (_motor.FacingRight ? 1f : -1f);
                transform.localScale = scale;
            }
        }
    }
}
