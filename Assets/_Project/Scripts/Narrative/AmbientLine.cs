#nullable enable

using System;
using UnityEngine;

namespace Aurora.Narrative
{
    /// <summary>A line said over the speaker's head without pausing the game.</summary>
    [Serializable]
    public struct AmbientLine
    {
        public string SpeakerId;
        public string LineKey;

        [Tooltip("Higher goes first and interrupts a lower one already on screen.")]
        public int Priority;

        [Tooltip("Seconds on screen.")]
        public float Duration;

        public AmbientLine(string speakerId, string lineKey, int priority = 0, float duration = 3f)
        {
            SpeakerId = speakerId;
            LineKey = lineKey;
            Priority = priority;
            Duration = duration;
        }
    }
}
