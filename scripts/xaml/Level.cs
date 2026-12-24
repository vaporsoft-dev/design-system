// A button beside a field stands level with it. The checks of Avalonia, WPF and WinUI 3 share this rule;
// scripts/clip-detect.js has the same one for the web.
using System;
using System.Collections.Generic;

static class Level
{
    /// <summary>A field or button, and where it stands in the window.</summary>
    internal sealed record Box(object Of, string Name, double Left, double Top, double Right, double Bottom)
    {
        public double Height => Bottom - Top;
        public double Middle => (Top + Bottom) / 2;
    }

    /// <summary>The buttons that are not level with the field beside them.</summary>
    /// <param name="fields">Every field in view.</param>
    /// <param name="buttons">Every button in view.</param>
    /// <param name="rowHeight">How high the nearest thing is that holds both.</param>
    internal static IEnumerable<string> Faults(IReadOnlyList<Box> fields, IEnumerable<Box> buttons, Func<object, object, double> rowHeight)
    {
        foreach (var button in buttons)
            foreach (var field in fields)
            {
                var gap = Math.Max(button.Left - field.Right, field.Left - button.Right);
                var overlap = Math.Min(button.Bottom, field.Bottom) - Math.Max(button.Top, field.Top);
                var off = button.Middle - field.Middle;
                if (Math.Abs(off) <= 0.75 || gap is < -1 or > 24 || overlap < Math.Min(button.Height, field.Height) / 2 || button.Height < 16) continue;
                // Beside each other in one row, and not in two columns.
                if (rowHeight(button.Of, field.Of) > Math.Max(button.Height, field.Height) * 2.5) continue;
                yield return $"the button \"{button.Name}\" stands {Math.Abs(off):0.#} px {(off > 0 ? "lower" : "higher")} than the field \"{field.Name}\" beside it";
            }
    }
}
