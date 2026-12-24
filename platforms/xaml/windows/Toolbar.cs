using System;
using System.Collections.Generic;
using System.Linq;
#if WINUI
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Key = Windows.System.VirtualKey;
using KeyEventArgs = Microsoft.UI.Xaml.Input.KeyRoutedEventArgs;
using Vector = Windows.Foundation.Point;
#else
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
#endif

namespace Vaporsoft;

public partial class Toolbar
{
    /// <summary>Left, Right, Home and End go from button to button. Fields and sliders keep these keys.</summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnKeyDown(e);
        if (e.Handled || !Held.Nothing || e.OriginalSource is not ButtonBase from) return;
        var all = Tree.Below<Control>(this).Where(c => c.IsTabStop && c.IsEnabled && Shows(c)).ToList();
        var to = e.Key switch { Key.Left => all.IndexOf(from) - 1, Key.Right => all.IndexOf(from) + 1, Key.Home => 0, Key.End => all.Count - 1, _ => -1 };
        if (to < 0 || to >= all.Count) return;
#if WINUI
        e.Handled = all[to].Focus(FocusState.Keyboard);
    }

    static bool Shows(Control c) => c.Visibility == Visibility.Visible && c.ActualWidth > 0;
#else
        e.Handled = all[to].Focus();
    }

    static bool Shows(Control c) => c.IsVisible && c.Focusable;
#endif
}

public partial class ToolGroup
{
    /// <summary>Defines the <see cref="IsNext"/> property.</summary>
    public static readonly DependencyProperty IsNextProperty = Kit.State<ToolGroup>(nameof(IsNext));
    /// <summary>Whether another group stands before it on its line. A hairline then stands in the space between them.</summary>
    public bool IsNext => (bool)GetValue(IsNextProperty);

    internal void Follows(bool on) { if (on != IsNext) SetValue(IsNextProperty, on); }

    // Its toolbar gives it more room, or another place.
    partial void Changed(DependencyPropertyChangedEventArgs e) => (VisualTreeHelper.GetParent(this) as UIElement)?.InvalidateMeasure();
}

/// <summary>The panel of a Toolbar. Whole groups move to the next line, where the bar looks fullest, and a hairline stands between two groups on a line.</summary>
public sealed partial class ToolStrip : Panel
{
    const double Gap = 17, Below = 8;

    List<FrameworkElement> Groups() => [.. Children.OfType<FrameworkElement>().Where(c => c.Visibility == Visibility.Visible)];

    static List<Strip.Line> Lines(double width, List<FrameworkElement> groups) => Strip.Break(width, Gap, groups.ConvertAll(g => g.DesiredSize.Width), groups.ConvertAll(Grows));

    static double Grows(FrameworkElement g) => g is ToolGroup { Stretch: true } ? Math.Max(0, g.MaxWidth - g.DesiredSize.Width) : 0;

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        var groups = Groups();
        foreach (var g in groups)
        {
            g.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
            if (g.DesiredSize.Width > availableSize.Width) g.Measure(new(availableSize.Width, double.PositiveInfinity));
        }
        var lines = Lines(availableSize.Width, groups);
        return lines.Count == 0 ? new(0, 0) : new(lines.Max(l => l.Width), lines.Sum(l => Tallest(groups, l)) + Below * (lines.Count - 1));
    }

    static double Tallest(List<FrameworkElement> groups, Strip.Line line) => groups.GetRange(line.First, line.Count).Max(g => g.DesiredSize.Height);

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
public sealed partial class ToolRow : Panel
{
    const double Gap = 4;

    IEnumerable<UIElement> Tools => Children.OfType<UIElement>().Where(c => c.Visibility == Visibility.Visible);

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        double width = 0, height = 0;
        foreach (var tool in Tools)
        {
            if (width > 0) width += Gap;
            tool.Measure(new(Math.Max(0, availableSize.Width - width), availableSize.Height));
            width += tool.DesiredSize.Width;
            height = Math.Max(height, tool.DesiredSize.Height);
        }
        return new(width, height);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        double left = 0;
        var last = Tools.LastOrDefault();
        foreach (var tool in Tools)
        {
            var size = tool.DesiredSize;
            tool.Arrange(new(left, Math.Max(0, Math.Round((finalSize.Height - size.Height) / 2)), tool == last ? Math.Max(size.Width, finalSize.Width - left) : size.Width, size.Height));
            left += size.Width + Gap;
        }
        return finalSize;
    }
}
