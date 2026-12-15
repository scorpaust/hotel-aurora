#nullable enable

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aurora.Narrative
{
    /// <summary>One line, optionally followed by choices.</summary>
    [Serializable]
    public sealed class DialogueNode
    {
        public string Id = string.Empty;

        [Tooltip("Id of a SpeakerDefinition.")]
        public string SpeakerId = string.Empty;

        [Tooltip("Key in the Gameplay String Table.")]
        public string LineKey = string.Empty;

        [Tooltip("Expression of the portrait, e.g. neutral, scared. Empty = neutral.")]
        public string PortraitVariant = string.Empty;

        [Tooltip("Node that follows, or 'end'. With choices, only used when this node's conditions fail.")]
        public string NextId = string.Empty;

        [Tooltip("Up to 4 (uispec.md §3.4).")]
        public List<DialogueChoice> Choices = new();

        [Tooltip("All must hold, or the node is skipped.")]
        public List<DialogueCondition> Conditions = new();

        [Tooltip("Run when the line is reached, even while skipping.")]
        public List<DialogueEffect> Effects = new();
    }
}
