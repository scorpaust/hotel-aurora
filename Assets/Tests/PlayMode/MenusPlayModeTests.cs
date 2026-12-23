#nullable enable

using System.Collections;
using Aurora.Core;
using Aurora.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Aurora.Tests.PlayMode
{
    // F4-01 "Testes / PlayMode: UIRouter empilha/desempilha e devolve foco ao ecrã anterior", with real buttons.
    public class MenusPlayModeTests : InputTestFixture
    {
        private TestInputScope? _inputScope;
        private Gamepad _gamepad = null!;
        private Keyboard _keyboard = null!;
        private GameObject _menus = null!;
        private PauseScreen _pause = null!;
        private OptionsScreen _options = null!;
        private ConfirmScreen _confirm = null!;
        private IGameStateService _state = null!;

        public override void Setup()
        {
            base.Setup();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _inputScope = TestInputScope.Push();
            if (!Services.TryGet(out _state))
            {
                _state = new GameStateService();
                Services.Register(_state);
            }

            if (_state.CurrentState != GameState.Playing)
                _state.SetState(GameState.Playing);
            Services.Get<IInputService>().SetContext(InputContext.Gameplay);

            _menus = new GameObject("TestMenus");
            _menus.SetActive(false);
            var document = _menus.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/_Project/UI/SO_OverlayPanelSettings.asset");
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/_Project/UI/Menu/UXML_Menus.uxml");
            _pause = _menus.AddComponent<PauseScreen>();
            _options = _menus.AddComponent<OptionsScreen>();
            _confirm = _menus.AddComponent<ConfirmScreen>();
            _menus.SetActive(true);
        }

        public override void TearDown()
        {
            UIRouter.Current.CloseAll(resume: true);
            Object.DestroyImmediate(_menus);
            if (_state.CurrentState is GameState.Paused or GameState.Chase)
                _state.SetState(GameState.Playing);
            Time.timeScale = 1f;
            _inputScope?.Dispose();
            base.TearDown();
        }

        private IEnumerator Tap(UnityEngine.InputSystem.Controls.ButtonControl button)
        {
            Press(button);
            yield return null;
            Release(button);
            yield return null;
        }

        [UnityTest]
        public IEnumerator PauseToOptionsAndBack_ByGamepad_GivesTheFocusBack()
        {
            yield return null;
            yield return Tap(_gamepad.startButton);
            Assert.IsTrue(_pause.IsVisible, "Start opens the pause menu");
            Assert.AreEqual(GameState.Paused, _state.CurrentState);

            yield return Tap(_gamepad.dpad.down);
            yield return Tap(_gamepad.dpad.down);
            Assert.AreEqual(2, _pause.SelectedIndex);
            yield return Tap(_gamepad.buttonSouth);
            Assert.IsTrue(_options.IsVisible);
            Assert.IsTrue(_pause.IsCovered);
            Assert.AreSame(_options, UIRouter.Current.Top);
            Assert.AreEqual(GameState.Paused, _state.CurrentState);

            yield return Tap(_gamepad.rightShoulder);
            Assert.AreEqual(OptionsScreen.Tab.Video, _options.CurrentTab);

            yield return Tap(_gamepad.buttonEast);
            Assert.IsFalse(_options.IsVisible);
            Assert.IsTrue(_pause.IsVisible, "one press closes only the top");
            Assert.IsFalse(_pause.IsCovered);
            Assert.AreEqual(2, _pause.SelectedIndex, "the focus is where it was");

            yield return Tap(_gamepad.buttonEast);
            Assert.IsFalse(_pause.IsVisible);
            Assert.AreEqual(GameState.Playing, _state.CurrentState);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator PausedInAChase_GoesBackToTheChase()
        {
            _state.SetState(GameState.Chase);
            yield return null;
            yield return Tap(_keyboard.pKey);
            Assert.IsTrue(_pause.IsVisible);
            Assert.AreEqual(GameState.Paused, _state.CurrentState);
            yield return Tap(_keyboard.escapeKey);
            Assert.IsFalse(_pause.IsVisible, "and the same press does not open it again");
            Assert.AreEqual(GameState.Chase, _state.CurrentState);
        }

        [UnityTest]
        public IEnumerator Confirm_StartsOnTheSafeAnswer_AndRunsOnlyOnYes()
        {
            yield return null;
            _pause.Show();
            yield return null;
            var accepted = 0;
            _confirm.Ask("ui.confirm.menu", "ui.confirm.menu.yes", () => accepted++);
            yield return null;
            Assert.AreEqual(0, _confirm.SelectedIndex);
            yield return Tap(_keyboard.enterKey);
            Assert.IsFalse(_confirm.IsVisible);
            Assert.AreEqual(0, accepted);

            _confirm.Ask("ui.confirm.menu", "ui.confirm.menu.yes", () => accepted++);
            yield return null;
            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.enterKey);
            Assert.AreEqual(1, accepted);
            Assert.IsTrue(_pause.IsVisible);
        }

        [UnityTest]
        public IEnumerator AScreenDestroyedWhileOpen_LeavesTheStack_AndTheGameGoesOn()
        {
            yield return null;
            _pause.Show();
            _options.Show();
            Assert.AreEqual(2, UIRouter.Current.Count);
            Object.Destroy(_options);
            yield return null;
            Assert.AreSame(_pause, UIRouter.Current.Top);
            Assert.IsFalse(_pause.IsCovered);
            _menus.SetActive(false);
            Assert.AreEqual(0, UIRouter.Current.Count);
            Assert.AreEqual(GameState.Playing, _state.CurrentState);
        }

        [UnityTest]
        public IEnumerator TheButtonThatPauses_AlsoResumes()
        {
            yield return null;
            yield return Tap(_gamepad.startButton);
            Assert.IsTrue(_pause.IsVisible);
            yield return Tap(_gamepad.startButton);
            Assert.IsFalse(_pause.IsVisible);
            Assert.AreEqual(GameState.Playing, _state.CurrentState);
        }

        [UnityTest]
        public IEnumerator Screens_DoNotOpenDuringAConversation()
        {
            _state.SetState(GameState.Dialogue);
            yield return null;
            _pause.Show();
            Assert.IsFalse(_pause.IsVisible);
            Assert.AreEqual(GameState.Dialogue, _state.CurrentState);
            _state.SetState(GameState.Playing);
        }
    }
}
