#nullable enable

using System;
using UnityEngine;

namespace Aurora.Narrative
{
    [Serializable]
    public sealed class DialogueCondition
    {
        public DialogueConditionType Type;

        [Tooltip("Flag key, item id or memory id, depending on the type.")]
        public string Key = string.Empty;

        [Tooltip("Only for the flag conditions.")]
        public int Value;
    }
}
