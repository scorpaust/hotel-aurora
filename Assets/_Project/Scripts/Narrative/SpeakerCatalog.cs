#nullable enable

using System.Collections.Generic;
using UnityEngine;

namespace Aurora.Narrative
{
    /// <summary>Every speaker, so dialogue nodes can refer to them by id.</summary>
    [CreateAssetMenu(menuName = "Aurora/Content/Speaker Catalog", fileName = "SO_SpeakerCatalog")]
    public sealed class SpeakerCatalog : ScriptableObject
    {
        [SerializeField] private List<SpeakerDefinition> _speakers = new();

        public IReadOnlyList<SpeakerDefinition> Speakers => _speakers;

        public SpeakerDefinition? Find(string id)
        {
            foreach (var speaker in _speakers)
            {
                if (speaker != null && speaker.Id == id)
                    return speaker;
            }

            return null;
        }

        /// <summary>Editor tooling and tests only.</summary>
        public void SetSpeakers(IEnumerable<SpeakerDefinition> speakers)
        {
            _speakers = new List<SpeakerDefinition>(speakers);
        }
    }
}
