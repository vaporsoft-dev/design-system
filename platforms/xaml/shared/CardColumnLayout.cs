using System;

namespace Vaporsoft;

internal static class CardColumnLayout
{
    // Measure and arrange use the same pixel-aligned widths so text wraps at the
    // rendered boundary. Snap both edges rather than rounding X and width separately.
    // Integer pixel subtraction avoids drifting beyond the panel's trailing edge.
    internal static (double Left, double Width) At(int i, int columns, double spacing, double space, double scale)
    {
        var gap = columns > 1 ? Math.Min(spacing, space / (columns - 1)) : 0;
        var width = Math.Max(0, (space - (columns - 1) * gap) / columns);
        var left = i * (width + gap);
        var right = i == columns - 1 ? space : left + width;
        if (scale <= 0) return (left, right - left);
        var limit = Math.Floor(space * scale + 1e-8);
        var start = Math.Min(limit, Math.Round(left * scale));
        var end = Math.Min(limit, Math.Round(right * scale));
        return (start / scale, (end - start) / scale);
    }
}
