#nullable enable

using Aurora.Core;
using Aurora.Narrative;
using UnityEngine;

namespace Aurora.Gameplay
{
    /// <summary>A torn photograph: one fragment of a memory.</summary>
    public sealed class MemoryFragmentPickUp : FlagCollectible
    {
        [SerializeField] private MemoryDefinition? _memory;

        [Tooltip("Position in the memory's list, from 0.")]
        [SerializeField] private int _fragment;

        protected override string FlagKey => _memory != null ? _memory.FragmentFlag(_fragment) : string.Empty;

        protected override void Collect()
        {
            if (_memory != null && Services.TryGet<MemoryJournal>(out var journal))
                journal.Recover(_memory, _fragment);
        }

        /// <summary>Editor tooling and tests only.</summary>
        public void Configure(MemoryDefinition memory, int fragment)
        {
            _memory = memory;
            _fragment = fragment;
        }
    }
}
