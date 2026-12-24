#nullable enable

using System;
using Aurora.Core;
using UnityEngine;

namespace Aurora.Persistence
{
    /// <summary>ISettingsService over settings.json: read once at start, written whenever something changes.</summary>
    public sealed class SettingsService : ISettingsService
    {
        private readonly SaveSlotStore _store;
        private readonly SettingsData _data;
        private bool _saving;
        private bool _dirty;

        public event Action? Changed;

        public SettingsService(SaveSlotStore store)
        {
            _store = store;
            _data = store.LoadSettings();
            _data.MasterVolume = Mathf.Clamp01(_data.MasterVolume);
            _data.MusicVolume = Mathf.Clamp01(_data.MusicVolume);
            _data.SfxVolume = Mathf.Clamp01(_data.SfxVolume);
            _data.AmbienceVolume = Mathf.Clamp01(_data.AmbienceVolume);
            _data.Brightness = Mathf.Clamp(_data.Brightness, SettingsRange.MinBrightness, SettingsRange.MaxBrightness);
            if (Array.IndexOf(SettingsRange.FrameLimits, _data.FrameLimit) < 0)
                _data.FrameLimit = 0;
            _data.LanternSensitivity = Mathf.Clamp(_data.LanternSensitivity, SettingsRange.MinSensitivity, SettingsRange.MaxSensitivity);
            _data.Vibration = Mathf.Clamp01(_data.Vibration);
            _data.UiScale = Mathf.Clamp(_data.UiScale, SettingsRange.MinUiScale, SettingsRange.MaxUiScale);
            _data.TextSize = Mathf.Clamp(_data.TextSize, 0, SettingsRange.TextSizes - 1);
            _data.BindingOverridesJson ??= string.Empty;
            _data.TouchSize = Mathf.Clamp(_data.TouchSize, SettingsRange.MinTouchSize, SettingsRange.MaxTouchSize);
            _data.TouchOpacity = Mathf.Clamp(_data.TouchOpacity, SettingsRange.MinTouchOpacity, 1f);
            _data.TouchPlacements ??= string.Empty;
        }

        public float MasterVolume => _data.MasterVolume;

        public void SetMasterVolume(float value)
        {
            _data.MasterVolume = RoundVolume(value);
            _ = SaveAsync();
        }

        public float MusicVolume => _data.MusicVolume;

        public void SetMusicVolume(float value)
        {
            _data.MusicVolume = RoundVolume(value);
            _ = SaveAsync();
        }

        public float SfxVolume => _data.SfxVolume;

        public void SetSfxVolume(float value)
        {
            _data.SfxVolume = RoundVolume(value);
            _ = SaveAsync();
        }

        public float AmbienceVolume => _data.AmbienceVolume;

        public void SetAmbienceVolume(float value)
        {
            _data.AmbienceVolume = RoundVolume(value);
            _ = SaveAsync();
        }

        private static float RoundVolume(float value) => Mathf.Round(Mathf.Clamp01(value) * 100f) / 100f;

        public bool Fullscreen => _data.Fullscreen;

        public void SetFullscreen(bool value)
        {
            _data.Fullscreen = value;
            _ = SaveAsync();
        }

        public Vector2Int ScreenSize => new(_data.ScreenWidth, _data.ScreenHeight);

        public void SetScreenSize(Vector2Int value)
        {
            _data.ScreenWidth = value.x;
            _data.ScreenHeight = value.y;
            _ = SaveAsync();
        }

        public bool VSync => _data.VSync;

        public void SetVSync(bool value)
        {
            _data.VSync = value;
            _ = SaveAsync();
        }

        public int FrameLimit => _data.FrameLimit;

        public void SetFrameLimit(int value)
        {
            _data.FrameLimit = value;
            _ = SaveAsync();
        }

        public float Brightness => _data.Brightness;

        public void SetBrightness(float value)
        {
            _data.Brightness = Mathf.Round(Mathf.Clamp(value, SettingsRange.MinBrightness, SettingsRange.MaxBrightness) * 100f) / 100f;
            _ = SaveAsync();
        }

        public bool FilmGrain => _data.FilmGrain;

        public void SetFilmGrain(bool value)
        {
            _data.FilmGrain = value;
            _ = SaveAsync();
        }

        public float LanternSensitivity => _data.LanternSensitivity;

        public void SetLanternSensitivity(float value)
        {
            var clamped = Mathf.Clamp(value, SettingsRange.MinSensitivity, SettingsRange.MaxSensitivity);
            _data.LanternSensitivity = Mathf.Round(clamped * 100f) / 100f;
            _ = SaveAsync();
        }

        public void ResetToDefaults()
        {
            var fresh = new SettingsData();
            _data.MasterVolume = fresh.MasterVolume;
            _data.MusicVolume = fresh.MusicVolume;
            _data.SfxVolume = fresh.SfxVolume;
            _data.AmbienceVolume = fresh.AmbienceVolume;
            _data.ScreenWidth = fresh.ScreenWidth;
            _data.ScreenHeight = fresh.ScreenHeight;
            _data.VSync = fresh.VSync;
            _data.FrameLimit = fresh.FrameLimit;
            _data.Brightness = fresh.Brightness;
            _data.FilmGrain = fresh.FilmGrain;
            _data.LanternSensitivity = fresh.LanternSensitivity;
            _data.TolerantChase = fresh.TolerantChase;
            _data.ReduceFlashes = fresh.ReduceFlashes;
            _data.ReduceCameraShake = fresh.ReduceCameraShake;
            _data.ToggleRun = fresh.ToggleRun;
            _data.ToggleCrouch = fresh.ToggleCrouch;
            _data.ToggleFocus = fresh.ToggleFocus;
            _data.Vibration = fresh.Vibration;
            _data.UiScale = fresh.UiScale;
            _data.TextSize = fresh.TextSize;
            _data.PlainTextBackground = fresh.PlainTextBackground;
            _data.BalloonNames = fresh.BalloonNames;
            _data.ThreatArrows = fresh.ThreatArrows;
            _data.TouchSize = fresh.TouchSize;
            _data.TouchOpacity = fresh.TouchOpacity;
            _data.TouchMirrored = fresh.TouchMirrored;
            _data.TouchEffects = fresh.TouchEffects;
            _data.TouchPlacements = fresh.TouchPlacements;
            _data.BindingOverridesJson = fresh.BindingOverridesJson;
            _ = SaveAsync();
        }

        public string LocaleCode => _data.LocaleCode;

        public void SetLocaleCode(string code)
        {
            if (_data.LocaleCode == code)
                return;

            _data.LocaleCode = code;
            _ = SaveAsync();
        }

        public bool TolerantChase => _data.TolerantChase;

        public void SetTolerantChase(bool value)
        {
            if (_data.TolerantChase == value)
                return;

            _data.TolerantChase = value;
            _ = SaveAsync();
        }

        public bool ReduceFlashes => _data.ReduceFlashes;

        public void SetReduceFlashes(bool value)
        {
            if (_data.ReduceFlashes == value)
                return;

            _data.ReduceFlashes = value;
            _ = SaveAsync();
        }

        public bool ReduceCameraShake => _data.ReduceCameraShake;

        public void SetReduceCameraShake(bool value)
        {
            if (_data.ReduceCameraShake == value)
                return;

            _data.ReduceCameraShake = value;
            _ = SaveAsync();
        }

        public bool ToggleRun => _data.ToggleRun;

        public void SetToggleRun(bool value)
        {
            if (_data.ToggleRun == value)
                return;

            _data.ToggleRun = value;
            _ = SaveAsync();
        }

        public bool ToggleCrouch => _data.ToggleCrouch;

        public void SetToggleCrouch(bool value)
        {
            if (_data.ToggleCrouch == value)
                return;

            _data.ToggleCrouch = value;
            _ = SaveAsync();
        }

        public bool ToggleFocus => _data.ToggleFocus;

        public void SetToggleFocus(bool value)
        {
            if (_data.ToggleFocus == value)
                return;

            _data.ToggleFocus = value;
            _ = SaveAsync();
        }

        public bool PlainTextBackground => _data.PlainTextBackground;

        public void SetPlainTextBackground(bool value)
        {
            if (_data.PlainTextBackground == value)
                return;

            _data.PlainTextBackground = value;
            _ = SaveAsync();
        }

        public bool BalloonNames => _data.BalloonNames;

        public void SetBalloonNames(bool value)
        {
            if (_data.BalloonNames == value)
                return;

            _data.BalloonNames = value;
            _ = SaveAsync();
        }

        public bool ThreatArrows => _data.ThreatArrows;

        public void SetThreatArrows(bool value)
        {
            if (_data.ThreatArrows == value)
                return;

            _data.ThreatArrows = value;
            _ = SaveAsync();
        }

        public float Vibration => _data.Vibration;

        public void SetVibration(float value)
        {
            _data.Vibration = Mathf.Round(Mathf.Clamp01(value) * 100f) / 100f;
            _ = SaveAsync();
        }

        public float UiScale => _data.UiScale;

        public void SetUiScale(float value)
        {
            _data.UiScale = Mathf.Round(Mathf.Clamp(value, SettingsRange.MinUiScale, SettingsRange.MaxUiScale) * 100f) / 100f;
            _ = SaveAsync();
        }

        public int TextSize => _data.TextSize;

        public void SetTextSize(int value)
        {
            _data.TextSize = Mathf.Clamp(value, 0, SettingsRange.TextSizes - 1);
            _ = SaveAsync();
        }

        public float TouchSize => _data.TouchSize;

        public void SetTouchSize(float value)
        {
            _data.TouchSize = Mathf.Round(Mathf.Clamp(value, SettingsRange.MinTouchSize, SettingsRange.MaxTouchSize) * 100f) / 100f;
            _ = SaveAsync();
        }

        public float TouchOpacity => _data.TouchOpacity;

        public void SetTouchOpacity(float value)
        {
            _data.TouchOpacity = Mathf.Round(Mathf.Clamp(value, SettingsRange.MinTouchOpacity, 1f) * 100f) / 100f;
            _ = SaveAsync();
        }

        public bool TouchMirrored => _data.TouchMirrored;

        public void SetTouchMirrored(bool value)
        {
            if (_data.TouchMirrored == value)
                return;

            _data.TouchMirrored = value;
            _ = SaveAsync();
        }

        public bool TouchEffects => _data.TouchEffects;

        public void SetTouchEffects(bool value)
        {
            if (_data.TouchEffects == value)
                return;

            _data.TouchEffects = value;
            _ = SaveAsync();
        }

        public string TouchPlacements => _data.TouchPlacements;

        public void SetTouchPlacements(string text)
        {
            if (_data.TouchPlacements == text)
                return;

            _data.TouchPlacements = text;
            _ = SaveAsync();
        }

        public string BindingOverrides => _data.BindingOverridesJson;

        public void SetBindingOverrides(string json)
        {
            if (_data.BindingOverridesJson == json)
                return;

            _data.BindingOverridesJson = json;
            _ = SaveAsync();
        }

        /// <summary>One write at a time: a slider changes faster than the disk, and two writes would share the temporary file.</summary>
        private async Awaitable SaveAsync()
        {
            Changed?.Invoke();
            _dirty = true;
            if (_saving)
                return;

            _saving = true;
            while (_dirty)
            {
                _dirty = false;
                try
                {
                    await StorageTask.RunAsync(() => _store.SaveSettings(_data));
                }
                catch (Exception e)
                {
                    // The choice still applies to this session; it just will not be remembered.
                    Debug.LogWarning($"[SettingsService] Could not save the settings: {e.Message}");
                }
            }

            _saving = false;
        }
    }
}
