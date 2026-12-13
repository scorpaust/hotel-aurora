#nullable enable

using System.Collections;
using Aurora.Core;
using Aurora.Gameplay;
using Aurora.Input;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;

namespace Aurora.Tests.PlayMode
{
    // F1-05 "Testes": the full mechanism, with and without the tool, driven by real
    // (simulated) keyboard input through PlayerInteractor and the Mechanism action map.
    public class MechanismPlayModeTests : InputTestFixture
    {
        private const string PrefabPath = "Assets/_Project/Prefabs/Characters/PFB_TomasPreview.prefab";
        private const string FlagKey = "test.f1_05.panel.open";

        private Keyboard _keyboard = null!;
        private GameObject _tomas = null!;
        private GameObject _panelObject = null!;
        private Mechanism _mechanism = null!;
        private ItemDefinition _screwdriver = null!;
        private GameEventString _thought = null!;
        private Inventory _inventory = null!;
        private IInputService _input = null!;
        private TestInputScope? _inputScope;
        private string? _lastThought;

        public override void Setup()
        {
            base.Setup();

            _keyboard = InputSystem.AddDevice<Keyboard>();
            _inputScope = TestInputScope.Push();
            _input = _inputScope.Service;
            _inventory = new Inventory();
            Services.Register<IInventoryService>(_inventory);

            Services.TryGet<IWorldFlagsService>(out var flags);
            flags.SetFlag(FlagKey, 0);

            _screwdriver = ScriptableObject.CreateInstance<ItemDefinition>();
            _screwdriver.Configure("screwdriver", true, "item.screwdriver.name", "item.screwdriver.description", "tool.missing.screwdriver");

            _thought = ScriptableObject.CreateInstance<GameEventString>();
            _lastThought = null;
            _thought.Register(OnThought);

            _tomas = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));

            _panelObject = new GameObject("TestPanel");
            _panelObject.transform.position = _tomas.transform.position + new Vector3(0.5f, 0f, 0f);
            var collider = _panelObject.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = new Vector2(0.5f, 1.6f);

            _mechanism = _panelObject.AddComponent<Mechanism>();
            _mechanism.Configure(_screwdriver, new[]
            {
                new DisassembleStep(DisassembleInput.Left, 2),
                new DisassembleStep(DisassembleInput.Confirm)
            }, FlagKey, _thought);
        }

        public override void TearDown()
        {
            _thought.Unregister(OnThought);
            if (_panelObject != null)
                Object.Destroy(_panelObject);
            if (_tomas != null)
                Object.Destroy(_tomas);
            Object.Destroy(_screwdriver);
            Object.Destroy(_thought);
            _inputScope?.Dispose();

            base.TearDown();
        }

        private void OnThought(string key) => _lastThought = key;

        private IEnumerator Tap(ButtonControl key)
        {
            Press(key);
            yield return null;
            Release(key);
            yield return null;
        }

        private static IEnumerator WaitForRetarget()
        {
            // PlayerInteractor re-targets at 10 Hz.
            for (var i = 0; i < 10; i++)
                yield return null;
        }

        [UnityTest]
        public IEnumerator WithoutTool_CommentsAndDoesNotOpen()
        {
            yield return WaitForRetarget();

            yield return Tap(_keyboard.eKey);

            Assert.AreEqual("tool.missing.screwdriver", _lastThought);
            Assert.IsFalse(_mechanism.IsRunning);
            Assert.AreEqual(InputContext.Gameplay, _input.CurrentContext);
            Assert.AreEqual(0, Services.Get<IWorldFlagsService>().GetFlag(FlagKey));
        }

        [UnityTest]
        public IEnumerator WithTool_SequenceOpensPanel_AndTomasStandsStill()
        {
            _inventory.AddItem(_screwdriver);
            yield return WaitForRetarget();

            yield return Tap(_keyboard.eKey);
            Assert.IsTrue(_mechanism.IsRunning, "having the screwdriver starts the sequence");
            Assert.AreEqual(InputContext.Mechanism, _input.CurrentContext);
            Assert.AreSame(_screwdriver, _inventory.ActiveTool);

            var startX = _tomas.transform.position.x;

            yield return Tap(_keyboard.aKey);
            yield return Tap(_keyboard.dKey); // wrong: restarts step 0 only
            Assert.AreEqual(0, _mechanism.Sequence!.CurrentStepIndex);
            Assert.AreEqual(0, _mechanism.Sequence.CurrentStepPresses);

            yield return Tap(_keyboard.aKey);
            yield return Tap(_keyboard.aKey);
            Assert.AreEqual(1, _mechanism.Sequence.CurrentStepIndex);
            Assert.AreEqual(startX, _tomas.transform.position.x, 0.0001f, "A/D must not walk Tomas mid-sequence");

            yield return Tap(_keyboard.eKey);

            Assert.IsFalse(_mechanism.IsRunning);
            Assert.IsTrue(_mechanism.IsOpen);
            Assert.AreEqual(1, Services.Get<IWorldFlagsService>().GetFlag(FlagKey));
            Assert.AreEqual(InputContext.Gameplay, _input.CurrentContext);
            Assert.IsNull(_lastThought);
        }

        [UnityTest]
        public IEnumerator Cancel_LeavesPanelClosed_AndRestoresGameplay()
        {
            _inventory.AddItem(_screwdriver);
            yield return WaitForRetarget();

            yield return Tap(_keyboard.eKey);
            yield return Tap(_keyboard.aKey);
            yield return Tap(_keyboard.backspaceKey);

            Assert.IsFalse(_mechanism.IsRunning);
            Assert.IsFalse(_mechanism.IsOpen);
            Assert.AreEqual(InputContext.Gameplay, _input.CurrentContext);
        }
    }
}
