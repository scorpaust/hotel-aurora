#nullable enable

using System;
using System.Threading;
using Aurora.Core;
using Aurora.Gameplay;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Aurora.Hotel
{
    /// <summary>
    /// The frightened lift (F3-03). Its first ride is always the harmless one: called from the panel,
    /// the cabin trembles, the light wavers, the dial climbs and falls back — it refuses — and the
    /// doors open again. Only after that may the director arm the crushing one: once Tomás has stood
    /// inside a second with the doors open, the metal shrieks, the light goes cold, the doors close
    /// slowly (30 % over 1.5 s) then fast (the rest in 1 s). Out of the cabin by 2.5 s he is safe;
    /// still inside, one thud and the caught screen (the same as a chase), back at the restart point.
    /// Nothing of the cabin is seen closed and nothing heard but the thud.
    /// </summary>
    public sealed class FearfulLiftEvent : HotelEvent
    {
        [SerializeField] private string _id = "teste";
        [SerializeField] private Collider2D? _cabin;
        [SerializeField] private Transform? _doors;
        [SerializeField] private Vector2 _doorsOpenLocal;
        [SerializeField] private Vector2 _doorsClosedLocal;
        [SerializeField] private Transform? _cabinVisual;
        [SerializeField] private Transform? _dialPointer;
        [SerializeField] private Light2D? _light;
        [SerializeField] private Transform? _restartPoint;

        [Header("Timing")]
        [SerializeField] private float _insideBeforeStart = 1f;
        [SerializeField] private float _slowCloseSeconds = 1.5f;
        [SerializeField] private float _fastCloseSeconds = 1f;
        [SerializeField, Range(0f, 1f)] private float _slowCloseFraction = 0.3f;
        [SerializeField] private float _harmlessSeconds = 3f;

        [Header("Caught")]
        [SerializeField] private GameEventString? _caught;
        [SerializeField] private GameEvent? _restarted;
        [SerializeField] private string[] _caughtLineKeys = Array.Empty<string>();
        [SerializeField] private string _lockedLineKey = "hotel.caught.10";
        [SerializeField] private string _lockedLineFlag = "memoria.tomas.fragmento2";
        [SerializeField] private float _resetAtSeconds = 0.5f;
        [SerializeField] private float _restartAtSeconds = 2.3f;

        [Header("Sound")]
        [SerializeField] private AudioSource? _audio;
        [SerializeField] private AudioSource? _trembleLoop;
        [SerializeField] private AudioClip? _refuseClip;
        [SerializeField] private AudioClip? _warnClip;
        [SerializeField] private AudioClip? _crushClip;
        [SerializeField] private string[] _warningKeys = { "beatriz.event.elevator.01", "beatriz.event.elevator.02" };

        private float _inside;
        private Color _warmColor = Color.white;
        private float _warmIntensity = 1f;
        private bool _caughtRunning;
        private CancellationTokenSource? _cancel;
        private string? _scaredFlag;
        private float _calmUntil;

        public override HotelEventKind DefaultKind => HotelEventKind.FearfulLift;
        public string ScaredFlag => _scaredFlag ??= $"elevador.{_id}.assustado";
        public bool IsHarmlessRunning { get; private set; }
        public bool DoorsClosed { get; private set; }
        public bool CrushedHim { get; private set; }

        /// <summary>Only once its harmless first ride has taught what it does.</summary>
        public override bool CanTrigger =>
            _cabin != null && !IsHarmlessRunning && Time.time >= _calmUntil &&
            Services.TryGet<IWorldFlagsService>(out var flags) && flags.GetFlag(ScaredFlag) != 0;

        /// <summary>After its harmless ride it stays calm this long, so the lesson is never followed straight by the trap.</summary>
        public const float CalmAfterRideSeconds = 30f;

        private void Awake()
        {
            if (_light != null)
            {
                _warmColor = _light.color;
                _warmIntensity = _light.intensity;
            }

            SetDoors(0f);
        }

        protected override void OnDisable()
        {
            if (_caughtRunning)
                AbortCaught();
            base.OnDisable();
        }

        protected override void OnArmed() => _inside = 0f;

        protected override bool ShouldStartWhileArmed()
        {
            if (!PlayerInside(_cabin) || IsHarmlessRunning)
            {
                _inside = 0f;
                return false;
            }

            _inside += Time.deltaTime;
            return _inside >= _insideBeforeStart;
        }

        /// <summary>The panel inside the cabin: the harmless ride (it refuses the floor).</summary>
        public void Ride()
        {
            if (IsBusy || IsHarmlessRunning)
                return;
            _ = HarmlessAsync(destroyCancellationToken);
        }

        private async Awaitable HarmlessAsync(CancellationToken token)
        {
            IsHarmlessRunning = true;
            var refused = false;
            if (_trembleLoop != null)
                _trembleLoop.Play();
            ShakeCamera(0.05f, _harmlessSeconds);
            try
            {
                for (var t = 0f; t < _harmlessSeconds; t += Time.deltaTime)
                {
                    var phase = t / _harmlessSeconds;
                    // The dial climbs towards the next floor, then falls back: refused.
                    if (_dialPointer != null)
                        _dialPointer.localRotation = Quaternion.Euler(0f, 0f, 60f - 120f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, phase * 1.4f)) * 0.5f);
                    if (_cabinVisual != null && !ReduceCameraShake)
                        _cabinVisual.localPosition = new Vector3(Mathf.Sin(t * 47f) * 0.02f, Mathf.Sin(t * 31f) * 0.01f, 0f);
                    else if (_cabinVisual != null)
                        _cabinVisual.localPosition = new Vector3(Mathf.Sin(t * 9f) * 0.01f, 0f, 0f);
                    Waver(t);
                    if (!refused && phase >= 0.6f)
                    {
                        refused = true;
                        if (_audio != null && _refuseClip != null)
                            _audio.PlayOneShot(_refuseClip);
                    }
                    await Awaitable.NextFrameAsync(token);
                }
            }
            catch (OperationCanceledException)
            {
                return;
            }
            finally
            {
                if (_trembleLoop != null)
                    _trembleLoop.Stop();
                if (_cabinVisual != null)
                    _cabinVisual.localPosition = Vector3.zero;
                if (_light != null)
                {
                    _light.color = _warmColor;
                    _light.intensity = _warmIntensity;
                }

                IsHarmlessRunning = false;
                _calmUntil = Time.time + CalmAfterRideSeconds;
            }

            if (Services.TryGet<IWorldFlagsService>(out var flags))
                flags.SetFlag(ScaredFlag, 1);
        }

        /// <summary>The cabin light wavers at 2 Hz (never off; 60 %–100 % with reduce flashes, 30 %–100 % without).</summary>
        private void Waver(float t)
        {
            if (_light == null)
                return;
            var low = ReduceFlashes ? 0.6f : 0.3f;
            _light.intensity = _warmIntensity * Mathf.Lerp(low, 1f, 0.5f + 0.5f * Mathf.Cos(t * Mathf.PI * 4f));
        }

        protected override void OnBegin() => _ = CrushAsync(destroyCancellationToken);

        private async Awaitable CrushAsync(CancellationToken token)
        {
            CrushedHim = false;
            WarnFirstTimes(_warningKeys, "hotel.aviso.elevador");
            if (_audio != null && _warnClip != null)
                _audio.PlayOneShot(_warnClip);
            if (_light != null)
            {
                _light.color = new Color(0.62f, 0.77f, 0.78f); // cold (--aurora-ghost)
                _light.intensity = _warmIntensity * 0.5f;
            }

            try
            {
                for (var t = 0f; t < _slowCloseSeconds; t += Time.deltaTime)
                {
                    SetDoors(_slowCloseFraction * t / _slowCloseSeconds);
                    await Awaitable.NextFrameAsync(token);
                }

                HotelCaught.Vibrate(VibrationKind.LiftDoors);
                for (var t = 0f; t < _fastCloseSeconds; t += Time.deltaTime)
                {
                    SetDoors(Mathf.Lerp(_slowCloseFraction, 1f, t / _fastCloseSeconds));
                    await Awaitable.NextFrameAsync(token);
                }

                SetDoors(1f);
                if (_audio != null && _crushClip != null)
                    _audio.PlayOneShot(_crushClip);

                if (PlayerInside(_cabin))
                {
                    CrushedHim = true;
                    await CaughtAsync(token);
                }
                else
                {
                    await Awaitable.WaitForSecondsAsync(2f, token);
                }
            }
            catch (OperationCanceledException)
            {
                return;
            }
            finally
            {
                SetDoors(0f);
                if (_light != null)
                {
                    _light.color = _warmColor;
                    _light.intensity = _warmIntensity;
                }

                Finish();
            }
        }

        private async Awaitable CaughtAsync(CancellationToken token)
        {
            if (!Services.TryGet<IGameStateService>(out var gameState) || gameState.CurrentState != GameState.Playing)
                return;

            _caughtRunning = true;
            _cancel?.Dispose();
            _cancel = CancellationTokenSource.CreateLinkedTokenSource(token);
            var keys = _caughtLineKeys.Length > 0 ? _caughtLineKeys : HotelCaught.DefaultLines();
            var line = HotelCaught.NextLine(keys, _lockedLineKey, _lockedLineFlag);
            gameState.SetState(GameState.GameOver);
            _caught?.Raise(line);
            HotelCaught.Vibrate(VibrationKind.Caught);
            try
            {
                await Awaitable.WaitForSecondsAsync(_resetAtSeconds, _cancel.Token);
                if (!_caughtRunning || gameState.CurrentState != GameState.GameOver)
                {
                    Interrupted();
                    return;
                }
                SetDoors(0f);
                if (_restartPoint != null &&
                    (!Services.TryGet<IRoomTransitionService>(out var rooms) || !rooms.PlaceInstantly(_restartPoint.position)))
                    PlayerController.Current?.WarpTo(_restartPoint.position);
                await Awaitable.WaitForSecondsAsync(Mathf.Max(0f, _restartAtSeconds - _resetAtSeconds), _cancel.Token);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            if (!_caughtRunning || gameState.CurrentState != GameState.GameOver)
            {
                Interrupted();
                return;
            }

            _caughtRunning = false;
            _restarted?.Raise();
            gameState.SetState(GameState.Playing);
            if (Services.TryGet<IHotelDirector>(out var director))
                director.Restarted();
        }

        /// <summary>Something else left GameOver (a load, the main menu): lift the screen, never stuck.</summary>
        private void Interrupted()
        {
            if (!_caughtRunning)
                return;
            _caughtRunning = false;
            _restarted?.Raise();
        }

        /// <summary>Interrupted (unloaded, a load): lift the screen and leave the game playable.</summary>
        private void AbortCaught()
        {
            _caughtRunning = false;
            _cancel?.Cancel();
            _restarted?.Raise();
            if (Services.TryGet<IGameStateService>(out var gameState) && gameState.CurrentState == GameState.GameOver)
                gameState.SetState(GameState.Playing);
        }

        private void SetDoors(float closed01)
        {
            DoorsClosed = closed01 >= 0.999f;
            if (_doors != null)
                _doors.localPosition = Vector2.Lerp(_doorsOpenLocal, _doorsClosedLocal, Mathf.Clamp01(closed01));
        }

        /// <summary>Editor tooling and tests only.</summary>
        public void Configure(string id, Collider2D cabin, Transform? doors, Vector2 doorsOpenLocal, Vector2 doorsClosedLocal, Transform? restartPoint)
        {
            _id = id;
            _cabin = cabin;
            _doors = doors;
            _doorsOpenLocal = doorsOpenLocal;
            _doorsClosedLocal = doorsClosedLocal;
            _restartPoint = restartPoint;
        }

        /// <summary>Editor tooling only.</summary>
        public void ConfigureLook(Transform? cabinVisual, Transform? dialPointer, Light2D? light)
        {
            _cabinVisual = cabinVisual;
            _dialPointer = dialPointer;
            _light = light;
        }

        /// <summary>Editor tooling and tests only.</summary>
        public void ConfigureCaught(GameEventString? caught, GameEvent? restarted, string[] lineKeys)
        {
            _caught = caught;
            _restarted = restarted;
            _caughtLineKeys = lineKeys;
        }

        /// <summary>Editor tooling only.</summary>
        public void ConfigureSounds(AudioSource? audio, AudioSource? trembleLoop, AudioClip? refuse, AudioClip? warn, AudioClip? crush)
        {
            _audio = audio;
            _trembleLoop = trembleLoop;
            _refuseClip = refuse;
            _warnClip = warn;
            _crushClip = crush;
        }
    }
}
