#nullable enable

using Aurora.Core;

namespace Aurora.UI
{
    /// <summary>
    /// Pure grid navigation over a flat, row-major list of <c>count</c> cells laid out in
    /// <c>columns</c> columns. Never wraps; moving down from a partial last row's gap lands
    /// on the last cell, so the pouch row below the tools is always reachable.
    /// </summary>
    public static class GridNavigator
    {
        public static int Move(int index, CardinalDirection direction, int columns, int count)
        {
            if (count <= 0 || columns <= 0)
                return -1;

            if (index < 0 || index >= count)
                return 0;

            var column = index % columns;
            var row = index / columns;
            var lastRow = (count - 1) / columns;

            switch (direction)
            {
                case CardinalDirection.Left:
                    return column > 0 ? index - 1 : index;
                case CardinalDirection.Right:
                    return column < columns - 1 && index + 1 < count ? index + 1 : index;
                case CardinalDirection.Up:
                    return row > 0 ? index - columns : index;
                case CardinalDirection.Down:
                    if (row >= lastRow)
                        return index;
                    return index + columns < count ? index + columns : count - 1;
                default:
                    return index;
            }
        }
    }
}
