#nullable enable

using System.Collections;
using Aurora.Core;
using Aurora.Input;
using Aurora.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Aurora.Tests.PlayMode
{
    // F1-05 acceptance: "Mochila navegável só com gamepad; Back fecha" — and equipping from it.
    public class BackpackPlayModeTests : InputTestFixture
    {
        private TestInputScope? _inputScope;

        private const string UxmlPath = "Assets/_Project/UI/Backpack/UXML_Backpack.uxml";
        private const string PanelSettingsPath = "Assets/_Project/UI/SO_OverlayPanelSettings.asset";

        private Gamepad _gamepad = null!;
        private Keyboard _keyboard = null!;
        private GameObject _backpackObject = null!;
        private BackpackScreen _backpack = null!;
        private Inventory _inventory = null!;
        private ItemDefinition _screwdriver = null!;
        private ItemDefinition _pliers = null!;
        private ItemDefinition _brassKey = null!;

        public override void Setup()
        {
            base.Setup();

            _gamepad = InputSystem.AddDevice<Gamepad>();
            _keyboard = InputSystem.AddDevice<Keyboard>();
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
            // Re-apply the context so the freshly registered InputService gets the Gameplay map.
            Services.Get<IInputService>().SetContext(InputContext.Gameplay);

            _screwdriver = MakeItem("screwdriver", true);
            _pliers = MakeItem("pliers", true);
            _brassKey = MakeItem("brass_key", false);
            _inventory.AddItem(_screwdriver);
            _inventory.AddItem(_pliers);
            _inventory.AddItem(_brassKey);

            _backpackObject = new GameObject("TestBackpack");
            _backpackObject.SetActive(false);
            var document = _backpackObject.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath);
            _backpack = _backpackObject.AddComponent<BackpackScreen>();
            _backpackObject.SetActive(true);
        }

        public override void TearDown()
        {
            if (_backpack != null && _backpack.IsVisible)
                _backpack.Hide();
            if (_backpackObject != null)
                Object.Destroy(_backpackObject);
            Object.Destroy(_screwdriver);
            Object.Destroy(_pliers);
            Object.Destroy(_brassKey);
            Time.timeScale = 1f;

            _inputScope?.Dispose();
            base.TearDown();
        }

        private static ItemDefinition MakeItem(string id, bool isTool)
        {
            var item = ScriptableObject.CreateInstance<ItemDefinition>();
            item.Configure(id, isTool, $"item.{id}.name", $"item.{id}.description", $"tomas.missing.{id}");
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
        public IEnumerator Gamepad_OpensNavigatesEquipsAndBackCloses()
        {
            yield return null;

            yield return Tap(_gamepad.selectButton);
            Assert.IsTrue(_backpack.IsVisible, "Select opens the backpack");
            Assert.AreEqual(GameState.Paused, Services.Get<IGameStateService>().CurrentState);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.AreEqual("screwdriver", _backpack.SelectedItem!.Id, "focus starts on the active tool");

            yield return Tap(_gamepad.dpad.right);
            Assert.AreEqual("pliers", _backpack.SelectedItem!.Id);

            yield return Tap(_gamepad.buttonSouth);
            Assert.AreEqual("pliers", _inventory.ActiveTool!.Id, "Submit equips the selected tool");

            // Down from the tool row (3 cols x 2 rows) reaches the pouch with the brass key.
            yield return Tap(_gamepad.dpad.down);
            yield return Tap(_gamepad.dpad.down);
            Assert.AreEqual("brass_key", _backpack.SelectedItem!.Id);
            yield return Tap(_gamepad.buttonSouth);
            Assert.AreEqual("pliers", _inventory.ActiveTool!.Id, "key items are never equipped");

            yield return Tap(_gamepad.buttonEast);
            Assert.IsFalse(_backpack.IsVisible, "Back closes the backpack");
            Assert.AreEqual(GameState.Playing, Services.Get<IGameStateService>().CurrentState);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator Keyboard_IOpens_EEquips_EscCloses()
        {
            yield return null;

            yield return Tap(_keyboard.iKey);
            Assert.IsTrue(_backpack.IsVisible, "I opens the backpack");

            yield return Tap(_keyboard.dKey);
            Assert.AreEqual("pliers", _backpack.SelectedItem!.Id);

            yield return Tap(_keyboard.eKey);
            Assert.AreEqual("pliers", _inventory.ActiveTool!.Id, "E equips inside the backpack, like Interact does in the world");

            yield return Tap(_keyboard.escapeKey);
            Assert.IsFalse(_backpack.IsVisible, "Esc closes the backpack");
        }
    }
}
