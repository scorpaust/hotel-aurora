#nullable enable

using System;
using System.Collections.Generic;
using Aurora.Core;
using UnityEngine;

namespace Aurora.Gameplay
{
    /// <summary>
    /// A wardrobe, a bed, a locker (F3-01, codespec §5.17). Interact to get in: after a short
    /// moment Tomás is out of sight, the camera closes in and Move peeks to the sides. A tap of
    /// Interact gets him out; with an enemy within reach, holding it holds his breath (BreathHold).
    /// Breathing normally can be heard up close, and a gasp gives him away. Enemies that know the
    /// spot (set in the scene, or because they saw him get in) look in it when searching; a held
    /// breath gets him past that check.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class HidingSpot : MonoBehaviour, IInteractable
    {
        // Released sooner than this is "get out"; held longer is "hold the breath".
        private const float TapSeconds = 0.2f;

        [SerializeField] private string _verbKey = "interact.hide";
        [SerializeField] private int _priority = 1;
        [Tooltip("Ids of the enemies that know this spot from the start (show it in the world: scratches, an open door).")]
        [SerializeField] private string[] _knownBy = Array.Empty<string>();
        [SerializeField] private float _enterSeconds = 0.4f;

        [Header("Framing")]
        [SerializeField] private float _zoom = 0.85f;
        [SerializeField] private float _peekDistance = 2f;

        [Header("Noise")]
        [SerializeField] private float _gaspNoiseRadius = 4f;
        [SerializeField] private float _breathingInterval = 1f;

        [Header("Look and sound")]
        [SerializeField] private SpriteRenderer? _renderer;
        [SerializeField] private Sprite? _closedSprite;
        [Tooltip("Optional: shown while Tomás peeks (a door ajar).")]
        [SerializeField] private Sprite? _ajarSprite;
        [SerializeField] private AudioSource? _audio;
        [SerializeField] private AudioClip? _enterClip;
        [SerializeField] private AudioClip? _exitClip;
        [SerializeField] private AudioClip? _breathHoldClip;
        [SerializeField] private AudioClip? _breathSafeClip;
        [SerializeField] private AudioClip? _gaspClip;

        private readonly BreathHold _breath = new();
        private readonly List<string> _learnedBy = new();
        private PlayerController? _occupant;
        private IInputService? _input;
        private float _insideSeconds;
        private float _pressedSeconds;
        private bool _pressStartedInside;
        private float _breathingTimer;
        private int _enteredFrame = -1;
        private bool _concealed;

        public string VerbKey => _verbKey;
        public InteractionKind Kind => InteractionKind.Press;
        public float HoldDuration => 0f;
        public int Priority => _priority;
        public bool IsOccupied => _occupant != null;
        public bool IsFullyInside => _occupant != null && _insideSeconds >= _enterSeconds;
        public bool IsHoldingBreath => _breath.IsHolding;
        public bool IsStraining => _breath.IsStraining;
        public float Breath01 => _breath.Remaining01;

        /// <summary>Inside, not holding the breath, and an enemy close enough to hear it.</summary>
        public bool IsBreathingAudible { get; private set; }

        /// <summary>The breath prompt: shown as soon as Interact is held inside (so a tap and a hold never look alike).</summary>
        public bool IsBreathPromptVisible => IsOccupied && _pressStartedInside;

        public event Action<BreathResult>? BreathChanged;

        public bool IsKnownBy(string enemyId) => Array.IndexOf(_knownBy, enemyId) >= 0 || _learnedBy.Contains(enemyId);

        /// <summary>An enemy saw Tomás get in: from now on it checks this spot.</summary>
        public void MarkKnownBy(string enemyId)
        {
            if (!IsKnownBy(enemyId))
                _learnedBy.Add(enemyId);
        }

        // F3-02: no hiding in a chase — the chaser has seen him; running is the answer.
        public bool CanInteract(InteractionContext context) =>
            !IsOccupied && !(Services.TryGet<IGameStateService>(out var gameState) && gameState.CurrentState == GameState.Chase);

        public void Interact(InteractionContext context)
        {
            if (IsOccupied || !context.Actor.TryGetComponent<PlayerController>(out var player))
                return;

            _occupant = player;
            _insideSeconds = 0f;
            _breath.Reset();
            _pressStartedInside = false; // the press that got him in must not get him out
            _enteredFrame = Time.frameCount;
            _concealed = false;
            _breathingTimer = _breathingInterval;
            player.EnterHiding(this);
            Play(_enterClip);
        }

        private void Update()
        {
            if (_occupant == null)
                return;

            if (_input == null)
            {
                if (!Services.TryGet<IInputService>(out var input))
                    return;
                _input = input;
            }

            if (!Services.TryGet<IGameStateService>(out var gameState) ||
                (gameState.CurrentState != GameState.Playing && gameState.CurrentState != GameState.Chase))
                return;

            _insideSeconds += Time.deltaTime;
            if (IsFullyInside && !_concealed)
            {
                _concealed = true;
                _occupant.ConcealBody(); // he stays visible (and visible to enemies) while getting in
            }

            var actions = _input.Gameplay;
            // The press that got him in can still read as "pressed this frame" here, depending on
            // script order: ignore that frame, and anything before he is fully inside.
            if (actions.Interact.WasPressedThisFrame() && Time.frameCount != _enteredFrame && IsFullyInside)
            {
                _pressStartedInside = true;
                _pressedSeconds = 0f;
            }

            var held = _pressStartedInside && actions.Interact.IsPressed();
            if (held)
                _pressedSeconds += Time.deltaTime;

            var enemyDistance = Services.TryGet<NoiseSystem>(out var noise)
                ? noise.NearestListenerDistance(transform.position)
                : float.PositiveInfinity;
            TickBreath(held && _pressedSeconds >= TapSeconds, enemyDistance, noise);

            if (_pressStartedInside && actions.Interact.WasReleasedThisFrame())
            {
                var tap = _pressedSeconds < TapSeconds;
                _pressStartedInside = false;
                if (tap && !_breath.IsHolding)
                {
                    Leave();
                    return;
                }
            }

            Frame(actions.Move.ReadValue<Vector2>().x);
        }

        private void TickBreath(bool holdPressed, float enemyDistance, NoiseSystem? noise)
        {
            var result = _breath.Tick(Time.deltaTime, holdPressed, enemyDistance);
            switch (result)
            {
                case BreathResult.Started:
                    Play(_breathHoldClip);
                    break;
                case BreathResult.ReleasedSafely:
                    Play(_breathSafeClip);
                    break;
                case BreathResult.Gasp:
                    Play(_gaspClip);
                    noise?.Emit(new Noise(transform.position, _gaspNoiseRadius, NoiseKind.Gasp));
                    break;
            }

            if (result != BreathResult.None)
                BreathChanged?.Invoke(result);

            // Not holding it with someone right outside: he can be heard breathing.
            IsBreathingAudible = IsFullyInside && !_breath.IsHolding && enemyDistance <= _breath.AudibleDistance;
            if (!IsBreathingAudible)
            {
                _breathingTimer = _breathingInterval;
                return;
            }

            _breathingTimer -= Time.deltaTime;
            if (_breathingTimer > 0f)
                return;

            _breathingTimer = _breathingInterval;
            noise?.Emit(new Noise(transform.position, _breath.AudibleDistance + 0.1f, NoiseKind.Loud));
        }

        private void Frame(float peek)
        {
            var ajar = Mathf.Abs(peek) > 0.2f;
            if (_renderer != null && _ajarSprite != null && _closedSprite != null)
                _renderer.sprite = ajar ? _ajarSprite : _closedSprite;

            if (Services.TryGet<ICameraDirector>(out var camera))
                camera.SetFocus(_zoom, new Vector2(Mathf.Clamp(peek, -1f, 1f) * _peekDistance, 0f));
        }

        /// <summary>Gets Tomás out (also when an enemy drags him out, F3-02).</summary>
        public void Leave()
        {
            if (_occupant == null)
                return;

            var player = _occupant;
            _occupant = null;
            _breath.Reset();
            _pressStartedInside = false;
            IsBreathingAudible = false;
            player.ExitHiding();
            Play(_exitClip);
            if (_renderer != null && _closedSprite != null)
                _renderer.sprite = _closedSprite;
            if (Services.TryGet<ICameraDirector>(out var camera))
                camera.ClearFocus();
        }

        private void OnDisable() => Leave();

        private void Play(AudioClip? clip)
        {
            if (_audio != null && clip != null)
                _audio.PlayOneShot(clip);
        }

        /// <summary>Editor tooling and tests only.</summary>
        public void Configure(string[] knownBy, SpriteRenderer? renderer, Sprite? closed, Sprite? ajar)
        {
            _knownBy = knownBy;
            _renderer = renderer;
            _closedSprite = closed;
            _ajarSprite = ajar;
        }

        /// <summary>Editor tooling only.</summary>
        public void ConfigureSounds(AudioSource audio, AudioClip? enter, AudioClip? exit, AudioClip? hold, AudioClip? safe, AudioClip? gasp)
        {
            _audio = audio;
            _enterClip = enter;
            _exitClip = exit;
            _breathHoldClip = hold;
            _breathSafeClip = safe;
            _gaspClip = gasp;
        }
    }
}
