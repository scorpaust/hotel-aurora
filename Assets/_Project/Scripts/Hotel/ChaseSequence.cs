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
    /// One chase (F3-02, codespec §5.18): start line, route through one or more rooms, finish
    /// line (and/or a flag, "shut Y"), its own restart point. Rooms of one chase are laid out
    /// one after the other along x, so the lines and obstacles compare by world x in the escape
    /// direction (left or right). Armed while not yet won and (if set) Tomás owns the tool its tool
    /// obstacle needs, so it can always be finished. Starting puts the game in Chase (red vignette,
    /// Beatriz in warning mode, camera leading the way); doors keep it in Chase. Caught: GameOver,
    /// the hotel's line, the world put back while the screen is dark, and Chase again in under 3 s.
    /// If anything else takes the game out of the chase (a load, a menu), the chase stands down
    /// cleanly and re-arms. Nothing is saved during a chase.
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
        [Tooltip("Optional \"shut Y\" win: the chase is won as soon as this flag is set.")]
        [SerializeField] private string _finishFlag = string.Empty;

        [Header("Direction without HUD")]
        [SerializeField] private Vector2 _escapeDirection = Vector2.right;
        [Tooltip("The camera frames this far ahead of Tomás, so he sees where to run.")]
        [SerializeField] private float _cameraLead = 1f;

        [Header("Caught")]
        [SerializeField] private string[] _caughtLineKeys = Array.Empty<string>();
        [SerializeField] private string _lockedLineKey = "hotel.caught.10";
        [SerializeField] private string _lockedLineFlag = "memoria.tomas.fragmento2";
        [Tooltip("Seconds after the catch at which the world is put back (screen already dark).")]
        [SerializeField] private float _resetAtSeconds = 0.5f;
        [Tooltip("Seconds from the catch to being back in the chase. Spec: 3 at most; uispec §3.9: screen ≤ 2 s.")]
        [SerializeField] private float _restartAtSeconds = 2.3f;

        [Header("Beatriz")]
        [SerializeField] private string[] _returnLineKeys = Array.Empty<string>();
        [SerializeField] private string _startLineKey = "beatriz.chase.01";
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
        private bool _tolerant;
        private IGameStateService? _gameState;
        private CancellationTokenSource? _caughtCancel;

        public bool IsRunning => _phase == Phase.Running;
        public bool IsCaught => _phase == Phase.Caught;
        public bool IsDone => _phase == Phase.Done;
        public int CatchesThisRun => _catchesThisRun;
        public string DoneFlag => $"perseguicao.{_id}.concluida";
        public string CaughtCountFlag => $"perseguicao.{_id}.apanhado";
        public const string TotalCaughtFlag = HotelCaught.TotalCaughtFlag;

        private float Direction => _escapeDirection.x < 0f ? -1f : 1f;

        private static bool ReadTolerant() =>
            Services.TryGet<ISettingsService>(out var settings) && settings.TolerantChase;

        /// <summary>How far past <paramref name="line"/> x is, in the escape direction.</summary>
        private float Past(Transform? line, float x) => line == null ? float.NegativeInfinity : (x - line.position.x) * Direction;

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

            if (_gameState != null)
                _gameState.StateChanged -= OnStateChanged;

            if (_phase == Phase.Caught)
                AbortCaught(true);
            else if (_phase == Phase.Running)
                End(false);
            _gameState = null; // only now: standing down still needs it
        }

        private void Update()
        {
            if (_gameState == null && Services.TryGet<IGameStateService>(out var found))
            {
                _gameState = found;
                found.StateChanged += OnStateChanged;
            }

            if (PlayerController.Current is not { } player || _gameState == null)
                return;

            var x = player.transform.position.x;
            switch (_phase)
            {
                case Phase.Armed:
                    // Only between the lines: entering from the finish side never starts and wins at once.
                    if (Past(_startLine, x) >= 0f && Past(_finishLine, x) < 0f && _gameState.CurrentState == GameState.Playing && CanArm())
                        Begin(_gameState);
                    break;
                case Phase.Running:
                    if (_gameState.CurrentState != GameState.Chase)
                        return;
                    if (Past(_finishLine, x) >= 0f || FinishFlagSet())
                    {
                        End(true);
                        return;
                    }

                    Hints(x);
                    break;
            }
        }

        private bool FinishFlagSet() =>
            !string.IsNullOrEmpty(_finishFlag) && Services.TryGet<IWorldFlagsService>(out var flags) && flags.GetFlag(_finishFlag) != 0;

        /// <summary>Someone else took the game out of the chase (a load, a menu, the debug toggle).</summary>
        private void OnStateChanged(GameState state)
        {
            switch (_phase)
            {
                case Phase.Running when state is GameState.Playing or GameState.MainMenu or GameState.Dialogue or GameState.Cutscene:
                    End(false);
                    break;
                case Phase.Caught when state != GameState.GameOver:
                    AbortCaught(false);
                    break;
            }
        }

        /// <summary>
        /// F3-03: a scripted start (the collapsing room), without a start line. False if it cannot
        /// start now (already running or won, not in Playing, the tool missing).
        /// </summary>
        public bool StartNow()
        {
            if (_phase != Phase.Armed)
                return false;
            if (_gameState == null && Services.TryGet<IGameStateService>(out var found))
                _gameState = found;
            if (_gameState == null || _gameState.CurrentState != GameState.Playing || !CanArm())
                return false;
            _gameState.StateChanged -= OnStateChanged;
            _gameState.StateChanged += OnStateChanged;
            Begin(_gameState);
            return _phase == Phase.Running;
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
                camera.SetFocus(1f, new Vector2(_cameraLead * Direction, 0f));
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
                Mathf.Abs(_chaser.GapToPlayer) <= ChaseElastic.NearDistance(_settings, _tolerant))
            {
                _closeLineTimer = _closeLineCooldown;
                beatriz.Say(_closeLineKey, true);
            }

            if (_obstacleHintGiven)
                return;
            foreach (var obstacle in _obstacles)
            {
                if (obstacle == null || !obstacle.IsIdle || string.IsNullOrEmpty(obstacle.HintLineKey))
                    continue;
                var ahead = (obstacle.X - playerX) * Direction;
                if (ahead < 0f || ahead > _obstacleHintDistance)
                    continue;
                _obstacleHintGiven = true;
                beatriz.Say(obstacle.HintLineKey, true);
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
            _caughtCancel?.Dispose();
            _caughtCancel = CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);
            _ = CaughtAsync(_caughtCancel.Token);
        }

        private async Awaitable CaughtAsync(CancellationToken token)
        {
            _phase = Phase.Caught;
            _catchesThisRun++;

            var lineKey = _caughtLineKeys.Length > 0 ? _caughtLineKeys[0] : string.Empty;
            if (Services.TryGet<IWorldFlagsService>(out var flags))
            {
                lineKey = HotelCaught.NextLine(_caughtLineKeys, _lockedLineKey, _lockedLineFlag);
#if AURORA_DEV
                // Local telemetry for tuning (spec item 7): catches per chase, dev builds only.
                var count = flags.Increment(CaughtCountFlag);
                Debug.Log($"[ChaseSequence] '{_id}' caught (this run: {_catchesThisRun}, all time: {count}).");
#endif
            }

            _gameState?.SetState(GameState.GameOver);
            Play(_caughtClip);
            _caught?.Raise(lineKey);
            HotelCaught.Vibrate(VibrationKind.Caught);

            try
            {
                await Awaitable.WaitForSecondsAsync(_resetAtSeconds, token);
                if (_phase != Phase.Caught)
                    return;
                PutBack(true);
                await Awaitable.WaitForSecondsAsync(Mathf.Max(0f, _restartAtSeconds - _resetAtSeconds), token);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            if (_phase != Phase.Caught || _gameState == null || _gameState.CurrentState != GameState.GameOver)
                return;

            _phase = Phase.Running;
            _restarted?.Raise();
            _gameState.SetState(GameState.Chase);
            if (Services.TryGet<IHotelDirector>(out var director))
                director.Restarted();
            // The return lines are light, but they are Beatriz greeting him back, so they pass the chase's no-jokes filter.
            if (BeatrizController.Current is { } beatriz && _returnLineKeys.Length > 0)
                beatriz.Say(_returnLineKeys[(_catchesThisRun - 1) % _returnLineKeys.Length], true);
        }

        /// <summary>
        /// The caught screen was interrupted (a load, the chase being switched off or destroyed): lift the
        /// screen, stand the chase down and leave the game playable.
        /// </summary>
        private void AbortCaught(bool restoreState)
        {
            _caughtCancel?.Cancel();
            _restarted?.Raise();
            End(false);
            if (restoreState && _gameState != null && _gameState.CurrentState == GameState.GameOver)
                _gameState.SetState(GameState.Playing);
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
            _tolerant = ReadTolerant(); // read once per run, so the chaser and the hints agree

            if (PlayerController.Current is not { } player)
                return;
            if (warpPlayer && _restartPoint != null)
            {
                // Through the room service, so the camera moves to the restart room too.
                if (!Services.TryGet<IRoomTransitionService>(out var rooms) || !rooms.PlaceInstantly(_restartPoint.position))
                    player.WarpTo(_restartPoint.position);
            }

            if (_chaser != null)
            {
                Vector2 playerPosition = player.transform.position;
                _chaser.Begin(_settings, _tolerant, _obstacles, Direction,
                    new Vector2(playerPosition.x - Direction * _settings.StartBehind, _chaser.transform.position.y));
            }
        }

        private void End(bool won)
        {
            var wasRunning = _phase is Phase.Running or Phase.Caught;
            _phase = won ? Phase.Done : Phase.Armed;
            if (!wasRunning)
                return;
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
            Transform finishLine, ItemDefinition? requiredItem, string[] ownedFlags, Vector2? escapeDirection = null, string finishFlag = "")
        {
            _escapeDirection = escapeDirection ?? Vector2.right;
            _finishFlag = finishFlag;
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
