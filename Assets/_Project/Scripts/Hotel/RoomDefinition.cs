#nullable enable

using Aurora.Audio;
using Aurora.Core;
using UnityEngine;

namespace Aurora.Hotel
{
    /// <summary>
    /// Shareable facts about a room: name, past layer, level flow (F1-10) and its place on the
    /// hotel plan (F2-03). Connections and spawn points live on the Room in the scene (F1-02).
    /// </summary>
    [CreateAssetMenu(menuName = "Aurora/Content/Room Definition", fileName = "SO_NewRoom")]
    public sealed class RoomDefinition : ScriptableObject, IContentDefinition, IPlanRoom
    {
        [SerializeField] private string _id = string.Empty;
        [SerializeField] private string _displayName = string.Empty;

        [Tooltip("Whether this room has a lantern past-layer to reveal (F1-04).")]
        [SerializeField] private bool _hasPastLayer;

        [SerializeField] private LevelFlowDefinition? _flow;

        [Header("Sound (F4-03); empty = silence")]
        [SerializeField] private MusicCueDefinition? _music;
        [SerializeField] private MusicCueDefinition? _ambience;

        [Header("Hotel plan (guest book)")]
        [SerializeField] private string _nameKey = string.Empty;
        [SerializeField] private int _floor;
        [Tooltip("0..1 on the sheet, origin top left. Zero size = not on the plan.")]
        [SerializeField] private Rect _planRect;

        public string Id => _id;
        public string DisplayName => _displayName;
        public bool HasPastLayer => _hasPastLayer;
        public LevelFlowDefinition? Flow => _flow;
        public MusicCueDefinition? Music => _music;
        public MusicCueDefinition? Ambience => _ambience;
        public string NameKey => _nameKey;
        public int Floor => _floor;
        public Rect PlanRect => _planRect;

        /// <summary>Editor-authoring helper — lets tooling set these private fields without SerializedObject.</summary>
        public void Configure(string id, string displayName)
        {
            _id = id;
            _displayName = displayName;
        }

        /// <summary>Editor tooling and tests only.</summary>
        public void ConfigureSound(MusicCueDefinition? music, MusicCueDefinition? ambience)
        {
            _music = music;
            _ambience = ambience;
        }

        /// <summary>Editor tooling and tests only.</summary>
        public void ConfigurePlan(string nameKey, int floor, Rect planRect)
        {
            _nameKey = nameKey;
            _floor = floor;
            _planRect = planRect;
        }
    }
}
