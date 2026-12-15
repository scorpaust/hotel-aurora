#nullable enable

using System.Collections.Generic;
using Aurora.Editor;
using Aurora.Narrative;
using NUnit.Framework;
using UnityEditor;
using static Aurora.Tests.EditMode.DialogueTestData;

namespace Aurora.Tests.EditMode
{
    public class DialogueGraphValidatorTests
    {
        private static List<string> Validate(params DialogueNode[] nodes) =>
            DialogueGraphValidator.Validate(Graph(nodes), key => !key.Contains("missing"), null);

        private static void AssertOnly(List<string> issues, string expected)
        {
            Assert.AreEqual(1, issues.Count, string.Join("\n", issues));
            StringAssert.Contains(expected, issues[0]);
        }

        [Test]
        public void GoodDialogue_HasNoIssues() =>
            Assert.IsEmpty(Validate(Line("a", "b"), Line("b", DialogueGraph.End)));

        [Test]
        public void MissingTextKey_IsReported()
        {
            var node = Line("a", DialogueGraph.End);
            node.LineKey = "missing.key";
            AssertOnly(Validate(node), "'missing.key'");
        }

        [Test]
        public void KeyThatIsNotInTheRealTable_IsReported()
        {
            var node = Line("a", DialogueGraph.End);
            node.LineKey = "dialogo.nao.existe";
            AssertOnly(DialogueGraphValidator.Validate(Graph(node), DialogueGraphValidator.TextExists, null), "'dialogo.nao.existe'");
        }

        [Test]
        public void DeadEnd_IsReported() => AssertOnly(Validate(Line("a", string.Empty)), "has no exit");

        [Test]
        public void LinkToUnknownNode_IsReported() => AssertOnly(Validate(Line("a", "nowhere")), "does not exist");

        [Test]
        public void UnreachableNode_IsReported() =>
            AssertOnly(Validate(Line("a", DialogueGraph.End), Line("b", DialogueGraph.End)), "never be reached");

        [Test]
        public void DuplicateId_IsReported() =>
            AssertOnly(Validate(Line("a", DialogueGraph.End), Line("a", DialogueGraph.End)), "duplicate node id");

        [Test]
        public void MoreThanFourChoices_IsReported()
        {
            var node = Line("a", string.Empty);
            for (var i = 0; i < 5; i++)
                node.Choices.Add(Choice("k", DialogueGraph.End));
            AssertOnly(Validate(node), "maximum is 4");
        }

        [Test]
        public void EveryDialogueInTheProject_IsValid()
        {
            var catalog = DialogueGraphValidator.LoadCatalog();
            var guids = AssetDatabase.FindAssets("t:DialogueGraph", new[] { "Assets" });
            Assert.IsNotEmpty(guids);
            foreach (var guid in guids)
            {
                var graph = AssetDatabase.LoadAssetAtPath<DialogueGraph>(AssetDatabase.GUIDToAssetPath(guid));
                var issues = DialogueGraphValidator.Validate(graph, DialogueGraphValidator.TextExists, catalog);
                Assert.IsEmpty(issues, graph.name + ": " + string.Join("\n", issues));
            }
        }
    }
}
