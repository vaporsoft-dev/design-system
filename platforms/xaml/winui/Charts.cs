using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;

namespace Vaporsoft;

/// <summary>What a control that draws puts its shapes on. A control of WinUI cannot draw by itself.</summary>
sealed class Drawing
{
    readonly Canvas _canvas;
    public Drawing(Canvas canvas) => _canvas = canvas;

    public void Clear() => _canvas.Children.Clear();

    public void Add(UIElement element, double x, double y)
    {
        Canvas.SetLeft(element, x);
        Canvas.SetTop(element, y);
        _canvas.Children.Add(element);
    }

    public void Box(Brush? fill, double x, double y, double width, double height, double opacity = 1) =>
        Add(new Rectangle { Fill = fill, Width = width, Height = height, Opacity = opacity }, x, y);
}

[TemplatePart(Name = "PART_Canvas", Type = typeof(Canvas))]
public partial class Meter
{
    Drawing? _drawing;

    /// <summary>Defines the <see cref="IsWarning"/> property.</summary>
    public static readonly DependencyProperty IsWarningProperty = Kit.State<Meter>(nameof(IsWarning));
    /// <summary>Whether the value passed WarnAt, but not DangerAt.</summary>
    public bool IsWarning => (bool)GetValue(IsWarningProperty);

    /// <summary>Defines the <see cref="IsDanger"/> property.</summary>
    public static readonly DependencyProperty IsDangerProperty = Kit.State<Meter>(nameof(IsDanger));
    /// <summary>Whether the value passed DangerAt.</summary>
    public bool IsDanger => (bool)GetValue(IsDangerProperty);

    partial void Made()
    {
        SizeChanged += (_, _) => Draw();
        ActualThemeChanged += (_, _) => Draw();
    }

    partial void Changed(DependencyPropertyChangedEventArgs e)
    {
        if (e.Property == ValueProperty || e.Property == WarnAtProperty || e.Property == DangerAtProperty)
        {
            var danger = Value >= DangerAt;
            SetValue(IsDangerProperty, danger);
            SetValue(IsWarningProperty, !danger && Value >= WarnAt);
        }
        Draw();
    }

    /// <inheritdoc/>
    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _drawing = GetTemplateChild("PART_Canvas") is Canvas canvas ? new Drawing(canvas) : null;
        Draw();
    }

    void Draw()
    {
        if (_drawing == null || ActualWidth <= 0 || XamlRoot == null) return;
        var scale = XamlRoot.RasterizationScale;
        var paint = IsDanger ? VaporsoftTheme.BrushOf("Danger", ActualTheme) : IsWarning ? VaporsoftTheme.BrushOf("Warn", ActualTheme) : Fill;
        _drawing.Clear();
        foreach (var box in Numbers.Boxes(Look, Numbers.Share(Value, Minimum, Maximum), Count, ActualWidth, ActualHeight, v => Math.Round(v * scale) / scale))
        {
            if (box is not { Width: > 0, Height: > 0 }) continue;
            if (box.Part < 1) _drawing.Box(Track, box.X, box.Y, box.Width, box.Height);
            if (box.Part > 0) _drawing.Box(paint, box.X, box.Y, box.Width, box.Height, box.Part);
        }
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    sealed partial class Peer(Meter meter) : FrameworkElementAutomationPeer(meter), IRangeValueProvider
    {
        public bool IsReadOnly => true;
        public double Minimum => meter.Minimum;
        public double Maximum => meter.Maximum;
        public double Value => meter.Value;
        public double LargeChange => 0;
        public double SmallChange => 0;
        public void SetValue(double value) { }
        protected override object GetPatternCore(PatternInterface patternInterface) => patternInterface == PatternInterface.RangeValue ? this : base.GetPatternCore(patternInterface);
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
        Chart?.DrawSoon();
    }

    internal void Watch(bool on)
    {
        if (Values is not INotifyCollectionChanged values) return;
        values.CollectionChanged -= ValuesChanged;
        if (on) values.CollectionChanged += ValuesChanged;
    }

    void ValuesChanged(object? sender, NotifyCollectionChangedEventArgs e) => Chart?.DrawSoon();

    internal IReadOnlyList<double> Points => Values as IReadOnlyList<double> ?? Values?.ToArray() ?? [];
}

[ContentProperty(Name = nameof(Series))]
[TemplatePart(Name = "PART_Canvas", Type = typeof(Canvas))]
public partial class LineChart
{
    const double LegendHeight = 24, LabelsHeight = 24, End = 3;

    Drawing? _drawing;
    bool _waiting;

    /// <summary>Defines the <see cref="GridBrush"/> property.</summary>
    public static readonly DependencyProperty GridBrushProperty = DependencyProperty.Register(nameof(GridBrush), typeof(Brush), typeof(LineChart), new PropertyMetadata(null, OnChanged));
    /// <summary>The colour of the grid.</summary>
    public Brush? GridBrush { get => (Brush?)GetValue(GridBrushProperty); set => SetValue(GridBrushProperty, value); }

    /// <summary>The lines. The first is drawn on top.</summary>
    public ObservableCollection<LineSeries> Series { get; } = [];

    partial void Made()
    {
        Series.CollectionChanged += (_, e) =>
        {
            foreach (var s in e.OldItems?.OfType<LineSeries>() ?? []) { s.Watch(false); s.Chart = null; }
            foreach (var s in e.NewItems?.OfType<LineSeries>() ?? []) { s.Chart = this; s.DataContext = DataContext; s.Watch(IsLoaded); }
            DrawSoon();
        };
        // The lines are not in the tree of the window, so what their bindings look at has to be handed on.
        DataContextChanged += (_, e) => { foreach (var s in Series) s.DataContext = e.NewValue; };
        Loaded += (_, _) => { foreach (var s in Series) s.Watch(true); DrawSoon(); };
        Unloaded += (_, _) => { foreach (var s in Series) s.Watch(false); };
        SizeChanged += (_, _) => Draw();
        ActualThemeChanged += (_, _) => DrawSoon();
    }

    partial void Changed(DependencyPropertyChangedEventArgs e) => DrawSoon();

    /// <inheritdoc/>
    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _drawing = GetTemplateChild("PART_Canvas") is Canvas canvas ? new Drawing(canvas) : null;
        DrawSoon();
    }

    // Several new values at once cost one drawing. Values may change on any thread.
    internal void DrawSoon()
    {
        if (_waiting) return;
        _waiting = DispatcherQueue.TryEnqueue(() => { _waiting = false; Draw(); });
    }

    void Draw()
    {
        if (_drawing == null || XamlRoot == null) return;
        _drawing.Clear();
        var scale = XamlRoot.RasterizationScale;
        var lines = Series.Select((s, i) => (s.Points, Brush: s.Stroke ?? VaporsoftTheme.BrushOf($"Chart{i % 4 + 1}", ActualTheme), s.Title)).ToArray();
        var top = double.IsNaN(Maximum) ? Numbers.NiceTop(lines.SelectMany(l => l.Points)) : Maximum;
        var steps = Math.Max(1, GridLines);
        var (left, right, up, down) = (0.0, ActualWidth, End, ActualHeight - End);
        if (ShowAxis)
        {
            var numbers = Enumerable.Range(0, steps + 1).Select(i => Text(Numbers.Write(Format, Minimum + (top - Minimum) * i / steps))).ToArray();
            var named = lines.Where(l => !string.IsNullOrEmpty(l.Title)).ToArray();
            left = Math.Ceiling(numbers.Max(n => n.DesiredSize.Width)) + 8;
            right -= End;
            up += named.Length > 1 ? LegendHeight : 4;
            down -= string.IsNullOrEmpty(Labels) ? 4 : LabelsHeight;
            if (right <= left || down <= up) return;
            for (var i = 0; i <= steps; i++)
            {
                var y = Math.Round((down - (down - up) * i / steps) * scale) / scale;
                _drawing.Box(GridBrush, left, y, right - left, 1);
                _drawing.Add(numbers[i], left - 8 - numbers[i].DesiredSize.Width, y + 0.5 - numbers[i].DesiredSize.Height / 2);
            }
            var labels = string.IsNullOrEmpty(Labels) ? [] : Labels.Split(',', StringSplitOptions.TrimEntries);
            for (var i = 0; i < labels.Length; i++)
            {
                var text = Text(labels[i].ToUpper(CultureInfo.CurrentCulture));
                _drawing.Add(text, left + (right - left - text.DesiredSize.Width) * (labels.Length == 1 ? 1 : (double)i / (labels.Length - 1)), down + End + 8);
            }
            var x = left;
            if (named.Length > 1)
                foreach (var (_, brush, title) in named)
                {
                    var text = Text(title!.ToUpper(CultureInfo.CurrentCulture));
                    var size = text.DesiredSize; // it is zero again once the text is on the canvas
                    _drawing.Box(brush, x, End + 4, 6, 6);
                    _drawing.Add(text, x + 14, End + 7 - size.Height / 2);
                    x += 14 + size.Width + 20;
                }
        }
        if (right <= left || down <= up) return;
        foreach (var (points, brush, _) in lines.Reverse())
        {
            Point At((double X, double Y) p) => new(left + (right - left) * p.X, up + (down - up) * p.Y);
            var pieces = Numbers.Line(points, Capacity, Minimum, top, right - left);
            foreach (var piece in pieces)
            {
                var line = new Polyline { Stroke = brush, StrokeThickness = 1.5, StrokeLineJoin = PenLineJoin.Bevel };
                foreach (var p in piece) line.Points.Add(At(p));
                _drawing.Add(line, 0, 0);
            }
            if (points.Count > 0 && double.IsFinite(points[^1]) && pieces.Count > 0)
            {
                var end = At(pieces[^1][^1]);
                _drawing.Box(brush, end.X - End, end.Y - End, End * 2, End * 2);
            }
        }
    }

    TextBlock Text(string text)
    {
        var block = new TextBlock { Text = text, FontFamily = FontFamily, FontSize = FontSize, Foreground = Foreground };
        block.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return block;
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    // A screen reader says the newest value of every line.
    sealed partial class Peer(LineChart chart) : FrameworkElementAutomationPeer(chart)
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
