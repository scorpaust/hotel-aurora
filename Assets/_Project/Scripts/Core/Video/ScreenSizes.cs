#nullable enable

using System.Collections.Generic;
using UnityEngine;

namespace Aurora.Core
{
    /// <summary>The sizes the player can choose, and what to do with one that is no longer possible (F4-05, pure).</summary>
    public static class ScreenSizes
    {
        /// <summary>"Automatic": the whole screen, or a window of three quarters of it.</summary>
        public static readonly Vector2Int Automatic = Vector2Int.zero;

        private const int MinHeight = 720;
        private const float WindowShare = 0.75f;

        /// <summary>Automatic first, then small to large, each once. A window has to be smaller than the screen.</summary>
        public static List<Vector2Int> Choices(IEnumerable<Vector2Int> supported, Vector2Int display, bool fullscreen)
        {
            var sizes = new List<Vector2Int>();
            foreach (var size in supported)
            {
                var fits = fullscreen ? size.x <= display.x && size.y <= display.y : size.x < display.x && size.y < display.y;
                if (fits && size.y >= MinHeight && !sizes.Contains(size))
                    sizes.Add(size);
            }

            sizes.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            sizes.Insert(0, Automatic);
            return sizes;
        }

        /// <summary>The saved size if it can still be used (another monitor?); otherwise automatic.</summary>
        public static Vector2Int Usable(Vector2Int saved, List<Vector2Int> choices) => choices.Contains(saved) ? saved : Automatic;

        public static Vector2Int InPixels(Vector2Int size, Vector2Int display, bool fullscreen)
        {
            if (size != Automatic)
                return size;
            return fullscreen
                ? display
                : new Vector2Int(Mathf.RoundToInt(display.x * WindowShare), Mathf.RoundToInt(display.y * WindowShare));
        }
    }
}
