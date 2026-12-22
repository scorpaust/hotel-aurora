#nullable enable

using Aurora.Core;
using UnityEngine;

namespace Aurora.Hotel
{
    /// <summary>
    /// One living-hotel event (F3-03, codespec §5.4): its kind, how the director treats it, and
    /// whether it is scripted (the content fires it; the director never picks it).
    /// </summary>
    [CreateAssetMenu(menuName = "Aurora/Hotel/Hotel Event", fileName = "SO_HotelEvent_New")]
    public sealed class HotelEventDefinition : ScriptableObject, IContentDefinition
    {
        [SerializeField] private string _id = string.Empty;
        [SerializeField] private HotelEventKind _kind;
        [SerializeField] private HotelEventTuning _tuning = new();
        [Tooltip("Fired by the content (a puzzle, a room's exit), never by the director.")]
        [SerializeField] private bool _scripted;

        public string Id => _id;
        public HotelEventKind Kind => _kind;
        public HotelEventTuning Tuning => _tuning;
        public bool Scripted => _scripted;

        /// <summary>Editor tooling only.</summary>
        public void Configure(string id, HotelEventKind kind, HotelEventTuning tuning, bool scripted)
        {
            _id = id;
            _kind = kind;
            _tuning = tuning;
            _scripted = scripted;
        }
    }
}
