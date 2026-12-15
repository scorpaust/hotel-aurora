using UnityEngine;

namespace Aurora.Core
{
    /// <summary>Finds a spot near the wanted one that is out of the lantern's beam (F2-02: Beatriz must not block it).</summary>
    public static class BeamAvoidance
    {
        private const float Step = 0.1f;

        /// <summary>
        /// The wanted point if it is already clear; otherwise the closest clear one straight up,
        /// or straight down within <paramref name="maxDown"/>. Falls back to the highest point
        /// tried when nothing within <paramref name="maxUp"/> is clear.
        /// </summary>
        public static Vector2 FindClear(Vector2 wanted, LanternCone beam, float maxUp = 1.5f, float maxDown = 0f)
        {
            if (!beam.Contains(wanted))
                return wanted;

            for (var offset = Step; offset <= Mathf.Max(maxUp, maxDown) + 0.001f; offset += Step)
            {
                if (offset <= maxUp + 0.001f && !beam.Contains(wanted + Vector2.up * offset))
                    return wanted + Vector2.up * offset;
                if (offset <= maxDown + 0.001f && !beam.Contains(wanted + Vector2.down * offset))
                    return wanted + Vector2.down * offset;
            }

            return wanted + Vector2.up * maxUp;
        }
    }
}
