#nullable enable

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aurora.Narrative
{
    /// <summary>
    /// One run through a graph, without UI, input or game state (so it is testable on its own).
    /// </summary>
    public sealed class DialogueSession
    {
        private readonly DialogueGraph _graph;
        private readonly DialogueRules _rules;
        private readonly List<DialogueChoice> _choices = new();

        public DialogueSession(DialogueGraph graph, DialogueRules rules)
        {
            _graph = graph;
            _rules = rules;
            MoveTo(graph.StartNodeId);
        }

        /// <summary>Null once the conversation is over.</summary>
        public DialogueNode? Current { get; private set; }

        public bool IsFinished => Current == null;

        /// <summary>The choices on offer at the current node (conditions already applied).</summary>
        public IReadOnlyList<DialogueChoice> Choices => _choices;

        /// <summary>Moves on from a line. Ignored while a choice is pending.</summary>
        public void Advance()
        {
            if (Current != null && _choices.Count == 0)
                MoveTo(Current.NextId);
        }

        public void Choose(int index)
        {
            if (Current == null)
                return;
            if (index < 0 || index >= _choices.Count)
                throw new ArgumentOutOfRangeException(nameof(index));

            var choice = _choices[index];
            // Position in the authored list, not among the visible ones: a hidden choice must
            // not change what the flag means.
            _rules.RecordChoice(_graph.ChoiceFlagKey(Current.Id), Current.Choices.IndexOf(choice) + 1);
            _rules.Apply(choice.Effects);
            MoveTo(choice.NextId);
        }

        /// <summary>Jumps to the next choice or to the end. Effects of the lines in between still run.</summary>
        public void SkipToChoice()
        {
            // A conversation that loops without ever offering a choice must not hang the game.
            for (var steps = 0; Current != null && _choices.Count == 0; steps++)
            {
                if (steps > _graph.Nodes.Count)
                {
                    Debug.LogError($"[DialogueSession] '{_graph.Id}' loops without a choice; ended.");
                    Finish();
                    return;
                }

                MoveTo(Current.NextId);
            }
        }

        private void MoveTo(string nodeId)
        {
            for (var steps = 0; steps <= _graph.Nodes.Count; steps++)
            {
                if (string.IsNullOrEmpty(nodeId) || nodeId == DialogueGraph.End)
                {
                    Finish();
                    return;
                }

                var node = _graph.Find(nodeId);
                if (node == null)
                {
                    Debug.LogError($"[DialogueSession] '{_graph.Id}' has no node '{nodeId}'; ended.");
                    Finish();
                    return;
                }

                if (_rules.AllHold(node.Conditions))
                {
                    Enter(node);
                    return;
                }

                nodeId = node.NextId;
            }

            Debug.LogError($"[DialogueSession] '{_graph.Id}' loops through nodes whose conditions all fail; ended.");
            Finish();
        }

        private void Enter(DialogueNode node)
        {
            Current = node;
            _rules.Apply(node.Effects);

            _choices.Clear();
            foreach (var choice in node.Choices)
            {
                if (_rules.AllHold(choice.Conditions))
                    _choices.Add(choice);
            }
        }

        private void Finish()
        {
            Current = null;
            _choices.Clear();
        }
    }
}
