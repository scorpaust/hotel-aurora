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
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
using SettingsService = Aurora.Persistence.SettingsService;

namespace Aurora.Tests.PlayMode
{
    // F4-05: the effects reach the camera on screen, and the menus change them by gamepad and keyboard.
    public class VideoPlayModeTests : InputTestFixture
    {
        private TestInputScope? _scope;
        private Gamepad _gamepad = null!;
        private Keyboard _keyboard = null!;
        private GameObject _menus = null!;
        private GameObject _video = null!;
        private Camera _low = null!;
        private Camera _high = null!;
        private OptionsScreen _options = null!;
        private BrightnessScreen _brightness = null!;
        private ConfirmScreen _confirm = null!;
        private VideoEffects? _realEffects;
        private IGameStateService _state = null!;
        private ISettingsService? _realSettings;
        private SettingsService _settings = null!;
        private string _folder = string.Empty;

        public override void Setup()
        {
            base.Setup();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            _keyboard = InputSystem.AddDevice<Keyboard>();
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
            _folder = Path.Combine(Path.GetTempPath(), "AuroraVideoTests_" + Guid.NewGuid().ToString("N"));
            _realSettings = Services.TryGet<ISettingsService>(out var real) ? real : null;
            _settings = new SettingsService(new SaveSlotStore(new FileSaveStorage(_folder)));
            Services.Register<ISettingsService>(_settings);
            _realEffects = Object.FindAnyObjectByType<VideoEffects>();
            if (_realEffects != null)
                _realEffects.enabled = false;

            _low = NewCamera("Low", 1000f);
            _high = NewCamera("High", 1001f);
            _video = new GameObject("TestVideo");
            _video.SetActive(false);
            var volume = _video.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/_Project/Data/Video/SO_VideoProfile.asset");
            _video.AddComponent<VideoEffects>();
            _video.SetActive(true);

            _menus = new GameObject("TestMenus");
            _menus.SetActive(false);
            var document = _menus.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/_Project/UI/SO_OverlayPanelSettings.asset");
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/_Project/UI/Menu/UXML_Menus.uxml");
            _options = _menus.AddComponent<OptionsScreen>();
            _confirm = _menus.AddComponent<ConfirmScreen>();
            _brightness = _menus.AddComponent<BrightnessScreen>();
            _menus.SetActive(true);
        }

        public override void TearDown()
        {
            UIRouter.Current.CloseAll(resume: true);
            Object.DestroyImmediate(_menus);
            Object.DestroyImmediate(_video);
            Object.DestroyImmediate(_low.gameObject);
            if (_high != null)
                Object.DestroyImmediate(_high.gameObject);
            if (_realEffects != null)
                _realEffects.enabled = true;
            if (_state.CurrentState == GameState.Paused)
                _state.SetState(GameState.Playing);
            Time.timeScale = 1f;
            if (_realSettings != null)
                Services.Register(_realSettings);
            else
                Services.Unregister<ISettingsService>(_settings);
            _scope?.Dispose();
            DeleteFolder();
            base.TearDown();
        }

        /// <summary>The last change may still be on its way to the disk, on its own thread.</summary>
        private void DeleteFolder()
        {
            for (var tries = 20; Directory.Exists(_folder); tries--)
            {
                try
                {
                    Directory.Delete(_folder, true);
                }
                catch (IOException) when (tries > 0)
                {
                    System.Threading.Thread.Sleep(50);
                }
            }
        }

        private static Camera NewCamera(string name, float depth)
        {
            var camera = new GameObject(name).AddComponent<Camera>();
            camera.depth = depth;
            return camera;
        }

        private static bool HasEffects(Camera camera) => camera.GetUniversalAdditionalCameraData().renderPostProcessing;

        private IEnumerator Tap(ButtonControl button)
        {
            Press(button);
            yield return null;
            Release(button);
            yield return null;
        }

        [UnityTest]
        public IEnumerator OnlyTheCameraOnScreenHasTheEffects_AndNoneWhenThereIsNothingToChange()
        {
            yield return null;
            yield return null;
            Assert.IsTrue(HasEffects(_high), "grain is on by default");
            Assert.IsFalse(HasEffects(_low));

            _high.enabled = false; // a cutscene ends
            yield return null;
            yield return null;
            Assert.IsTrue(HasEffects(_low));
            Assert.IsFalse(HasEffects(_high));

            _settings.SetReduceFlashes(true);
            yield return null;
            Assert.IsFalse(HasEffects(_low), "no grain with fewer flashes, and neutral brightness: nothing to do");

            _settings.SetBrightness(1.3f);
            yield return null;
            Assert.IsTrue(HasEffects(_low));
            var profile = _video.GetComponent<Volume>().profile;
            Assert.IsTrue(profile.TryGet<ColorAdjustments>(out var color));
            Assert.IsTrue(profile.TryGet<FilmGrain>(out var grain));
            Assert.AreEqual(0.6f, color.postExposure.value, 0.001f);
            Assert.AreEqual(0f, grain.intensity.value);
        }

        [UnityTest]
        public IEnumerator TheFrameLimit_IsReachedOnlyWithoutVSync()
        {
            yield return null;
            _options.Show();
            _options.OpenTab(OptionsScreen.Tab.Video, false);
            yield return null;
            yield return Tap(_gamepad.dpad.down); // resolution
            yield return Tap(_gamepad.dpad.down); // V-Sync
            var vSync = _options.SelectedIndex;
            yield return Tap(_gamepad.dpad.down);
            Assert.AreEqual(vSync + 2, _options.SelectedIndex, "the limit is skipped");
            yield return Tap(_gamepad.dpad.up);
            yield return Tap(_gamepad.buttonSouth);
            Assert.IsFalse(_settings.VSync);
            yield return Tap(_gamepad.dpad.down);
            Assert.AreEqual(vSync + 1, _options.SelectedIndex);
            yield return Tap(_gamepad.dpad.right);
            Assert.AreEqual(30, _settings.FrameLimit);
        }

        [UnityTest]
        public IEnumerator VSyncAndTheLimit_ReachTheEngine_AndAreLeftAsTheyWere()
        {
            var vSync = QualitySettings.vSyncCount;
            var rate = Application.targetFrameRate;
            var applier = new GameObject("TestApplier").AddComponent<SettingsApplier>();
            yield return null;
            Assert.AreEqual(1, QualitySettings.vSyncCount);
            _settings.SetFrameLimit(60);
            _settings.SetVSync(false);
            Assert.AreEqual(0, QualitySettings.vSyncCount);
            Assert.AreEqual(60, Application.targetFrameRate);
            Object.DestroyImmediate(applier.gameObject);
            Assert.AreEqual(vSync, QualitySettings.vSyncCount);
            Assert.AreEqual(rate, Application.targetFrameRate);
        }

        [UnityTest]
        public IEnumerator Reset_BringsTheVideoBack_AndTheRowsWithIt()
        {
            yield return null;
            _settings.SetVSync(false);
            _settings.SetFrameLimit(60);
            _settings.SetBrightness(1.4f);
            _settings.SetFilmGrain(false);
            _settings.SetScreenSize(new Vector2Int(1280, 720));
            _options.Show();
            _options.OpenTab(OptionsScreen.Tab.Video, false);
            yield return null;
            yield return Tap(_gamepad.dpad.up); // round to the buttons, or stays: either way the reset is a tap away
            var reset = _options.Items.Count - 2;
            for (var i = 0; i < _options.Items.Count && _options.SelectedIndex != reset; i++)
                yield return Tap(_gamepad.dpad.down);
            yield return Tap(_gamepad.buttonSouth);
            Assert.IsTrue(_confirm.IsVisible);
            yield return Tap(_gamepad.dpad.right);
            yield return Tap(_gamepad.dpad.down);
            yield return Tap(_gamepad.buttonSouth);
            Assert.IsTrue(_settings.VSync);
            Assert.AreEqual(0, _settings.FrameLimit);
            Assert.AreEqual(1f, _settings.Brightness);
            Assert.IsTrue(_settings.FilmGrain);
            Assert.AreEqual(ScreenSizes.Automatic, _settings.ScreenSize);
            foreach (var item in _options.Items)
                Assert.AreEqual(!item.IsAvailable, item.Element.ClassListContains("menu-item--unavailable"));
        }

        [UnityTest]
        public IEnumerator ACameraThatIsDestroyed_LeavesTheEffectsToTheNext()
        {
            yield return null;
            yield return null;
            Object.DestroyImmediate(_high.gameObject);
            yield return null;
            yield return null;
            Assert.IsTrue(HasEffects(_low));
        }

        [UnityTest]
        public IEnumerator Brightness_ByKeyboard_ChangesThePicture_AndCanBeReset()
        {
            yield return null;
            _options.Show();
            yield return null;
            _brightness.Show();
            yield return null;
            var picture = _menus.GetComponent<UIDocument>().rootVisualElement.Q<VisualElement>("brightness-picture");
            var key = (CalibrationKey)picture[0];
            var before = key.Color.r;
            yield return Tap(_keyboard.rightArrowKey);
            Assert.AreEqual(1.05f, _settings.Brightness, 0.001f);
            Assert.Greater(key.Color.r, before);
            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.enterKey);
            Assert.AreEqual(1f, _settings.Brightness);
            Assert.AreEqual(before, key.Color.r, 0.0001f);
            yield return Tap(_keyboard.escapeKey);
            Assert.IsFalse(_brightness.IsVisible);
            Assert.IsTrue(_options.IsVisible);
        }
    }
}
