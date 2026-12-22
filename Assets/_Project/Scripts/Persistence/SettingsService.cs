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

        public SettingsService(SaveSlotStore store)
        {
            _store = store;
            _data = store.LoadSettings();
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

        private async Awaitable SaveAsync()
        {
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
    }
}
