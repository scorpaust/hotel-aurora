#nullable enable

using Aurora.Narrative;
using UnityEditor;

namespace Aurora.Editor
{
    /// <summary>
    /// Simple Inspector for a conversation: what is wrong with it, the script as it reads in
    /// Portuguese, then the editable fields.
    /// </summary>
    [CustomEditor(typeof(DialogueGraph))]
    public sealed class DialogueGraphEditor : UnityEditor.Editor
    {
        private bool _showScript = true;

        public override void OnInspectorGUI()
        {
            var graph = (DialogueGraph)target;
            var issues = DialogueGraphValidator.Validate(graph, DialogueGraphValidator.TextExists, DialogueGraphValidator.LoadCatalog());

            if (issues.Count == 0)
                EditorGUILayout.HelpBox("No issues.", MessageType.Info);
            else
                EditorGUILayout.HelpBox(string.Join("\n", issues), MessageType.Error);

            _showScript = EditorGUILayout.Foldout(_showScript, "Script", true);
            if (_showScript)
            {
                foreach (var node in graph.Nodes)
                    DrawNode(node);
            }

            EditorGUILayout.Space();
            DrawDefaultInspector();
        }

        private static void DrawNode(DialogueNode node)
        {
            var condition = node.Conditions.Count > 0 ? "  (conditional)" : string.Empty;
            EditorGUILayout.LabelField($"{node.Id}  ·  {node.SpeakerId}{condition}", EditorStyles.boldLabel);
            using (new EditorGUI.IndentLevelScope())
            {
                EditorGUILayout.LabelField(TextOf(node.LineKey), EditorStyles.wordWrappedLabel);
                foreach (var choice in node.Choices)
                    EditorGUILayout.LabelField($"•  {TextOf(choice.TextKey)}  →  {choice.NextId}", EditorStyles.wordWrappedLabel);
                if (node.Choices.Count == 0)
                    EditorGUILayout.LabelField($"→  {node.NextId}", EditorStyles.miniLabel);
            }
        }

        private static string TextOf(string key) => DialogueGraphValidator.FindText(key) ?? $"[{key}]";
    }
}
