#nullable enable

using System;
using Aurora.Core;
using UnityEngine;

namespace Aurora.Narrative
{
    /// <summary>Only the fields of the chosen type are used.</summary>
    [Serializable]
    public sealed class DialogueEffect
    {
        public DialogueEffectType Type;

        [Header("SetFlag")]
        public string FlagKey = string.Empty;
        public int FlagValue = 1;

        [Header("GiveItem")]
        public ItemDefinition? Item;

        [Header("RaiseEvent")]
        public GameEvent? Event;

        [Header("StartTimeline")]
        public CutsceneDefinition? Cutscene;
    }
}
