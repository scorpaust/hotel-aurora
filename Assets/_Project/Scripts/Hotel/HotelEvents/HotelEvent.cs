#nullable enable

using System;
using System.Collections.Generic;
using Aurora.Core;
using Aurora.Gameplay;
using UnityEngine;

namespace Aurora.Hotel
{
    /// <summary>
    /// Base of a living-hotel event placed in a room (F3-03). The director <see cref="Trigger"/>s it:
    /// an ambient event plays at once; a dangerous one is only armed and starts when Tomás walks
    /// into its spot (<see cref="ArmSeconds"/> or it stands down without costing anything), so
    /// danger never comes where he cannot see the warning. It reports <see cref="Happened"/> once it
    /// really starts. Comfort options (reduce flashes / camera shake) are read when it starts.
    /// </summary>
    public abstract class HotelEvent : MonoBehaviour
    {
        public const float ArmSeconds = 20f;

        /// <summary>After standing down unused, it stays out of the director's choice this long.</summary>
        public const float DisarmedRestSeconds = 30f;

        private static readonly List<HotelEvent> Active = new();
        private HotelEventTuning? _defaultTuning;
        private string? _roomId;
        private float _armedUntil = -1f;
        private float _restUntil = -1f;

        [SerializeField] private HotelEventDefinition? _definition;

        /// <summary>Raised when the event really starts (not when it is armed).</summary>
        public event Action<HotelEvent>? Happened;

        public static IReadOnlyList<HotelEvent> All => Active;

        public abstract HotelEventKind DefaultKind { get; }
        public HotelEventKind Kind => _definition != null ? _definition.Kind : DefaultKind;
        public HotelEventTuning Tuning => _definition != null ? _definition.Tuning : _defaultTuning ??= HotelEventTuning.DefaultFor(DefaultKind);
        public virtual bool Scripted => _definition != null && _definition.Scripted;
        public bool IsArmed => _armedUntil >= 0f;
        public bool IsRunning { get; protected set; }
        public bool IsBusy => IsArmed || IsRunning;

        /// <summary>The room it lives in (looked up once, by position).</summary>
        public string RoomId
        {
            get
            {
                if (string.IsNullOrEmpty(_roomId))
                    _roomId = Room.FindAt(transform.position)?.Id; // not cached while the room is not registered yet
                return _roomId ?? string.Empty;
            }
        }

        /// <summary>Stood down unused a moment ago: let the room's other events have their turn.</summary>
        public bool Resting => Time.time < _restUntil;

        /// <summary>
        /// Whether anything may start now: Playing, no memory scene, no load restoring. An armed
        /// danger waits through a conversation or a memory instead of starting in the middle of it.
        /// </summary>
        public static bool WorldAllowsStart()
        {
            if (!Services.TryGet<IGameStateService>(out var gameState) || gameState.CurrentState != GameState.Playing)
                return false;
            if (Services.TryGet<ISaveService>(out var saves) && saves.IsRestoring)
                return false;
            var scenes = MemoryScene.All;
            for (var i = 0; i < scenes.Count; i++)
            {
                if (scenes[i] != null && scenes[i].IsPlaying)
                    return false;
            }

            return true;
        }

        protected static bool ReduceFlashes => Services.TryGet<ISettingsService>(out var s) && s.ReduceFlashes;
        protected static bool ReduceCameraShake => Services.TryGet<ISettingsService>(out var s) && s.ReduceCameraShake;

        protected virtual void OnEnable() => Active.Add(this);

        protected virtual void OnDisable()
        {
            Active.Remove(this);
            _armedUntil = -1f;
        }

        /// <summary>The director (or the dev menu) wants it now.</summary>
        public void Trigger()
        {
            if (IsBusy)
                return;
            if (Tuning.Dangerous)
            {
                _armedUntil = Time.time + ArmSeconds;
                OnArmed();
            }
            else
            {
                Begin();
            }
        }

        /// <summary>Whether it can happen at all right now (its own preconditions).</summary>
        public virtual bool CanTrigger => true;

        protected virtual void OnArmed()
        {
        }

        protected virtual void Update()
        {
            if (!IsArmed)
                return;
            if (Time.time > _armedUntil)
            {
                _armedUntil = -1f; // nobody came: stand down, costs nothing, rests a while
                _restUntil = Time.time + DisarmedRestSeconds;
                OnDisarmed();
                return;
            }

            if (WorldAllowsStart() && ShouldStartWhileArmed())
            {
                _armedUntil = -1f;
                Begin();
            }
        }

        protected virtual void OnDisarmed()
        {
        }

        /// <summary>Armed and dangerous: Tomás is where the warning can be seen.</summary>
        protected virtual bool ShouldStartWhileArmed() => true;

        /// <summary>Starts it and tells the director.</summary>
        protected void Begin()
        {
            IsRunning = true;
            Happened?.Invoke(this);
            OnBegin();
        }

        protected abstract void OnBegin();

        /// <summary>Called by the event when it is over.</summary>
        protected void Finish() => IsRunning = false;

        /// <summary>
        /// Beatriz warns the first times only (each key once, in order, counted by a flag): after
        /// that the world's own signs are enough.
        /// </summary>
        protected static void WarnFirstTimes(string[] keys, string countFlag)
        {
            if (keys.Length == 0 || !Services.TryGet<IWorldFlagsService>(out var flags))
                return;
            var shown = flags.GetFlag(countFlag);
            if (shown >= keys.Length)
                return;
            flags.SetFlag(countFlag, shown + 1);
            BeatrizController.Current?.Say(keys[shown], true);
        }

        protected static void ShakeCamera(float amplitude, float seconds)
        {
            if (!ReduceCameraShake && Services.TryGet<ICameraDirector>(out var camera))
                camera.Shake(amplitude, seconds);
        }

        protected static bool PlayerInside(Collider2D? zone) =>
            zone != null && PlayerController.Current is { } player && zone.OverlapPoint(player.transform.position);

        /// <summary>Editor tooling only.</summary>
        public void SetDefinition(HotelEventDefinition? definition) => _definition = definition;
    }
}
