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
    // F1-05 acceptance "trocar ferramentas com teclado e gamepad": CycleTool through ToolBelt
    // on the real Tomás prefab, one step per press (holding does not spin the belt).
    public class ToolBeltPlayModeTests : InputTestFixture
    {
        private TestInputScope? _inputScope;

        private const string PrefabPath = "Assets/_Project/Prefabs/Characters/PFB_TomasPreview.prefab";

        private Keyboard _keyboard = null!;
        private Gamepad _gamepad = null!;
        private GameObject _tomas = null!;
        private Inventory _inventory = null!;
        private ItemDefinition[] _tools = null!;

        public override void Setup()
        {
            base.Setup();

            _keyboard = InputSystem.AddDevice<Keyboard>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            _inputScope = TestInputScope.Push();
            _inventory = new Inventory();
            Services.Register<IInventoryService>(_inventory);

            // Earlier fixtures (e.g. RoomTransitionControllerTests) may leave Services empty.
            if (!Services.TryGet<IGameStateService>(out var gameState))
            {
                gameState = new GameStateService();
                Services.Register(gameState);
            }
            if (gameState.CurrentState != GameState.Playing)
                gameState.SetState(GameState.Playing);
            Services.Get<IInputService>().SetContext(InputContext.Gameplay);

            _tools = new[] { MakeTool("screwdriver"), MakeTool("pliers"), MakeTool("electrical_tape") };
            foreach (var tool in _tools)
                _inventory.AddItem(tool);

            _tomas = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
            Assert.IsNotNull(_tomas.GetComponent<ToolBelt>(), "the Tomás prefab must carry a ToolBelt");
        }

        public override void TearDown()
        {
            if (_tomas != null)
                Object.Destroy(_tomas);
            if (_tools != null)
                foreach (var tool in _tools)
                    Object.Destroy(tool);

            _inputScope?.Dispose();
            base.TearDown();
        }

        private static ItemDefinition MakeTool(string id)
        {
            var item = ScriptableObject.CreateInstance<ItemDefinition>();
            item.Configure(id, true, $"item.{id}.name", $"item.{id}.description", $"tomas.missing.{id}");
            return item;
        }

        private IEnumerator Tap(ButtonControl button)
        {
            Press(button);
            yield return null;
            Release(button);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Keyboard_XAndZ_CycleForwardAndBack()
        {
            yield return null;
            Assert.AreEqual("screwdriver", _inventory.ActiveTool!.Id);

            yield return Tap(_keyboard.xKey);
            Assert.AreEqual("pliers", _inventory.ActiveTool!.Id);

            yield return Tap(_keyboard.zKey);
            yield return Tap(_keyboard.zKey);
            Assert.AreEqual("electrical_tape", _inventory.ActiveTool!.Id, "Z wraps backwards");
        }

        [UnityTest]
        public IEnumerator Keyboard_HoldingX_CyclesOnlyOnce()
        {
            yield return null;

            Press(_keyboard.xKey);
            for (var i = 0; i < 20; i++)
                yield return null;
            Release(_keyboard.xKey);
            yield return null;

            Assert.AreEqual("pliers", _inventory.ActiveTool!.Id);
        }

        [UnityTest]
        public IEnumerator Gamepad_DpadRight_Cycles_AndDoesNotMoveTomas()
        {
            yield return null;
            var startX = _tomas.transform.position.x;

            yield return Tap(_gamepad.dpad.right);

            Assert.AreEqual("pliers", _inventory.ActiveTool!.Id);
            Assert.AreEqual(startX, _tomas.transform.position.x, 0.0001f, "the d-pad no longer drives Move");
        }
    }
}
