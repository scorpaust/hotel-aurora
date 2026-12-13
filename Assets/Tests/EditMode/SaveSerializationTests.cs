#nullable enable

using System.Collections.Generic;
using Aurora.Persistence;
using NUnit.Framework;

namespace Aurora.Tests.EditMode
{
    // F1-06 "Testes": SaveData round-trip and migrations.
    public class SaveSerializationTests
    {
        private static SaveData Sample() => new()
        {
            Slot = 2,
            TimestampUtc = "2026-12-13T10:00:00.0000000Z",
            SceneName = "SCN_PrototypeSandbox",
            RoomId = "ToolRoom",
            SpawnId = "Spawn_Tool",
            InventoryItems = new List<string> { "screwdriver", "pliers", "brass_key" },
            ActiveToolId = "pliers",
            Memories = new List<string> { "memoria.rececao" },
            Flags = new Dictionary<string, int> { ["sandbox.f1_05.panel.open"] = 1, ["rececao.sino.toques"] = 3 },
            BeatrizPosition = new[] { 1.5f, -2f },
            PlayTimeSeconds = 754.5f
        };

        [Test]
        public void RoundTrip_KeepsEveryField()
        {
            var json = SaveSerializer.ToJson(Sample());

            Assert.IsTrue(SaveSerializer.TryReadSave(json, out var read));

            var expected = Sample();
            Assert.AreEqual(SaveData.CurrentVersion, read.SaveVersion);
            Assert.AreEqual(expected.Slot, read.Slot);
            Assert.AreEqual(expected.TimestampUtc, read.TimestampUtc);
            Assert.AreEqual(expected.SceneName, read.SceneName);
            Assert.AreEqual(expected.RoomId, read.RoomId);
            Assert.AreEqual(expected.SpawnId, read.SpawnId);
            CollectionAssert.AreEqual(expected.InventoryItems, read.InventoryItems);
            Assert.AreEqual(expected.ActiveToolId, read.ActiveToolId);
            CollectionAssert.AreEqual(expected.Memories, read.Memories);
            CollectionAssert.AreEquivalent(expected.Flags, read.Flags);
            CollectionAssert.AreEqual(expected.BeatrizPosition, read.BeatrizPosition);
            Assert.AreEqual(expected.PlayTimeSeconds, read.PlayTimeSeconds, 0.001f);
        }

        [Test]
        public void Migration_V0ToV1_ConvertsPlayTimeMinutesToSeconds()
        {
            // A v0 file: no SaveVersion, play time in whole minutes.
            const string v0 = "{ \"Slot\": 1, \"RoomId\": \"RoomA\", \"SpawnId\": \"Spawn_A\", \"PlayTimeMinutes\": 12 }";

            Assert.IsTrue(SaveSerializer.TryReadSave(v0, out var read));

            Assert.AreEqual(1, read.SaveVersion);
            Assert.AreEqual(720f, read.PlayTimeSeconds, 0.001f);
            Assert.AreEqual("RoomA", read.RoomId);
        }

        [Test]
        public void Migrator_ReportsTheVersionItStartedFrom()
        {
            var json = Newtonsoft.Json.Linq.JObject.Parse("{ \"PlayTimeMinutes\": 1 }");

            Assert.IsTrue(SaveMigrator.TryMigrate(json, out var from));

            Assert.AreEqual(0, from);
            Assert.AreEqual(1, (int)json["SaveVersion"]!);
        }

        [Test]
        public void NewerThanThisBuild_IsRejected()
        {
            Assert.IsFalse(SaveSerializer.TryReadSave("{ \"SaveVersion\": 99 }", out _));
        }

        [TestCase("")]
        [TestCase("not json at all")]
        [TestCase("{ \"Slot\": ")]
        [TestCase("[1, 2, 3]")]
        public void Malformed_ReturnsFalse_NeverThrows(string json)
        {
            Assert.IsFalse(SaveSerializer.TryReadSave(json, out _));
        }
    }
}
