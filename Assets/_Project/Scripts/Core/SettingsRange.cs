#nullable enable

namespace Aurora.Core
{
    /// <summary>Limits and starting values of the player's settings (F4-01).</summary>
    public static class SettingsRange
    {
        public const float DefaultVolume = 1f;
        public const float DefaultSensitivity = 1f;
        public const float MinSensitivity = 0.5f;
        public const float MaxSensitivity = 2f;
        public const float DefaultVibration = 1f;
        public const float DefaultUiScale = 1f;
        public const float MinUiScale = 0.8f;
        public const float MaxUiScale = 1.5f;

        /// <summary>Sizes of what is said: normal, large, very large.</summary>
        public const int TextSizes = 3;
    }
}
