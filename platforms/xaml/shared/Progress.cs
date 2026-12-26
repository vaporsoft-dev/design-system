#nullable enable
using System.Collections;
using System.Globalization;

namespace Vaporsoft;

// Where a job is, what happened and what is still coming.

public partial class Steps
{
    partial void Set(Prop property)
    {
        if (property == ItemsSourceProperty)
        {
            Children.Clear();
            foreach (var item in ItemsSource ?? Array.Empty<object>()) Children.Add(item as Step ?? new Step { Title = item?.ToString() });
        }
        InvalidateMeasure();
    }

    // Each step knows its place among those that show.
    List<Step> Dress()
    {
        var steps = Children.OfType<Step>().Where(Chrome.Shows).ToList();
        for (var i = 0; i < steps.Count; i++) steps[i].Wear(new(Look, i, steps.Count, Current));
        return steps;
    }

    double Gap => Look switch { StepsLook.Bar => 4, StepsLook.Inline => 8, _ => 0 };

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        var steps = Dress();
        double width = 0, height = 0, share = Math.Max(0, (availableSize.Width - Gap * (steps.Count - 1)) / Math.Max(1, steps.Count));
        foreach (var step in steps)
        {
            step.Measure(new(Look == StepsLook.Inline ? double.PositiveInfinity : share, availableSize.Height));
            width = Look == StepsLook.Inline ? width + step.DesiredSize.Width : Math.Max(width, step.DesiredSize.Width);
            height = Math.Max(height, step.DesiredSize.Height);
        }
        var needs = (Look == StepsLook.Inline ? width : width * steps.Count) + Gap * Math.Max(0, steps.Count - 1);
        return new(double.IsInfinity(availableSize.Width) ? needs : Math.Min(needs, availableSize.Width), height);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var steps = Children.OfType<Step>().Where(Chrome.Shows).ToList();
        if (steps.Count == 0) return finalSize;
        var room = finalSize.Width - Gap * (steps.Count - 1);
        // Beside its name every step but the last shares what is left, for the line after it.
        var spare = Look == StepsLook.Inline && steps.Count > 1 ? Math.Max(0, room - steps.Sum(s => s.DesiredSize.Width)) / (steps.Count - 1) : 0;
        double at = 0;
        foreach (var step in steps)
        {
            var width = Look == StepsLook.Inline ? step.DesiredSize.Width + (step == steps[^1] ? 0 : spare) : room / steps.Count;
            step.Arrange(new(at, 0, width, finalSize.Height));
            at += width + Gap;
        }
        return finalSize;
    }
}

/// <summary>What a step is told by the row it stands in.</summary>
readonly record struct StepPlace(StepsLook Look, int Index, int Count, int Current)
{
    public bool IsDone => Index < Current;
    public bool IsNow => Index == Current;
}

public partial class Step
{
    StepPlace _place = new(StepsLook.Squares, 0, 1, 0);

    internal void Wear(StepPlace place)
    {
        if (_place == place && IsBuilt) return;
        var other = _place.Look != place.Look;
        _place = place;
        if (other) Rebuild(); else Refresh();
    }

    TextBlock? _title, _number;
    Border? _square, _before, _after, _bar;

    private protected override Element Build()
    {
        Ui.Role(this, Role.Row);
        _title = Pieces.Tall(Ui.Text("", 13, "Soft", wrap: _place.Look != StepsLook.Inline), 18);
        _number = Ui.Text("", _place.Look == StepsLook.Bar ? 10 : 11, "Mute", "Mono", _place.Look == StepsLook.Bar ? 500 : 600);
        (_before, _after) = (Pieces.Rule("LineStrong"), Pieces.Rule("LineStrong"));
        if (_place.Look == StepsLook.Bar)
        {
            _bar = new Border { Height = 3 };
            return Flex.Column(4, _bar, Pieces.Box(0, 4), _number.Quiet(), _title.Quiet());
        }
        _number.HorizontalAlignment = HorizontalAlignment.Center;
        _square = new Border { Width = 26, Height = 26, Child = _number.Quiet() };
        if (_place.Look == StepsLook.Inline)
        {
            _after.MinWidth = 12;
            _after.VerticalAlignment = VerticalAlignment.Center;
            return Flex.Row(8, _square, _title.Quiet(), _after).Grow(_after);
        }
        _title.TextAlignment = TextAlignment.Center;
        (_before.VerticalAlignment, _after.VerticalAlignment, _before.Margin, _after.Margin) = (VerticalAlignment.Center, VerticalAlignment.Center, new(0, 0, 8, 0), new(8, 0, 0, 0));
        return Flex.Column(8, Pieces.Columns((1, _before), (0, _square), (1, _after)), _title.Quiet());
    }

    private protected override void Redraw()
    {
        var (look, done, now) = (_place.Look, _place.IsDone, _place.IsNow);
        _title!.Text = Title ?? "";
        _title.Ink(now ? "Ink" : "Soft");
        Ui.Weigh(_title, now ? 500 : 400);
        _number!.Text = (_place.Index + 1).ToString(look == StepsLook.Bar ? "00" : "0", CultureInfo.CurrentCulture);
        if (look == StepsLook.Bar)
        {
            _bar!.Fill(done ? "CarmineFill" : now ? "Ink" : "LineStrong");
            _number.Ink(done ? "Carmine" : now ? "Ink" : "Mute");
        }
        else
        {
            var outline = look == StepsLook.Outline;
            _square!.Fill(done && !outline ? "CarmineFill" : now && outline ? "Ink" : "Panel").Edge(done ? outline ? "Carmine" : "CarmineFill" : now ? "Ink" : "LineStrong", new(1));
            _number.Ink(done ? outline ? "Carmine" : "OnCarmine" : now ? outline ? "Bg" : "Ink" : "Mute");
            _before!.Fill(_place.Index <= _place.Current ? "Carmine" : "LineStrong");
            _after!.Fill(done ? "Carmine" : "LineStrong");
            // The room stays, so that the squares keep their places.
            _before!.Opacity = _place.Index == 0 ? 0 : 1;
            _after!.Opacity = _place.Index == _place.Count - 1 ? 0 : 1;
        }
        Say($"Step {_place.Index + 1} of {_place.Count}", Title, done ? "done" : now ? "now" : "to do");
    }
}

public partial class Timeline
{
    partial void Set(Prop property)
    {
        if (property == ItemsSourceProperty)
        {
            Children.Clear();
            foreach (var item in ItemsSource ?? Array.Empty<object>()) Children.Add(item as TimelineItem ?? new TimelineItem { Title = item?.ToString() });
        }
        InvalidateMeasure();
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        double width = 0, height = 0;
        var items = Children.OfType<TimelineItem>().Where(Chrome.Shows).ToList();
        foreach (var item in items)
        {
            item.Wear(Look, item == items[0], item == items[^1]);
            item.Measure(new(availableSize.Width, double.PositiveInfinity));
            (width, height) = (Math.Max(width, item.DesiredSize.Width), height + item.DesiredSize.Height);
        }
        return new(width, height);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        double at = 0;
        foreach (var item in Children.OfType<TimelineItem>().Where(Chrome.Shows))
        {
            item.Arrange(new(0, at, finalSize.Width, item.DesiredSize.Height));
            at += item.DesiredSize.Height;
        }
        return finalSize;
    }
}

public partial class TimelineItem
{
    TimelineLook _look;
    bool _first = true, _last = true;
    TextBlock? _title, _time;
    Border? _mark, _box, _edge;
    readonly Flex _more = Flex.Column(0);

    internal void Wear(TimelineLook look, bool first, bool last)
    {
        if (IsBuilt && (_look, _first, _last) == (look, first, last)) return;
        (_look, _first, _last) = (look, first, last);
        Rebuild();
    }

    private protected override Element Build()
    {
        Ui.Role(this, Role.Row);
        var dense = _look == TimelineLook.Dense;
        var size = dense ? 7 : 9;
        _title = Pieces.Tall(Ui.Text("", dense ? 14 : 16, "Ink", "Heading", 500, wrap: !dense), dense ? 18 : 20);
        _time = Pieces.Tall(Ui.Text("", 11, "Mute", "Mono"), 16);
        (_more.Parent as Flex)?.Children.Clear();
        // The line goes from the square of the first one to the end of the last one.
        var top = _look switch { TimelineLook.Boxed => 17, TimelineLook.Dense => 6, _ => 6 };
        _mark = new Border { Width = size, Height = size, VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Center, Margin = new(0, top, 0, 0) };
        var line = new Border { Width = 1, HorizontalAlignment = HorizontalAlignment.Center, Margin = new(0, _first ? top : 0, 0, _last ? 6 : 0) }.Fill("LineStrong");
        var rail = Pieces.Over(line, _mark);
        rail.Width = 11;
        var gap = _last ? 0 : dense || _look == TimelineLook.Boxed ? 8 : 16;
        if (_look == TimelineLook.Dates)
        {
            (_time.Width, _time.TextAlignment, _time.VerticalAlignment, _time.Margin, rail.Margin) = (96, TextAlignment.Right, VerticalAlignment.Top, new(0, 3, 0, 0), new(12, 0, 13, 0));
            var told = Flex.Column(2, _title, _more);
            told.Margin = new(0, 0, 0, gap);
            return Flex.Row(0, _time, rail, told).Grow(told);
        }
        _time.VerticalAlignment = VerticalAlignment.Center;
        var words = dense ? Flex.Column(2, Flex.Row(8, _title, _time), _more) : Flex.Column(2, _title, _time, _more);
        rail.Margin = new(0, 0, 13, 0);
        Element side = words;
        if (_look == TimelineLook.Boxed)
        {
            words.Margin = new(16, 12, 16, 12);
            _edge = new Border { Width = 2, HorizontalAlignment = HorizontalAlignment.Left }.Fill("Carmine");
            _box = new Border { Child = Pieces.Over(_edge, words) }.Fill("Panel");
            side = _box;
        }
        side.Margin = side == words ? new(0, 0, 0, gap) : new(0, 0, 0, gap);
        return Flex.Row(0, rail, side).Grow(side);
    }

    private protected override void Redraw()
    {
        (_title!.Text, _time!.Text) = (Title ?? "", Time ?? "");
        Chrome.Show(_time, !string.IsNullOrEmpty(Time) || _look == TimelineLook.Dates);
        var more = Pieces.Of(Content, _look == TimelineLook.Dense ? 12 : 13, "Soft");
        _more.Hold(more);
        Chrome.Show(_more, more != null);
        _mark!.Fill(IsCurrent ? "CarmineFill" : "Panel").Edge(IsCurrent ? "CarmineFill" : "LineStrong", new(1.5));
        if (_box != null && _look == TimelineLook.Boxed)
        {
            _box.Edge(IsCurrent ? "LineStrong" : "Line", new(1));
            Chrome.Show(_edge!, IsCurrent);
        }
        Say(Title, Time, Content as string);
    }
}

public partial class Skeleton
{
    const double Period = 1500;
    readonly List<(Border Shape, Border Light)> _shapes = [];
    Loop? _loop;

    partial void Set(Prop property) { if (property == LinesProperty || property == LookProperty) Rebuild(); }
    private protected override void Redraw() => _loop!.Run();

    private protected override Element Build()
    {
        _shapes.Clear();
        Ui.Role(this, Role.Progress);
        Say("Loading");
        _loop ??= new(this, () => IsBuilt, Step);
        if (Lines <= 0) return Shape();
        var lines = Flex.Column(8);
        for (var i = 0; i < Lines; i++)
        {
            var line = Shape();
            line.Height = 12;
            // The last line of a text ends early.
            lines.Children.Add(i > 0 && i == Lines - 1 ? Pieces.Columns((3, line), (2, new Border())) : line);
        }
        return lines;
    }

    Border Shape()
    {
        var light = new Border { HorizontalAlignment = HorizontalAlignment.Left };
        var shape = new Border { Child = light, MinHeight = 8 }.Fill("Line");
        Ui.Rounded(shape, 2);
        Ui.Clip(shape);
        if (Look == SkeletonLook.Wipe) { light.Fill("Ink"); light.Opacity = 0; }
        _shapes.Add((shape, light));
        return shape;
    }

    double _lit = -1;

    void Step(double at)
    {
        var way = at < 0 ? 0 : at % Period / Period;
        // The light takes its color from the theme each time it starts.
        if (Look is SkeletonLook.Sweep or SkeletonLook.Hatch && (_lit < 0 || way < _lit)) foreach (var (shape, light) in _shapes) light.Background = Look == SkeletonLook.Sweep ? Ui.Glow(this, "Bg", 0.55) : Ui.Hatching(this, "Ink", 0.1);
        _lit = way;
        foreach (var (shape, light) in _shapes)
        {
            var (wide, high) = Ui.SizeOf(shape);
            if (wide <= 0) continue;
            switch (Look)
            {
                case SkeletonLook.Pulse: shape.Opacity = at < 0 ? 1 : 1 - 0.55 * Math.Sin(way * Math.PI); break;
                case SkeletonLook.Wipe:
                    light.Width = Math.Max(0, wide * Math.Min(1, way / 0.6));
                    light.Opacity = at < 0 ? 0 : way < 0.6 ? 0.07 : 0.07 * (1 - (way - 0.6) / 0.4);
                    break;
                case SkeletonLook.Hatch:
                    light.Width = wide + 24;
                    light.Margin = new(Math.Round(way * 3) * 8 - 24, 0, 0, 0);
                    break;
                default:
                    light.Width = wide;
                    Ui.Pose(light, at < 0 ? 0 : 1, wide * (2 * way - 1), 0, 1);
                    break;
            }
        }
    }
}

public partial class Loader
{
    readonly TextBlock _text = Ui.Text("", 13, "Soft");
    readonly List<Border> _cells = [];
    Border? _runner;
    Loop? _loop;

    partial void Set(Prop property) { if (property == LookProperty) Rebuild(); }

    private protected override Element Build()
    {
        _cells.Clear();
        (_text.Parent as Flex)?.Children.Clear();
        Ui.Role(this, Role.Progress);
        Ui.Speaks(this);
        _loop ??= new(this, () => IsRunning && IsBuilt, Step);
        switch (Look)
        {
            case LoaderLook.Line:
                _runner = new Border { HorizontalAlignment = HorizontalAlignment.Left }.Fill("Carmine");
                var track = new Border { Height = 2, MinWidth = 80, Child = _runner }.Fill("Line");
                Ui.Clip(track);
                return Flex.Column(8, _text.Quiet(), track);
            case LoaderLook.Caret:
                _runner = Pieces.Box(8, 16, "Carmine");
                return Flex.Row(8, _text.Quiet(), _runner);
            case LoaderLook.Spinner:
                // A faint frame, and one side of it that is lit and goes round.
                var turns = new Border { Width = 12, Height = 12 }.Edge("Ink", new(1.5));
                turns.Opacity = 0.25;
                _runner = Pieces.Box(12, 12);
                foreach (var side in new[] { new Thickness(0, 1.5, 0, 0), new(0, 0, 1.5, 0), new(0, 0, 0, 1.5), new(1.5, 0, 0, 0) }) _cells.Add(new Border { Width = 12, Height = 12 }.Edge("Ink", side));
                var spinner = Pieces.Over([turns, .. _cells]);
                (spinner.Width, spinner.Height, spinner.VerticalAlignment) = (12, 12, VerticalAlignment.Center);
                return Flex.Row(8, spinner, _text.Quiet());
            default:
                var loom = new Canvas { Width = 22, Height = 22, VerticalAlignment = VerticalAlignment.Center };
                for (var i = 0; i < 9; i++)
                {
                    var (off, on) = (Pieces.Box(6, 6, "Line"), Pieces.Box(6, 6, Look == LoaderLook.Loom || i == 4 ? "Carmine" : "Ink"));
                    foreach (var square in new[] { off, on }) { Canvas.SetLeft(square, i % 3 * 8); Canvas.SetTop(square, i / 3 * 8); loom.Children.Add(square); }
                    _cells.Add(on);
                }
                return Flex.Row(12, loom, _text.Quiet());
        }
    }

    private protected override void Redraw()
    {
        _text.Text = Text ?? "";
        Chrome.Show(_text, !string.IsNullOrEmpty(Text));
        Say(string.IsNullOrEmpty(Text) ? "Busy" : Text);
        _loop!.Run();
    }

    // The order of a weave: which square comes when.
    static readonly int[] Weave = [0, 3, 6, 7, 1, 4, 5, 8, 2];

    void Step(double at)
    {
        for (var i = 0; i < _cells.Count; i++)
            _cells[i].Opacity = Look switch
            {
                // Each square takes 240 ms, and the full frame stays as long.
                LoaderLook.Loom => at < 0 ? i == 0 ? 1 : 0 : Math.Clamp(at % 2400 / 240 - i, 0, 1),
                LoaderLook.Weave => at < 0 ? i == 4 ? 1 : 0 : ((at - Weave[i] * 120 + 1800) % 1800) / 1800 is > 0.04 and < 0.58 ? 1 : 0,
                LoaderLook.Rows => i == 4 || (at < 0 ? i < 3 : (int)(at % 1200 / 400) == i / 3) ? 1 : 0,
                _ => at < 0 ? i == 0 ? 1 : 0 : (int)(at % 800 / 200) == i ? 1 : 0,
            };
        if (Look == LoaderLook.Caret && _runner != null) _runner.Opacity = at < 0 || at % 1000 < 500 ? 1 : 0;
        if (Look != LoaderLook.Line || _runner?.Parent is not Border track) return;
        var wide = Ui.SizeOf(track).Width;
        _runner.Width = Math.Max(0, wide * 0.4);
        Ui.Pose(_runner, 1, at < 0 ? 0 : wide * (1.4 * (at % 1600 / 1600) - 0.4), 0, 1);
    }
}
