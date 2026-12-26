#nullable enable

namespace Vaporsoft;

/// <summary>A line of two texts side by side: in both, only before or only after.</summary>
readonly record struct DiffLine(int? Before, int? After, string Text)
{
    public bool Added => Before == null;
    public bool Removed => After == null;
    public bool Same => Before != null && After != null;
}

/// <summary>Finds the fewest lines that turn one text into another (Myers).</summary>
static class Difference
{
    // Beyond this many changes the shortest way is not worth the wait: what lies between counts as replaced.
    const int Most = 2000;

    public static List<DiffLine> Of(string[] before, string[] after)
    {
        var lines = new List<DiffLine>(Math.Max(before.Length, after.Length));
        int start = 0, ends = 0;
        while (start < before.Length && start < after.Length && before[start] == after[start]) start++;
        while (ends < before.Length - start && ends < after.Length - start && before[^(ends + 1)] == after[^(ends + 1)]) ends++;
        for (var i = 0; i < start; i++) lines.Add(new(i, i, after[i]));
        Between(before, after, start, before.Length - ends, after.Length - ends, lines);
        for (var i = ends; i > 0; i--) lines.Add(new(before.Length - i, after.Length - i, after[^i]));
        return lines;
    }

    static void Between(string[] before, string[] after, int start, int endBefore, int endAfter, List<DiffLine> lines)
    {
        int n = endBefore - start, m = endAfter - start, most = Math.Min(n + m, Most);
        var trace = new List<int[]>();
        var far = new int[2 * most + 3];
        var found = false;
        for (var d = 0; d <= most && !found; d++)
        {
            // What the round before has reached, on the diagonals that this one looks at.
            trace.Add(far[(most - d)..(most + 3 + d)]);
            for (var k = -d; k <= d; k += 2)
            {
                var x = k == -d || k != d && far[most + k] < far[most + 2 + k] ? far[most + 2 + k] : far[most + k] + 1;
                while (x < n && x - k < m && before[start + x] == after[start + x - k]) x++;
                far[most + 1 + k] = x;
                if (x >= n && x - k >= m) { found = true; break; }
            }
        }
        if (!found)
        {
            for (var i = 0; i < n; i++) lines.Add(new(start + i, null, before[start + i]));
            for (var i = 0; i < m; i++) lines.Add(new(null, start + i, after[start + i]));
            return;
        }
        // Back along the way that was found.
        var back = new List<DiffLine>();
        int x1 = n, y1 = m;
        for (var d = trace.Count - 1; d >= 0; d--)
        {
            var row = trace[d];
            var k = x1 - y1;
            int At(int diagonal) => row[diagonal + d + 1];
            var down = d > 0 && (k == -d || k != d && At(k - 1) < At(k + 1));
            var x0 = d == 0 ? 0 : down ? At(k + 1) : At(k - 1);
            var y0 = d == 0 ? 0 : x0 - (down ? k + 1 : k - 1);
            while (x1 > x0 && y1 > y0) back.Add(new(start + --x1, start + --y1, after[start + y1]));
            if (d == 0) break;
            back.Add(down ? new(null, start + y0, after[start + y0]) : new(start + x0, null, before[start + x0]));
            (x1, y1) = (x0, y0);
        }
        back.Reverse();
        // In a change what is gone comes before what is new.
        for (var i = 0; i < back.Count;)
        {
            if (back[i].Same) { lines.Add(back[i++]); continue; }
            var to = i;
            while (to < back.Count && !back[to].Same) to++;
            var change = back[i..to];
            lines.AddRange(change.Where(l => l.Removed));
            lines.AddRange(change.Where(l => l.Added));
            i = to;
        }
    }
}
