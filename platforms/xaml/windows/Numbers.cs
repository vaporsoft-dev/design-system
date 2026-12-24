using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Vaporsoft;

/// <summary>The arithmetic behind <see cref="Meter"/> and <see cref="LineChart"/>, apart from how a platform draws.</summary>
internal static class Numbers
{
    /// <summary>A square of a meter: where it is, and how much of it has the colour.</summary>
    public readonly record struct Box(double X, double Y, double Width, double Height, double Part);

    /// <summary>The used share of a meter, from 0 to 1.</summary>
    public static double Share(double value, double minimum, double maximum) =>
        maximum > minimum && double.IsFinite(value) ? Math.Clamp((value - minimum) / (maximum - minimum), 0, 1) : 0;

    /// <summary>The boxes of a meter. snap puts an edge on a whole pixel, so all of them are sharp.</summary>
    public static IEnumerable<Box> Boxes(MeterLook look, double share, int count, double w, double h, Func<double, double> snap)
    {
        const double gap = 2;
        if (look == MeterLook.Bar)
        {
            var used = snap(w * share);
            yield return new(0, 0, used, h, 1);
            yield return new(used, 0, w - used, h, 0);
            yield break;
        }
        var (columns, rows) = look == MeterLook.Loom ? (3, 3) : (Math.Max(1, count), 1);
        var full = (int)Math.Round(share * columns);
        // A little is not nothing.
        if (full == 0 && share > 0) full = 1;
        for (var i = 0; i < columns * rows; i++)
        {
            double X(int c) => snap(c * (w + gap) / columns);
            double Y(int r) => snap(r * (h + gap) / rows);
            var (c, r) = (i % columns, i / columns);
            // The square the loom is at has the colour as far as it is.
            yield return new(X(c), Y(r), Math.Max(0, X(c + 1) - X(c) - gap), Math.Max(0, Y(r + 1) - Y(r) - gap),
                look == MeterLook.Loom ? Math.Clamp(share * 9 - i, 0, 1) : i < full ? 1 : 0);
        }
    }

    /// <summary>1, 2 or 5 times a power of ten: a top whose steps are easy to read.</summary>
    public static double NiceTop(IEnumerable<double> values)
    {
        var highest = values.Where(double.IsFinite).DefaultIfEmpty(1).Max();
        if (highest <= 0) return 1;
        var power = Math.Pow(10, Math.Floor(Math.Log10(highest)));
        return new[] { 1, 2, 5, 10 }.First(n => n * power >= highest) * power;
    }

    /// <summary>The number at a line of the grid, as it is written.</summary>
    public static string Write(string? format, double value) => string.Format(CultureInfo.CurrentCulture, format ?? "{0:0}", value);

    /// <summary>
    /// The points of a line, in shares of the width and the height from the top left. A gap in the values parts the line in
    /// pieces. With more values than pixels, the lowest and the highest of each pixel are enough.
    /// </summary>
    public static List<List<(double X, double Y)>> Line(IReadOnlyList<double> values, int capacity, double minimum, double top, double pixels)
    {
        var pieces = new List<List<(double, double)>>();
        var count = values.Count;
        if (count == 0 || top <= minimum) return pieces;
        var across = Math.Max(2, capacity > 0 ? capacity : count);
        var first = Math.Max(0, count - across);
        var bundle = Math.Max(1, (int)((count - first) / Math.Max(1, pixels) / 2));
        List<(double, double)>? piece = null;
        for (var i = first; i < count; i += bundle)
        {
            var (low, high) = (i, i);
            for (var j = i; j < Math.Min(count, i + bundle); j++)
            {
                if (!(values[j] >= values[low])) low = j;
                if (!(values[j] <= values[high])) high = j;
            }
            Add(Math.Min(low, high));
            if (low != high) Add(Math.Max(low, high));
        }
        return pieces;

        void Add(int i)
        {
            if (!double.IsFinite(values[i])) { piece = null; return; }
            if (piece == null) pieces.Add(piece = []);
            piece.Add((1 - (double)(count - 1 - i) / (across - 1), 1 - Math.Clamp((values[i] - minimum) / (top - minimum), 0, 1)));
        }
    }

    /// <summary>The left edges of columns, and the right edge of the last one. fixedWidth is NaN for a column with a share.</summary>
    public static double[] Edges(double width, IReadOnlyList<(double FixedWidth, double Share, double Least)> columns)
    {
        var widths = columns.Select(c => c.FixedWidth).ToArray();
        // Share what is left. A column that would become too narrow keeps its least width, and the others share again.
        for (var again = true; again;)
        {
            again = false;
            var left = Math.Max(0, width - widths.Where(w => !double.IsNaN(w)).Sum());
            var open = Enumerable.Range(0, widths.Length).Where(i => double.IsNaN(widths[i])).ToArray();
            var shares = open.Sum(i => columns[i].Share);
            foreach (var i in open.Where(i => left * columns[i].Share / shares < columns[i].Least)) { widths[i] = columns[i].Least; again = true; }
            if (!again) foreach (var i in open) widths[i] = left * columns[i].Share / shares;
        }
        var edges = new double[widths.Length + 1];
        double at = 0;
        for (var i = 0; i < widths.Length; i++) edges[i + 1] = Math.Round(at += widths[i]);
        return edges;
    }

    /// <summary>Items in the order of their keys. Items without a key stay last in both directions, and equal ones keep their order.</summary>
    public static object?[] Sort(object?[] items, object?[] keys, bool descending)
    {
        var order = Enumerable.Range(0, items.Length);
        var known = order.Where(i => keys[i] != null);
        known = descending ? known.OrderByDescending(i => keys[i], Values.Order) : known.OrderBy(i => keys[i], Values.Order);
        return [.. known.Concat(order.Where(i => keys[i] == null)).Select(i => items[i])];
    }

    sealed class Values : IComparer<object?>
    {
        public static readonly Values Order = new();
        // "Item 2" comes before "Item 10".
        static readonly StringComparer Text = StringComparer.Create(CultureInfo.CurrentCulture, CompareOptions.IgnoreCase | CompareOptions.NumericOrdering);

        public int Compare(object? a, object? b) => a is not string && a is IComparable c && a.GetType() == b?.GetType() ? c.CompareTo(b) : Text.Compare(a?.ToString(), b?.ToString());
    }
}
