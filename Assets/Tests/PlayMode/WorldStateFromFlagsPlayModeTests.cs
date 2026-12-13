#nullable enable

using System.Collections;
using System.Collections.Generic;
using Aurora.Core;
using Aurora.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Aurora.Tests.PlayMode
{
    // F1-06: loading a save replaces every flag; pickups and mechanisms must follow, so the
    // world matches the save (criterion "estado idêntico").
    public class WorldStateFromFlagsPlayModeTests
    {
        private const string PickUpFlag = "test.f1_06.pickup";
        private const string MechanismFlag = "test.f1_06.mechanism";

        private IWorldFlagsService _flags = null!;
        private GameObject _pickUpObject = null!;
        private GameObject _mechanismObject = null!;
        private ItemDefinition _item = null!;

        [SetUp]
        public void SetUp()
        {
            if (!Services.TryGet(out _flags))
            {
                _flags = new WorldFlagsService();
                Services.Register(_flags);
            }

            _flags.ReplaceAll(new Dictionary<string, int>());

            _item = ScriptableObject.CreateInstance<ItemDefinition>();
            _item.Configure("test_item", false, "n", "d", string.Empty);

            _pickUpObject = new GameObject("TestPickUp");
            _pickUpObject.AddComponent<BoxCollider2D>().isTrigger = true;
            _pickUpObject.AddComponent<SpriteRenderer>();
            _pickUpObject.AddComponent<PickUp>().Configure(_item, PickUpFlag);

            _mechanismObject = new GameObject("TestMechanism");
            _mechanismObject.AddComponent<BoxCollider2D>().isTrigger = true;
            _mechanismObject.AddComponent<Mechanism>().Configure(null, new[] { new DisassembleStep(DisassembleInput.Confirm) }, MechanismFlag, null);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_pickUpObject);
            Object.Destroy(_mechanismObject);
            Object.Destroy(_item);
        }

        [UnityTest]
        public IEnumerator LoadingFlags_HidesAndRestoresPickUps()
        {
            yield return null;
            var pickUp = _pickUpObject.GetComponent<PickUp>();
            Assert.IsFalse(pickUp.IsCollected);

            _flags.ReplaceAll(new Dictionary<string, int> { [PickUpFlag] = 1 });
            Assert.IsTrue(pickUp.IsCollected);
            Assert.IsFalse(_pickUpObject.GetComponent<SpriteRenderer>().enabled);
            Assert.IsFalse(_pickUpObject.GetComponent<Collider2D>().enabled);

            // An older save where it was not picked up yet brings it back.
            _flags.ReplaceAll(new Dictionary<string, int>());
            Assert.IsFalse(pickUp.IsCollected);
            Assert.IsTrue(_pickUpObject.GetComponent<SpriteRenderer>().enabled);
        }

        [UnityTest]
        public IEnumerator LoadingFlags_OpensAndClosesMechanismVisualsOnce()
        {
            var mechanism = _mechanismObject.GetComponent<Mechanism>();
            var opened = 0;
            var closed = 0;
            mechanism.OnOpened.AddListener(() => opened++);
            mechanism.OnClosed.AddListener(() => closed++);
            yield return null;

            _flags.ReplaceAll(new Dictionary<string, int> { [MechanismFlag] = 1 });
            _flags.ReplaceAll(new Dictionary<string, int> { [MechanismFlag] = 1, ["other"] = 3 });
            Assert.IsTrue(mechanism.IsOpen);
            Assert.AreEqual(1, opened, "opened once, not again for unrelated flag changes");

            _flags.ReplaceAll(new Dictionary<string, int>());
            Assert.IsFalse(mechanism.IsOpen);
            Assert.AreEqual(1, closed);
        }
    }
}
