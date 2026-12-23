#nullable enable

namespace Aurora.Core
{
    /// <summary>Gamepad vibration (F4-02), at the player's strength; silent without a gamepad in use.</summary>
    public interface IVibrationService
    {
        void Play(VibrationKind kind);
    }
}
