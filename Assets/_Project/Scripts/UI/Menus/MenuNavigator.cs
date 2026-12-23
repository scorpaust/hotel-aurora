#nullable enable

using System;
using Aurora.Core;

namespace Aurora.UI
{
    /// <summary>GridNavigator that steps over items which are not there now. Pure; stays put if nothing lies that way.</summary>
    public static class MenuNavigator
    {
        public static int Move(int index, CardinalDirection direction, int columns, int count, Func<int, bool> isAvailable)
        {
            var next = index;
            for (var i = 0; i < count; i++)
            {
                var moved = GridNavigator.Move(next, direction, columns, count);
                if (moved == next || moved < 0)
                    return index;
                if (isAvailable(moved))
                    return moved;
                next = moved;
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
