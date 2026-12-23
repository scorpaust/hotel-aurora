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
            _data.LanternSensitivity = Mathf.Clamp(_data.LanternSensitivity, SettingsRange.MinSensitivity, SettingsRange.MaxSensitivity);
        }

        public float MasterVolume => _data.MasterVolume;

        public void SetMasterVolume(float value)
        {
            _data.MasterVolume = Mathf.Round(Mathf.Clamp01(value) * 100f) / 100f;
            _ = SaveAsync();
        }

        public bool Fullscreen => _data.Fullscreen;

        public void SetFullscreen(bool value)
        {
            _data.Fullscreen = value;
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
            _data.MasterVolume = SettingsRange.DefaultVolume;
            _data.LanternSensitivity = SettingsRange.DefaultSensitivity;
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

        /// <summary>One write at a time: a slider changes faster than the disk, and two writes would share the temporary file.</summary>
        private async Awaitable SaveAsync()
        {
            Changed?.Invoke();
            _dirty = true;
            if (_saving)
                return;

            _saving = true;
            try
            {
                while (_dirty)
                {
                    _dirty = false;
                    await StorageTask.RunAsync(() => _store.SaveSettings(_data));
                }
            }
            catch (Exception e)
            {
                // The choice still applies to this session; it just will not be remembered.
                Debug.LogWarning($"[SettingsService] Could not save the settings: {e.Message}");
            }
            finally
            {
                _saving = false;
            }
        }
    }
}
