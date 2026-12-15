#nullable enable

using Aurora.Core;
using Aurora.Gameplay;
using NUnit.Framework;
using UnityEngine;
using Candidate = Aurora.Gameplay.HintSelector.Candidate;

namespace Aurora.Tests.EditMode
{
    public class BeatrizLogicTests
    {
        [Test]
        public void Hint_HighestPriorityThatApplies_InThisRoom()
        {
            var candidates = new[]
            {
                new Candidate("A", 1, true, 1f),
                new Candidate("A", 9, false, 1f), // already solved
                new Candidate("B", 9, true, 1f),  // another room
                new Candidate("A", 5, true, 8f)
            };
            Assert.AreEqual(3, HintSelector.SelectBest(candidates, "A"));
        }

        [Test]
        public void Hint_SamePriority_PicksTheNearest() =>
            Assert.AreEqual(1, HintSelector.SelectBest(new[] { new Candidate("A", 1, true, 5f), new Candidate("A", 1, true, 2f) }, "A"));

        [Test]
        public void Hint_NothingApplies_ReturnsMinusOne() =>
            Assert.AreEqual(-1, HintSelector.SelectBest(new[] { new Candidate("A", 1, false, 1f) }, "A"));

        [Test]
        public void Calls_RespectTheCooldown()
        {
            var calls = new HintCalls(20f);
            Assert.IsTrue(calls.TryCall("A", out _));
            calls.Tick(19f);
            Assert.IsFalse(calls.TryCall("A", out _));
            calls.Tick(1.1f);
            Assert.IsTrue(calls.TryCall("A", out _));
        }

        [Test]
        public void ThirdCallInTheSameRoom_IsExplicit_AndAnotherRoomStartsAgain()
        {
            var calls = new HintCalls(0f);
            calls.TryCall("A", out var first);
            calls.TryCall("A", out var second);
            calls.TryCall("A", out var third);
            calls.TryCall("B", out var elsewhere);
            Assert.AreEqual((false, false, true, false), (first, second, third, elsewhere));
        }

        [Test]
        public void BeamAvoidance_LeavesAClearPointAlone()
        {
            var beam = new LanternCone(Vector2.zero, Vector2.right, 20f, 5f);
            Assert.AreEqual(new Vector2(-1f, 0f), BeamAvoidance.FindClear(new Vector2(-1f, 0f), beam));
        }

        [Test]
        public void BeamAvoidance_MovesUpOutOfTheBeam()
        {
            var beam = new LanternCone(Vector2.zero, Vector2.right, 20f, 5f);
            var clear = BeamAvoidance.FindClear(new Vector2(1f, 0f), beam);
            Assert.IsFalse(beam.Contains(clear));
            Assert.AreEqual(1f, clear.x);
            Assert.Less(clear.y, 0.6f, "no further than needed");
        }
    }
}
