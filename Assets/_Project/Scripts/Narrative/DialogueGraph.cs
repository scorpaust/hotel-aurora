#nullable enable

using System.Collections.Generic;
using Aurora.Core;
using UnityEngine;

namespace Aurora.Narrative
{
    /// <summary>
    /// A conversation (F2-01): a list of nodes linked by id. A node whose conditions fail is
    /// skipped and the conversation follows its Next, so conditional lines are just chained.
    /// Every exit must be explicit: <see cref="End"/> finishes the conversation, an empty one is
    /// a mistake the validator reports.
    /// </summary>
    [CreateAssetMenu(menuName = "Aurora/Content/Dialogue Graph", fileName = "SO_NewDialogueGraph")]
    public sealed class DialogueGraph : ScriptableObject, IContentDefinition
    {
        /// <summary>Use as NextId to finish the conversation.</summary>
        public const string End = "end";

        [SerializeField] private string _id = string.Empty;

        [Tooltip("Empty = the first node of the list.")]
        [SerializeField] private string _startNodeId = string.Empty;

        [SerializeField] private List<DialogueNode> _nodes = new();

        public string Id => _id;
        public IReadOnlyList<DialogueNode> Nodes => _nodes;

        public string StartNodeId =>
            !string.IsNullOrEmpty(_startNodeId) ? _startNodeId : _nodes.Count > 0 ? _nodes[0].Id : string.Empty;

        public DialogueNode? Find(string nodeId)
        {
            foreach (var node in _nodes)
            {
                if (node.Id == nodeId)
                    return node;
            }

            return null;
        }

        /// <summary>Flag that records which choice was taken at a node (1-based; 0 = never answered).</summary>
        public string ChoiceFlagKey(string nodeId) => $"dialogo.{_id}.{nodeId}";

        /// <summary>Editor tooling and tests only.</summary>
        public void Configure(string id, IEnumerable<DialogueNode> nodes, string startNodeId = "")
        {
            _id = id;
            _startNodeId = startNodeId;
            _nodes = new List<DialogueNode>(nodes);
        }
    }
}
