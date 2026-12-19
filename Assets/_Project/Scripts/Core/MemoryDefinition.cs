#nullable enable

using System.Collections.Generic;
using UnityEngine;

namespace Aurora.Core
{
    /// <summary>
    /// A recoverable memory (F2-03): 1 to 5 photographs found one by one. Nothing is stored
    /// here: what has been recovered lives in world flags, whose keys this class defines.
    /// Append fragments, never reorder them, once a memory has shipped: flags use the position.
    /// </summary>
    [CreateAssetMenu(menuName = "Aurora/Content/Memory Definition", fileName = "SO_Memory_New")]
    public sealed class MemoryDefinition : ScriptableObject, IContentDefinition
    {
        [SerializeField] private string _id = string.Empty;
        [SerializeField] private string _wing = string.Empty;
        [SerializeField] private MemoryKind _kind;
        [SerializeField] private string _titleKey = string.Empty;
        [SerializeField] private List<MemoryFragment> _fragments = new();

        [Tooltip("Set to 1 when the memory is complete, besides its own flag.")]
        [SerializeField] private List<string> _flagsWhenComplete = new();

        public string Id => _id;
        public string Wing => _wing;
        public MemoryKind Kind => _kind;
        public string TitleKey => _titleKey;
        public IReadOnlyList<MemoryFragment> Fragments => _fragments;
        public IReadOnlyList<string> FlagsWhenComplete => _flagsWhenComplete;

        public string FragmentFlag(int index) => $"memoria.{_id}.fragmento{index + 1}";
        public string CompleteFlag => CompleteFlagOf(_id);

        /// <summary>Its scene in the past has been played to the end.</summary>
        public string SeenFlag => $"memoria.{_id}.vista";

        /// <summary>Also what the dialogue condition HasMemory reads.</summary>
        public static string CompleteFlagOf(string memoryId) => $"memoria.{memoryId}.recuperada";

        /// <summary>Editor tooling and tests only.</summary>
        public void Configure(string id, string wing, MemoryKind kind, string titleKey, IEnumerable<MemoryFragment> fragments, params string[] flagsWhenComplete)
        {
            _id = id;
            _wing = wing;
            _kind = kind;
            _titleKey = titleKey;
            _fragments = new List<MemoryFragment>(fragments);
            _flagsWhenComplete = new List<string>(flagsWhenComplete);
        }
    }
}
