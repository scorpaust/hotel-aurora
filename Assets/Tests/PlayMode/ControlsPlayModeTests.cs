#nullable enable

using System;
using System.Collections;
using System.IO;
using Aurora.Core;
using Aurora.Persistence;
using Aurora.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
using SettingsService = Aurora.Persistence.SettingsService;

namespace Aurora.Tests.PlayMode
{
    // F4-02 "Testes / PlayMode (InputTestFixture): rebinding simulado", through the real screen.
    public class ControlsPlayModeTests : InputTestFixture
    {
        private TestInputScope? _scope;
        private Gamepad _gamepad = null!;
        private Keyboard _keyboard = null!;
        private Mouse _mouse = null!;
        private GameObject _menus = null!;
        private ControlsScreen _controls = null!;
        private ConfirmScreen _confirm = null!;
        private IGameStateService _state = null!;
        private ISettingsService? _realSettings;
        private SettingsService _settings = null!;
        private string _folder = string.Empty;

        public override void Setup()
        {
            base.Setup();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
            _scope = TestInputScope.Push();
            if (!Services.TryGet(out _state))
            {
                _state = new GameStateService();
                Services.Register(_state);
            }

            if (_state.CurrentState != GameState.Playing)
                _state.SetState(GameState.Playing);
            _scope.Service.SetContext(InputContext.Gameplay);

            // Its own folder: never the player's settings.
            _folder = Path.Combine(Path.GetTempPath(), "AuroraControlsTests_" + Guid.NewGuid().ToString("N"));
            _realSettings = Services.TryGet<ISettingsService>(out var real) ? real : null;
            _settings = new SettingsService(new SaveSlotStore(new FileSaveStorage(_folder)));
            Services.Register<ISettingsService>(_settings);

            _menus = new GameObject("TestMenus");
            _menus.SetActive(false);
            var document = _menus.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/_Project/UI/SO_OverlayPanelSettings.asset");
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/_Project/UI/Menu/UXML_Menus.uxml");
            _controls = _menus.AddComponent<ControlsScreen>();
            _confirm = _menus.AddComponent<ConfirmScreen>();
            _menus.SetActive(true);
        }

        public override void TearDown()
        {
            UIRouter.Current.CloseAll(resume: true);
            Object.DestroyImmediate(_menus);
            if (_state.CurrentState == GameState.Paused)
                _state.SetState(GameState.Playing);
            Time.timeScale = 1f;
            if (_realSettings != null)
                Services.Register(_realSettings);
            else
                Services.Unregister<ISettingsService>(_settings);
            if (Directory.Exists(_folder))
                Directory.Delete(_folder, true);
            _scope?.Dispose();
            base.TearDown();
        }

        private IEnumerator Tap(ButtonControl button)
        {
            Press(button);
            yield return null;
            Release(button);
            yield return null;
        }

        /// <summary>Real frames, moving the Input System's test clock: listening settles 0.05 s after the press.</summary>
        private IEnumerator Settle(float seconds)
        {
            var until = Time.unscaledTime + seconds;
            while (Time.unscaledTime < until)
            {
                currentTime += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        private IEnumerator Choose(RebindControl control, bool gamepad)
        {
            // By hand to the cell: the navigation has its own tests.
            while (_controls.SelectedIndex / 4 < _controls.IndexOf(control, gamepad) / 4)
                yield return Tap(_keyboard.downArrowKey);
            while (_controls.SelectedIndex < _controls.IndexOf(control, gamepad))
                yield return Tap(_keyboard.rightArrowKey);
            Assert.AreEqual(_controls.IndexOf(control, gamepad), _controls.SelectedIndex);
            yield return Tap(_keyboard.enterKey);
            Assert.IsTrue(_controls.IsListening);
        }

        [UnityTest]
        public IEnumerator Interact_GetsANewKey_AndTheOldOneStops()
        {
            var input = _scope!.Service;
            yield return null;
            _controls.Show();
            yield return null;
            yield return Choose(RebindControl.Interact, false);
            yield return Tap(_keyboard.gKey);
            yield return Settle(0.4f);
            Assert.IsFalse(_controls.IsListening);
            Assert.AreEqual("<Keyboard>/g", input.Bindings.PathOf(RebindControl.Interact, false));

            _controls.Hide();
            yield return null;
            // In a UnityTest a press only counts from the next frame.
            Press(_keyboard.gKey);
            yield return null;
            Assert.IsTrue(input.Gameplay.Interact.IsPressed());
            Release(_keyboard.gKey);
            yield return null;
            Press(_keyboard.eKey);
            yield return null;
            Assert.IsTrue(_keyboard.eKey.isPressed);
            Assert.IsFalse(input.Gameplay.Interact.IsPressed());
            Release(_keyboard.eKey);
        }

        [UnityTest]
        public IEnumerator Interact_OnTheGamepad_SwapsWithWhoHadTheButton()
        {
            var bindings = _scope!.Service.Bindings;
            yield return null;
            _controls.Show();
            yield return null;
            yield return Choose(RebindControl.Interact, true);
            yield return Tap(_gamepad.leftShoulder); // Beatriz's
            yield return Settle(0.4f);
            Assert.IsTrue(_confirm.IsVisible, "it asks before swapping");
            Assert.IsTrue(bindings.IsDefault(RebindControl.Interact, true));
            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.enterKey);
            Assert.AreEqual("<Gamepad>/leftShoulder", bindings.PathOf(RebindControl.Interact, true));
            Assert.AreEqual("<Gamepad>/buttonSouth", bindings.PathOf(RebindControl.Beatriz, true));
        }

        [UnityTest]
        public IEnumerator SwappingToTheButtonThatAnswersNo_WaitsUntilItIsLetGo()
        {
            var bindings = _scope!.Service.Bindings;
            foreach (var (control, button) in new[] { (RebindControl.Interact, _gamepad.buttonEast), (RebindControl.Run, _gamepad.buttonSouth) })
            {
                yield return null;
                _controls.Show();
                yield return null;
                yield return Choose(control, true);
                Press(button);
                yield return Settle(0.2f);
                Assert.IsTrue(_confirm.IsVisible);
                for (var i = 0; i < 4; i++) // a pad that keeps reporting, the button still down
                {
                    Set(_gamepad.leftStick, new Vector2(0.02f * (i % 2 + 1), 0f));
                    yield return null;
                }

                Assert.IsTrue(_confirm.IsVisible, "the press that chose the button does not answer the question");
                Release(button);
                yield return null;
                yield return null;
                yield return Tap(button);
                Assert.IsFalse(_confirm.IsVisible, "the next one does");
                Assert.IsTrue(bindings.IsDefault(control, true));
                _controls.Hide();
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator ClosingWhileListening_StopsListening()
        {
            yield return null;
            _controls.Show();
            yield return null;
            yield return Choose(RebindControl.Run, false);
            _controls.Hide();
            Assert.IsFalse(_controls.IsListening);
            Assert.IsFalse(_scope!.Service.Bindings.IsListening);
            yield return Tap(_keyboard.gKey);
            yield return Settle(0.2f);
            Assert.IsTrue(_scope!.Service.Bindings.IsDefault(RebindControl.Run, false));
        }

        [UnityTest]
        public IEnumerator Crouch_Toggled_IsNotTouchedByTheButtonThatClosesAMenu()
        {
            var held = _scope!.Service.Held;
            _settings.SetToggleCrouch(true);
            yield return null;
            _controls.Show();
            yield return null;
            Press(_gamepad.buttonEast); // back, and also crouch
            for (var i = 0; i < 5; i++)
            {
                yield return null;
                Assert.IsFalse(held.Crouch);
            }

            Assert.IsFalse(_controls.IsVisible);
            Release(_gamepad.buttonEast);
            yield return null;
            Assert.IsFalse(held.Crouch);
            Press(_gamepad.buttonEast);
            yield return null;
            Assert.IsTrue(held.Crouch, "pressed on purpose");
            Release(_gamepad.buttonEast);
        }

        [UnityTest]
        public IEnumerator Run_Toggled_GoesOnThroughADoor_WithTheKeyDown()
        {
            var input = _scope!.Service;
            _settings.SetToggleRun(true);
            yield return null;
            _ = _scope!.Service.Held.Run; // the game reads it every frame
            Press(_keyboard.dKey);
            Press(_keyboard.leftShiftKey);
            yield return null;
            Assert.IsTrue(input.Held.Run);
            input.SetContext(InputContext.Cutscene);
            yield return new WaitForSeconds(0.5f); // as long as a real door, longer than standing still
            input.SetContext(InputContext.Gameplay);
            Assert.IsTrue(input.Held.Run, "read before the stick or the key has come back");
            for (var i = 0; i < 4; i++)
            {
                yield return null;
                Assert.IsTrue(input.Held.Run);
            }

            Release(_keyboard.leftShiftKey);
            Release(_keyboard.dKey);
        }

        [UnityTest]
        public IEnumerator Esc_Cancels_AndDoesNotCloseTheScreen()
        {
            yield return null;
            _controls.Show();
            yield return null;
            yield return Choose(RebindControl.Run, false);
            yield return Tap(_keyboard.escapeKey);
            yield return Settle(0.4f);
            Assert.IsFalse(_controls.IsListening);
            Assert.IsTrue(_controls.IsVisible);
            Assert.IsTrue(_scope!.Service.Bindings.IsDefault(RebindControl.Run, false));
        }

        [UnityTest]
        public IEnumerator Prompts_FollowTheDeviceAtOnce()
        {
            yield return null;
            Press(_keyboard.dKey);
            yield return null;
            Release(_keyboard.dKey);
            Assert.AreEqual("E", InputPrompts.For(RebindControl.Interact).Text);
            var before = InputPrompts.Version;
            Press(_gamepad.rightShoulder);
            yield return null;
            Release(_gamepad.rightShoulder);
            Assert.AreEqual("A", InputPrompts.For(RebindControl.Interact).Text);
            Assert.AreNotEqual(before, InputPrompts.Version);
            Press(_mouse.rightButton);
            yield return null;
            Release(_mouse.rightButton);
            Assert.AreEqual("E", InputPrompts.For(RebindControl.Interact).Text);
        }

        [UnityTest]
        public IEnumerator Run_Toggled_StaysOnWhileWalking_AndEndsStandingStill()
        {
            var held = _scope!.Service.Held;
            _settings.SetToggleRun(true);
            yield return null;
            _ = _scope!.Service.Held.Run; // the game reads it every frame
            Press(_keyboard.dKey);
            yield return null;
            Press(_keyboard.leftShiftKey);
            yield return null;
            Assert.IsTrue(held.Run);
            Release(_keyboard.leftShiftKey);
            yield return null;
            Assert.IsTrue(held.Run, "still running with the key up");
            Release(_keyboard.dKey);
            for (var end = Time.time + 0.5f; Time.time < end;)
            {
                yield return null;
                _ = held.Run;
            }

            Assert.IsFalse(held.Run);

            _settings.SetToggleRun(false);
            Press(_keyboard.leftShiftKey);
            yield return null;
            Assert.IsTrue(held.Run);
            Release(_keyboard.leftShiftKey);
            yield return null;
            Assert.IsFalse(held.Run, "held again");
            yield return new WaitForSecondsRealtime(0.2f); // the settings finish writing before the folder goes
        }

        [UnityTest]
        public IEnumerator ThreatArrows_PointToASoundOutOfSight_OnlyWhenTurnedOn()
        {
            var had = Services.TryGet<ThreatSounds>(out var before);
            var sounds = new ThreatSounds();
            Services.Register(sounds);
            var camera = new GameObject("TestCamera", typeof(Camera)).GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 3f;
            camera.depth = 100f;
            camera.transform.position = new Vector3(0f, 0f, -10f);
            var hud = new GameObject("TestArrows");
            hud.SetActive(false);
            hud.AddComponent<UIDocument>().panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/_Project/UI/SO_HUDPanelSettings.asset");
            var arrows = hud.AddComponent<ThreatArrows>();
            hud.SetActive(true);
            var edge = camera.orthographicSize * camera.aspect;
            yield return null;
            yield return null;

            sounds.Report(new Vector2(edge + 1f, 0f));
            yield return null;
            Assert.IsFalse(arrows.IsShowing(true), "off until asked for");

            _settings.SetThreatArrows(true);
            sounds.Report(new Vector2(edge + 1f, 0f));
            yield return null;
            Assert.IsTrue(arrows.IsShowing(true));
            Assert.IsFalse(arrows.IsShowing(false));
            yield return new WaitForSeconds(1.1f);
            Assert.IsFalse(arrows.IsShowing(true), "gone with the sound");
            sounds.Report(new Vector2(edge * 0.5f, 0f));
            yield return null;
            Assert.IsFalse(arrows.IsShowing(true), "in sight it speaks for itself");

            Object.DestroyImmediate(hud);
            Object.DestroyImmediate(camera.gameObject);
            if (had)
                Services.Register(before);
            else
                Services.Unregister(sounds);
        }
    }
}
