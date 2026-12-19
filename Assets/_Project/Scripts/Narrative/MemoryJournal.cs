#nullable enable

using System;
using Aurora.Core;

namespace Aurora.Narrative
{
    /// <summary>
    /// Records recovered memories in the world flags and tells who wants to know (the HUD's
    /// polaroid). Registered in Services by NarrativeBootstrap.
    /// </summary>
    public sealed class MemoryJournal
    {
        private readonly IWorldFlagsService _flags;

        public MemoryJournal(IWorldFlagsService flags)
        {
            _flags = flags;
        }

        /// <summary>The memory and the position of the photograph just found.</summary>
        public event Action<MemoryDefinition, int>? FragmentRecovered;

        public event Action<MemoryDefinition>? Completed;

        public bool IsComplete(MemoryDefinition memory) => _flags.GetFlag(memory.CompleteFlag) > 0;

        /// <summary>False if he already had it.</summary>
        public bool Recover(MemoryDefinition memory, int fragment)
        {
            if (fragment < 0 || fragment >= memory.Fragments.Count)
                throw new ArgumentOutOfRangeException(nameof(fragment));

            var key = memory.FragmentFlag(fragment);
            if (_flags.GetFlag(key) > 0)
                return false;

            _flags.SetFlag(key, 1);
            FragmentRecovered?.Invoke(memory, fragment);

            if (!IsComplete(memory) && GuestBook.CountFragments(memory, _flags) == memory.Fragments.Count)
            {
                foreach (var flag in memory.FlagsWhenComplete)
                    _flags.SetFlag(flag, 1);
                _flags.SetFlag(memory.CompleteFlag, 1);
                Completed?.Invoke(memory);
            }

            return true;
        }
    }
}
