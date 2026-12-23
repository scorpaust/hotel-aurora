#nullable enable

using Aurora.Core;
using UnityEngine;

namespace Aurora.UI
{
    /// <summary>
    /// Puts the saved settings into effect (F4-01): on start and whenever one changes; the player's keys
    /// (F4-02) are read once and saved as they change. Also stops the
    /// world's sound while the game is paused (stopping the clock does not). Fullscreen is
    /// remembered on PC only: a browser allows it only after a click or a key, never on its own.
    /// </summary>
    public sealed class SettingsApplier : MonoBehaviour
    {
        private ISettingsService? _settings;
        private IGameStateService? _state;
        private IInputBindings? _bindings;

        private static bool IsWeb => Application.platform == RuntimePlatform.WebGLPlayer;

        private void Update()
        {
            if (_settings != null || !Services.TryGet<ISettingsService>(out var settings) ||
                !Services.TryGet<IGameStateService>(out var state) || !Services.TryGet<IInputService>(out var input))
                return;
            _state = state;
            state.StateChanged += OnStateChanged;
            _settings = settings;
            settings.Changed += Apply;
            Apply();
            _bindings = input.Bindings;
            _bindings.Load(settings.BindingOverrides);
            _bindings.Changed += SaveBindings;
            if (!IsWeb && !Application.isEditor && Screen.fullScreen != settings.Fullscreen)
                ApplyFullscreen(settings.Fullscreen);
            enabled = false;
        }

        private void OnDestroy()
        {
            if (_settings != null)
                _settings.Changed -= Apply;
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
        }

        public static void SetFullscreen(ISettingsService settings, bool on)
        {
            if (!IsWeb)
                settings.SetFullscreen(on);
            ApplyFullscreen(on);
        }

        private static void ApplyFullscreen(bool on)
        {
            if (IsWeb || Application.isEditor)
            {
                Screen.fullScreen = on;
                return;
            }

            var display = Screen.currentResolution;
            if (on)
                Screen.SetResolution(display.width, display.height, FullScreenMode.FullScreenWindow);
            else
                Screen.SetResolution(Mathf.RoundToInt(display.width * 0.75f), Mathf.RoundToInt(display.height * 0.75f), FullScreenMode.Windowed);
        }
    }
}
