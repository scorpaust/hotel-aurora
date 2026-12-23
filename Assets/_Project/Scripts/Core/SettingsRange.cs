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
    }
}
