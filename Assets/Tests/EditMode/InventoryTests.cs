#nullable enable

using System.Collections.Generic;
using Aurora.Core;
using NUnit.Framework;
using UnityEngine;

namespace Aurora.Tests.EditMode
{
    // F1-05 "Testes": Inventory limits and events.
    public class InventoryTests
    {
        private readonly List<ItemDefinition> _created = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var item in _created)
                Object.DestroyImmediate(item);
            _created.Clear();
        }

        private ItemDefinition Tool(string id) => Make(id, true);
        private ItemDefinition KeyItem(string id) => Make(id, false);

        private ItemDefinition Make(string id, bool isTool)
        {
            var item = ScriptableObject.CreateInstance<ItemDefinition>();
            item.Configure(id, isTool, $"item.{id}.name", $"item.{id}.description", $"tool.missing.{id}");
            _created.Add(item);
            return item;
        }

        [Test]
        public void AddItem_FirstTool_IsEquippedAutomatically()
        {
            var inventory = new Inventory();
            ItemDefinition? equipped = null;
            inventory.ToolEquipped += t => equipped = t;

            var screwdriver = Tool("screwdriver");
            Assert.IsTrue(inventory.AddItem(screwdriver));

            Assert.AreSame(screwdriver, inventory.ActiveTool);
            Assert.AreSame(screwdriver, equipped);
        }

        [Test]
        public void AddItem_SecondTool_DoesNotChangeActiveTool()
        {
            var inventory = new Inventory();
            var screwdriver = Tool("screwdriver");
            inventory.AddItem(screwdriver);

            inventory.AddItem(Tool("pliers"));

            Assert.AreSame(screwdriver, inventory.ActiveTool);
            Assert.AreEqual(2, inventory.Tools.Count);
        }

        [Test]
        public void AddItem_RaisesItemAdded_BeforeToolEquipped()
        {
            var inventory = new Inventory();
            var order = new List<string>();
            inventory.ItemAdded += _ => order.Add("added");
            inventory.ToolEquipped += _ => order.Add("equipped");

            inventory.AddItem(Tool("screwdriver"));

            CollectionAssert.AreEqual(new[] { "added", "equipped" }, order);
        }

        [Test]
        public void AddItem_Duplicate_IsRefusedWithoutEvent()
        {
            var inventory = new Inventory();
            var count = 0;
            inventory.ItemAdded += _ => count++;

            inventory.AddItem(Tool("screwdriver"));
            Assert.IsFalse(inventory.AddItem(Tool("screwdriver")));

            Assert.AreEqual(1, count);
            Assert.AreEqual(1, inventory.Tools.Count);
        }

        [Test]
        public void AddItem_ToolSlotsFull_RefusesSeventhTool()
        {
            var inventory = new Inventory();
            for (var i = 0; i < Inventory.DefaultMaxTools; i++)
                Assert.IsTrue(inventory.AddItem(Tool($"tool{i}")));

            Assert.IsFalse(inventory.AddItem(Tool("one_too_many")));
            Assert.AreEqual(Inventory.DefaultMaxTools, inventory.Tools.Count);
            Assert.IsFalse(inventory.Has("one_too_many"));
        }

        [Test]
        public void AddItem_KeyItems_AreUnlimitedAndNeverEquipped()
        {
            var inventory = new Inventory();
            for (var i = 0; i < Inventory.DefaultMaxTools; i++)
                inventory.AddItem(Tool($"tool{i}"));

            for (var i = 0; i < 20; i++)
                Assert.IsTrue(inventory.AddItem(KeyItem($"key{i}")));

            Assert.AreEqual(20, inventory.KeyItems.Count);
            Assert.AreEqual("tool0", inventory.ActiveTool!.Id);
        }

        [Test]
        public void Has_ComparesById_NotByAssetReference()
        {
            var inventory = new Inventory();
            inventory.AddItem(Tool("pliers"));

            Assert.IsTrue(inventory.Has("pliers"));
            Assert.IsFalse(inventory.Has("screwdriver"));
        }

        [Test]
        public void Equip_ToolNotOwned_IsRefused()
        {
            var inventory = new Inventory();
            inventory.AddItem(Tool("screwdriver"));

            Assert.IsFalse(inventory.Equip(Tool("pliers")));
            Assert.AreEqual("screwdriver", inventory.ActiveTool!.Id);
        }

        [Test]
        public void Equip_KeyItem_IsRefused()
        {
            var inventory = new Inventory();
            var key = KeyItem("brass_key");
            inventory.AddItem(key);

            Assert.IsFalse(inventory.Equip(key));
            Assert.IsNull(inventory.ActiveTool);
        }

        [Test]
        public void Equip_AlreadyActive_DoesNotRaiseAgain()
        {
            var inventory = new Inventory();
            var screwdriver = Tool("screwdriver");
            inventory.AddItem(screwdriver);
            var count = 0;
            inventory.ToolEquipped += _ => count++;

            Assert.IsTrue(inventory.Equip(screwdriver));

            Assert.AreEqual(0, count);
        }

        [Test]
        public void CycleTool_WrapsAroundBothWays()
        {
            var inventory = new Inventory();
            inventory.AddItem(Tool("a"));
            inventory.AddItem(Tool("b"));
            inventory.AddItem(Tool("c"));

            inventory.CycleTool(1);
            Assert.AreEqual("b", inventory.ActiveTool!.Id);
            inventory.CycleTool(1);
            inventory.CycleTool(1);
            Assert.AreEqual("a", inventory.ActiveTool!.Id);
            inventory.CycleTool(-1);
            Assert.AreEqual("c", inventory.ActiveTool!.Id);
        }

        [Test]
        public void CycleTool_WithSingleToolOrNone_RaisesNothing()
        {
            var inventory = new Inventory();
            var count = 0;
            inventory.ToolEquipped += _ => count++;

            inventory.CycleTool(1);
            inventory.AddItem(Tool("only"));
            count = 0;
            inventory.CycleTool(1);
            inventory.CycleTool(-1);

            Assert.AreEqual(0, count);
            Assert.AreEqual("only", inventory.ActiveTool!.Id);
        }

        [Test]
        public void Clear_EmptiesEverything_AndReportsNoActiveTool()
        {
            var inventory = new Inventory();
            inventory.AddItem(Tool("screwdriver"));
            inventory.AddItem(KeyItem("brass_key"));
            ItemDefinition? equipped = Tool("sentinel");
            inventory.ToolEquipped += t => equipped = t;

            inventory.Clear();

            Assert.AreEqual(0, inventory.Tools.Count);
            Assert.AreEqual(0, inventory.KeyItems.Count);
            Assert.IsNull(inventory.ActiveTool);
            Assert.IsNull(equipped);
        }
    }
}
