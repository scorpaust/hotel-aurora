#nullable enable

using System;
using System.Collections;
using System.IO;
using Aurora.Core;
using Aurora.Gameplay;
using Aurora.Persistence;
using Aurora.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
using SettingsService = Aurora.Persistence.SettingsService;

namespace Aurora.Tests.PlayMode
{
    // F4-07 "Testes / PlayMode": simulated fingers move Tomás and interact, through the pad itself.
    public class TouchPlayModeTests : InputTestFixture
    {
        private TestInputScope? _scope;
        private GameObject _tomas = null!;
        private GameObject _touch = null!;
        private TouchControls _pad = null!;
        private Keyboard _keyboard = null!;
        private Gamepad _gamepad = null!;
        private IGameStateService _state = null!;
        private ISettingsService? _realSettings;
        private SettingsService _settings = null!;
        private string _folder = string.Empty;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            InputSystem.AddDevice<Touchscreen>();
            _scope = TestInputScope.Push();
            _state = Services.Get<IGameStateService>();
            if (_state.CurrentState != GameState.Playing)
                _state.SetState(GameState.Playing);
            _scope.Service.SetContext(InputContext.Gameplay);

            // Its own folder: never the player's settings.
            _folder = Path.Combine(Path.GetTempPath(), "AuroraTouchTests_" + Guid.NewGuid().ToString("N"));
            _realSettings = Services.TryGet<ISettingsService>(out var real) ? real : null;
            _settings = new SettingsService(new SaveSlotStore(new FileSaveStorage(_folder)));
            Services.Register<ISettingsService>(_settings);

            _tomas = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Characters/PFB_TomasPreview.prefab"));
            _touch = new GameObject("TestTouch");
            _touch.SetActive(false);
            var document = _touch.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/_Project/UI/SO_TouchPanelSettings.asset");
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/_Project/UI/Touch/UXML_Touch.uxml");
            _pad = _touch.AddComponent<TouchControls>();
            _touch.SetActive(true);
        }

        public override void TearDown()
        {
            Object.DestroyImmediate(_touch);
            Object.DestroyImmediate(_tomas);
            if (_state.CurrentState != GameState.Playing)
                _state.SetState(GameState.Playing);
            if (_realSettings != null)
                Services.Register(_realSettings);
            else
                Services.Unregister<ISettingsService>(_settings);
            if (Directory.Exists(_folder))
                Directory.Delete(_folder, true);
            _scope?.Dispose();
            base.TearDown();
        }

        private static Vector2 OnScreen(Vector2 fromTop) => new(fromTop.x, Screen.height - fromTop.y);

        private Vector2 At(TouchControl control, float radiiRight = 0f) =>
            OnScreen(_pad.SpotOf(control).Center + new Vector2(_pad.SpotOf(control).Radius * radiiRight, 0f));

        private static IEnumerator Frames(int count)
        {
            for (var i = 0; i < count; i++)
                yield return null;
        }

        /// <summary>The first touch only brings the pad up.</summary>
        private IEnumerator Wake()
        {
            yield return null;
            Assert.IsFalse(_pad.Shows(TouchControl.Stick));
            var nowhere = new Vector2(Screen.width * 0.5f, Screen.height * 0.9f);
            BeginTouch(1, nowhere);
            yield return null;
            EndTouch(1, nowhere);
            yield return Frames(2);
            Assert.AreEqual(InputDeviceKind.Touch, _scope!.Service.CurrentDevice);
            Assert.IsTrue(_pad.Shows(TouchControl.Stick));
        }

        [UnityTest]
        public IEnumerator Stick_WalksTomas_AndPastTheRimHeRuns()
        {
            yield return Wake();
            var start = _tomas.transform.position.x;
            BeginTouch(2, At(TouchControl.Stick));
            yield return null;
            MoveTouch(2, At(TouchControl.Stick, 0.8f));
            yield return Frames(20);
            Assert.Greater(_tomas.transform.position.x, start);
            Assert.IsFalse(_scope!.Service.Held.Run);

            MoveTouch(2, At(TouchControl.Stick, 1.3f));
            yield return Frames(3);
            Assert.IsTrue(_scope.Service.Held.Run);

            EndTouch(2, At(TouchControl.Stick, 1.3f));
            yield return Frames(3);
            Assert.IsFalse(_scope.Service.Held.Run);
            Assert.AreEqual(Vector2.zero, _scope.Service.Gameplay.Move.ReadValue<Vector2>());
        }

        [UnityTest]
        public IEnumerator AFingerLeftOnAButton_DoesNotPressItAgain_AfterADoorOrInAConversation()
        {
            yield return Wake();
            BeginTouch(2, At(TouchControl.Interact));
            yield return Frames(2);
            Assert.IsTrue(_scope!.Service.Gameplay.Interact.IsPressed());
            _state.SetState(GameState.Transition);
            yield return Frames(3);
            _state.SetState(GameState.Playing);
            _scope.Service.SetContext(InputContext.Gameplay);
            yield return Frames(3);
            Assert.IsFalse(_scope.Service.Gameplay.Interact.IsPressed());
            EndTouch(2, At(TouchControl.Interact));
            yield return null;
            BeginTouch(2, At(TouchControl.Interact));
            yield return Frames(2);
            Assert.IsTrue(_scope.Service.Gameplay.Interact.IsPressed(), "a new touch counts");
            EndTouch(2, At(TouchControl.Interact));
            yield return null;

            _state.SetState(GameState.Cutscene);
            _scope.Service.SetContext(InputContext.Cutscene);
            yield return Frames(2);
            BeginTouch(3, new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
            yield return Frames(2);
            Assert.IsTrue(_scope.Service.Cutscene.Skip.IsPressed());
            _state.SetState(GameState.Playing);
            _state.SetState(GameState.Dialogue);
            _scope.Service.SetContext(InputContext.Dialogue);
            yield return Frames(3);
            Assert.IsFalse(_scope.Service.Dialogue.Skip.IsPressed());
            EndTouch(3, new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheRim_AlwaysMeansRun_AlsoWhenRunToggles()
        {
            _settings.SetToggleRun(true);
            yield return Wake();
            BeginTouch(2, At(TouchControl.Stick));
            yield return null;
            foreach (var (reach, runs) in new[] { (1.3f, true), (0.8f, false), (1.3f, true), (0.8f, false) })
            {
                MoveTouch(2, At(TouchControl.Stick, reach));
                yield return Frames(8);
                Assert.AreEqual(runs, _scope!.Service.Held.Run, $"at {reach}");
                yield return Frames(8);
                Assert.AreEqual(runs, _scope.Service.Held.Run, $"still at {reach}");
            }

            EndTouch(2, At(TouchControl.Stick));
            yield return new WaitForSecondsRealtime(0.5f); // the settings are still being written
        }

        [UnityTest]
        public IEnumerator TwoThumbs_WalkAndInteractAtOnce_AlsoOnARemappedButton()
        {
            _scope!.Service.Bindings.Assign(RebindControl.Interact, true, "<Gamepad>/buttonWest");
            yield return Wake();
            BeginTouch(2, At(TouchControl.Stick, -0.8f));
            BeginTouch(3, At(TouchControl.Interact));
            yield return Frames(2);
            Assert.IsTrue(_scope.Service.Gameplay.Interact.IsPressed());
            Assert.Less(_scope.Service.Gameplay.Move.ReadValue<Vector2>().x, -0.9f);
            Assert.IsFalse(_scope.Service.Gameplay.Crouch.IsPressed());
            EndTouch(3, At(TouchControl.Interact));
            yield return Frames(2);
            Assert.IsFalse(_scope.Service.Gameplay.Interact.IsPressed());
            Assert.Less(_scope.Service.Gameplay.Move.ReadValue<Vector2>().x, -0.9f);
        }

        [UnityTest]
        public IEnumerator DraggingUpOnTheRight_TiltsTheLanternUp()
        {
            yield return Wake();
            var from = new Vector2(Screen.width * 0.62f, Screen.height * 0.5f);
            BeginTouch(2, from);
            yield return null;
            MoveTouch(2, from + new Vector2(0f, Screen.height * 0.1f));
            yield return Frames(3);
            var up = _scope!.Service.Gameplay.LanternAim.ReadValue<Vector2>();
            Assert.Greater(up.y, 0.2f);
            Assert.Greater(up.x, 0f);
            Assert.Greater(_tomas.GetComponent<LanternController>().Cone.Direction.y, 0.2f, "the lantern follows, with no code of its own for touch");
        }

        [UnityTest]
        public IEnumerator ARealDevice_PutsThePadAway_AndATouchBringsItBack()
        {
            yield return Wake();
            Press(_gamepad.buttonNorth);
            Press(_gamepad.buttonSouth);
            yield return Frames(2);
            Assert.IsFalse(_pad.Shows(TouchControl.Stick));
            Release(_gamepad.buttonSouth);
            Release(_gamepad.buttonNorth);
            yield return null;
            yield return Wake();
            Press(_keyboard.dKey);
            yield return Frames(2);
            Assert.IsFalse(_pad.Shows(TouchControl.Stick));
        }

        [UnityTest]
        public IEnumerator Chase_RotsThePad_UnlessThePlayerSaidNo()
        {
            yield return Wake();
            _state.SetState(GameState.Chase);
            yield return Frames(2);
            Assert.IsTrue(_pad.IsDanger);
            _settings.SetTouchEffects(false);
            yield return Frames(2);
            Assert.IsFalse(_pad.IsDanger);
        }

        [UnityTest]
        public IEnumerator Arranging_DragsAPiece_WithoutPressingIt()
        {
            yield return Wake();
            _pad.SetArranging(true);
            yield return null;
            var from = At(TouchControl.Tool);
            var to = from + new Vector2(-Screen.width * 0.1f, Screen.height * 0.2f);
            BeginTouch(2, from);
            yield return null;
            MoveTouch(2, to);
            yield return Frames(2);
            EndTouch(2, to);
            yield return Frames(2);
            Assert.AreEqual(TouchControl.Tool, _pad.Chosen);
            Assert.Less(Vector2.Distance(to, At(TouchControl.Tool)), 3f);
            Assert.AreEqual(0f, _scope!.Service.Gameplay.CycleTool.ReadValue<float>());
            _pad.SetArranging(false);
            Assert.IsNotEmpty(_settings.TouchPlacements);
            _pad.ResetPlaces();
            yield return null;
            Assert.Less(Vector2.Distance(from, At(TouchControl.Tool)), 1f);
            yield return new WaitForSecondsRealtime(0.5f); // the settings are still being written
        }
    }
}
