#nullable enable

namespace Aurora.Core
{
    /// <summary>
    /// Player settings, kept apart from progress (codespec.md §7). Only the language so far; F4-01
    /// and F4-02 add the rest.
    /// </summary>
    public interface ISettingsService
    {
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
