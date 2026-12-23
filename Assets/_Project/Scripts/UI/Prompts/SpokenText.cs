#nullable enable

using Aurora.Core;
using UnityEngine.UIElements;

namespace Aurora.UI
{
    /// <summary>Puts the player's choices for what characters say (F4-02) on a panel; the look is in its USS.</summary>
    public static class SpokenText
    {
        private const string LargeClass = "spoken--large";
        private const string LargestClass = "spoken--largest";
        private const string PlainClass = "spoken--plain";

        public static void Style(VisualElement element)
        {
            if (!Services.TryGet<ISettingsService>(out var settings))
                return;
            element.EnableInClassList(LargeClass, settings.TextSize == 1);
            element.EnableInClassList(LargestClass, settings.TextSize >= 2);
            element.EnableInClassList(PlainClass, settings.PlainTextBackground);
        }

        public static bool ShowsBalloonNames => Services.TryGet<ISettingsService>(out var settings) && settings.BalloonNames;
    }
}
