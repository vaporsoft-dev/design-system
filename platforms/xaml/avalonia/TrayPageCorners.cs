using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;

namespace Vaporsoft;

public sealed partial class VsWindowStage
{
    CornerRadius? _pageCorners;
    readonly record struct ClipBox(Rect Paper, Thickness Stroke, CornerRadius Radius);
    readonly Dictionary<Control, (ClipBox Box, IDisposable? Lease)> _pageClips = [];

    internal void SetPageCorners(CornerRadius? value)
    {
        if (_pageCorners == value) return;
        _pageCorners = value;
        InvalidateMeasure();
    }

    partial void OverrideTrayCorners(ref CornerRadius radius)
    {
        if (_pageCorners is { } value) radius = value;
    }

    // The paper is behind these presenters, not their parent. Clip only their paint and hits,
    // in their own coordinate systems. Never clip the adjacent sidebar, caption or resize edges.
    partial void UpdateTrayClips()
    {
        if (_pageCorners is not { } radius || Look != ChromeLook.Tray || _bar!.IsCollapsed)
        {
            foreach (var (_, lease) in _pageClips.Values) lease?.Dispose();
            _pageClips.Clear();
            return;
        }
        var stroke = _paper.BorderThickness;
        if (_paper.UseLayoutRounding)
            stroke = LayoutHelper.RoundLayoutThickness(stroke, LayoutHelper.GetLayoutScale(_paper));
        Apply(_page!); Apply(_foot!); Apply(_strips[Spot.Tabs]); Apply(_strips[Spot.Row]);

        void Apply(Control child)
        {
            if (!child.IsVisible) return;
            var local = new Rect(_paper.Bounds.X - child.Bounds.X, _paper.Bounds.Y - child.Bounds.Y,
                _paper.Bounds.Width, _paper.Bounds.Height);
            var key = new ClipBox(local, stroke, radius);
            if (_pageClips.TryGetValue(child, out var previous) && key == previous.Box) return;
            previous.Lease?.Dispose();
            var shape = InnerEdge(local, stroke, radius);
            if (child.Clip is { } prior) shape = new CombinedGeometry(GeometryCombineMode.Intersect, shape, prior);
            // A temporary layer, so clearing the option restores even a custom template's binding.
            _pageClips[child] = (key, child.SetValue(ClipProperty, shape, BindingPriority.Animation));
        }
    }

    // Like the Avalonia Border, radii are measured at the stroke centreline. The inner edge
    // subtracts half of each adjoining stroke; large pairs share the available side proportionally.
    static Geometry InnerEdge(Rect paper, Thickness stroke, CornerRadius r)
    {
        var box = paper.Deflate(stroke);
        if (box.Width <= 0 || box.Height <= 0 || r == default) return new RectangleGeometry(box);
        double Inside(double radius, double width) => Math.Max(0, radius - width / 2);
        var (tlX, tlY) = (Inside(r.TopLeft, stroke.Left), Inside(r.TopLeft, stroke.Top));
        var (trX, trY) = (Inside(r.TopRight, stroke.Right), Inside(r.TopRight, stroke.Top));
        var (brX, brY) = (Inside(r.BottomRight, stroke.Right), Inside(r.BottomRight, stroke.Bottom));
        var (blX, blY) = (Inside(r.BottomLeft, stroke.Left), Inside(r.BottomLeft, stroke.Bottom));
        static void Fit(ref double start, ref double end, double span)
        {
            if (start <= span - end) return;
            var max = Math.Max(start, end);
            start = span * ((start / max) / (start / max + end / max));
            end = span - start;
        }
        Fit(ref tlX, ref trX, box.Width); Fit(ref blX, ref brX, box.Width);
        Fit(ref tlY, ref blY, box.Height); Fit(ref trY, ref brY, box.Height);
        var path = new StreamGeometry();
        using var ctx = path.Open();
        var (l, t, b, right) = (box.X, box.Y, box.Bottom, box.Right);
        ctx.BeginFigure(new(l + tlX, t), true);
        ctx.LineTo(new(right - trX, t)); Arc(new(right, t + trY), trX, trY);
        ctx.LineTo(new(right, b - brY)); Arc(new(right - brX, b), brX, brY);
        ctx.LineTo(new(l + blX, b)); Arc(new(l, b - blY), blX, blY);
        ctx.LineTo(new(l, t + tlY)); Arc(new(l + tlX, t), tlX, tlY);
        ctx.EndFigure(true);
        return path;

        void Arc(Point end, double x, double y)
        {
            if (x > 0 && y > 0) ctx.ArcTo(end, new Size(x, y), 0, false, SweepDirection.Clockwise);
            else ctx.LineTo(end);
        }
    }
}
