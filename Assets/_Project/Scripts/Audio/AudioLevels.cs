#nullable enable

using UnityEngine;

namespace Aurora.Audio
{
    /// <summary>Slider position to mixer decibels.</summary>
    public static class AudioLevels
    {
        public const float SilenceDb = -80f;

        /// <summary>
        /// The slider squared, in dB: the ear hears loudness roughly that way, so half on the slider
        /// sounds like half (the same curve as the overall volume).
        /// </summary>
        public static float ToDecibels(float slider) =>
            slider <= 0.01f ? SilenceDb : 40f * Mathf.Log10(Mathf.Min(slider, 1f));

        /// <summary>The slider position that gives these decibels.</summary>
        public static float FromDecibels(float decibels) =>
            decibels <= SilenceDb ? 0f : Mathf.Min(1f, Mathf.Pow(10f, decibels / 40f));
    }
}
