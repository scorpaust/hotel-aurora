#nullable enable

using System;
using Aurora.Core;

namespace Aurora.Hotel
{
    /// <summary>
    /// What every "caught" shares (F3-02 chases, F3-03 the lift): the count of catches that picks
    /// the hotel's line, deterministically (first catch always the first line, never the same twice
    /// in a row, a locked line only after its story flag). The screen itself is the CaughtPanel,
    /// raised with the line's key on SO_ChaseCaught and lifted by SO_ChaseRestarted.
    /// </summary>
    public static class HotelCaught
    {
        public const string TotalCaughtFlag = "perseguicao.apanhado.total";

        /// <summary>Counts this catch and returns the line to show.</summary>
        public static string NextLine(string[] lineKeys, string lockedLineKey, string lockedLineFlag)
        {
            var fallback = lineKeys.Length > 0 ? lineKeys[0] : string.Empty;
            if (!Services.TryGet<IWorldFlagsService>(out var flags))
                return fallback;
            var total = flags.Increment(TotalCaughtFlag);
            return CaughtLines.Pick(lineKeys, total,
                key => key != lockedLineKey || string.IsNullOrEmpty(lockedLineFlag) || flags.GetFlag(lockedLineFlag) != 0);
        }

        public static void Vibrate(VibrationKind kind)
        {
            if (Services.TryGet<IVibrationService>(out var vibration))
                vibration.Play(kind);
        }

        /// <summary>The twelve lines of the hotel (F3-02), in order.</summary>
        public static string[] DefaultLines()
        {
            var keys = new string[12];
            for (var i = 0; i < keys.Length; i++)
                keys[i] = $"hotel.caught.{i + 1:00}";
            return keys;
        }
    }
}
