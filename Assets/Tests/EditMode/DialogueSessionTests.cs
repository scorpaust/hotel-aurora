#nullable enable

using System.Text.RegularExpressions;
using Aurora.Core;
using Aurora.Narrative;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Aurora.Tests.EditMode.DialogueTestData;

namespace Aurora.Tests.EditMode
{
    public class DialogueSessionTests
    {
        private WorldFlagsService _flags = null!;
        private Inventory _inventory = null!;
        private DialogueRules _rules = null!;

        [SetUp]
        public void SetUp()
        {
            _flags = new WorldFlagsService();
            _inventory = new Inventory();
            _rules = new DialogueRules(_flags, _inventory);
        }

        private static ItemDefinition Item(string id)
        {
            var item = ScriptableObject.CreateInstance<ItemDefinition>();
            item.Configure(id, true, "n", "d", string.Empty);
            return item;
        }

        [TestCase(DialogueConditionType.FlagEquals, 2, 2, true)]
        [TestCase(DialogueConditionType.FlagEquals, 3, 2, false)]
        [TestCase(DialogueConditionType.FlagAtLeast, 3, 2, true)]
        [TestCase(DialogueConditionType.FlagAtLeast, 1, 2, false)]
        public void FlagConditions(DialogueConditionType type, int flag, int wanted, bool expected)
        {
            _flags.SetFlag("f", flag);
            Assert.AreEqual(expected, _rules.Holds(Condition(type, "f", wanted)));
        }

        [Test]
        public void HasItem_And_HasMemory()
        {
            var item = Condition(DialogueConditionType.HasItem, "key");
            var memory = Condition(DialogueConditionType.HasMemory, "quarto7");
            Assert.IsFalse(_rules.Holds(item));
            Assert.IsFalse(_rules.Holds(memory));

            _inventory.AddItem(Item("key"));
            _flags.SetFlag("memoria.quarto7.recuperada", 1);
            Assert.IsTrue(_rules.Holds(item));
            Assert.IsTrue(_rules.Holds(memory));
        }

        [Test]
        public void Effects_SetFlag_GiveItem_RaiseEvent()
        {
            var gameEvent = ScriptableObject.CreateInstance<GameEvent>();
            var raised = 0;
            gameEvent.Register(() => raised++);

            _rules.Apply(new[]
            {
                SetFlag("f", 3),
                new DialogueEffect { Type = DialogueEffectType.GiveItem, Item = Item("key") },
                new DialogueEffect { Type = DialogueEffectType.RaiseEvent, Event = gameEvent }
            });

            Assert.AreEqual(3, _flags.GetFlag("f"));
            Assert.IsTrue(_inventory.Has("key"));
            Assert.AreEqual(1, raised);
        }

        [Test]
        public void NodeWithFailedCondition_IsSkipped_AndItsEffectsDoNotRun()
        {
            var b = Line("b", "c");
            b.Conditions.Add(Condition(DialogueConditionType.FlagEquals, "f", 1));
            b.Effects.Add(SetFlag("wrong", 1));
            var session = new DialogueSession(Graph(Line("a", "b"), b, Line("c", DialogueGraph.End)), _rules);

            session.Advance();

            Assert.AreEqual("c", session.Current!.Id);
            Assert.AreEqual(0, _flags.GetFlag("wrong"));
            session.Advance();
            Assert.IsTrue(session.IsFinished);
        }

        [Test]
        public void Choosing_RecordsTheAuthoredPosition_EvenWithAHiddenChoice()
        {
            var a = Line("a", string.Empty);
            var hidden = Choice("k1", DialogueGraph.End);
            hidden.Conditions.Add(Condition(DialogueConditionType.HasItem, "nope"));
            var second = Choice("k2", "b");
            second.Effects.Add(SetFlag("tone", 5));
            a.Choices.Add(hidden);
            a.Choices.Add(second);
            var graph = Graph(a, Line("b", DialogueGraph.End));
            var session = new DialogueSession(graph, _rules);

            Assert.AreEqual(1, session.Choices.Count);
            session.Advance();
            Assert.AreEqual("a", session.Current!.Id, "a pending choice cannot be skipped by advancing");

            session.Choose(0);

            Assert.AreEqual("b", session.Current!.Id);
            Assert.AreEqual(5, _flags.GetFlag("tone"));
            Assert.AreEqual(2, _flags.GetFlag(graph.ChoiceFlagKey("a")));
        }

        [Test]
        public void Skip_StopsAtTheNextChoice_RunningTheEffectsInBetween()
        {
            var b = Line("b", "c");
            b.Effects.Add(SetFlag("seen", 1));
            var c = Line("c", string.Empty);
            c.Choices.Add(Choice("k", DialogueGraph.End));
            var session = new DialogueSession(Graph(Line("a", "b"), b, c), _rules);

            session.SkipToChoice();

            Assert.AreEqual("c", session.Current!.Id);
            Assert.AreEqual(1, _flags.GetFlag("seen"));
        }

        [Test]
        public void Skip_OnALoopWithoutChoices_EndsInsteadOfHanging()
        {
            var session = new DialogueSession(Graph(Line("a", "b"), Line("b", "a")), _rules);

            LogAssert.Expect(LogType.Error, new Regex("loops without a choice"));
            session.SkipToChoice();

            Assert.IsTrue(session.IsFinished);
        }
    }
}
