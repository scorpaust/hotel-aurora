#nullable enable

using UnityEngine;

namespace Aurora.Core
{
    /// <summary>The player's brightness as exposure (F4-05). The calibration picture uses the same sum as the game.</summary>
    public static class Brightness
    {
        private const float StopsPerUnit = 2f;

        /// <summary>1 (100 %) is the picture as it was made; each half is one stop.</summary>
        public static float ToExposure(float brightness) => (brightness - SettingsRange.DefaultBrightness) * StopsPerUnit;

        public static bool IsNeutral(float brightness) => Mathf.Approximately(brightness, SettingsRange.DefaultBrightness);

        /// <summary>How a grey (0–1, as in an image) looks in the game at this brightness.</summary>
        public static Color Grey(float grey, float brightness)
        {
            var light = Mathf.GammaToLinearSpace(grey) * Mathf.Pow(2f, ToExposure(brightness));
            var shown = Mathf.LinearToGammaSpace(Mathf.Clamp01(light));
            return new Color(shown, shown, shown);
        }
    }
}
