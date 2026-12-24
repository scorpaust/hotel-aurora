#nullable enable

namespace Aurora.Core
{
    /// <summary>
    /// Player settings, kept apart from progress (codespec.md §7).
    /// </summary>
    public interface ISettingsService
    {
        /// <summary>Something changed: whoever applies settings (volume, screen) applies them again.</summary>
        event System.Action? Changed;

        /// <summary>Overall volume, 0–1 (F4-01).</summary>
        float MasterVolume { get; }

        void SetMasterVolume(float value);

        /// <summary>Volumes of each kind of sound, 0–1, on top of the overall one (F4-03).</summary>
        float MusicVolume { get; }

        void SetMusicVolume(float value);

        float SfxVolume { get; }

        void SetSfxVolume(float value);

        float AmbienceVolume { get; }

        void SetAmbienceVolume(float value);

        /// <summary>Fullscreen on PC; in a browser it is never remembered.</summary>
        bool Fullscreen { get; }

        void SetFullscreen(bool value);

        /// <summary>Size of the picture or window on PC; ScreenSizes.Automatic follows the screen (F4-05).</summary>
        UnityEngine.Vector2Int ScreenSize { get; }

        void SetScreenSize(UnityEngine.Vector2Int value);

        bool VSync { get; }

        void SetVSync(bool value);

        /// <summary>Frames per second, 0 for no limit; only counts without V-Sync.</summary>
        int FrameLimit { get; }

        void SetFrameLimit(int value);

        /// <summary>Brightness of the game picture, 1 as it was made (SettingsRange). The menus do not change.</summary>
        float Brightness { get; }

        void SetBrightness(float value);

        bool FilmGrain { get; }

        void SetFilmGrain(bool value);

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

        /// <summary>F4-02: each press switches it, instead of holding the button.</summary>
        bool ToggleRun { get; }

        void SetToggleRun(bool value);

        bool ToggleCrouch { get; }

        void SetToggleCrouch(bool value);

        bool ToggleFocus { get; }

        void SetToggleFocus(bool value);

        /// <summary>Gamepad vibration, 0 (off) to 1.</summary>
        float Vibration { get; }

        void SetVibration(float value);

        /// <summary>How big the player wants the UI; each screen grows only as far as it still fits.</summary>
        float UiScale { get; }

        void SetUiScale(float value);

        /// <summary>Size of what characters say: 0 normal, 1 large, 2 very large.</summary>
        int TextSize { get; }

        void SetTextSize(int value);

        /// <summary>Plain dark background behind what is said, instead of the paper.</summary>
        bool PlainTextBackground { get; }

        void SetPlainTextBackground(bool value);

        /// <summary>The balloons also say who is talking.</summary>
        bool BalloonNames { get; }

        void SetBalloonNames(bool value);

        /// <summary>An arrow at the edge of the screen for threats heard out of sight.</summary>
        bool ThreatArrows { get; }

        void SetThreatArrows(bool value);

        /// <summary>Size of the on-screen pad (F4-07); it grows only as far as it fits.</summary>
        float TouchSize { get; }

        void SetTouchSize(float value);

        /// <summary>How much of the pad shows while it is not being touched.</summary>
        float TouchOpacity { get; }

        void SetTouchOpacity(float value);

        /// <summary>Walking on the right, doing on the left.</summary>
        bool TouchMirrored { get; }

        void SetTouchMirrored(bool value);

        /// <summary>The pad rots in a chase and cracks with the lantern.</summary>
        bool TouchEffects { get; }

        void SetTouchEffects(bool value);

        /// <summary>The pieces the player moved, as TouchPlacements.Save wrote them; empty for their own places.</summary>
        string TouchPlacements { get; }

        void SetTouchPlacements(string text);

        /// <summary>The player's keys, as IInputBindings.Save wrote them; empty for the original ones.</summary>
        string BindingOverrides { get; }

        void SetBindingOverrides(string json);
    }
}
