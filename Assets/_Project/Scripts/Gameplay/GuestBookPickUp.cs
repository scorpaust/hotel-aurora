#nullable enable

using Aurora.Core;
using UnityEngine;

namespace Aurora.Gameplay
{
    /// <summary>Something that goes into the guest book, such as a note from Tomás's father: unlocks the page and opens the book on it.</summary>
    public sealed class GuestBookPickUp : FlagCollectible
    {
        [SerializeField] private GuestBookEntry? _entry;

        [Tooltip("Raised with the entry's id; the guest book opens there.")]
        [SerializeField] private GameEventString? _openRequested;

        protected override string FlagKey => _entry != null ? _entry.UnlockFlag : string.Empty;

        protected override void Collect()
        {
            if (_entry == null || !Services.TryGet<IWorldFlagsService>(out var flags))
                return;

            flags.SetFlag(_entry.UnlockFlag, 1);
            if (_openRequested != null)
                _openRequested.Raise(_entry.Id);
        }

        /// <summary>Editor tooling and tests only.</summary>
        public void Configure(GuestBookEntry entry, GameEventString? openRequested)
        {
            _entry = entry;
            _openRequested = openRequested;
        }
    }
}
