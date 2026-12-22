#nullable enable

using System;
using System.Threading;
using Aurora.Core;
using Aurora.Gameplay;
using Aurora.Narrative;
using UnityEngine;

namespace Aurora.Hotel
{
    /// <summary>
    /// One chase (F3-02, codespec §5.18): start line, route, finish line, its own restart point.
    /// Armed while not yet won and (if set) Tomás owns the tool its tool obstacle needs, so it
    /// can always be finished. Starting puts the game in Chase (red vignette, Beatriz in warning
    /// mode, camera leading the way). Caught: GameOver, the hotel's line, the world put back while
    /// the screen is dark, and Chase again in under 3 s. Nothing is saved during a chase: the
    /// checkpoint ignores it and the obstacles' state is transient.
    /// </summary>
    public sealed class ChaseSequence : MonoBehaviour
    {
        private enum Phase
        {
            Armed,
            Running,
            Caught,
            Done
        }

        [SerializeField] private string _id = "test";
        [SerializeField] private ChaseSettings _settings = new();
        [SerializeField] private Chaser? _chaser;
        [SerializeField] private ChaseObstacle[] _obstacles = Array.Empty<ChaseObstacle>();

        [Header("Route (world x, along the corridor)")]
        [SerializeField] private Transform? _startLine;
        [SerializeField] private Transform? _restartPoint;
        [SerializeField] private Transform? _finishLine;
        [Tooltip("The chase only arms once Tomás has this, so its tool obstacle can be done.")]
        [SerializeField] private ItemDefinition? _requiredItem;
        [Tooltip("Flags this chase sets (a tool obstacle's mechanism): cleared on every restart.")]
        [SerializeField] private string[] _ownedFlags = Array.Empty<string>();

        [Header("Direction without HUD")]
        [SerializeField] private Vector2 _escapeDirection = Vector2.right;
        [Tooltip("The camera frames this far ahead of Tomás, so he sees where to run.")]
        [SerializeField] private float _cameraLead = 1.5f;

        [Header("Caught")]
        [SerializeField] private string[] _caughtLineKeys = Array.Empty<string>();
        [SerializeField] private string _lockedLineKey = "hotel.caught.10";
        [SerializeField] private string _lockedLineFlag = "memoria.tomas.fragmento2";
        [Tooltip("Seconds after the catch at which the world is put back (screen already dark).")]
        [SerializeField] private float _resetAtSeconds = 0.6f;
        [Tooltip("Seconds from the catch to being back in the chase. Spec: 3 at most.")]
        [SerializeField] private float _restartAtSeconds = 2.6f;

        [Header("Beatriz")]
        [SerializeField] private string[] _returnLineKeys = Array.Empty<string>();
        [SerializeField] private string _startLineKey = "beatriz.chase.01";
        [SerializeField] private string _obstacleLineKey = "beatriz.chase.02";
        [SerializeField] private string _brokeThroughLineKey = "beatriz.chase.03";
        [SerializeField] private string _closeLineKey = "beatriz.chase.04";
        [SerializeField] private float _closeLineCooldown = 8f;
        [SerializeField] private float _obstacleHintDistance = 3f;

        [Header("Events and sound")]
        [Tooltip("Raised with the hotel's line key: the caught screen shows it.")]
        [SerializeField] private GameEventString? _caught;
        [SerializeField] private GameEvent? _restarted;
        [SerializeField] private AudioSource? _audio;
        [SerializeField] private AudioClip? _stingerClip;
        [SerializeField] private AudioClip? _caughtClip;

        private Phase _phase;
        private bool _obstacleHintGiven;
        private float _closeLineTimer;
        private int _catchesThisRun;

        public bool IsRunning => _phase == Phase.Running;
        public bool IsCaught => _phase == Phase.Caught;
        public bool IsDone => _phase == Phase.Done;
        public int CatchesThisRun => _catchesThisRun;
        public string DoneFlag => $"perseguicao.{_id}.concluida";
        public string CaughtCountFlag => $"perseguicao.{_id}.apanhado";
        public const string TotalCaughtFlag = "perseguicao.apanhado.total";

        private static bool Tolerant =>
            Services.TryGet<ISettingsService>(out var settings) && settings.TolerantChase;

        private void OnEnable()
        {
            if (_chaser != null)
            {
                _chaser.CaughtPlayer += OnCaught;
                _chaser.BrokeThrough += OnBrokeThrough;
                _chaser.Stop();
                _chaser.gameObject.SetActive(false);
            }
        }

        private void OnDisable()
        {
            if (_chaser != null)
            {
                _chaser.CaughtPlayer -= OnCaught;
                _chaser.BrokeThrough -= OnBrokeThrough;
            }

            if (_phase == Phase.Running)
                End(false);
        }

        private void Update()
        {
            if (PlayerController.Current is not { } player || !Services.TryGet<IGameStateService>(out var gameState))
                return;

            var x = player.transform.position.x;
            switch (_phase)
            {
                case Phase.Armed:
                    if (_startLine != null && x >= _startLine.position.x && gameState.CurrentState == GameState.Playing && CanArm())
                        Begin(gameState);
                    break;
                case Phase.Running:
                    if (gameState.CurrentState != GameState.Chase)
                        return;
                    if (_finishLine != null && x >= _finishLine.position.x)
                    {
                        End(true);
                        return;
                    }

                    Hints(x);
                    break;
            }
        }

        private bool CanArm()
        {
            if (Services.TryGet<IWorldFlagsService>(out var flags) && flags.GetFlag(DoneFlag) != 0)
            {
                _phase = Phase.Done;
                return false;
            }

            return _requiredItem == null ||
                   (Services.TryGet<IInventoryService>(out var inventory) && inventory.Has(_requiredItem.Id));
        }

        private void Begin(IGameStateService gameState)
        {
            if (PlayerController.Current is { IsHidden: true })
                return;

            _catchesThisRun = 0;
            gameState.SetState(GameState.Chase);
            if (gameState.CurrentState != GameState.Chase)
                return;

            _phase = Phase.Running;
            PutBack(false);
            Play(_stingerClip);
            if (Services.TryGet<ICameraDirector>(out var camera))
                camera.SetFocus(1f, new Vector2(_cameraLead * Mathf.Sign(_escapeDirection.x), 0f));
            if (BeatrizController.Current is { } beatriz)
            {
                beatriz.SetEscapeDirection(_escapeDirection);
                beatriz.Say(_startLineKey, true);
            }
        }

        private void Hints(float playerX)
        {
            if (BeatrizController.Current is not { } beatriz || _chaser == null)
                return;

            _closeLineTimer -= Time.deltaTime;
            if (_closeLineTimer <= 0f && !_chaser.IsHeldUp &&
                _chaser.GapToPlayer <= ChaseElastic.NearDistance(_settings, Tolerant))
            {
                _closeLineTimer = _closeLineCooldown;
                beatriz.Say(_closeLineKey, true);
            }

            if (_obstacleHintGiven)
                return;
            foreach (var obstacle in _obstacles)
            {
                if (obstacle == null || !obstacle.IsIdle)
                    continue;
                var ahead = obstacle.X - playerX;
                if (ahead < 0f || ahead > _obstacleHintDistance)
                    continue;
                _obstacleHintGiven = true;
                beatriz.Say(_obstacleLineKey, true);
                return;
            }
        }

        private void OnBrokeThrough(ChaseObstacle obstacle)
        {
            if (_phase == Phase.Running && BeatrizController.Current is { } beatriz)
                beatriz.Say(_brokeThroughLineKey, true);
        }

        private void OnCaught()
        {
            if (_phase != Phase.Running)
                return;
            _ = CaughtAsync(destroyCancellationToken);
        }

        private async Awaitable CaughtAsync(CancellationToken token)
        {
            _phase = Phase.Caught;
            _catchesThisRun++;

            var total = 1;
            var lineKey = _caughtLineKeys.Length > 0 ? _caughtLineKeys[0] : string.Empty;
            if (Services.TryGet<IWorldFlagsService>(out var flags))
            {
                flags.Increment(CaughtCountFlag); // local telemetry: catches per chase, for tuning
                total = flags.Increment(TotalCaughtFlag);
                lineKey = CaughtLines.Pick(_caughtLineKeys, total,
                    key => key != _lockedLineKey || flags.GetFlag(_lockedLineFlag) != 0);
            }
#if AURORA_DEV
            Debug.Log($"[ChaseSequence] '{_id}' caught (this run: {_catchesThisRun}, all time: {flags?.GetFlag(CaughtCountFlag)}).");
#endif

            if (Services.TryGet<IGameStateService>(out var gameState))
                gameState.SetState(GameState.GameOver);
            Play(_caughtClip);
            _caught?.Raise(lineKey);

            try
            {
                await Awaitable.WaitForSecondsAsync(_resetAtSeconds, token);
                PutBack(true);
                await Awaitable.WaitForSecondsAsync(Mathf.Max(0f, _restartAtSeconds - _resetAtSeconds), token);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            if (_phase != Phase.Caught)
                return;

            _phase = Phase.Running;
            _restarted?.Raise();
            if (Services.TryGet<IGameStateService>(out var state))
                state.SetState(GameState.Chase);
            if (BeatrizController.Current is { } beatriz && _returnLineKeys.Length > 0)
                beatriz.Say(_returnLineKeys[(_catchesThisRun - 1) % _returnLineKeys.Length], true);
        }

        /// <summary>
        /// Puts the chase back to its start: obstacles, the flags it owns, Beatriz's queued lines,
        /// the chaser behind Tomás and (after a catch) Tomás at the restart point.
        /// </summary>
        private void PutBack(bool warpPlayer)
        {
            if (Services.TryGet<IWorldFlagsService>(out var flags))
            {
                foreach (var key in _ownedFlags)
                {
                    if (!string.IsNullOrEmpty(key) && flags.HasFlag(key))
                        flags.SetFlag(key, 0);
                }
            }

            foreach (var obstacle in _obstacles)
            {
                if (obstacle != null)
                    obstacle.ResetState();
            }

            if (Services.TryGet<AmbientLineQueue>(out var queue))
                queue.Clear();

            _obstacleHintGiven = false;
            _closeLineTimer = 0f;

            if (PlayerController.Current is not { } player)
                return;
            if (warpPlayer && _restartPoint != null)
                player.WarpTo(_restartPoint.position);

            if (_chaser != null)
            {
                Vector2 playerPosition = player.transform.position;
                var behind = -Mathf.Sign(_escapeDirection.x) * _settings.StartBehind;
                _chaser.Begin(_settings, Tolerant, _obstacles, new Vector2(playerPosition.x + behind, _chaser.transform.position.y));
            }
        }

        private void End(bool won)
        {
            _phase = won ? Phase.Done : Phase.Armed;
            if (_chaser != null)
            {
                _chaser.Stop();
                _chaser.gameObject.SetActive(false);
            }

            if (won && Services.TryGet<IWorldFlagsService>(out var flags))
                flags.SetFlag(DoneFlag, 1);
            if (Services.TryGet<ICameraDirector>(out var camera))
                camera.ClearFocus();
            if (BeatrizController.Current is { } beatriz)
                beatriz.SetEscapeDirection(null);
            if (Services.TryGet<IGameStateService>(out var gameState) && gameState.CurrentState == GameState.Chase)
                gameState.SetState(GameState.Playing);
        }

        private void Play(AudioClip? clip)
        {
            if (_audio != null && clip != null)
                _audio.PlayOneShot(clip);
        }

        /// <summary>Editor tooling and tests only.</summary>
        public void Configure(string id, Chaser chaser, ChaseObstacle[] obstacles, Transform startLine, Transform restartPoint,
            Transform finishLine, ItemDefinition? requiredItem, string[] ownedFlags)
        {
            _id = id;
            _chaser = chaser;
            _obstacles = obstacles;
            _startLine = startLine;
            _restartPoint = restartPoint;
            _finishLine = finishLine;
            _requiredItem = requiredItem;
            _ownedFlags = ownedFlags;
        }

        /// <summary>Editor tooling only.</summary>
        public void ConfigureLines(string[] caughtLineKeys, string[] returnLineKeys)
        {
            _caughtLineKeys = caughtLineKeys;
            _returnLineKeys = returnLineKeys;
        }

        /// <summary>Editor tooling only.</summary>
        public void ConfigureFeedback(GameEventString? caught, GameEvent? restarted, AudioSource? audio, AudioClip? stinger, AudioClip? caughtClip)
        {
            _caught = caught;
            _restarted = restarted;
            _audio = audio;
            _stingerClip = stinger;
            _caughtClip = caughtClip;
        }

        /// <summary>Tests only: the numbers this chase runs with.</summary>
        public ChaseSettings Settings => _settings;
    }
}
