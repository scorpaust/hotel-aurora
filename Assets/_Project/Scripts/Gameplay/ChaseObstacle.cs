#nullable enable

using System;
using Aurora.Core;
using UnityEngine;

namespace Aurora.Gameplay
{
    /// <summary>
    /// Something Tomás shuts or knocks over in a chase to hold the chaser back (F3-02): a door,
    /// a luggage trolley, a lift gate jammed with a tool. Idle → Blocking (the chaser stops in
    /// front of it for DelaySeconds) → Spent (it broke through). A press obstacle is used
    /// directly; a tool obstacle points at a Mechanism on a child object and blocks once that
    /// mechanism is done. Its state is transient: a restart puts it back to Idle.
    /// </summary>
    public sealed class ChaseObstacle : MonoBehaviour, IInteractable
    {
        private enum State
        {
            Idle,
            Blocking,
            Spent
        }

        [SerializeField] private string _verbKey = "interact.chase.door";
        [SerializeField] private int _priority = 5;
        [Tooltip("How long the chaser is held up (director: door 3 s, trolley 2 s, tool 4 s).")]
        [SerializeField] private float _delaySeconds = 3f;

        [Tooltip("Beatriz's warning as Tomás nears it (\"The door! Shut it!\"). Empty = she says nothing.")]
        [SerializeField] private string _hintLineKey = string.Empty;

        [Tooltip("Tool obstacles: blocks once this mechanism is done. Empty = used by pressing.")]
        [SerializeField] private Mechanism? _mechanism;

        [Header("Look and sound")]
        [SerializeField] private SpriteRenderer? _renderer;
        [SerializeField] private Sprite? _idleSprite;
        [SerializeField] private Sprite? _blockingSprite;
        [Tooltip("Empty = keeps the blocking sprite.")]
        [SerializeField] private Sprite? _spentSprite;
        [SerializeField] private AudioSource? _audio;
        [SerializeField] private AudioClip? _blockClip;
        [SerializeField] private AudioClip? _breakClip;

        private State _state;

        public event Action<ChaseObstacle>? Blocked;

        public bool IsBlocking => _state == State.Blocking;
        public bool IsIdle => _state == State.Idle;
        public float DelaySeconds => _delaySeconds;
        public string HintLineKey => _hintLineKey;
        public float X => transform.position.x;

        public string VerbKey => _verbKey;
        public InteractionKind Kind => InteractionKind.Press;
        public float HoldDuration => 0f;
        public int Priority => _priority;

        public bool CanInteract(InteractionContext context) =>
            _mechanism == null && _state == State.Idle &&
            Services.TryGet<IGameStateService>(out var gameState) && gameState.CurrentState == GameState.Chase;

        public void Interact(InteractionContext context)
        {
            if (CanInteract(context))
                Block();
        }

        private void Update()
        {
            if (_mechanism != null && _state == State.Idle && _mechanism.IsOpen)
                Block();
        }

        private void Block()
        {
            _state = State.Blocking;
            Show(_blockingSprite);
            Play(_blockClip);
            Blocked?.Invoke(this);
        }

        /// <summary>The chaser waited it out and forced its way through.</summary>
        public void BreakThrough()
        {
            if (_state != State.Blocking)
                return;

            _state = State.Spent;
            Show(_spentSprite != null ? _spentSprite : _blockingSprite);
            Play(_breakClip);
        }

        /// <summary>Restart after being caught: back as it was.</summary>
        public void ResetState()
        {
            _state = State.Idle;
            Show(_idleSprite);
        }

        private void Show(Sprite? sprite)
        {
            if (_renderer != null && sprite != null)
                _renderer.sprite = sprite;
        }

        private void Play(AudioClip? clip)
        {
            if (_audio != null && clip != null)
                _audio.PlayOneShot(clip);
        }

        /// <summary>Editor tooling and tests only.</summary>
        public void Configure(string verbKey, float delaySeconds, Mechanism? mechanism, SpriteRenderer? renderer,
            Sprite? idle, Sprite? blocking, Sprite? spent)
        {
            _verbKey = verbKey;
            _delaySeconds = delaySeconds;
            _mechanism = mechanism;
            _renderer = renderer;
            _idleSprite = idle;
            _blockingSprite = blocking;
            _spentSprite = spent;
        }

        /// <summary>Editor tooling only.</summary>
        public void ConfigureHint(string hintLineKey) => _hintLineKey = hintLineKey;

        /// <summary>Editor tooling only.</summary>
        public void ConfigureSounds(AudioSource? audio, AudioClip? block, AudioClip? breakThrough)
        {
            _audio = audio;
            _blockClip = block;
            _breakClip = breakThrough;
        }
    }
}
