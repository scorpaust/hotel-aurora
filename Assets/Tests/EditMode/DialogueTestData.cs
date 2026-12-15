#nullable enable

using Aurora.Narrative;
using UnityEngine;

namespace Aurora.Tests.EditMode
{
    /// <summary>Builds small conversations for the dialogue tests.</summary>
    internal static class DialogueTestData
    {
        public static DialogueGraph Graph(params DialogueNode[] nodes)
        {
            var graph = ScriptableObject.CreateInstance<DialogueGraph>();
            graph.Configure("test", nodes);
            return graph;
        }

        public static DialogueNode Line(string id, string next) =>
            new() { Id = id, SpeakerId = "a", LineKey = "key." + id, NextId = next };

        public static DialogueChoice Choice(string key, string next) => new() { TextKey = key, NextId = next };

        public static DialogueCondition Condition(DialogueConditionType type, string key, int value = 0) =>
            new() { Type = type, Key = key, Value = value };

        public static DialogueEffect SetFlag(string key, int value) =>
            new() { Type = DialogueEffectType.SetFlag, FlagKey = key, FlagValue = value };
    }
}
