#nullable enable

namespace Aurora.Core
{
    /// <summary>
    /// What V-Sync and the frame limit ask of the engine (F4-05). A limit only counts without V-Sync. In a
    /// browser the page always follows the screen, so there is only the limit.
    /// </summary>
    public readonly struct FramePacing
    {
        /// <summary>No limit, for Application.targetFrameRate.</summary>
        public const int Unlimited = -1;

        private FramePacing(int vSyncCount, int targetFrameRate)
        {
            VSyncCount = vSyncCount;
            TargetFrameRate = targetFrameRate;
        }

        public int VSyncCount { get; }
        public int TargetFrameRate { get; }

        /// <param name="limit">Frames per second; 0 is no limit.</param>
        public static FramePacing For(bool vSync, int limit, bool isWeb)
        {
            var follows = isWeb ? limit <= 0 : vSync;
            return follows ? new FramePacing(1, Unlimited) : new FramePacing(0, limit > 0 ? limit : Unlimited);
        }

        /// <summary>The next limit in the list, going round. One that is not there starts from the first.</summary>
        public static int NextLimit(int current, int step, bool isWeb)
        {
            var limits = isWeb ? SettingsRange.WebFrameLimits : SettingsRange.FrameLimits;
            var index = System.Array.IndexOf(limits, current);
            return index < 0 ? limits[0] : limits[(index + step + limits.Length) % limits.Length];
        }
    }
}
