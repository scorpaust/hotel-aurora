#nullable enable

using System;
using System.Collections.Generic;
using Aurora.Core;
using Aurora.UI;
using NUnit.Framework;
using UnityEngine;

namespace Aurora.Tests.EditMode
{
    public class MenuLogicTests
    {
        [Test]
        public void Navigator_SkipsWhatIsNotThere_AndStaysPutAtTheEnd()
        {
            var available = new[] { true, false, true, false };
            Assert.AreEqual(2, MenuNavigator.Move(0, CardinalDirection.Down, 1, 4, i => available[i]));
            Assert.AreEqual(2, MenuNavigator.Move(2, CardinalDirection.Down, 1, 4, i => available[i]));
            Assert.AreEqual(0, MenuNavigator.Move(2, CardinalDirection.Up, 1, 4, i => available[i]));
            Assert.AreEqual(0, MenuNavigator.First(4, i => available[i]));
            Assert.AreEqual(-1, MenuNavigator.First(4, _ => false));
        }

        [Test]
        public void Navigator_FromATagWithNoDelete_ReachesBackBelow()
        {
            // Three tags, three deletes (only the first exists), back.
            var available = new[] { true, true, true, true, false, false, true };
            Assert.AreEqual(6, MenuNavigator.Move(1, CardinalDirection.Down, 3, 7, i => available[i]));
            Assert.AreEqual(3, MenuNavigator.Move(0, CardinalDirection.Down, 3, 7, i => available[i]));
        }

        [Test]
        public void Navigator_WithASaveOnlyInTheSecondSlot_NeverGetsStuckOnBack()
        {
            var available = new[] { false, true, false, false, true, false, true };
            Assert.AreEqual(4, MenuNavigator.Move(6, CardinalDirection.Up, 3, 7, i => available[i]));
            Assert.AreEqual(1, MenuNavigator.Move(4, CardinalDirection.Up, 3, 7, i => available[i]));
            Assert.AreEqual(1, MenuNavigator.Move(1, CardinalDirection.Left, 3, 7, i => available[i]));
        }

        [Test]
        public void LatestSlot_IsTheMostRecentSave()
        {
            ISaveService? before = Services.TryGet<ISaveService>(out var real) ? real : null;
            var saves = new FakeSaves();
            Services.Register<ISaveService>(saves);
            try
            {
                var flow = new GameFlowService(new RoomDestination("R", "S", "Scene"));
                Assert.AreEqual(0, flow.LatestSlot);
                saves.Slots[1] = "2026-12-20T10:00:00.0000000Z";
                saves.Slots[3] = "2026-12-22T09:00:00.0000000Z";
                Assert.AreEqual(3, flow.LatestSlot);
                saves.Slots[2] = "2026-12-22T09:00:01.0000000Z";
                Assert.AreEqual(2, flow.LatestSlot);
            }
            finally
            {
                Services.Unregister<ISaveService>(saves);
                if (before != null)
                    Services.Register(before);
            }
        }

        private sealed class FakeSaves : ISaveService
        {
            public readonly Dictionary<int, string> Slots = new();
            public int SlotCount => 3;
            public int ActiveSlot => 1;
            public bool IsRestoring => false;
            public RoomDestination LastCheckpoint => default;
            public event Action<int>? Saved { add { } remove { } }
            public event Action<int>? Loaded { add { } remove { } }
            public void SetActiveSlot(int slot) { }
            public bool HasSave(int slot) => Slots.ContainsKey(slot);
            public SaveSummary? GetSummary(int slot) => Slots.TryGetValue(slot, out var time) ? new SaveSummary(slot, time, "R", 0f) : null;
            public Awaitable<bool> SaveAsync(RoomDestination checkpoint) => throw new NotSupportedException();
            public Awaitable<bool> StartNewGameAsync(int slot, RoomDestination start) => throw new NotSupportedException();
            public Awaitable<bool> LoadAsync(int slot) => throw new NotSupportedException();
            public Awaitable<bool> ReloadLastCheckpointAsync() => throw new NotSupportedException();
            public Awaitable DeleteAsync(int slot) => throw new NotSupportedException();
        }
    }
}
