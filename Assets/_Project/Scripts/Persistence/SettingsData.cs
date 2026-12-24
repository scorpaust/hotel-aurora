#nullable enable

using Aurora.Core;

namespace Aurora.Persistence
{
    /// <summary>
    /// Player settings, kept in their own file so a broken or deleted progress slot never takes
    /// them along (codespec.md §7).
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
        public float MusicVolume { get; set; } = SettingsRange.DefaultVolume;
        public float SfxVolume { get; set; } = SettingsRange.DefaultVolume;
        public float AmbienceVolume { get; set; } = SettingsRange.DefaultVolume;
        public bool Fullscreen { get; set; } = true;
        /// <summary>0 × 0 = automatic (F4-05).</summary>
        public int ScreenWidth { get; set; }
        public int ScreenHeight { get; set; }
        public bool VSync { get; set; } = true;
        public int FrameLimit { get; set; }
        public float Brightness { get; set; } = SettingsRange.DefaultBrightness;
        public bool FilmGrain { get; set; } = true;
        public float LanternSensitivity { get; set; } = SettingsRange.DefaultSensitivity;
        public bool ToggleRun { get; set; }
        public bool ToggleCrouch { get; set; }
        public bool ToggleFocus { get; set; }
        public float Vibration { get; set; } = SettingsRange.DefaultVibration;
        public float UiScale { get; set; } = SettingsRange.DefaultUiScale;
        public int TextSize { get; set; }
        public bool PlainTextBackground { get; set; }
        public bool BalloonNames { get; set; }
        public bool ThreatArrows { get; set; }
        public float TouchSize { get; set; } = SettingsRange.DefaultTouchSize;
        public float TouchOpacity { get; set; } = SettingsRange.DefaultTouchOpacity;
        public bool TouchMirrored { get; set; }
        public bool TouchEffects { get; set; } = true;
        public string TouchPlacements { get; set; } = string.Empty;
    }
}
