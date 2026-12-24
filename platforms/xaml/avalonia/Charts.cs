using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Metadata;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Metadata;

namespace Vaporsoft;

[PseudoClasses(":warn", ":danger")]
public partial class Meter
{
    const double Gap = 2;

    static Meter()
    {
        AffectsRender<Meter>(ValueProperty, MinimumProperty, MaximumProperty, LookProperty, CountProperty, FillProperty, TrackProperty);
        foreach (var p in new AvaloniaProperty[] { ValueProperty, WarnAtProperty, DangerAtProperty })
            p.Changed.AddClassHandler<Meter>((m, _) => m.Judge());
    }

    /// <summary>The used share, from 0 to 1.</summary>
    double Share => Maximum > Minimum && double.IsFinite(Value) ? Math.Clamp((Value - Minimum) / (Maximum - Minimum), 0, 1) : 0;

    void Judge()
    {
        var danger = Value >= DangerAt;
        PseudoClasses.Set(":danger", danger);
        PseudoClasses.Set(":warn", !danger && Value >= WarnAt);
    }

    /// <inheritdoc/>
    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var (w, h) = (Bounds.Width, Bounds.Height);
        if (Look == MeterLook.Bar)
        {
            var used = Math.Round(w * Share);
            Box(new(used, 0, w - used, h), Track);
            Box(new(0, 0, used, h), Fill);
            return;
        }
        var (columns, rows) = Look == MeterLook.Loom ? (3, 3) : (Math.Max(1, Count), 1);
        var full = (int)Math.Round(Share * columns * rows);
        // A little is not nothing.
        if (full == 0 && Share > 0) full = 1;
        for (var i = 0; i < columns * rows; i++)
        {
            // Every box on whole pixels, so all edges are sharp.
            double X(int c) => Math.Round(c * (w + Gap) / columns);
            double Y(int r) => Math.Round(r * (h + Gap) / rows);
            var (c, r) = (i % columns, i / columns);
            var box = new Rect(X(c), Y(r), Math.Max(0, X(c + 1) - X(c) - Gap), Math.Max(0, Y(r + 1) - Y(r) - Gap));
            var part = Look == MeterLook.Loom ? Math.Clamp(Share * 9 - i, 0, 1) : i < full ? 1 : 0;
            if (part < 1) Box(box, Track);
            // The square the loom is at has the colour as far as it is.
            using (context.PushOpacity(part)) if (part > 0) Box(box, Fill);
        }

        void Box(Rect box, IBrush? brush) { if (brush != null && box is { Width: > 0, Height: > 0 }) context.FillRectangle(brush, box); }
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    sealed class Peer(Meter meter) : ControlAutomationPeer(meter), IRangeValueProvider
    {
        public bool IsReadOnly => true;
        public double Minimum => meter.Minimum;
        public double Maximum => meter.Maximum;
        public double Value => meter.Value;
        public double LargeChange => 0;
        public double SmallChange => 0;
        public void SetValue(double value) { }
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ProgressBar;
        protected override bool IsContentElementCore() => true;
    }
}

public partial class LineSeries
{
    internal LineChart? Chart { get; set; }

    static LineSeries()
    {
        ValuesProperty.Changed.AddClassHandler<LineSeries>((s, e) => s.Follow(e.OldValue as INotifyCollectionChanged, e.NewValue as INotifyCollectionChanged));
        StrokeProperty.Changed.AddClassHandler<LineSeries>((s, _) => s.Chart?.InvalidateVisual());
        TitleProperty.Changed.AddClassHandler<LineSeries>((s, _) => s.Chart?.InvalidateVisual());
    }

    void Follow(INotifyCollectionChanged? before, INotifyCollectionChanged? now)
    {
        if (before != null) before.CollectionChanged -= Changed;
        if (now != null && Chart != null) now.CollectionChanged += Changed;
        Chart?.InvalidateVisual();
    }

    internal void Watch(bool on)
    {
        if (Values is not INotifyCollectionChanged values) return;
        values.CollectionChanged -= Changed;
        if (on) values.CollectionChanged += Changed;
    }

    void Changed(object? sender, NotifyCollectionChangedEventArgs e) => Chart?.InvalidateVisual();

    internal IReadOnlyList<double> Points => Values as IReadOnlyList<double> ?? Values?.ToArray() ?? [];
}

public partial class LineChart
{
    const double LegendHeight = 24, LabelsHeight = 24, End = 3;

    readonly Dictionary<string, FormattedText> _texts = [];
    (IBrush?, FontFamily, double) _textStyle;

    /// <summary>Defines the <see cref="GridBrush"/> property.</summary>
    public static readonly StyledProperty<IBrush?> GridBrushProperty = AvaloniaProperty.Register<LineChart, IBrush?>(nameof(GridBrush));
    /// <summary>The colour of the grid.</summary>
    public IBrush? GridBrush { get => GetValue(GridBrushProperty); set => SetValue(GridBrushProperty, value); }

    /// <summary>The lines. The first is drawn on top.</summary>
    [Content]
    public AvaloniaList<LineSeries> Series { get; } = [];

    static LineChart() => AffectsRender<LineChart>(
        MinimumProperty, MaximumProperty, CapacityProperty, GridLinesProperty, FormatProperty, LabelsProperty, ShowAxisProperty,
        GridBrushProperty, TextElement.ForegroundProperty, TextElement.FontFamilyProperty, TextElement.FontSizeProperty);

    /// <summary>Makes a chart.</summary>
    public LineChart()
    {
        ActualThemeVariantChanged += (_, _) => InvalidateVisual();
        Series.CollectionChanged += (_, e) =>
        {
            foreach (var s in e.OldItems?.OfType<LineSeries>() ?? []) { s.Watch(false); s.Chart = null; LogicalChildren.Remove(s); }
            foreach (var s in e.NewItems?.OfType<LineSeries>() ?? []) { s.Chart = this; s.Watch(((ILogical)this).IsAttachedToLogicalTree); LogicalChildren.Add(s); }
            InvalidateVisual();
        };
    }

    /// <inheritdoc/>
    protected override void OnAttachedToLogicalTree(LogicalTreeAttachmentEventArgs e)
    {
        base.OnAttachedToLogicalTree(e);
        foreach (var s in Series) s.Watch(true);
    }

    /// <inheritdoc/>
    protected override void OnDetachedFromLogicalTree(LogicalTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromLogicalTree(e);
        foreach (var s in Series) s.Watch(false);
    }

    /// <inheritdoc/>
    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var lines = Series.Select((s, i) => (s.Points, Brush: s.Stroke ?? this.FindResource(ActualThemeVariant, $"Vs.Brush.Chart{i % 4 + 1}") as IBrush, s.Title)).ToArray();
        var top = double.IsNaN(Maximum) ? NiceTop(lines.SelectMany(l => l.Points).Where(double.IsFinite).DefaultIfEmpty(1).Max()) : Maximum;
        var steps = Math.Max(1, GridLines);
        var plot = new Rect(Bounds.Size).Deflate(new Thickness(0, End));
        if (ShowAxis)
        {
            var numbers = Enumerable.Range(0, steps + 1).Select(i => Text(string.Format(CultureInfo.CurrentCulture, Format ?? "{0:0}", Minimum + (top - Minimum) * i / steps))).ToArray();
            var left = Math.Ceiling(numbers.Max(n => n.Width)) + 8;
            var named = lines.Count(l => !string.IsNullOrEmpty(l.Title)) > 1;
            plot = plot.Deflate(new Thickness(left, named ? LegendHeight : 4, End, Labels == null ? 4 : LabelsHeight));
            if (plot.Width <= 0 || plot.Height <= 0) return;
            for (var i = 0; i <= steps; i++)
            {
                var y = Math.Round(plot.Bottom - plot.Height * i / steps);
                if (GridBrush is { } grid) context.FillRectangle(grid, new(plot.Left, y, plot.Width, 1));
                context.DrawText(numbers[i], new(left - 8 - numbers[i].Width, y + 0.5 - numbers[i].Height / 2));
            }
            DrawLabels(context, plot);
            if (named) DrawLegend(context, plot, lines.Select(l => (l.Title, l.Brush)));
        }
        if (plot.Width <= 0 || plot.Height <= 0) return;
        foreach (var line in lines.Reverse()) DrawLine(context, plot, line.Points, line.Brush, top);
    }

    void DrawLabels(DrawingContext context, Rect plot)
    {
        var labels = Labels?.Split(',', StringSplitOptions.TrimEntries) ?? [];
        for (var i = 0; i < labels.Length; i++)
        {
            var text = Text(labels[i].ToUpper(CultureInfo.CurrentCulture));
            var share = labels.Length == 1 ? 1 : (double)i / (labels.Length - 1);
            context.DrawText(text, new(plot.Left + (plot.Width - text.Width) * share, plot.Bottom + End + 8));
        }
    }

    void DrawLegend(DrawingContext context, Rect plot, IEnumerable<(string? Title, IBrush? Brush)> lines)
    {
        var x = plot.Left;
        foreach (var (title, brush) in lines.Where(l => !string.IsNullOrEmpty(l.Title)))
        {
            var text = Text(title!.ToUpper(CultureInfo.CurrentCulture));
            if (brush != null) context.FillRectangle(brush, new(x, End + 4, 6, 6));
            context.DrawText(text, new(x + 14, End + 7 - text.Height / 2));
            x += 14 + text.Width + 20;
        }
    }

    void DrawLine(DrawingContext context, Rect plot, IReadOnlyList<double> values, IBrush? brush, double top)
    {
        var count = values.Count;
        if (brush == null || count == 0 || top <= Minimum) return;
        var across = Math.Max(2, Capacity > 0 ? Capacity : count);
        var first = Math.Max(0, count - across);
        Point At(int i) => new(plot.Right - plot.Width * (count - 1 - i) / (across - 1), plot.Bottom - plot.Height * Math.Clamp((values[i] - Minimum) / (top - Minimum), 0, 1));

        var path = new StreamGeometry();
        // With more values than pixels, the lowest and the highest of each pixel are enough.
        var bundle = Math.Max(1, (int)((count - first) / Math.Max(1, plot.Width) / 2));
        using (var pen = path.Open())
        {
            var drawing = false;
            for (var i = first; i < count; i += bundle)
            {
                var (low, high) = (i, i);
                for (var j = i; j < Math.Min(count, i + bundle); j++)
                {
                    if (!(values[j] >= values[low])) low = j;
                    if (!(values[j] <= values[high])) high = j;
                }
                foreach (var j in low == high ? (ReadOnlySpan<int>)[low] : [Math.Min(low, high), Math.Max(low, high)])
                {
                    if (!double.IsFinite(values[j])) { if (drawing) pen.EndFigure(false); drawing = false; }
                    else if (drawing) pen.LineTo(At(j));
                    else { pen.BeginFigure(At(j), false); drawing = true; }
                }
            }
            if (drawing) pen.EndFigure(false);
        }
        context.DrawGeometry(null, new Pen(brush, 1.5, lineJoin: PenLineJoin.Bevel), path);
        if (double.IsFinite(values[^1])) context.FillRectangle(brush, new Rect(At(count - 1) - new Point(End, End), new Size(End * 2, End * 2)));
    }

    // 1, 2 or 5 times a power of ten: a top whose steps are easy to read.
    static double NiceTop(double highest)
    {
        if (highest <= 0) return 1;
        var power = Math.Pow(10, Math.Floor(Math.Log10(highest)));
        return new[] { 1, 2, 5, 10 }.First(n => n * power >= highest) * power;
    }

    // The few texts of a chart hardly change, so they are laid out once.
    FormattedText Text(string text)
    {
        var style = (TextElement.GetForeground(this), TextElement.GetFontFamily(this), TextElement.GetFontSize(this));
        if (style != _textStyle || _texts.Count > 64) { _texts.Clear(); _textStyle = style; }
        if (!_texts.TryGetValue(text, out var laid))
            _texts[text] = laid = new(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(style.Item2), style.Item3, style.Item1);
        return laid;
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    // A screen reader says the newest value of every line.
    sealed class Peer(LineChart chart) : ControlAutomationPeer(chart)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Image;
        protected override bool IsContentElementCore() => true;
        protected override string? GetNameCore()
        {
            var values = chart.Series.Where(s => s.Points.Count > 0).Select(s => $"{s.Title} {string.Format(CultureInfo.CurrentCulture, chart.Format ?? "{0:0}", s.Points[^1])}".Trim());
            return string.Join(", ", new[] { AutomationProperties.GetName(chart) }.Concat(values).Where(t => !string.IsNullOrEmpty(t)));
        }
    }
}
