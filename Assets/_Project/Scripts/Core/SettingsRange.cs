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

        public const float DefaultTouchSize = 1f;
        public const float MinTouchSize = 0.8f;
        public const float MaxTouchSize = 1.5f;
        public const float DefaultTouchOpacity = 0.6f;
        public const float MinTouchOpacity = 0.2f;

        public const float DefaultBrightness = 1f;
        public const float MinBrightness = 0.5f;
        public const float MaxBrightness = 1.5f;

        /// <summary>Frames per second to choose from; 0 is no limit (F4-05).</summary>
        public static readonly int[] FrameLimits = { 0, 30, 60, 120 };
        public static readonly int[] WebFrameLimits = { 0, 30 };

        /// <summary>Sizes of what is said: normal, large, very large.</summary>
        public const int TextSizes = 3;
    }
}
