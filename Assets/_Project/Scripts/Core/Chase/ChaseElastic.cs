#nullable enable

using UnityEngine;

namespace Aurora.Core
{
    /// <summary>
    /// The chaser's rubber band (F3-02), pure and testable. Close: it eases off, so a near-miss
    /// never turns into an unfair catch. Far and off screen: it catches up, so the chase never
    /// goes slack. Nothing is random.
    /// </summary>
    public static class ChaseElastic
    {
        /// <param name="distance">Gap between chaser and Tomás along the floor (units).</param>
        /// <param name="chaserOnScreen">Catch-up is only allowed while the player can't see it.</param>
        /// <param name="playerBusy">Tomás is working an obstacle with a tool.</param>
        public static float TargetSpeed(ChaseSettings s, float distance, bool chaserOnScreen, bool playerBusy, bool tolerant)
        {
            var factor = tolerant ? s.TolerantSpeedFactor : 1f;
            if (playerBusy)
                return s.MechanismSpeed * factor;

            var near = NearDistance(s, tolerant);
            float speed;
            if (distance <= near)
                speed = s.NearSpeed;
            else if (distance <= s.FarDistance)
                speed = Mathf.Lerp(s.NearSpeed, s.BaseSpeed, Mathf.InverseLerp(near, s.FarDistance, distance));
            else if (chaserOnScreen || s.CatchUpRamp <= 0f)
                speed = s.BaseSpeed;
            else
                speed = Mathf.Lerp(s.BaseSpeed, s.CatchUpSpeed, (distance - s.FarDistance) / s.CatchUpRamp);

            return speed * factor;
        }

        /// <summary>Moves the current speed towards the target at the chase's acceleration.</summary>
        public static float Step(ChaseSettings s, float current, float target, float deltaTime) =>
            Mathf.MoveTowards(current, target, s.Acceleration * deltaTime);

        public static float NearDistance(ChaseSettings s, bool tolerant) =>
            s.NearDistance + (tolerant ? s.TolerantExtraNear : 0f);

        public static float CatchDistance(ChaseSettings s, bool tolerant) =>
            tolerant ? s.TolerantCatchDistance : s.CatchDistance;

        public static bool IsCaught(ChaseSettings s, float distance, bool tolerant) =>
            distance <= CatchDistance(s, tolerant);

        public static float ObstacleDelay(ChaseSettings s, float seconds, bool tolerant) =>
            tolerant ? seconds * s.TolerantObstacleFactor : seconds;
    }
}
