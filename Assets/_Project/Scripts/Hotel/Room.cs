#nullable enable

using System.Collections.Generic;
using Aurora.Audio;
using Aurora.Core;
using Aurora.Gameplay;
using UnityEngine;

namespace Aurora.Hotel
{
    /// <summary>
    /// A room in-scene: wraps a RoomDefinition, exposes its camera-confiner bounds
    /// and named spawn points, and registers itself by id so RoomConnection/
    /// RoomTransitionController can resolve destinations (see F1-02 spec item 1).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class Room : MonoBehaviour
    {
        private static readonly Dictionary<string, Room> RegistryById = new();

        [SerializeField] private RoomDefinition? _definition;
        [SerializeField] private Collider2D? _bounds;
        [Tooltip("F3-01: units visible on each side of Tomás while he is here; 0 = the camera's default. In stealth rooms, at least the enemies' sight + 0.5, so nobody is seen from off screen.")]
        [SerializeField] private float _minVisibleHalfWidth;

        private string? _visitedFlag;

        public string Id => _definition != null ? _definition.Id : string.Empty;
        public RoomDefinition? Definition => _definition;
        public Collider2D? Bounds => _bounds;

        public float MinVisibleHalfWidth => _minVisibleHalfWidth;

        /// <summary>Editor tooling only.</summary>
        public void SetMinVisibleHalfWidth(float halfWidth) => _minVisibleHalfWidth = halfWidth;

        /// <summary>
        /// Editor-authoring helper — lets tooling set these private fields without
        /// SerializedObject. Re-registers under the new Id: callers that invoke this
        /// right after AddComponent&lt;Room&gt;() (where OnEnable already ran with no
        /// definition set) still end up correctly registered.
        /// </summary>

        public void Configure(RoomDefinition definition, Collider2D bounds)
        {
            Unregister();
            _definition = definition;
            _bounds = bounds;

            if (isActiveAndEnabled)
                Register();
        }

        public static bool TryGetById(string id, out Room room)
        {
            if (RegistryById.TryGetValue(id, out var found))
            {
                room = found;
                return true;
            }

            room = null!;
            return false;
        }

        /// <summary>The loaded room whose bounds contain the point, if any.</summary>
        public static Room? FindAt(Vector2 point)
        {
            foreach (var room in RegistryById.Values)
            {
                if (room._bounds != null && room._bounds.OverlapPoint(point))
                    return room;
            }

            return null;
        }

        private void OnEnable() => Register();

        // Stay, not Enter: the flags service may not exist yet on the first frame, and a loaded
        // save can replace every flag while he is standing here. Costs one lookup per step.
        private void OnTriggerStay2D(Collider2D other)
        {
            if (string.IsNullOrEmpty(Id) || !Services.TryGet<IWorldFlagsService>(out var flags) ||
                PlayerController.Current == null || other.gameObject != PlayerController.Current.gameObject)
                return;

            _visitedFlag ??= RoomFlags.Visited(Id);
            if (flags.GetFlag(_visitedFlag) == 0)
                flags.SetFlag(_visitedFlag, 1);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (PlayerController.Current == null || other.gameObject != PlayerController.Current.gameObject)
                return;
            if (Services.TryGet<ICameraDirector>(out var camera))
                camera.SetRoomMinHalfWidth(_minVisibleHalfWidth);
            if (_definition != null && Services.TryGet<AudioDirector>(out var audio))
                audio.EnterRoom(_definition.Music, _definition.Ambience);
        }

        private void OnDisable() => Unregister();

        private void Register()
        {
            if (!string.IsNullOrEmpty(Id))
                RegistryById[Id] = this;
        }

        private void Unregister()
        {
            if (!string.IsNullOrEmpty(Id) && RegistryById.TryGetValue(Id, out var room) && room == this)
                RegistryById.Remove(Id);
        }

        /// <summary>
        /// Scans children live rather than caching in Awake — Configure() and a
        /// RoomSpawnPoint child can be added in either order by authoring code, and
        /// this is only ever called at transition time, never per-frame.
        /// </summary>
        public bool TryGetSpawnPoint(string spawnId, out RoomSpawnPoint spawnPoint)
        {
            foreach (var candidate in GetComponentsInChildren<RoomSpawnPoint>(includeInactive: true))
            {
                if (candidate.Id == spawnId)
                {
                    spawnPoint = candidate;
                    return true;
                }
            }

            spawnPoint = null!;
            return false;
        }
    }
}
