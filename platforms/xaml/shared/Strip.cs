using System;
using System.Collections.Generic;

namespace Vaporsoft;

/// <summary>Where a toolbar breaks: which groups stand on which line. The same for every platform.</summary>
static class Strip
{
    /// <summary>One line: its first group, how many, and how wide they are with the spaces between them.</summary>
    internal readonly record struct Line(int First, int Count, double Width);

    /// <summary>The lines with the least empty space at their ends, and as few of them as that allows.</summary>
    /// <param name="width">The room for a line.</param>
    /// <param name="spacing">The space between two groups.</param>
    /// <param name="widths">How wide each group is.</param>
    /// <param name="grows">How much wider each group can get. Infinity for one that takes all that is left.</param>
    internal static List<Line> Break(double width, double spacing, IReadOnlyList<double> widths, IReadOnlyList<double> grows)
    {
        var n = widths.Count;
        // The best way to set the first j groups: how much it costs, on how many lines, and where the last one starts.
        var best = new (double Cost, int Lines, int From, double Width)[n + 1];
        for (var j = 1; j <= n; j++)
        {
            best[j] = (double.PositiveInfinity, int.MaxValue, 0, 0);
            var line = -spacing;
            for (var i = j - 1; i >= 0; i--)
            {
                line += widths[i] + spacing;
                // A group wider than the bar still gets a line of its own.
                if (line > width + 0.5 && i < j - 1) break;
                var gap = Math.Max(0, width - line - Growth(grows, i, j - i).By);
                var cost = double.IsNaN(gap) || double.IsInfinity(width) ? 0 : best[i].Cost + gap * gap;
                var lines = best[i].Lines + 1;
                if (cost < best[j].Cost - 1e-9 || (cost < best[j].Cost + 1e-9 && lines < best[j].Lines)) best[j] = (cost, lines, i, line);
            }
        }
        var found = new List<Line>();
        for (var j = n; j > 0; j = best[j].From) found.Insert(0, new(best[j].From, j - best[j].From, best[j].Width));
        return found;
    }

    /// <summary>The group on a line that takes the space that is left, and how much of it. The first one that can.</summary>
    internal static (int Index, double By) Growth(IReadOnlyList<double> grows, int first, int count)
    {
        for (var i = first; i < first + count; i++) if (grows[i] > 0) return (i, grows[i]);
        return (-1, 0);
    }
}
