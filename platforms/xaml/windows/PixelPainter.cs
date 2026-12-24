#nullable enable
using System;
using System.Collections.Generic;

namespace Vaporsoft;

/// <summary>Paints the pixels of a PixelCanvas for WinUI 3, which can't draw a picture larger with hard edges. Colours are premultiplied, with blue in the lowest byte.</summary>
static class PixelPainter
{
    internal readonly record struct Picture(uint[] Pixels, int Width, int Height);

    /// <summary>Paints what the canvas shows. All sizes are in pixels of the screen.</summary>
    /// <param name="into">The canvas, line after line.</param>
    /// <param name="width">The width of the canvas.</param>
    /// <param name="height">The height of the canvas.</param>
    /// <param name="frame">Where the first picture is.</param>
    /// <param name="pictures">The picture, then what lies over it. Each covers the whole picture.</param>
    /// <param name="backdrop">The two colours of the checkerboard behind them.</param>
    /// <param name="step">How many pixels of the picture a square of the checkerboard covers.</param>
    /// <param name="line">The colour of the grid, or 0 for none.</param>
    internal static void Paint(Span<uint> into, int width, int height, PixelFrame frame, IReadOnlyList<Picture> pictures, (uint Light, uint Dark) backdrop, int step, uint line)
    {
        into.Clear();
        if (pictures.Count == 0) return;
        var (columns, rows) = (pictures[0].Width, pictures[0].Height);
        int[] xs = Edges(frame.Left, frame.Scale, columns), ys = Edges(frame.Top, frame.Scale, rows);
        var (left, top, right, bottom) = (Math.Max(0, xs[0]), Math.Max(0, ys[0]), Math.Min(width, xs[^1]), Math.Min(height, ys[^1]));
        if (left >= right || top >= bottom) return;

        var (columnAt, rowAt) = (Cells(xs, left, right), Cells(ys, top, bottom));
        var across = new int[pictures.Count][];
        for (var i = 0; i < across.Length; i++) across[i] = Starts(pictures[i].Width, xs[0], xs[^1], left, right);
        var down = new int[pictures.Count][];
        for (var i = 0; i < down.Length; i++) down[i] = Starts(pictures[i].Height, ys[0], ys[^1], top, bottom);

        for (var y = top; y < bottom; y++)
        {
            var to = into.Slice(y * width + left, right - left);
            if (y > top && Same(y - top))
            {
                into.Slice((y - 1) * width + left, right - left).CopyTo(to);
                continue;
            }
            for (var x = 0; x < to.Length; x++) to[x] = (columnAt[x] / step + rowAt[y - top] / step) % 2 == 0 ? backdrop.Dark : backdrop.Light;
            for (var i = 0; i < pictures.Count; i++) Row(pictures[i], down[i][y - top], down[i][y - top + 1], across[i], to);
        }
        if (line == 0) return;
        foreach (var x in xs) if (Math.Min(x, xs[^1] - 1) is var at && at >= left && at < right) for (var y = top; y < bottom; y++) into[y * width + at] = Over(line, into[y * width + at]);
        foreach (var y in ys) if (Math.Min(y, ys[^1] - 1) is var at && at >= top && at < bottom) foreach (ref var pixel in into.Slice(at * width + left, right - left)) pixel = Over(line, pixel);

        // A line that shows the same pixels as the one above it.
        bool Same(int y)
        {
            if (rowAt[y] / step != rowAt[y - 1] / step) return false;
            foreach (var d in down) if (d[y] != d[y - 1] || d[y + 1] != d[y]) return false;
            return true;
        }
    }

    // One line of the canvas. Where a pixel of the screen covers several of the picture, it gets their mean.
    static void Row(Picture picture, int from, int to, int[] across, Span<uint> line)
    {
        to = Math.Max(from + 1, to);
        for (var x = 0; x < line.Length; x++)
        {
            var (start, end) = (across[x], Math.Max(across[x] + 1, across[x + 1]));
            uint colour;
            if (end == start + 1 && to == from + 1) colour = picture.Pixels[from * picture.Width + start];
            else
            {
                ulong a = 0, r = 0, g = 0, b = 0;
                for (var row = from; row < to; row++)
                    foreach (var p in picture.Pixels.AsSpan(row * picture.Width + start, end - start)) { a += p >> 24; r += p >> 16 & 255; g += p >> 8 & 255; b += p & 255; }
                var n = (ulong)((end - start) * (to - from));
                uint Mean(ulong sum) => (uint)((sum + n / 2) / n);
                colour = Mean(a) << 24 | Mean(r) << 16 | Mean(g) << 8 | Mean(b);
            }
            line[x] = Over(colour, line[x]);
        }
    }

    // The edges of the pixels of the picture, on whole pixels of the screen.
    static int[] Edges(double start, double scale, int count)
    {
        var edges = new int[count + 1];
        for (var i = 0; i <= count; i++) edges[i] = (int)Math.Round(start + i * scale);
        return edges;
    }

    // Which pixel of the picture is at each place from one edge to another.
    static int[] Cells(int[] edges, int from, int to)
    {
        var cells = new int[to - from];
        for (int i = 0, cell = 0; i < cells.Length; i++)
        {
            while (cell < edges.Length - 2 && edges[cell + 1] <= from + i) cell++;
            cells[i] = cell;
        }
        return cells;
    }

    // The first pixel of a picture at each place, and one more for the end of the last.
    static int[] Starts(int count, int first, int last, int from, int to)
    {
        var starts = new int[to - from + 1];
        if (count <= last - first)
        {
            // Larger than the screen: the same edges as the ones that the grid gets.
            Cells(Edges(first, (double)(last - first) / count, count), from, to).CopyTo(starts, 0);
            starts[^1] = starts[^2];
        }
        else for (var i = 0; i < starts.Length; i++) starts[i] = Math.Min(count - (i == starts.Length - 1 ? 0 : 1), (int)((long)(from + i - first) * count / (last - first)));
        return starts;
    }

    internal static uint Premultiplied(byte a, byte r, byte g, byte b)
    {
        uint Of(byte v) => (uint)((v * a + 127) / 255);
        return (uint)a << 24 | Of(r) << 16 | Of(g) << 8 | Of(b);
    }

    internal static uint Over(uint front, uint back)
    {
        var rest = 255 - (front >> 24);
        if (rest == 0) return front;
        if (rest == 255) return back;
        var rb = (back & 0xFF00FF) * rest + 0x800080;
        var ag = (back >> 8 & 0xFF00FF) * rest + 0x800080;
        rb = (rb + (rb >> 8 & 0xFF00FF)) >> 8 & 0xFF00FF;
        ag = ag + (ag >> 8 & 0xFF00FF) & 0xFF00FF00;
        return front + (rb | ag);
    }
}
