#nullable enable

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aurora.Core
{
    /// <summary>
    /// The list of known world flags (codespec.md §5.5). "Aurora/Generate Flag Keys" turns it
    /// into FlagKeys.cs so gameplay code uses constants instead of typing the strings.
    /// </summary>
    [CreateAssetMenu(menuName = "Aurora/Content/Flag Registry", fileName = "SO_FlagRegistry")]
    public sealed class FlagRegistry : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            [Tooltip("`ala.objeto.estado`, e.g. quartos.governanta.libertada")]
            public string Key;

            [TextArea] public string Description;
        }

        [SerializeField] private List<Entry> _entries = new();

        public IReadOnlyList<Entry> Entries => _entries;

        /// <summary>Editor tooling only.</summary>
        public void SetEntries(IEnumerable<Entry> entries)
        {
            _entries = new List<Entry>(entries);
        }
    }
}
