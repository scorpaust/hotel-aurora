#nullable enable

using System;
using UnityEngine;

namespace Aurora.Core
{
    /// <summary>
    /// Where a threat has just made a sound (F4-02), so whoever cannot hear it can be shown.
    /// Enemies report; the UI draws. Not NoiseSystem, which is what enemies hear.
    /// </summary>
    public sealed class ThreatSounds
    {
        public event Action<Vector2>? Heard;

        public void Report(Vector2 position) => Heard?.Invoke(position);

        public static void ReportAt(Vector2 position)
        {
            if (Services.TryGet<ThreatSounds>(out var sounds))
                sounds.Report(position);
        }
    }
}
