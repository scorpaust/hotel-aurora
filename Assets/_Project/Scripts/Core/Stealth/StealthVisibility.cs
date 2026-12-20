#nullable enable

namespace Aurora.Core
{
    /// <summary>
    /// How visible Tomás is before distance (F3-01, numbers from the director): hidden 0; crouched
    /// 0 in the dark and 0.5 in the light; standing 0.35 in the dark and 1 in the light; running
    /// ×1.25; a lit lantern replaces everything with 2.5, which makes enemies notice him very fast.
    /// </summary>
    public static class StealthVisibility
    {
        public const float CrouchingInLight = 0.5f;
        public const float StandingInDark = 0.35f;
        public const float StandingInLight = 1f;
        public const float RunningFactor = 1.25f;
        public const float LanternOn = 2.5f;

        public static float Of(bool isHidden, bool isCrouching, bool isInLight, bool isRunning, bool lanternOn)
        {
            if (isHidden)
                return 0f;
            if (lanternOn)
                return LanternOn;

            var visibility = isCrouching
                ? isInLight ? CrouchingInLight : 0f
                : isInLight ? StandingInLight : StandingInDark;
            return isRunning ? visibility * RunningFactor : visibility;
        }

        /// <summary>Full gain up to 2 units away, falling linearly to 0.4 at the edge of sight.</summary>
        public static float DistanceFactor(float distance, float sightRange)
        {
            const float near = 2f;
            if (distance <= near)
                return 1f;
            if (sightRange <= near)
                return 0.4f;
            var t = UnityEngine.Mathf.Clamp01((distance - near) / (sightRange - near));
            return UnityEngine.Mathf.Lerp(1f, 0.4f, t);
        }
    }
}
