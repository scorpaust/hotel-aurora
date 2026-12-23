#nullable enable

using Aurora.Core;

namespace Aurora.Persistence
{
    /// <summary>
    /// Player settings, kept in their own file so a broken or deleted progress slot never takes
    /// them along (codespec.md §7). F4-01/F4-02 fill in the actual options.
    /// </summary>
    public sealed class SettingsData
    {
        public const int CurrentVersion = 1;

        public int SettingsVersion { get; set; } = CurrentVersion;
        /// <summary>Empty = the player has not chosen: follow the system or browser (F2-04).</summary>
        public string LocaleCode { get; set; } = string.Empty;
        public bool TolerantChase { get; set; }
        public bool ReduceFlashes { get; set; }
        public bool ReduceCameraShake { get; set; }
        public string BindingOverridesJson { get; set; } = string.Empty;
        public float MasterVolume { get; set; } = SettingsRange.DefaultVolume;
        public bool Fullscreen { get; set; } = true;
        public float LanternSensitivity { get; set; } = SettingsRange.DefaultSensitivity;
    }
}
