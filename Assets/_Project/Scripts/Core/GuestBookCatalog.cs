#nullable enable

using System.Collections.Generic;
using UnityEngine;

namespace Aurora.Core
{
    /// <summary>Everything the guest book can show, in page order.</summary>
    [CreateAssetMenu(menuName = "Aurora/Content/Guest Book Catalog", fileName = "SO_GuestBookCatalog")]
    public sealed class GuestBookCatalog : ScriptableObject
    {
        [SerializeField] private List<MemoryDefinition> _memories = new();
        [SerializeField] private List<GuestBookEntry> _entries = new();

        [Tooltip("Room definitions (anything implementing IPlanRoom).")]
        [SerializeField] private List<ScriptableObject> _rooms = new();

        public IReadOnlyList<MemoryDefinition> Memories => _memories;
        public IReadOnlyList<GuestBookEntry> Entries => _entries;

        public IEnumerable<IPlanRoom> PlanRooms
        {
            get
            {
                foreach (var asset in _rooms)
                {
                    if (asset is IPlanRoom room && room.PlanRect.width > 0f)
                        yield return room;
                }
            }
        }

        /// <summary>Editor tooling and tests only.</summary>
        public void Configure(IEnumerable<MemoryDefinition> memories, IEnumerable<GuestBookEntry> entries, IEnumerable<ScriptableObject> rooms)
        {
            _memories = new List<MemoryDefinition>(memories);
            _entries = new List<GuestBookEntry>(entries);
            _rooms = new List<ScriptableObject>(rooms);
        }
    }
}
