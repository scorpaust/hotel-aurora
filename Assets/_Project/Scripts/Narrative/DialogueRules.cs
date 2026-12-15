#nullable enable

using System.Collections.Generic;
using Aurora.Core;
using UnityEngine;

namespace Aurora.Narrative
{
    /// <summary>Evaluates conditions and applies effects against the game's services.</summary>
    public sealed class DialogueRules
    {
        private readonly IWorldFlagsService _flags;
        private readonly IInventoryService? _inventory;

        public DialogueRules(IWorldFlagsService flags, IInventoryService? inventory)
        {
            _flags = flags;
            _inventory = inventory;
        }

        /// <summary>Set by the memories feature (F2-03) when a memory is recovered.</summary>
        public static string MemoryFlagKey(string memoryId) => $"memoria.{memoryId}.recuperada";

        public bool AllHold(IReadOnlyList<DialogueCondition> conditions)
        {
            for (var i = 0; i < conditions.Count; i++)
            {
                if (!Holds(conditions[i]))
                    return false;
            }

            return true;
        }

        public bool Holds(DialogueCondition condition) => condition.Type switch
        {
            DialogueConditionType.FlagEquals => _flags.GetFlag(condition.Key) == condition.Value,
            DialogueConditionType.FlagAtLeast => _flags.GetFlag(condition.Key) >= condition.Value,
            DialogueConditionType.HasItem => _inventory != null && _inventory.Has(condition.Key),
            DialogueConditionType.HasMemory => _flags.GetFlag(MemoryFlagKey(condition.Key)) > 0,
            _ => false
        };

        public void Apply(IReadOnlyList<DialogueEffect> effects)
        {
            for (var i = 0; i < effects.Count; i++)
                Apply(effects[i]);
        }

        public void RecordChoice(string flagKey, int value) => _flags.SetFlag(flagKey, value);

        private void Apply(DialogueEffect effect)
        {
            switch (effect.Type)
            {
                case DialogueEffectType.SetFlag:
                    _flags.SetFlag(effect.FlagKey, effect.FlagValue);
                    break;

                case DialogueEffectType.GiveItem:
                    if (effect.Item == null || _inventory == null)
                        Debug.LogWarning("[DialogueRules] GiveItem without an item or an inventory.");
                    else if (!_inventory.Has(effect.Item.Id) && !_inventory.AddItem(effect.Item))
                        Debug.LogWarning($"[DialogueRules] No room in the backpack for '{effect.Item.Id}'.");
                    break;

                case DialogueEffectType.RaiseEvent:
                    if (effect.Event != null)
                        effect.Event.Raise();
                    break;

                case DialogueEffectType.StartTimeline:
                    Debug.LogWarning("[DialogueRules] StartTimeline needs the CutscenePlayer (F4-04); ignored.");
                    break;
            }
        }
    }
}
