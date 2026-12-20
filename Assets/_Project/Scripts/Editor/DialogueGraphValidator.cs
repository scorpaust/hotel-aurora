#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using Aurora.Narrative;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;

namespace Aurora.Editor
{
    /// <summary>
    /// "Aurora/Validate Dialogues" (F2-01 spec item 6): dead ends, links to nodes that do not
    /// exist, repeated ids, unreachable nodes, unknown speakers/portraits and missing texts.
    /// Validate() is pure so it can be tested and reused by the Inspector.
    /// </summary>
    public static class DialogueGraphValidator
    {
        private const int MaxChoices = 4; // uispec.md §3.4

        [MenuItem("Aurora/Validate Dialogues")]
        public static void ValidateMenuItem()
        {
            var catalog = LoadCatalog();
            var issueCount = 0;
            var graphCount = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:DialogueGraph", new[] { "Assets" }))
            {
                var graph = AssetDatabase.LoadAssetAtPath<DialogueGraph>(AssetDatabase.GUIDToAssetPath(guid));
                graphCount++;
                foreach (var issue in Validate(graph, TextExists, catalog))
                {
                    issueCount++;
                    Debug.LogError($"[Aurora/Validate Dialogues] {graph.name}: {issue}", graph);
                }
            }

            if (issueCount == 0)
                Debug.Log($"[Aurora/Validate Dialogues] {graphCount} dialogue(s) checked, no issues.");
        }

        public static SpeakerCatalog? LoadCatalog()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:SpeakerCatalog", new[] { "Assets" }))
                return AssetDatabase.LoadAssetAtPath<SpeakerCatalog>(AssetDatabase.GUIDToAssetPath(guid));
            return null;
        }

        /// <summary>The Portuguese text of a key, or null if any language lacks it.</summary>
        public static string? FindText(string key)
        {
            if (string.IsNullOrEmpty(key))
                return null;

            foreach (var collection in LocalizationEditorSettings.GetStringTableCollections())
            {
                if (collection.SharedData.GetEntry(key) == null)
                    continue;

                var texts = collection.StringTables.Select(t => t.GetEntry(key)?.Value).ToList();
                return texts.Any(string.IsNullOrWhiteSpace) ? null : collection.StringTables
                    .First(t => t.LocaleIdentifier.Code == Aurora.UI.LocalizationService.SourceLocale).GetEntry(key).Value;
            }

            return null;
        }

        public static bool TextExists(string key) => FindText(key) != null;

        public static List<string> Validate(DialogueGraph graph, Func<string, bool> textExists, SpeakerCatalog? speakers)
        {
            var issues = new List<string>();
            if (string.IsNullOrWhiteSpace(graph.Id))
                issues.Add("the dialogue has no id.");
            if (graph.Nodes.Count == 0)
            {
                issues.Add("the dialogue has no nodes.");
                return issues;
            }

            var ids = new HashSet<string>();
            foreach (var node in graph.Nodes)
            {
                if (string.IsNullOrWhiteSpace(node.Id))
                    issues.Add("a node has no id.");
                else if (node.Id == DialogueGraph.End)
                    issues.Add($"'{DialogueGraph.End}' is reserved and cannot be a node id.");
                else if (!ids.Add(node.Id))
                    issues.Add($"duplicate node id '{node.Id}'.");
            }

            if (!ids.Contains(graph.StartNodeId))
                issues.Add($"the start node '{graph.StartNodeId}' does not exist.");

            foreach (var node in graph.Nodes)
                ValidateNode(node, ids, textExists, speakers, issues);

            var reachable = FindReachable(graph);
            foreach (var id in ids)
            {
                if (!reachable.Contains(id))
                    issues.Add($"node '{id}' can never be reached.");
            }

            return issues;
        }

        private static void ValidateNode(DialogueNode node, HashSet<string> ids, Func<string, bool> textExists,
            SpeakerCatalog? speakers, List<string> issues)
        {
            var name = $"node '{node.Id}'";
            CheckText(node.LineKey, name, textExists, issues);

            if (speakers != null)
            {
                var speaker = speakers.Find(node.SpeakerId);
                if (speaker == null)
                    issues.Add($"{name} has an unknown speaker '{node.SpeakerId}'.");
                else if (!string.IsNullOrEmpty(node.PortraitVariant) && !speaker.HasVariant(node.PortraitVariant))
                    issues.Add($"{name} asks for the portrait '{node.PortraitVariant}', which '{speaker.Id}' does not have.");
            }

            CheckConditions(node.Conditions, name, issues);
            CheckEffects(node.Effects, name, issues);

            // Next is also where a node with choices goes when its conditions fail.
            if (node.Choices.Count == 0 || node.Conditions.Count > 0 || !string.IsNullOrEmpty(node.NextId))
                CheckLink(node.NextId, name, ids, issues);

            if (node.Choices.Count > MaxChoices)
                issues.Add($"{name} has {node.Choices.Count} choices; the maximum is {MaxChoices}.");

            var alwaysOffered = 0;
            for (var i = 0; i < node.Choices.Count; i++)
            {
                var choice = node.Choices[i];
                var choiceName = $"{name}, choice {i + 1}";
                CheckText(choice.TextKey, choiceName, textExists, issues);
                CheckLink(choice.NextId, choiceName, ids, issues);
                CheckConditions(choice.Conditions, choiceName, issues);
                CheckEffects(choice.Effects, choiceName, issues);
                if (choice.Conditions.Count == 0)
                    alwaysOffered++;
            }

            if (node.Choices.Count > 0 && alwaysOffered == 0 && string.IsNullOrEmpty(node.NextId))
                issues.Add($"{name} may end up with no choice to offer: leave one without conditions or set its Next.");
        }

        private static void CheckText(string key, string name, Func<string, bool> textExists, List<string> issues)
        {
            if (string.IsNullOrWhiteSpace(key))
                issues.Add($"{name} has no text key.");
            else if (!textExists(key))
                issues.Add($"{name} uses the text key '{key}', which is missing from the String Table.");
        }

        private static void CheckLink(string target, string name, HashSet<string> ids, List<string> issues)
        {
            if (string.IsNullOrEmpty(target))
                issues.Add($"{name} has no exit (use '{DialogueGraph.End}' to finish).");
            else if (target != DialogueGraph.End && !ids.Contains(target))
                issues.Add($"{name} leads to '{target}', which does not exist.");
        }

        private static void CheckConditions(List<DialogueCondition> conditions, string name, List<string> issues)
        {
            foreach (var condition in conditions)
            {
                if (string.IsNullOrWhiteSpace(condition.Key))
                    issues.Add($"{name} has a {condition.Type} condition without a key.");
            }
        }

        private static void CheckEffects(List<DialogueEffect> effects, string name, List<string> issues)
        {
            foreach (var effect in effects)
            {
                var missing = effect.Type switch
                {
                    DialogueEffectType.SetFlag => string.IsNullOrWhiteSpace(effect.FlagKey),
                    DialogueEffectType.GiveItem => effect.Item == null,
                    DialogueEffectType.RaiseEvent => effect.Event == null,
                    DialogueEffectType.StartTimeline => effect.Cutscene == null,
                    _ => false
                };
                if (missing)
                    issues.Add($"{name} has an incomplete {effect.Type} effect.");
            }
        }

        private static HashSet<string> FindReachable(DialogueGraph graph)
        {
            var reachable = new HashSet<string>();
            var pending = new Stack<string>();
            pending.Push(graph.StartNodeId);
            while (pending.Count > 0)
            {
                var node = graph.Find(pending.Pop());
                if (node == null || !reachable.Add(node.Id))
                    continue;

                pending.Push(node.NextId);
                foreach (var choice in node.Choices)
                    pending.Push(choice.NextId);
            }

            return reachable;
        }
    }
}
