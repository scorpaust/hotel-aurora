#nullable enable

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aurora.UI
{
    /// <summary>What the credits say (F4-06): titles and sentences by text key, names and licences as they are.</summary>
    [CreateAssetMenu(menuName = "Aurora/Credits", fileName = "SO_Credits")]
    public sealed class CreditsDefinition : ScriptableObject
    {
        [Serializable]
        public struct Section
        {
            [Tooltip("Text key.")]
            public string TitleKey;

            [Tooltip("Proper names, never translated.")]
            public string[] Names;

            [Tooltip("Text keys, under the names.")]
            public string[] NoteKeys;

            [Tooltip("Licence notices, word for word.")]
            [TextArea(3, 20)]
            public string Legal;
        }

        [Tooltip("Pixels per second at 1080p.")]
        [SerializeField, Min(1f)] private float _speed = 45f;
        [SerializeField] private Section[] _sections = Array.Empty<Section>();

        [Tooltip("Read apart from the credits.")]
        [SerializeField] private Section[] _licences = Array.Empty<Section>();

        public float Speed => _speed;
        public IReadOnlyList<Section> Sections => _sections;
        public IReadOnlyList<Section> Licences => _licences;

        /// <summary>Editor tooling only.</summary>
        public void Configure(Section[] sections, Section[] licences)
        {
            _sections = sections;
            _licences = licences;
        }
    }
}
