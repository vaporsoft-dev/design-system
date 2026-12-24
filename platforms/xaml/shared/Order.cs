using System.Collections.Generic;

namespace Vaporsoft;

/// <summary>Where a row that is dragged lands. The same for every platform.</summary>
static class Order
{
    /// <summary>The gap between the rows that is nearest: 0 is above the first one. A row counts as passed from its middle.</summary>
    /// <param name="rows">The top and the height of each row, from top to bottom.</param>
    /// <param name="y">Where the pointer is.</param>
    internal static int Gap(IReadOnlyList<(double Top, double Height)> rows, double y)
    {
        for (var i = 0; i < rows.Count; i++) if (y < rows[i].Top + rows[i].Height / 2) return i;
        return rows.Count;
    }

    /// <summary>Which index a row has once it is taken out and put in a gap.</summary>
    internal static int Landing(int from, int gap) => gap > from ? gap - 1 : gap;
}
