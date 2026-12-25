#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Aurora.Core
{
    /// <summary>The pieces of the pad the player moved, as one line of the settings: "Interact=0.9,0.8,1.2;…".</summary>
    public static class TouchPlacements
    {
        public static string Save(IReadOnlyDictionary<TouchControl, TouchPlacement> placements)
        {
            var text = new StringBuilder();
            foreach (var (control, placement) in placements)
            {
                if (text.Length > 0)
                    text.Append(';');
                text.Append(string.Format(CultureInfo.InvariantCulture, "{0}={1:0.####},{2:0.####},{3:0.##}",
                    control, placement.Position.x, placement.Position.y, placement.Size));
            }

            return text.ToString();
        }

        /// <summary>Anything unreadable is left out: that piece goes back to its own place.</summary>
        public static Dictionary<TouchControl, TouchPlacement> Load(string? text)
        {
            var placements = new Dictionary<TouchControl, TouchPlacement>();
            foreach (var part in (text ?? string.Empty).Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var equals = part.IndexOf('=');
                if (equals < 0 || !Enum.TryParse<TouchControl>(part[..equals], out var control) || !Enum.IsDefined(typeof(TouchControl), control))
                    continue;
                var numbers = part[(equals + 1)..].Split(',');
                if (numbers.Length == 3 && Read(numbers[0], out var x) && Read(numbers[1], out var y) && Read(numbers[2], out var size))
                    placements[control] = new TouchPlacement(new Vector2(x, y), size);
            }

            return placements;
        }

        private static bool Read(string text, out float value) =>
            float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
