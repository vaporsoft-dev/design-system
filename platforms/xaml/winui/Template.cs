using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;

namespace Vaporsoft;

/// <summary>
/// Puts a template in a visual state while a property has a value, as a trigger does in WPF:
/// <c>&lt;vs:When Value="{Binding Kind, RelativeSource={RelativeSource TemplatedParent}}" Is="Ok"/&gt;</c>.
/// </summary>
public sealed partial class When : StateTriggerBase
{
    /// <summary>Defines the <see cref="Value"/> property.</summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(object), typeof(When), new PropertyMetadata(null, (d, _) => ((When)d).Update()));
    /// <summary>The value to look at.</summary>
    public object? Value { get => GetValue(ValueProperty); set => SetValue(ValueProperty, value); }

    /// <summary>The value it waits for, as text.</summary>
    public string Is { get; set { field = value; Update(); } } = "True";

    void Update() => SetActive((Value?.ToString() ?? "") == Is);
}

/// <summary>The side of a <see cref="DockPanel"/> a child stands at.</summary>
public enum Dock
{
    /// <summary>Left.</summary>
    Left,
    /// <summary>Above.</summary>
    Top,
    /// <summary>Right.</summary>
    Right,
    /// <summary>Below.</summary>
    Bottom,
}

/// <summary>Children at the sides, one after the other; the last one gets the room that is left. Like the DockPanel of WPF.</summary>
public sealed partial class DockPanel : Panel
{
    /// <summary>Defines the Dock property.</summary>
    public static readonly DependencyProperty DockProperty = DependencyProperty.RegisterAttached("Dock", typeof(Dock), typeof(DockPanel), new PropertyMetadata(Dock.Left,
        (d, _) => (((FrameworkElement)d).Parent as DockPanel)?.InvalidateMeasure()));
    /// <summary>The side a child stands at.</summary>
    public static Dock GetDock(FrameworkElement child) => child?.GetValue(DockProperty) is Dock dock ? dock : Dock.Left;
    /// <summary>Sets the side a child stands at.</summary>
    public static void SetDock(FrameworkElement child, Dock value) => child?.SetValue(DockProperty, value);

    static bool IsBeside(UIElement child) => GetDock((FrameworkElement)child) is Dock.Left or Dock.Right;

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        double width = 0, height = 0, usedWidth = 0, usedHeight = 0;
        foreach (var child in Children)
        {
            child.Measure(new Size(Math.Max(0, availableSize.Width - usedWidth), Math.Max(0, availableSize.Height - usedHeight)));
            width = Math.Max(width, usedWidth + child.DesiredSize.Width);
            height = Math.Max(height, usedHeight + child.DesiredSize.Height);
            if (IsBeside(child)) usedWidth += child.DesiredSize.Width;
            else usedHeight += child.DesiredSize.Height;
        }
        return new Size(width, height);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        double left = 0, top = 0, right = finalSize.Width, bottom = finalSize.Height;
        for (var i = 0; i < Children.Count; i++)
        {
            var child = Children[i];
            var last = i == Children.Count - 1;
            var width = last || !IsBeside(child) ? Math.Max(0, right - left) : Math.Min(child.DesiredSize.Width, Math.Max(0, right - left));
            var height = last || IsBeside(child) ? Math.Max(0, bottom - top) : Math.Min(child.DesiredSize.Height, Math.Max(0, bottom - top));
            var side = GetDock((FrameworkElement)child);
            child.Arrange(new Rect(side == Dock.Right ? right - width : left, side == Dock.Bottom ? bottom - height : top, width, height));
            if (side == Dock.Left) left += width;
            else if (side == Dock.Right) right -= width;
            else if (side == Dock.Top) top += height;
            else bottom -= height;
        }
        return finalSize;
    }
}

/// <summary>A dashed line of one pixel, as wide as the room it gets. Each dash starts on a whole pixel, so it stays sharp.</summary>
public sealed partial class Dashes : Canvas
{
    readonly Line _line = new() { StrokeThickness = 1, Y1 = 0.5, Y2 = 0.5 };

    /// <summary>Makes a line.</summary>
    public Dashes()
    {
        Height = 1;
        Children.Add(_line);
        SizeChanged += (_, e) => _line.X2 = e.NewSize.Width;
    }

    /// <summary>Defines the <see cref="Stroke"/> property.</summary>
    public static readonly DependencyProperty StrokeProperty = DependencyProperty.Register(nameof(Stroke), typeof(Brush), typeof(Dashes), new PropertyMetadata(null, (d, e) => ((Dashes)d)._line.Stroke = (Brush?)e.NewValue));
    /// <summary>The colour.</summary>
    public Brush? Stroke { get => (Brush?)GetValue(StrokeProperty); set => SetValue(StrokeProperty, value); }

    /// <summary>How long a dash is, and the room after it.</summary>
    public double Length { get; set { field = value; _line.StrokeDashArray = [value, value]; } }
}

/// <summary>Children beside each other, and on the next line where the room ends. Like the WrapPanel of WPF.</summary>
public sealed partial class WrapPanel : Panel
{
    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        foreach (var child in Children) child.Measure(availableSize);
        return Lay(availableSize.Width, null);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        Lay(finalSize.Width, (child, at) => child.Arrange(at));
        return finalSize;
    }

    Size Lay(double room, Action<UIElement, Rect>? put)
    {
        double x = 0, y = 0, line = 0, width = 0;
        foreach (var child in Children)
        {
            var size = child.DesiredSize;
            if (x > 0 && x + size.Width > room) (x, y, line) = (0, y + line, 0);
            put?.Invoke(child, new(new Point(x, y), size));
            x += size.Width;
            (line, width) = (Math.Max(line, size.Height), Math.Max(width, x));
        }
        return new(width, y + line);
    }
}
