using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace Vaporsoft;

public partial class Toolbar
{
    /// <summary>Left, Right, Home and End go from button to button. Fields and sliders keep these keys.</summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnKeyDown(e);
        if (e.Handled || e.KeyModifiers != KeyModifiers.None || e.Source is not Button from) return;
        var all = this.GetVisualDescendants().OfType<InputElement>().Where(c => c.Focusable && c.IsTabStop && c.IsEffectivelyEnabled && c.IsEffectivelyVisible).ToList();
        var to = e.Key switch { Key.Left => all.IndexOf(from) - 1, Key.Right => all.IndexOf(from) + 1, Key.Home => 0, Key.End => all.Count - 1, _ => -1 };
        if (to < 0 || to >= all.Count) return;
        e.Handled = all[to].Focus(NavigationMethod.Directional);
    }
}

[PseudoClasses(":next")]
public partial class ToolGroup
{
    // Another group stands before it on its line: a hairline in the space between them.
    internal void Follows(bool on) => PseudoClasses.Set(":next", on);
}

/// <summary>The panel of a Toolbar. Whole groups move to the next line, where the bar looks fullest, and a hairline stands between two groups on a line.</summary>
public sealed class ToolStrip : Panel
{
    const double Gap = 17, Below = 8;

    static ToolStrip() => AffectsParentMeasure<ToolStrip>(ToolGroup.StretchProperty, ToolGroup.AtEndProperty);

    List<Control> Groups() => [.. Children.Where(c => c.IsVisible)];

    static List<Strip.Line> Lines(double width, List<Control> groups) => Strip.Break(width, Gap, groups.ConvertAll(g => g.DesiredSize.Width), groups.ConvertAll(Grows));

    static double Grows(Control g) => g is ToolGroup { Stretch: true } ? Math.Max(0, g.MaxWidth - g.DesiredSize.Width) : 0;

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        var groups = Groups();
        foreach (var g in groups)
        {
            g.Measure(Size.Infinity);
            if (g.DesiredSize.Width > availableSize.Width) g.Measure(availableSize.WithHeight(double.PositiveInfinity));
        }
        var lines = Lines(availableSize.Width, groups);
        return lines.Count == 0 ? default : new(lines.Max(l => l.Width), lines.Sum(l => Tallest(groups, l)) + Below * (lines.Count - 1));
    }

    static double Tallest(List<Control> groups, Strip.Line line) => groups.GetRange(line.First, line.Count).Max(g => g.DesiredSize.Height);

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var groups = Groups();
        List<double> grows = groups.ConvertAll(Grows);
        double top = 0;
        foreach (var line in Lines(finalSize.Width, groups))
        {
            var (height, left) = (Tallest(groups, line), 0.0);
            var rest = Math.Max(0, finalSize.Width - line.Width);
            var (wide, by) = Strip.Growth(grows, line.First, line.Count);
            var more = Math.Min(rest, by);
            rest -= more;
            for (var i = line.First; i < line.First + line.Count; i++)
            {
                var g = groups[i] as ToolGroup;
                if (g is { AtEnd: true }) (left, rest) = (left + rest, 0);
                g?.Follows(i > line.First && !g.AtEnd);
                var width = groups[i].DesiredSize.Width + (i == wide ? more : 0);
                groups[i].Arrange(new(left, top, width, height));
                left += width + Gap;
            }
            top += height + Below;
        }
        return finalSize;
    }
}

/// <summary>The panel of a ToolGroup: its tools beside each other, in the middle. When the group is wider than they need, the last one takes the rest.</summary>
public sealed class ToolRow : Panel
{
    const double Gap = 4;

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        double width = 0, height = 0;
        foreach (var child in Children.Where(c => c.IsVisible))
        {
            if (width > 0) width += Gap;
            child.Measure(availableSize.WithWidth(Math.Max(0, availableSize.Width - width)));
            width += child.DesiredSize.Width;
            height = Math.Max(height, child.DesiredSize.Height);
        }
        return new(width, height);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        double left = 0;
        var last = Children.LastOrDefault(c => c.IsVisible);
        foreach (var child in Children.Where(c => c.IsVisible))
        {
            var size = child.DesiredSize;
            child.Arrange(new(left, Math.Round((finalSize.Height - size.Height) / 2), child == last ? Math.Max(size.Width, finalSize.Width - left) : size.Width, size.Height));
            left += size.Width + Gap;
        }
        return finalSize;
    }
}
