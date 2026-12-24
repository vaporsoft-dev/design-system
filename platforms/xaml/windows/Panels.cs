using System;
using System.Linq;
#if WINUI
using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
#else
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
#endif

namespace Vaporsoft;

/// <summary>A row that can stand under a group heading.</summary>
internal interface IGrouped
{
    string? Group { get; }
    bool StartsGroup { set; }
}

/// <summary>Rows below each other with a line between them, and a heading where the group changes.</summary>
public sealed partial class Rows : Panel
{
    /// <summary>Defines the <see cref="Line"/> property.</summary>
    public static readonly DependencyProperty LineProperty = DependencyProperty.Register(nameof(Line), typeof(Brush), typeof(Rows), new PropertyMetadata(null, (d, _) =>
    {
        ((Rows)d).InvalidateMeasure();
        ((Rows)d).Redraw();
    }));
    /// <summary>The colour of the lines. Without one there are no lines.</summary>
    public Brush? Line { get => (Brush?)GetValue(LineProperty); set => SetValue(LineProperty, value); }

    double[] _lines = [];

#if WINUI
    // A panel in a template cannot be changed by a state, so it asks its section whether there is a box.
    double Gap => ItemsControl.GetItemsOwner(this) is Section { Boxed: false } ? 12 : Line == null ? 0 : 1;
#else
    double Gap => Line == null ? 0 : 1;
#endif

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        string? group = null;
        double width = 0, height = 0;
        foreach (var child in Kit.Shown(Children))
        {
            if (child is IGrouped row)
            {
                row.StartsGroup = !string.IsNullOrEmpty(row.Group) && row.Group != group;
                group = row.Group;
            }
            child.Measure(new Size(availableSize.Width, double.PositiveInfinity));
            width = Math.Max(width, child.DesiredSize.Width);
            height += child.DesiredSize.Height + (height > 0 ? Gap : 0);
        }
        return new Size(width, height);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        double top = 0;
        var shown = Kit.Shown(Children);
        _lines = new double[Gap != 1 ? 0 : Math.Max(0, shown.Length - 1)];
        for (var i = 0; i < shown.Length; i++)
        {
            if (i > 0 && Gap == 1) _lines[i - 1] = top;
            if (i > 0) top += Gap;
            shown[i].Arrange(new Rect(0, top, finalSize.Width, shown[i].DesiredSize.Height));
            top += shown[i].DesiredSize.Height;
        }
        Redraw();
        return finalSize;
    }

#if WINUI
    // A panel cannot draw here. Its lines are visuals of the compositor.
    void Redraw()
    {
        var compositor = ElementCompositionPreview.GetElementVisual(this).Compositor;
        var lines = compositor.CreateContainerVisual();
        lines.RelativeSizeAdjustment = Vector2.One;
        if (Line is SolidColorBrush { Color: var color })
            foreach (var top in _lines)
            {
                var line = compositor.CreateSpriteVisual();
                line.Brush = compositor.CreateColorBrush(color);
                line.Offset = new Vector3(0, (float)top, 0);
                line.Size = new Vector2(0, 1);
                line.RelativeSizeAdjustment = Vector2.UnitX;
                lines.Children.InsertAtTop(line);
            }
        ElementCompositionPreview.SetElementChildVisual(this, lines);
    }
#else
    void Redraw() => InvalidateVisual();

    /// <inheritdoc/>
    protected override void OnRender(DrawingContext dc)
    {
        ArgumentNullException.ThrowIfNull(dc);
        base.OnRender(dc);
        if (Line != null) foreach (var top in _lines) dc.DrawRectangle(Line, null, new Rect(0, top, ActualWidth, 1));
    }
#endif
}

/// <summary>Children below each other; with <see cref="Fill"/> the last one gets the height that is left.</summary>
public sealed partial class PageStack : Panel
{
    /// <summary>Defines the <see cref="Spacing"/> property.</summary>
    public static readonly DependencyProperty SpacingProperty = DependencyProperty.Register(nameof(Spacing), typeof(double), typeof(PageStack), new PropertyMetadata(0.0, Kit.Remeasure));
    /// <summary>The space between the children.</summary>
    public double Spacing { get => (double)GetValue(SpacingProperty); set => SetValue(SpacingProperty, value); }

    /// <summary>Defines the <see cref="Fill"/> property.</summary>
    public static readonly DependencyProperty FillProperty = DependencyProperty.Register(nameof(Fill), typeof(bool), typeof(PageStack), new PropertyMetadata(false, Kit.Remeasure));
    /// <summary>Whether the last child gets the height that is left.</summary>
    public bool Fill { get => (bool)GetValue(FillProperty); set => SetValue(FillProperty, value); }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        double width = 0, height = 0;
        var shown = Kit.Shown(Children);
#if WINUI
        // A panel in a template cannot be bound to the control round it.
        if (ItemsControl.GetItemsOwner(this) is AppPage page) Fill = page.Fill;
#endif
        for (var i = 0; i < shown.Length; i++)
        {
            var last = i == shown.Length - 1;
            shown[i].Measure(new Size(availableSize.Width, Fill && last ? Math.Max(0, availableSize.Height - height) : double.PositiveInfinity));
            width = Math.Max(width, shown[i].DesiredSize.Width);
            height += shown[i].DesiredSize.Height + (last ? 0 : Spacing);
        }
        return new Size(width, height);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        double top = 0;
        var shown = Kit.Shown(Children);
        for (var i = 0; i < shown.Length; i++)
        {
            var height = Fill && i == shown.Length - 1 ? Math.Max(0, finalSize.Height - top) : shown[i].DesiredSize.Height;
            shown[i].Arrange(new Rect(0, top, finalSize.Width, height));
            top += height + Spacing;
        }
        return finalSize;
    }
}

/// <summary>Children beside each other, each in the middle of the line.</summary>
public sealed partial class Beside : Panel
{
    /// <summary>Defines the <see cref="Spacing"/> property.</summary>
    public static readonly DependencyProperty SpacingProperty = DependencyProperty.Register(nameof(Spacing), typeof(double), typeof(Beside), new PropertyMetadata(8.0, Kit.Remeasure));
    /// <summary>The space between the children.</summary>
    public double Spacing { get => (double)GetValue(SpacingProperty); set => SetValue(SpacingProperty, value); }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        double width = 0, height = 0;
        foreach (var child in Kit.Shown(Children))
        {
            if (width > 0) width += Spacing;
            child.Measure(new Size(Math.Max(0, availableSize.Width - width), availableSize.Height));
            width += child.DesiredSize.Width;
            height = Math.Max(height, child.DesiredSize.Height);
        }
        return new Size(width, height);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        double left = 0;
        foreach (var child in Kit.Shown(Children))
        {
            var size = child.DesiredSize;
            child.Arrange(new Rect(left, Math.Round((finalSize.Height - size.Height) / 2), size.Width, size.Height));
            left += size.Width + Spacing;
        }
        return finalSize;
    }
}
