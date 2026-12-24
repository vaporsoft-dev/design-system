using System;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;

namespace Vaporsoft;

/// <summary>
/// A panel that places children the way CSS places absolutely positioned
/// boxes. Children with none of the attached properties below sit in the
/// flow: they fill the layer and give it its size. The rest are placed from
/// the layer's edges and take no room, so they can overlap the flow, as
/// badges, dots, rails and backgrounds do.
///
/// Each offset is a length like "8", "-1", "50%" or "50%+21": a share of the
/// layer's width (Left, Right, BoxWidth, ShiftX) or height (Top, Bottom, BoxHeight,
/// ShiftY) plus pixels. ShiftX and ShiftY move a child by a share of its own
/// size, like translate(-50%) in CSS.
/// </summary>
public class Layer : Panel
{
    /// <summary>Defines the Left property.</summary>
    public static readonly AttachedProperty<string?> LeftProperty = AvaloniaProperty.RegisterAttached<Layer, Control, string?>("Left");
    /// <summary>Defines the Top property.</summary>
    public static readonly AttachedProperty<string?> TopProperty = AvaloniaProperty.RegisterAttached<Layer, Control, string?>("Top");
    /// <summary>Defines the Right property.</summary>
    public static readonly AttachedProperty<string?> RightProperty = AvaloniaProperty.RegisterAttached<Layer, Control, string?>("Right");
    /// <summary>Defines the Bottom property.</summary>
    public static readonly AttachedProperty<string?> BottomProperty = AvaloniaProperty.RegisterAttached<Layer, Control, string?>("Bottom");
    /// <summary>Defines the BoxWidth property.</summary>
    public static readonly AttachedProperty<string?> BoxWidthProperty = AvaloniaProperty.RegisterAttached<Layer, Control, string?>("BoxWidth");
    /// <summary>Defines the BoxHeight property.</summary>
    public static readonly AttachedProperty<string?> BoxHeightProperty = AvaloniaProperty.RegisterAttached<Layer, Control, string?>("BoxHeight");
    /// <summary>Defines the ShiftX property.</summary>
    public static readonly AttachedProperty<string?> ShiftXProperty = AvaloniaProperty.RegisterAttached<Layer, Control, string?>("ShiftX");
    /// <summary>Defines the ShiftY property.</summary>
    public static readonly AttachedProperty<string?> ShiftYProperty = AvaloniaProperty.RegisterAttached<Layer, Control, string?>("ShiftY");

    /// <summary>Width over height (CSS aspect-ratio): the layer takes the height that keeps it. 0 for none.</summary>
    public static readonly StyledProperty<double> RatioProperty = AvaloniaProperty.Register<Layer, double>(nameof(Ratio));
    /// <summary>Width over height: the layer takes the height that keeps it. 0 for none.</summary>
    public double Ratio { get => GetValue(RatioProperty); set => SetValue(RatioProperty, value); }

    static Layer()
    {
        AffectsMeasure<Layer>(RatioProperty);
        AffectsParentArrange<Layer>(LeftProperty, TopProperty, RightProperty, BottomProperty, BoxWidthProperty, BoxHeightProperty, ShiftXProperty, ShiftYProperty);
        AffectsParentMeasure<Layer>(LeftProperty, TopProperty, RightProperty, BottomProperty, BoxWidthProperty, BoxHeightProperty);
    }

    /// <summary>The distance from the left edge of the layer.</summary>
    public static string? GetLeft(Control c) => c.GetValue(LeftProperty);
    /// <summary>Sets the distance from the left edge of the layer.</summary>
    public static void SetLeft(Control c, string? v) => c.SetValue(LeftProperty, v);
    /// <summary>The distance from the top edge of the layer.</summary>
    public static string? GetTop(Control c) => c.GetValue(TopProperty);
    /// <summary>Sets the distance from the top edge of the layer.</summary>
    public static void SetTop(Control c, string? v) => c.SetValue(TopProperty, v);
    /// <summary>The distance from the right edge of the layer.</summary>
    public static string? GetRight(Control c) => c.GetValue(RightProperty);
    /// <summary>Sets the distance from the right edge of the layer.</summary>
    public static void SetRight(Control c, string? v) => c.SetValue(RightProperty, v);
    /// <summary>The distance from the bottom edge of the layer.</summary>
    public static string? GetBottom(Control c) => c.GetValue(BottomProperty);
    /// <summary>Sets the distance from the bottom edge of the layer.</summary>
    public static void SetBottom(Control c, string? v) => c.SetValue(BottomProperty, v);
    /// <summary>The width, as a share of the layer, plus pixels.</summary>
    public static string? GetBoxWidth(Control c) => c.GetValue(BoxWidthProperty);
    /// <summary>Sets the width, as a share of the layer, plus pixels.</summary>
    public static void SetBoxWidth(Control c, string? v) => c.SetValue(BoxWidthProperty, v);
    /// <summary>The height, as a share of the layer, plus pixels.</summary>
    public static string? GetBoxHeight(Control c) => c.GetValue(BoxHeightProperty);
    /// <summary>Sets the height, as a share of the layer, plus pixels.</summary>
    public static void SetBoxHeight(Control c, string? v) => c.SetValue(BoxHeightProperty, v);
    /// <summary>How far the child moves sideways, as a share of its own width.</summary>
    public static string? GetShiftX(Control c) => c.GetValue(ShiftXProperty);
    /// <summary>Sets how far the child moves sideways, as a share of its own width.</summary>
    public static void SetShiftX(Control c, string? v) => c.SetValue(ShiftXProperty, v);
    /// <summary>How far the child moves down, as a share of its own height.</summary>
    public static string? GetShiftY(Control c) => c.GetValue(ShiftYProperty);
    /// <summary>Sets how far the child moves down, as a share of its own height.</summary>
    public static void SetShiftY(Control c, string? v) => c.SetValue(ShiftYProperty, v);

    static bool Placed(Control c) =>
        GetLeft(c) != null || GetTop(c) != null || GetRight(c) != null || GetBottom(c) != null || GetBoxWidth(c) != null || GetBoxHeight(c) != null;

    /// <summary>"50%+21" of a length of 300 is 171; null stays null.</summary>
    public static double? Resolve(string? value, double of)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        double sum = 0;
        var s = value.Replace(" ", "");
        int i = 0;
        while (i < s.Length)
        {
            int j = i + 1;
            while (j < s.Length && s[j] != '+' && s[j] != '-') j++;
            var term = s.Substring(i, j - i);
            sum += term.EndsWith("%")
                ? double.Parse(term.TrimEnd('%'), CultureInfo.InvariantCulture) / 100 * of
                : double.Parse(term, CultureInfo.InvariantCulture);
            i = j;
        }
        return sum;
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size available)
    {
        // A kept ratio fixes the height from the width the parent offers.
        if (Ratio > 0 && !double.IsInfinity(available.Width))
            available = new Size(available.Width, available.Width / Ratio);
        double w = 0, h = 0;
        foreach (var c in Children)
        {
            if (Placed(c)) continue;
            c.Measure(available);
            w = Math.Max(w, c.DesiredSize.Width);
            h = Math.Max(h, c.DesiredSize.Height);
        }
        // Placed children are measured against the size the flow gives the layer.
        var box = new Size(double.IsInfinity(available.Width) ? w : Math.Max(w, available.Width), double.IsInfinity(available.Height) ? h : h);
        foreach (var c in Children)
            if (Placed(c)) c.Measure(Room(c, box));
        return Ratio > 0 && !double.IsInfinity(available.Width) ? available : new Size(w, h);
    }

    static Size Room(Control c, Size box)
    {
        var (l, r, t, b) = (Resolve(GetLeft(c), box.Width), Resolve(GetRight(c), box.Width), Resolve(GetTop(c), box.Height), Resolve(GetBottom(c), box.Height));
        var w = Resolve(GetBoxWidth(c), box.Width) ?? (l != null && r != null ? Math.Max(0, box.Width - l.Value - r.Value) : double.PositiveInfinity);
        var h = Resolve(GetBoxHeight(c), box.Height) ?? (t != null && b != null ? Math.Max(0, box.Height - t.Value - b.Value) : double.PositiveInfinity);
        return new Size(w, h);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size size)
    {
        foreach (var c in Children)
        {
            if (!Placed(c)) { c.Arrange(new Rect(size)); continue; }
            var (l, r, t, b) = (Resolve(GetLeft(c), size.Width), Resolve(GetRight(c), size.Width), Resolve(GetTop(c), size.Height), Resolve(GetBottom(c), size.Height));
            var room = Room(c, size);
            c.Measure(room);
            var w = double.IsInfinity(room.Width) ? c.DesiredSize.Width : room.Width;
            var h = double.IsInfinity(room.Height) ? c.DesiredSize.Height : room.Height;
            var x = l ?? (r != null ? size.Width - r.Value - w : 0);
            var y = t ?? (b != null ? size.Height - b.Value - h : 0);
            x += Resolve(GetShiftX(c), w) ?? 0;
            y += Resolve(GetShiftY(c), h) ?? 0;
            c.Arrange(new Rect(x, y, w, h));
        }
        return size;
    }
}
