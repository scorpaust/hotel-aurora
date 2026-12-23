#nullable enable

using System;
using Aurora.Core;

namespace Aurora.UI
{
    /// <summary>
    /// Moves over a grid where some entries are not there now (pure). Left/right step over them within
    /// the row; up/down keep the column if they can and otherwise take the nearest one there, so no
    /// entry is ever a dead end. Stays put if nothing lies that way.
    /// </summary>
    public static class MenuNavigator
    {
        public static int Move(int index, CardinalDirection direction, int columns, int count, Func<int, bool> isAvailable)
        {
            if (count <= 0 || columns <= 0)
                return -1;
            if (index < 0 || index >= count)
                return First(count, isAvailable);

            var row = index / columns;
            var column = index % columns;
            if (direction is CardinalDirection.Left or CardinalDirection.Right)
            {
                var step = direction == CardinalDirection.Right ? 1 : -1;
                for (var c = column + step; c >= 0 && c < columns && row * columns + c < count; c += step)
                {
                    if (isAvailable(row * columns + c))
                        return row * columns + c;
                }

                return index;
            }

            if (direction is not (CardinalDirection.Up or CardinalDirection.Down))
                return index;

            var rowStep = direction == CardinalDirection.Down ? 1 : -1;
            // Straight on first, past what is not there (a short last row belongs to every column)…
            for (var r = row + rowStep; r >= 0 && r * columns < count; r += rowStep)
            {
                var straight = Math.Min(r * columns + column, count - 1);
                if (isAvailable(straight))
                    return straight;
            }

            // …and only if that leads nowhere, to the nearest one of the first row that has any.
            for (var r = row + rowStep; r >= 0 && r * columns < count; r += rowStep)
            {
                var nearest = -1;
                for (var c = 0; c < columns && r * columns + c < count; c++)
                {
                    if (isAvailable(r * columns + c) && (nearest < 0 || Math.Abs(c - column) < Math.Abs(nearest - column)))
                        nearest = c;
                }

                if (nearest >= 0)
                    return r * columns + nearest;
            }

            return index;
        }

        public static int First(int count, Func<int, bool> isAvailable)
        {
            for (var i = 0; i < count; i++)
            {
                if (isAvailable(i))
                    return i;
            }

            return -1;
        }
    }
}
