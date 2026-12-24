#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using Aurora.Core;
using UnityEngine;

namespace Aurora.Gameplay
{
    /// <summary>
    /// The room as it was (F2-03 spec item 4). Plays once its memory is complete: fades, swaps
    /// the present for the past, lets Tomás walk about with nothing to fear, and ends when he
    /// reaches the exit — back where he stood, nothing else touched. Beatriz is not in it: it is
    /// his memory, not hers. The rule "complete and not yet seen" is checked against the flags,
    /// so quitting in the middle plays it again after loading.
    /// </summary>
    public sealed class MemoryScene : MonoBehaviour
    {
        [SerializeField] private MemoryDefinition? _memory;
        [SerializeField] private GameObject _past = null!;
        [SerializeField] private Transform _entry = null!;

        [Tooltip("Walking into this ends it.")]
        [SerializeField] private Collider2D _exit = null!;

        [Tooltip("Things of the present to switch off meanwhile, if the past does not simply cover them.")]
        [SerializeField] private List<GameObject> _hideInPast = new();

        [Tooltip("The same fade as a change of room.")]
        [SerializeField] private GameEvent? _fadeOut;
        [SerializeField] private GameEvent? _fadeIn;
        [SerializeField] private float _fadeSeconds = 0.4f;

        [Tooltip("Time to look at the last photograph before it takes him back.")]
        [SerializeField] private float _delaySeconds = 3f;

        private readonly List<GameObject> _hidden = new();
        private IGameStateService? _gameState;
        private Vector2 _returnTo;
        private float _waited;
        private bool _isFading;

        public bool IsPlaying { get; private set; }

        private void SetPlaying(bool playing)
        {
            IsPlaying = playing;
            if (Services.TryGet<IAudioService>(out var audio))
                audio.InMemory = playing;
        }

        private static readonly System.Collections.Generic.List<MemoryScene> Instances = new();

        /// <summary>F3-03: the hotel director holds its breath while any memory scene plays.</summary>
        public static System.Collections.Generic.IReadOnlyList<MemoryScene> All => Instances;

        private void Awake() => _past.SetActive(false);

        private void OnEnable() => Instances.Add(this);

        private void OnDisable()
        {
            Instances.Remove(this);
            if (IsPlaying)
                RestorePresent();
        }

        private void Update()
        {
            if (_isFading || _memory == null || PlayerController.Current == null ||
                !Services.TryGet<IGameStateService>(out var gameState) || !Services.TryGet<IWorldFlagsService>(out var flags))
                return;

            if (IsPlaying)
            {
                if (gameState.CurrentState == GameState.Playing && _exit.OverlapPoint(PlayerController.Current.transform.position))
                    Run(LeaveAsync);
                return;
            }

            if (gameState.CurrentState != GameState.Playing || flags.GetFlag(_memory.CompleteFlag) == 0 || flags.GetFlag(_memory.SeenFlag) > 0)
            {
                _waited = 0f;
                return;
            }

            _waited += Time.deltaTime;
            if (_waited < _delaySeconds)
                return;

            _waited = 0f;
            _gameState = gameState;
            Run(EnterAsync);
        }

        private async void Run(Func<CancellationToken, Awaitable> step)
        {
            _isFading = true;
            try
            {
                await step(destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
                // The scene was unloaded mid-fade.
            }
            finally
            {
                _isFading = false;
            }
        }

        private async Awaitable EnterAsync(CancellationToken cancellationToken)
        {
            _gameState!.SetState(GameState.Transition);
            _fadeOut?.Raise();
            await Awaitable.WaitForSecondsAsync(_fadeSeconds, cancellationToken);

            var player = PlayerController.Current!;
            _returnTo = player.transform.position;
            ShowPast(player);
            player.WarpTo(_entry.position);
            SetPlaying(true);

            _fadeIn?.Raise();
            await Awaitable.WaitForSecondsAsync(_fadeSeconds, cancellationToken);
            _gameState.SetState(GameState.Playing);
            _gameState.StateChanged += OnStateChanged;
        }

        private async Awaitable LeaveAsync(CancellationToken cancellationToken)
        {
            _gameState!.StateChanged -= OnStateChanged;
            _gameState.SetState(GameState.Transition);
            _fadeOut?.Raise();
            await Awaitable.WaitForSecondsAsync(_fadeSeconds, cancellationToken);

            RestorePresent();
            if (PlayerController.Current != null)
                PlayerController.Current.WarpTo(_returnTo);
            if (Services.TryGet<IWorldFlagsService>(out var flags))
                flags.SetFlag(_memory!.SeenFlag, 1);

            _fadeIn?.Raise();
            await Awaitable.WaitForSecondsAsync(_fadeSeconds, cancellationToken);
            _gameState.SetState(GameState.Playing);
        }

        /// <summary>A load or a change of room is taking him elsewhere: give the present back at once.</summary>
        private void OnStateChanged(GameState state)
        {
            if (state == GameState.Transition)
                RestorePresent();
        }

        private void ShowPast(PlayerController player)
        {
            _past.SetActive(true);
            foreach (var go in _hideInPast)
                Hide(go);
            if (BeatrizController.Current != null)
                Hide(BeatrizController.Current.gameObject);

            // What is behind the past is still there, but cannot be touched from it.
            if (player.TryGetComponent<PlayerInteractor>(out var interactor))
                interactor.enabled = false;
        }

        private void Hide(GameObject go)
        {
            if (go == null || !go.activeSelf)
                return;

            go.SetActive(false);
            _hidden.Add(go);
        }

        private void RestorePresent()
        {
            SetPlaying(false);
            if (_gameState != null)
                _gameState.StateChanged -= OnStateChanged;

            if (_past != null)
                _past.SetActive(false);
            foreach (var go in _hidden)
            {
                if (go != null)
                    go.SetActive(true);
            }

            _hidden.Clear();
            if (PlayerController.Current != null && PlayerController.Current.TryGetComponent<PlayerInteractor>(out var interactor))
                interactor.enabled = true;
        }

        /// <summary>Editor tooling and tests only.</summary>
        public void Configure(MemoryDefinition memory, GameObject past, Transform entry, Collider2D exit, GameEvent? fadeOut, GameEvent? fadeIn)
        {
            _memory = memory;
            _past = past;
            _entry = entry;
            _exit = exit;
            _fadeOut = fadeOut;
            _fadeIn = fadeIn;
        }
    }
}
