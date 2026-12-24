using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;

namespace Vaporsoft;

public partial class Meter
{
    /// <summary>Defines the <see cref="IsWarning"/> property.</summary>
    public static readonly DependencyProperty IsWarningProperty = Kit.State<Meter>(nameof(IsWarning));
    /// <summary>Whether the value passed WarnAt, but not DangerAt.</summary>
    public bool IsWarning => (bool)GetValue(IsWarningProperty);

    /// <summary>Defines the <see cref="IsDanger"/> property.</summary>
    public static readonly DependencyProperty IsDangerProperty = Kit.State<Meter>(nameof(IsDanger));
    /// <summary>Whether the value passed DangerAt.</summary>
    public bool IsDanger => (bool)GetValue(IsDangerProperty);

    partial void Changed(DependencyPropertyChangedEventArgs e)
    {
        if (e.Property != ValueProperty && e.Property != WarnAtProperty && e.Property != DangerAtProperty) return;
        var danger = Value >= DangerAt;
        SetValue(IsDangerProperty, danger);
        SetValue(IsWarningProperty, !danger && Value >= WarnAt);
    }

    /// <inheritdoc/>
    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        var scale = VisualTreeHelper.GetDpi(this).DpiScaleX;
        foreach (var box in Numbers.Boxes(Look, Numbers.Share(Value, Minimum, Maximum), Count, ActualWidth, ActualHeight, v => Math.Round(v * scale) / scale))
        {
            if (box is not { Width: > 0, Height: > 0 }) continue;
            var place = new Rect(box.X, box.Y, box.Width, box.Height);
            if (box.Part < 1) drawingContext.DrawRectangle(Track, null, place);
            if (box.Part <= 0) continue;
            drawingContext.PushOpacity(box.Part);
            drawingContext.DrawRectangle(Fill, null, place);
            drawingContext.Pop();
        }
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    sealed class Peer(Meter meter) : FrameworkElementAutomationPeer(meter), IRangeValueProvider
    {
        public bool IsReadOnly => true;
        public double Minimum => meter.Minimum;
        public double Maximum => meter.Maximum;
        public double Value => meter.Value;
        public double LargeChange => 0;
        public double SmallChange => 0;
        public void SetValue(double value) { }
        public override object? GetPattern(PatternInterface patternInterface) => patternInterface == PatternInterface.RangeValue ? this : base.GetPattern(patternInterface);
        protected override string GetClassNameCore() => nameof(Meter);
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ProgressBar;
    }
}

public partial class LineSeries
{
    internal LineChart? Chart { get; set; }

    partial void Changed(DependencyPropertyChangedEventArgs e)
    {
        if (e.Property == ValuesProperty)
        {
            if (e.OldValue is INotifyCollectionChanged before) before.CollectionChanged -= ValuesChanged;
            Watch(Chart is { IsLoaded: true });
        }
        Chart?.InvalidateVisual();
    }

    internal void Watch(bool on)
    {
        if (Values is not INotifyCollectionChanged values) return;
        values.CollectionChanged -= ValuesChanged;
        if (on) values.CollectionChanged += ValuesChanged;
    }

    void ValuesChanged(object? sender, NotifyCollectionChangedEventArgs e) => Chart?.InvalidateVisual();

    internal IReadOnlyList<double> Points => Values as IReadOnlyList<double> ?? Values?.ToArray() ?? [];
}

[ContentProperty(nameof(Series))]
public partial class LineChart
{
    const double LegendHeight = 24, LabelsHeight = 24, End = 3;

    /// <summary>Defines the <see cref="GridBrush"/> property.</summary>
    public static readonly DependencyProperty GridBrushProperty = DependencyProperty.Register(
        nameof(GridBrush), typeof(Brush), typeof(LineChart), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
    /// <summary>The colour of the grid.</summary>
    public Brush? GridBrush { get => (Brush?)GetValue(GridBrushProperty); set => SetValue(GridBrushProperty, value); }

    /// <summary>The lines. The first is drawn on top.</summary>
    public ObservableCollection<LineSeries> Series { get; } = [];

    partial void Made()
    {
        Series.CollectionChanged += (_, e) =>
        {
            foreach (var s in e.OldItems?.OfType<LineSeries>() ?? []) { s.Watch(false); s.Chart = null; RemoveLogicalChild(s); }
            foreach (var s in e.NewItems?.OfType<LineSeries>() ?? []) { s.Chart = this; s.Watch(IsLoaded); AddLogicalChild(s); }
            InvalidateVisual();
        };
        Loaded += (_, _) => { foreach (var s in Series) s.Watch(true); InvalidateVisual(); };
        Unloaded += (_, _) => { foreach (var s in Series) s.Watch(false); };
    }

    /// <inheritdoc/>
    protected override System.Collections.IEnumerator LogicalChildren => Kit.Children(this, base.LogicalChildren, [.. Series]);

    /// <inheritdoc/>
    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        var scale = VisualTreeHelper.GetDpi(this).DpiScaleY;
        var lines = Series.Select((s, i) => (s.Points, Brush: s.Stroke ?? TryFindResource($"Vs.Brush.Chart{i % 4 + 1}") as Brush, s.Title)).ToArray();
        var top = double.IsNaN(Maximum) ? Numbers.NiceTop(lines.SelectMany(l => l.Points)) : Maximum;
        var steps = Math.Max(1, GridLines);
        var (left, right, up, down) = (0.0, ActualWidth, End, ActualHeight - End);
        if (ShowAxis)
        {
            var numbers = Enumerable.Range(0, steps + 1).Select(i => Text(Numbers.Write(Format, Minimum + (top - Minimum) * i / steps))).ToArray();
            var named = lines.Where(l => !string.IsNullOrEmpty(l.Title)).ToArray();
            left = Math.Ceiling(numbers.Max(n => n.Width)) + 8;
            right -= End;
            up += named.Length > 1 ? LegendHeight : 4;
            down -= Labels == null ? 4 : LabelsHeight;
            if (right <= left || down <= up) return;
            for (var i = 0; i <= steps; i++)
            {
                var y = Math.Round((down - (down - up) * i / steps) * scale) / scale;
                drawingContext.DrawRectangle(GridBrush, null, new Rect(left, y, right - left, 1));
                drawingContext.DrawText(numbers[i], new Point(left - 8 - numbers[i].Width, y + 0.5 - numbers[i].Height / 2));
            }
            var labels = Labels?.Split(',', StringSplitOptions.TrimEntries) ?? [];
            for (var i = 0; i < labels.Length; i++)
            {
                var text = Text(labels[i].ToUpper(CultureInfo.CurrentCulture));
                drawingContext.DrawText(text, new Point(left + (right - left - text.Width) * (labels.Length == 1 ? 1 : (double)i / (labels.Length - 1)), down + End + 8));
            }
            var x = left;
            if (named.Length > 1)
                foreach (var (_, brush, title) in named)
                {
                    var text = Text(title!.ToUpper(CultureInfo.CurrentCulture));
                    drawingContext.DrawRectangle(brush, null, new Rect(x, End + 4, 6, 6));
                    drawingContext.DrawText(text, new Point(x + 14, End + 7 - text.Height / 2));
                    x += 14 + text.Width + 20;
                }
        }
        if (right <= left || down <= up) return;
        foreach (var (points, brush, _) in lines.Reverse())
        {
            Point At((double X, double Y) p) => new(left + (right - left) * p.X, up + (down - up) * p.Y);
            var pieces = Numbers.Line(points, Capacity, Minimum, top, right - left);
            var path = new StreamGeometry();
            using (var pen = path.Open())
                foreach (var piece in pieces)
                {
                    pen.BeginFigure(At(piece[0]), false, false);
                    pen.PolyLineTo([.. piece.Skip(1).Select(At)], true, false);
                }
            path.Freeze();
            drawingContext.DrawGeometry(null, new Pen(brush, 1.5) { LineJoin = PenLineJoin.Bevel }, path);
            if (points.Count > 0 && double.IsFinite(points[^1]) && pieces.Count > 0)
            {
                var end = At(pieces[^1][^1]);
                drawingContext.DrawRectangle(brush, null, new Rect(end.X - End, end.Y - End, End * 2, End * 2));
            }
        }
    }

    FormattedText Text(string text) => new(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
        new Typeface(TextElement.GetFontFamily(this), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), TextElement.GetFontSize(this), TextElement.GetForeground(this), VisualTreeHelper.GetDpi(this).PixelsPerDip);

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    // A screen reader says the newest value of every line.
    sealed class Peer(LineChart chart) : FrameworkElementAutomationPeer(chart)
    {
        protected override string GetClassNameCore() => nameof(LineChart);
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Image;
        protected override string GetNameCore()
        {
            var values = chart.Series.Where(s => s.Points.Count > 0).Select(s => $"{s.Title} {Numbers.Write(chart.Format, s.Points[^1])}".Trim());
            return string.Join(", ", new[] { AutomationProperties.GetName(chart) }.Concat(values).Where(t => !string.IsNullOrEmpty(t)));
        }
    }
}
