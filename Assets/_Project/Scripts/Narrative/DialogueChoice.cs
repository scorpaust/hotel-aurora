#nullable enable

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aurora.Narrative
{
    /// <summary>
    /// An answer. Its position in the node's list is recorded in a flag, so never reorder the
    /// choices of a conversation that has shipped: append instead.
    /// </summary>
    [Serializable]
    public sealed class DialogueChoice
    {
        public string TextKey = string.Empty;

        [Tooltip("Node that follows, or 'end'.")]
        public string NextId = string.Empty;

        [Tooltip("All must hold, or the choice is not offered.")]
        public List<DialogueCondition> Conditions = new();

        public List<DialogueEffect> Effects = new();
    }
}
