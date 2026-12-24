#nullable enable

using System.Collections.Generic;
using System.Linq;
using Aurora.Core;
using UnityEngine;

namespace Aurora.UI
{
    /// <summary>
    /// Puts the saved settings into effect (F4-01): on start and whenever one changes; the player's keys
    /// (F4-02) are read once and saved as they change. Also stops the
    /// world's sound while the game is paused (stopping the clock does not). Fullscreen is
    /// remembered on PC only: a browser allows it only after a click or a key, never on its own. The size
    /// of the picture (F4-05) is a PC setting too. Brightness and grain: VideoEffects.
    /// </summary>
    public sealed class SettingsApplier : MonoBehaviour
    {
        private ISettingsService? _settings;
        private IGameStateService? _state;
        private IInputBindings? _bindings;

        private int _originalVSync;
        private int _originalFrameRate;

        /// <summary>Only a PC lets the game choose the size of its picture and V-Sync.</summary>
        public static bool IsDesktop => Application.isEditor || (!IsWeb && !Application.isMobilePlatform);

        public static bool IsWeb => Application.platform == RuntimePlatform.WebGLPlayer;

        private void Update()
        {
            if (_settings != null || !Services.TryGet<ISettingsService>(out var settings) ||
                !Services.TryGet<IGameStateService>(out var state) || !Services.TryGet<IInputService>(out var input))
                return;
            _state = state;
            state.StateChanged += OnStateChanged;
            _settings = settings;
            _originalVSync = QualitySettings.vSyncCount;
            _originalFrameRate = Application.targetFrameRate;
            settings.Changed += Apply;
            Apply();
            _bindings = input.Bindings;
            _bindings.Load(settings.BindingOverrides);
            _bindings.Changed += SaveBindings;
            // The size too: Unity remembers the last one, and the monitor may be another by now.
            if (IsDesktop && !Application.isEditor && (Screen.fullScreen != settings.Fullscreen ||
                    PixelsFor(settings, settings.Fullscreen) != new Vector2Int(Screen.width, Screen.height)))
                ApplyScreen(settings, settings.Fullscreen);
            enabled = false;
        }

        private void OnDestroy()
        {
            if (_settings != null)
            {
                _settings.Changed -= Apply;
                // In the Editor these would stay changed in the project.
                QualitySettings.vSyncCount = _originalVSync;
                Application.targetFrameRate = _originalFrameRate;
            }

            if (_bindings != null)
                _bindings.Changed -= SaveBindings;
            if (_state == null)
                return;
            _state.StateChanged -= OnStateChanged;
            AudioListener.pause = false;
        }

        private void SaveBindings() => _settings!.SetBindingOverrides(_bindings!.Save());

        // The menus' own sounds ignore it (MenuSounds).
        private static void OnStateChanged(GameState state) => AudioListener.pause = state == GameState.Paused;

        // Squared: the ear hears loudness roughly that way, so half on the slider sounds like half.
        private void Apply()
        {
            var volume = _settings!.MasterVolume;
            AudioListener.volume = volume * volume;

            // A phone keeps the engine's own pace (F7-04).
            if (!IsDesktop && !IsWeb)
                return;
            var pacing = FramePacing.For(_settings.VSync, _settings.FrameLimit, IsWeb);
            if (QualitySettings.vSyncCount != pacing.VSyncCount)
                QualitySettings.vSyncCount = pacing.VSyncCount;
            if (Application.targetFrameRate != pacing.TargetFrameRate)
                Application.targetFrameRate = pacing.TargetFrameRate;
        }

        public static void SetFullscreen(ISettingsService settings, bool on)
        {
            if (!IsWeb)
                settings.SetFullscreen(on);
            ApplyScreen(settings, on);
        }

        /// <summary>The sizes on offer for the current mode, automatic first.</summary>
        public static List<Vector2Int> SizeChoices() => SizeChoices(Screen.fullScreen);

        private static List<Vector2Int> SizeChoices(bool fullscreen) =>
            ScreenSizes.Choices(Screen.resolutions.Select(r => new Vector2Int(r.width, r.height)), Display, fullscreen);

        public static void StepSize(ISettingsService settings, int step)
        {
            var choices = SizeChoices();
            var index = choices.IndexOf(ScreenSizes.Usable(settings.ScreenSize, choices));
            settings.SetScreenSize(choices[(index + step + choices.Count) % choices.Count]);
            ApplyScreen(settings, Screen.fullScreen);
        }

        // Not Screen.currentResolution: in fullscreen that is the size the game asked for, not the monitor's.
        private static Vector2Int Display
        {
            get
            {
                var display = Screen.mainWindowDisplayInfo;
                return new Vector2Int(display.width, display.height);
            }
        }

        private static Vector2Int PixelsFor(ISettingsService settings, bool fullscreen) =>
            ScreenSizes.InPixels(ScreenSizes.Usable(settings.ScreenSize, SizeChoices(fullscreen)), Display, fullscreen);

        private static void ApplyScreen(ISettingsService settings, bool fullscreen)
        {
            if (!IsDesktop || Application.isEditor)
            {
                Screen.fullScreen = fullscreen;
                return;
            }

            var size = PixelsFor(settings, fullscreen);
            Screen.SetResolution(size.x, size.y, fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }
    }
}
