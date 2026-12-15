#nullable enable

using System;
using System.Collections.Generic;
using Aurora.Core;
using UnityEngine;

namespace Aurora.Narrative
{
    /// <summary>Someone who can speak in a conversation or a balloon: name and portraits.</summary>
    [CreateAssetMenu(menuName = "Aurora/Content/Speaker Definition", fileName = "SO_Speaker_New")]
    public sealed class SpeakerDefinition : ScriptableObject, IContentDefinition
    {
        public const string NeutralVariant = "neutral";

        [Serializable]
        public struct Portrait
        {
            public string Variant;
            public Sprite? Sprite;
        }

        [SerializeField] private string _id = string.Empty;
        [SerializeField] private string _nameKey = string.Empty;

        [Tooltip("Empty for voices without a face (telephone, reception bell).")]
        [SerializeField] private List<Portrait> _portraits = new();

        public string Id => _id;
        public string NameKey => _nameKey;
        public IReadOnlyList<Portrait> Portraits => _portraits;

        public bool HasVariant(string variant)
        {
            foreach (var portrait in _portraits)
            {
                if (portrait.Variant == variant)
                    return true;
            }

            return false;
        }

        /// <summary>The requested expression, or the neutral one if it does not exist.</summary>
        public Sprite? GetPortrait(string variant)
        {
            Sprite? neutral = null;
            foreach (var portrait in _portraits)
            {
                if (!string.IsNullOrEmpty(variant) && portrait.Variant == variant)
                    return portrait.Sprite;
                if (portrait.Variant == NeutralVariant)
                    neutral = portrait.Sprite;
            }

            return neutral;
        }

        /// <summary>Editor tooling and tests only.</summary>
        public void Configure(string id, string nameKey, IEnumerable<Portrait> portraits)
        {
            _id = id;
            _nameKey = nameKey;
            _portraits = new List<Portrait>(portraits);
        }
    }
}
