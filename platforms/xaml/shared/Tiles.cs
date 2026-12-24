using System;

namespace Vaporsoft;

/// <summary>How the tiles of a gallery stand: how many fit beside each other, and which ones are in view. The same for every platform.</summary>
/// <param name="Columns">How many tiles stand on a line.</param>
/// <param name="Width">How wide a tile is.</param>
/// <param name="Left">The room before the first one.</param>
readonly record struct Tiles(int Columns, double Width, double Left)
{
    /// <summary>As many tiles as fit, in the middle of the width. With stretch they get wider instead, so that nothing is left.</summary>
    internal static Tiles Fit(double width, double tile, double gap, bool stretch)
    {
        tile = Math.Max(1, tile);
        if (double.IsInfinity(width)) return new(int.MaxValue, tile, 0);
        var columns = Math.Max(1, (int)((width + gap + 0.01) / (tile + gap)));
        var room = Math.Max(0, width - (columns * (tile + gap) - gap));
        // In a gallery narrower than one tile, the tile gets narrower too.
        if (width < tile) return new(1, Math.Max(1, width), 0);
        return stretch ? new(columns, tile + room / columns, 0) : new(columns, tile, Math.Floor(room / 2));
    }

    /// <summary>How many lines a number of tiles takes.</summary>
    internal int Lines(int count) => (int)(((long)count + Columns - 1) / Columns);

    /// <summary>The first tile and the one after the last that are needed to show a part of the gallery, with a spare line below it.</summary>
    internal (int From, int To) Seen(double top, double bottom, double height, double gap, int count)
    {
        if (count == 0) return (0, 0);
        var last = Lines(count) - 1;
        var a = Math.Clamp((int)(Math.Max(0, top) / (height + gap)), 0, last);
        var b = Math.Clamp((int)Math.Ceiling(Math.Max(0, bottom) / (height + gap)), a, last);
        return ((int)Math.Min(count, (long)a * Columns), (int)Math.Min(count, (long)(b + 1) * Columns));
    }

    /// <summary>The tile that an arrow key goes to from another one, or the same one when there is none that way.</summary>
    internal int Go(int at, int across, int down, int count)
    {
        var to = at + across + down * Columns;
        // From the line before the last one, also where the last one has no tile below this one.
        if (down > 0 && to >= count && at / Columns < (count - 1) / Columns) to = count - 1;
        return to < 0 || to >= count ? at : to;
    }
}
