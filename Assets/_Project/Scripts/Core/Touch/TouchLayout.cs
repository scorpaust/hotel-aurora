#nullable enable

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aurora.Core
{
    /// <summary>
    /// Where the pieces of the on-screen pad go (F4-07, uispec.md §3.11), measured in millimetres so a thumb finds them
    /// the same on every phone: walking on the left, doing on the right, within reach of each thumb and
    /// inside the safe area. No piece is ever smaller than <see cref="MinDiameter"/>.
    /// </summary>
    public static class TouchLayout
    {
        /// <summary>48 dp.</summary>
        public const float MinDiameter = 9f;

        /// <summary>8 dp between pieces.</summary>
        public const float Gap = 1.27f;

        /// <summary>The height of a usual phone held sideways, for screens that do not say how big they are.</summary>
        public const float UsualHeight = 68f;

        private const float Edge = 1.5f;

        // Reach of the lower right cluster and of the stick, and height of the top row, at size 1.
        private static readonly Vector2 Lower = new(48f, 35f);
        private const float StickReach = 36f;
        private const float TopRow = 11.75f;

        public static readonly int Count = Enum.GetValues(typeof(TouchControl)).Length;

        /// <summary>What there is to touch in each kind of moment; menus and conversations are touched themselves.</summary>
        public static bool Shows(TouchControl control, InputContext context) => context switch
        {
            InputContext.Gameplay => control is not (TouchControl.Cancel or TouchControl.Skip),
            InputContext.Mechanism => control is TouchControl.Stick or TouchControl.Interact or TouchControl.Cancel,
            InputContext.Dialogue => control == TouchControl.Skip,
            _ => false
        };

        /// <summary>Diameter, and distance of the centre from its corner (x from the side, y from the bottom or, in the top row, from the top).</summary>
        private static (float Diameter, float X, float Y, bool Left, bool Top) Default(TouchControl control) => control switch
        {
            TouchControl.Stick => (26f, 20f, 20f, true, false),
            TouchControl.Interact => (14f, 13f, 13f, false, false),
            TouchControl.Focus => (12f, 29f, 9f, false, false),
            TouchControl.Lantern => (11f, 25f, 23f, false, false),
            TouchControl.Crouch => (11f, 10f, 28.5f, false, false),
            TouchControl.Tool => (10f, 43f, 8f, false, false),
            TouchControl.Beatriz => (10f, 39f, 21f, false, false),
            TouchControl.Pause => (9.5f, 7f, 7f, false, true),
            TouchControl.Backpack => (9.5f, 20f, 7f, false, true),
            TouchControl.Skip => (9.5f, 7f, 7f, false, true), // above the card, in the place of the pause
            _ => (11f, 25f, 23f, false, false) // where the lantern is, which is away whenever this shows
        };

        /// <param name="safe">Safe area, in pixels from the top left corner.</param>
        /// <param name="scale">Size the player wants; smaller if that much does not fit.</param>
        public static TouchSpot[] Build(Rect safe, float pixelsPerMm, float scale, bool mirrored, IReadOnlyDictionary<TouchControl, TouchPlacement>? moved = null)
        {
            var width = safe.width / pixelsPerMm;
            var height = safe.height / pixelsPerMm;
            scale = Mathf.Min(scale, Mathf.Min(width / (Lower.x + StickReach), (height - Gap) / (Lower.y + TopRow)));

            var spots = new TouchSpot[Count];
            for (var i = 0; i < Count; i++)
            {
                var control = (TouchControl)i;
                var (diameter, x, y, left, top) = Default(control);
                var size = Mathf.Max(MinDiameter, diameter * scale);
                // The top row stays by its corner: only the pieces grow.
                var spread = top ? Mathf.Max(1f, scale) : scale;
                var center = new Vector2(left ? x * spread : width - x * spread, top ? y * spread : height - y * spread);
                // Giving up goes wherever the player left the lantern, which is clear of the keyhole.
                if (moved != null && moved.TryGetValue(control == TouchControl.Cancel ? TouchControl.Lantern : control, out var placement))
                {
                    size = Mathf.Max(MinDiameter, size * placement.Size);
                    center = new Vector2(placement.Position.x * width, placement.Position.y * height);
                }

                var radius = Mathf.Min(size, Mathf.Min(width, height) - Edge * 2f) * 0.5f;
                center.x = Mathf.Clamp(center.x, radius + Edge, width - radius - Edge);
                center.y = Mathf.Clamp(center.y, radius + Edge, height - radius - Edge);
                if (mirrored)
                    center.x = width - center.x;
                spots[i] = new TouchSpot(safe.position + center * pixelsPerMm, radius * pixelsPerMm);
            }

            return spots;
        }

        /// <summary>The other way round: the placement that puts a piece at this point of the screen.</summary>
        public static TouchPlacement PlacementAt(Vector2 point, Rect safe, bool mirrored, float size)
        {
            var position = (point - safe.position) / safe.size;
            if (mirrored)
                position.x = 1f - position.x;
            return new TouchPlacement(position, size);
        }
    }
}
