#nullable enable

using System.Collections.Generic;
using Aurora.Core;
using Aurora.Gameplay;
using Aurora.Narrative;
using UnityEngine;

namespace Aurora.Hotel
{
    /// <summary>
    /// The living hotel (F3-03, codespec §5.19): feeds <see cref="HotelDirectorLogic"/> with what
    /// Tomás is doing and, when an event of his room is due, triggers it. Holds its breath outside
    /// Playing (conversation, memory, chase, doors, caught), right after a room change or a load,
    /// and keeps danger away while he is hidden, busy with a tool or an enemy is suspicious nearby.
    /// One per wing (the sandbox has one). Also an INoiseListener: Tomás's noise raises the tension.
    /// </summary>
    public sealed class HotelDirector : MonoBehaviour, IHotelDirector, INoiseListener
    {
        private const float BubbleQuietSeconds = 2f;
        private const float EnemyCalmSecondsAfterAlert = 3f;
        private const float NearEnemyDistance = 8f;

        [Tooltip("Rooms (ids) where tension never passes 0.3: only ambient things happen there.")]
        [SerializeField] private string[] _calmRooms = System.Array.Empty<string>();
        [Tooltip("Dev: show the tension, cooldowns and last events on screen (AURORA_DEV only).")]
        [SerializeField] private bool _showOverlay;
        [Tooltip("Sandbox testing only: the tension builds this many times faster. 1 in a real wing.")]
        [SerializeField, Min(1f)] private float _tensionRiseScale = 1f;

        private readonly HotelDirectorLogic _logic = new();
        private readonly List<HotelEvent> _candidates = new();
        private readonly List<HotelEventKind> _kinds = new();
        private readonly List<HotelEventTuning> _tunings = new();
        private readonly HashSet<HotelEvent> _subscribed = new();
        private readonly Queue<string> _log = new();
        private NoiseSystem? _noise;
        private string _roomId = string.Empty;
        private float _bubbleQuiet;
        private float _sinceAlert = float.PositiveInfinity;
        private bool _wasRestoring;

        public float Tension => _logic.Tension;
        public HotelDirectorLogic Logic => _logic;

        private void Start() => Services.Register<IHotelDirector>(this);

        private void OnDestroy()
        {
            Services.Unregister<IHotelDirector>(this);
            _noise?.Unregister(this);
            foreach (var hotelEvent in _subscribed)
            {
                if (hotelEvent != null)
                    hotelEvent.Happened -= OnHappened;
            }
        }

        public Vector2 ListeningPosition => PlayerController.Current != null ? (Vector2)PlayerController.Current.transform.position : Vector2.zero;

        public void Hear(in Noise noise)
        {
            // Only Tomás's own noise (it starts at his feet).
            if (PlayerController.Current is { } player && ((Vector2)player.transform.position - noise.Position).sqrMagnitude < 1f)
                _logic.Noise(HotelDirectorLogic.NoiseAmount(noise.Kind));
        }

        private void Update()
        {
            if (_noise == null && Services.TryGet<NoiseSystem>(out var noiseSystem))
            {
                _noise = noiseSystem;
                noiseSystem.Register(this);
            }

            if (PlayerController.Current is not { } player)
                return;

            var input = ReadInput(player);
            TrackRoom(player);
            _logic.Tick(Time.deltaTime, input, _tensionRiseScale);
            if (!input.CanFire)
                return;

            GatherCandidates();
            var pick = _logic.Pick(_kinds, _tunings, input);
            if (pick >= 0)
                _candidates[pick].Trigger();
        }

        private HotelDirectorInput ReadInput(PlayerController player)
        {
            var allowed = HotelEvent.WorldAllowsStart();
            var restoring = Services.TryGet<ISaveService>(out var saves) && saves.IsRestoring;
            if (restoring)
                _wasRestoring = true;
            else if (_wasRestoring)
            {
                _wasRestoring = false;
                _logic.Loaded();
            }

            var busyWithTool = Services.TryGet<IInputService>(out var input) && input.CurrentContext == InputContext.Mechanism;

            if (Services.TryGet<AmbientLineQueue>(out var bubbles) && bubbles.Current != null)
                _bubbleQuiet = 0f;
            else
                _bubbleQuiet += Time.deltaTime;

            var suspicious = EnemySuspiciousNearby(player);
            var anyBusy = AnyEventBusy();
            return new HotelDirectorInput
            {
                CanFire = allowed && !anyBusy,
                DangerBlocked = player.IsHidden || busyWithTool || suspicious,
                BubblesQuiet = _bubbleQuiet >= BubbleQuietSeconds,
                Hidden = player.IsHidden,
                RevealingPast = LanternRevealing(player),
                CalmRoom = System.Array.IndexOf(_calmRooms, _roomId) >= 0
            };
        }

        private static bool LanternRevealing(PlayerController player) =>
            player.TryGetComponent<LanternController>(out var lantern) && lantern.IsRevealing;

        private bool EnemySuspiciousNearby(PlayerController player)
        {
            var any = false;
            var enemies = StealthEnemy.All;
            for (var i = 0; i < enemies.Count; i++)
            {
                var enemy = enemies[i];
                if (enemy == null || ((Vector2)enemy.transform.position - (Vector2)player.transform.position).sqrMagnitude > NearEnemyDistance * NearEnemyDistance)
                    continue;
                if (enemy.State == AwarenessState.Alert)
                    _sinceAlert = 0f;
                if (enemy.State != AwarenessState.Idle)
                    any = true;
            }

            _sinceAlert += Time.deltaTime;
            return any || _sinceAlert < EnemyCalmSecondsAfterAlert;
        }

        /// <summary>Only the events of Tomás's room hold the director back (not one armed elsewhere).</summary>
        private bool AnyEventBusy()
        {
            var events = HotelEvent.All;
            for (var i = 0; i < events.Count; i++)
            {
                if (events[i].IsBusy && events[i].RoomId == _roomId)
                    return true;
            }

            return false;
        }

        private void TrackRoom(PlayerController player)
        {
            var room = Room.FindAt(player.transform.position);
            var id = room != null ? room.Id : string.Empty;
            if (id == _roomId)
                return;
            _roomId = id;
            if (string.IsNullOrEmpty(id))
                return;
            var firstVisit = Services.TryGet<IWorldFlagsService>(out var flags) && flags.GetFlag(RoomFlags.Visited(id)) == 0;
            _logic.EnteredRoom(firstVisit);
        }

        private void GatherCandidates()
        {
            _candidates.Clear();
            _kinds.Clear();
            _tunings.Clear();
            var events = HotelEvent.All;
            for (var i = 0; i < events.Count; i++)
            {
                var hotelEvent = events[i];
                // Scripted events report themselves (RecordScripted): never counted twice.
                if (hotelEvent.Scripted)
                    continue;
                if (!_subscribed.Contains(hotelEvent))
                {
                    _subscribed.Add(hotelEvent);
                    hotelEvent.Happened += OnHappened;
                }

                if (hotelEvent.RoomId != _roomId || hotelEvent.Resting || !hotelEvent.CanTrigger)
                    continue;
                _candidates.Add(hotelEvent);
                _kinds.Add(hotelEvent.Kind);
                _tunings.Add(hotelEvent.Tuning);
            }
        }

        private void OnHappened(HotelEvent hotelEvent)
        {
            _logic.Record(hotelEvent.Kind, hotelEvent.Tuning);
            Log(hotelEvent.Kind.ToString());
        }

        public void RecordScripted(HotelEventKind kind, HotelEventTuning tuning)
        {
            _logic.Record(kind, tuning);
            Log($"{kind} (scripted)");
        }

        /// <summary>A chase restart or a caught screen: back to a low tension and a quiet moment.</summary>
        public void Restarted() => _logic.Restarted();

        public bool Force(HotelEventKind kind)
        {
            GatherCandidates();
            var events = HotelEvent.All;
            for (var i = 0; i < events.Count; i++)
            {
                var hotelEvent = events[i];
                if (hotelEvent.Kind != kind || hotelEvent.RoomId != _roomId || hotelEvent.IsBusy || hotelEvent.Scripted)
                    continue;
                if (!_subscribed.Contains(hotelEvent))
                {
                    _subscribed.Add(hotelEvent);
                    hotelEvent.Happened += OnHappened;
                }

                hotelEvent.Trigger();
                return true;
            }

            return false;
        }

        private void Log(string entry)
        {
            _log.Enqueue($"{_logic.Now:0}s {entry}");
            while (_log.Count > 5)
                _log.Dequeue();
        }

#if AURORA_DEV
        private void OnGUI()
        {
            if (!_showOverlay || !Application.isPlaying)
                return;
            GUI.Label(new Rect(10, 10, 420, 140),
                $"Hotel: tension {_logic.Tension:0.00}  global {_logic.GlobalCooldown:0}s  quiet {_logic.QuietFor:0}s  room {_roomId}\n" +
                string.Join("\n", _log));
        }
#endif

        /// <summary>Editor tooling only.</summary>
        public void Configure(string[] calmRooms, float tensionRiseScale = 1f, bool showOverlay = false)
        {
            _calmRooms = calmRooms;
            _tensionRiseScale = tensionRiseScale;
            _showOverlay = showOverlay;
        }
    }
}
