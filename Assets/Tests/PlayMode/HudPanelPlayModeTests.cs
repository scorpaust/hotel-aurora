#nullable enable

using System.Collections;
using Aurora.Core;
using Aurora.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Aurora.Tests.PlayMode
{
    // F1-11 "Testes": each event shows the right HUD element and hides it in time.
    public class HudPanelPlayModeTests
    {
        private const string PanelSettingsPath = "Assets/_Project/UI/SO_HUDPanelSettings.asset";
        private const string UxmlPath = "Assets/_Project/UI/HUD/UXML_Hud.uxml";

        private GameObject _hudObject = null!;
        private HudPanel _hud = null!;
        private Inventory _inventory = null!;
        private IGameStateService _gameState = null!;
        private GameEvent _checkpoint = null!;
        private GameEventString _memory = null!;
        private GameEvent _overheatStarted = null!;
        private GameEvent _overheatEnded = null!;
        private ItemDefinition _screwdriver = null!;
        private ItemDefinition _pliers = null!;

        [SetUp]
        public void SetUp()
        {
            _inventory = new Inventory();
            Services.Register<IInventoryService>(_inventory);

            if (!Services.TryGet(out _gameState))
            {
                _gameState = new GameStateService();
                Services.Register(_gameState);
            }
            if (_gameState.CurrentState != GameState.Playing)
                _gameState.SetState(GameState.Playing);

            _checkpoint = ScriptableObject.CreateInstance<GameEvent>();
            _memory = ScriptableObject.CreateInstance<GameEventString>();
            _overheatStarted = ScriptableObject.CreateInstance<GameEvent>();
            _overheatEnded = ScriptableObject.CreateInstance<GameEvent>();
            _screwdriver = MakeTool("screwdriver");
            _pliers = MakeTool("pliers");

            _hudObject = new GameObject("TestHud");
            _hudObject.SetActive(false);
            var document = _hudObject.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath);
            _hud = _hudObject.AddComponent<HudPanel>();
            var so = new SerializedObject(_hud);
            so.FindProperty("_checkpointEvent").objectReferenceValue = _checkpoint;
            so.FindProperty("_memoryEvent").objectReferenceValue = _memory;
            so.FindProperty("_lanternOverheatStarted").objectReferenceValue = _overheatStarted;
            so.FindProperty("_lanternOverheatEnded").objectReferenceValue = _overheatEnded;
            so.ApplyModifiedPropertiesWithoutUndo();
            _hudObject.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            if (_gameState.CurrentState == GameState.Chase)
                _gameState.SetState(GameState.Playing);

            Object.Destroy(_hudObject);
            foreach (var asset in new Object[] { _checkpoint, _memory, _overheatStarted, _overheatEnded, _screwdriver, _pliers })
                Object.Destroy(asset);
        }

        private static ItemDefinition MakeTool(string id)
        {
            var item = ScriptableObject.CreateInstance<ItemDefinition>();
            item.Configure(id, true, $"item.{id}.name", $"item.{id}.description", string.Empty);
            return item;
        }

        private static IEnumerator Wait(float seconds)
        {
            var start = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - start < seconds)
                yield return null;
        }

        [UnityTest]
        public IEnumerator SwitchingTool_ShowsItForTwoSeconds()
        {
            yield return null; // HudPanel binds to the services on its first Update
            _inventory.AddItem(_screwdriver);
            _inventory.AddItem(_pliers);
            yield return Wait(2.2f); // let the first-tool indicator expire

            _inventory.CycleTool(1);
            Assert.IsTrue(_hud.IsShowing(HudPanel.Element.Tool));
            StringAssert.Contains(UiText.Get("item.pliers.name"), _hud.ToolText);

            yield return Wait(1.5f);
            Assert.IsTrue(_hud.IsShowing(HudPanel.Element.Tool), "still there before 2 s");

            yield return Wait(0.7f);
            Assert.IsFalse(_hud.IsShowing(HudPanel.Element.Tool), "gone after 2 s");
        }

        [UnityTest]
        public IEnumerator PickedUpTool_ShowsOneNotice_NotTwo()
        {
            yield return null;
            _inventory.AddItem(_screwdriver); // the first tool goes straight into the hand
            Assert.IsTrue(_hud.IsShowing(HudPanel.Element.Tool));
            Assert.IsFalse(_hud.IsShowing(HudPanel.Element.Thought), "the tag already says it");

            _inventory.AddItem(_pliers); // this one only goes into the backpack
            Assert.IsTrue(_hud.IsShowing(HudPanel.Element.Thought));
        }

        [UnityTest]
        public IEnumerator Chase_TurnsTheVignetteOn_AndLeavingTurnsItOff()
        {
            yield return null;
            Assert.IsFalse(_hud.IsShowing(HudPanel.Element.Danger));

            _gameState.SetState(GameState.Chase);
            Assert.IsTrue(_hud.IsShowing(HudPanel.Element.Danger));

            _gameState.SetState(GameState.Playing);
            Assert.IsFalse(_hud.IsShowing(HudPanel.Element.Danger));
        }

        [UnityTest]
        public IEnumerator Memory_ShowsTheNotification_ThenSlidesOut()
        {
            yield return null;
            _memory.Raise("memoria.teste.titulo");
            Assert.IsTrue(_hud.IsShowing(HudPanel.Element.Memory));

            yield return Wait(4.8f);
            Assert.IsFalse(_hud.IsShowing(HudPanel.Element.Memory));
        }

        [UnityTest]
        public IEnumerator Checkpoint_ShowsTheCaptionForOneAndAHalfSeconds()
        {
            yield return null;
            _checkpoint.Raise();
            Assert.IsTrue(_hud.IsShowing(HudPanel.Element.Checkpoint));

            yield return Wait(1.0f);
            Assert.IsTrue(_hud.IsShowing(HudPanel.Element.Checkpoint), "still there before 1.5 s");

            yield return Wait(0.7f);
            Assert.IsFalse(_hud.IsShowing(HudPanel.Element.Checkpoint), "gone after 1.5 s");
        }

        [UnityTest]
        public IEnumerator LanternOverheat_ShowsTheIconUntilItRecovers()
        {
            yield return null;
            _overheatStarted.Raise();
            Assert.IsTrue(_hud.IsShowing(HudPanel.Element.Lantern));

            _overheatEnded.Raise();
            Assert.IsFalse(_hud.IsShowing(HudPanel.Element.Lantern));
        }
    }
}
