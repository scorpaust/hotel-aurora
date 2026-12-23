#nullable enable

namespace Aurora.Core
{
    /// <summary>
    /// Player settings, kept apart from progress (codespec.md §7). Only the language so far; F4-01
    /// and F4-02 add the rest.
    /// </summary>
    public interface ISettingsService
    {
        /// <summary>Something changed: whoever applies settings (volume, screen) applies them again.</summary>
        event System.Action? Changed;

        /// <summary>Overall volume, 0–1 (F4-01).</summary>
        float MasterVolume { get; }

        void SetMasterVolume(float value);

        /// <summary>Fullscreen on PC; in a browser it is never remembered.</summary>
        bool Fullscreen { get; }

        void SetFullscreen(bool value);

        /// <summary>Multiplies how fast the mouse tilts the lantern (SettingsRange).</summary>
        float LanternSensitivity { get; }

        void SetLanternSensitivity(float value);

        /// <summary>The options screen back to how it came. The language stays: it is not a preference to undo.</summary>
        void ResetToDefaults();

        /// <summary>Empty while the player has not chosen: follow the system or browser.</summary>
        string LocaleCode { get; }

        void SetLocaleCode(string code);

        /// <summary>F3-02 accessibility: chasers 15 % slower and a more generous rubber band.</summary>
        bool TolerantChase { get; }

        void SetTolerantChase(bool value);

        /// <summary>F3-03 comfort hook (F4-02 shows it): no light ever goes fully dark, no full-screen flashes.</summary>
        bool ReduceFlashes { get; }

        void SetReduceFlashes(bool value);

        /// <summary>F3-03 comfort hook (F4-02 shows it): no camera shake; objects shake instead.</summary>
        bool ReduceCameraShake { get; }

        void SetReduceCameraShake(bool value);
    }
}
