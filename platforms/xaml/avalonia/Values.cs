using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace Vaporsoft;

/// <summary><c>vs:SliderTrack.Brush</c> on a Slider shows a brush in its track, such as the colours that it goes through.</summary>
public static class SliderTrack
{
    /// <summary>Defines the Brush property.</summary>
    public static readonly AttachedProperty<IBrush?> BrushProperty = AvaloniaProperty.RegisterAttached<Slider, IBrush?>("Brush", typeof(SliderTrack));
    /// <summary>The brush in the track.</summary>
    public static IBrush? GetBrush(Slider s) => s.GetValue(BrushProperty);
    /// <summary>Sets the brush in the track.</summary>
    public static void SetBrush(Slider s, IBrush? v) => s.SetValue(BrushProperty, v);

    static SliderTrack() => BrushProperty.Changed.AddClassHandler<Slider>((s, e) => s.Classes.Set("vs-ramp", e.NewValue != null));
}

/// <summary>One end of a RangeSlider: it takes the focus, and a screen reader reads its value.</summary>
public sealed class RangeKnob : Border
{
    internal RangeSlider? Owner { get; set; }
    internal bool IsStart { get; set; }

    /// <summary>Makes an end.</summary>
    public RangeKnob() => Focusable = true;

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    sealed class Peer(RangeKnob owner) : ControlAutomationPeer(owner), IRangeValueProvider
    {
        RangeSlider? Of => ((RangeKnob)Owner).Owner;
        bool Start => ((RangeKnob)Owner).IsStart;
        public bool IsReadOnly => Of?.IsEffectivelyEnabled != true;
        public double Minimum => Of?.Minimum ?? 0;
        public double Maximum => Of?.Maximum ?? 0;
        public double Value => (Start ? Of?.Start : Of?.End) ?? 0;
        public double SmallChange => Of?.SmallChange ?? 0;
        public double LargeChange => Of?.LargeChange ?? 0;
        public void SetValue(double value) => Of?.Put(Start, value);
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Slider;
        protected override string? GetNameCore() => AutomationProperties.GetName(Owner) is { Length: > 0 } own ? own : Start ? "From" : "To";
    }
}

[TemplatePart("PART_Rail", typeof(Canvas))]
[TemplatePart("PART_Start", typeof(RangeKnob))]
[TemplatePart("PART_End", typeof(RangeKnob))]
[PseudoClasses(":ramp")]
public partial class RangeSlider
{
    Canvas? _rail;
    RangeKnob? _start, _end;
    Border? _fill, _before, _after;
    IPointer? _pointer;
    // The end that is dragged. null while both are at one place and the pointer has not moved.
    bool? _takes;

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnApplyTemplate(e);
        _rail = e.NameScope.Find<Canvas>("PART_Rail");
        (_fill, _before, _after) = (e.NameScope.Find<Border>("Fill"), e.NameScope.Find<Border>("Before"), e.NameScope.Find<Border>("After"));
        (_start, _end) = (e.NameScope.Find<RangeKnob>("PART_Start"), e.NameScope.Find<RangeKnob>("PART_End"));
        if (_start != null) (_start.Owner, _start.IsStart) = (this, true);
        if (_end != null) _end.Owner = this;
        if (_rail != null) _rail.SizeChanged += (_, _) => Place();
        Place();
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);
        base.OnPropertyChanged(change);
        if (change.Property == TrackProperty) PseudoClasses.Set(":ramp", Track != null);
        if (change.Property == StartProperty || change.Property == EndProperty || change.Property == MinimumProperty || change.Property == MaximumProperty) Place();
    }

    double At(double value) => Maximum > Minimum ? Math.Clamp((value - Minimum) / (Maximum - Minimum), 0, 1) * _rail!.Bounds.Width : 0;

    void Place()
    {
        if (_rail == null || _start == null || _end == null) return;
        var (from, to) = (At(Math.Min(Start, End)), At(Math.Max(Start, End)));
        Canvas.SetLeft(_start, from - _start.Width / 2);
        Canvas.SetLeft(_end, to - _end.Width / 2);
        if (_fill != null) { Canvas.SetLeft(_fill, from); _fill.Width = to - from; }
        if (_before != null) _before.Width = from;
        if (_after != null) { Canvas.SetLeft(_after, to); _after.Width = Math.Max(0, _rail.Bounds.Width - to); }
    }

    // Moves one end. It stops at the other one.
    internal void Put(bool start, double value)
    {
        value = RangeSums.Snap(value, Minimum, Maximum, Step);
        if (start) SetCurrentValue(StartProperty, Math.Min(value, Math.Max(Start, End)));
        else SetCurrentValue(EndProperty, Math.Max(value, Math.Min(Start, End)));
    }

    double ValueAt(PointerEventArgs e) => _rail is { Bounds.Width: > 0 } ? Minimum + (Maximum - Minimum) * Math.Clamp(e.GetPosition(_rail).X / _rail.Bounds.Width, 0, 1) : Minimum;

    /// <inheritdoc/>
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnPointerPressed(e);
        if (e.Handled || _rail == null || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        _pointer = e.Pointer;
        e.Pointer.Capture(this);
        e.Handled = true;
        var at = ValueAt(e);
        _takes = RangeSums.TakesStart(at, Start, End);
        Drag(at);
    }

    /// <inheritdoc/>
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnPointerMoved(e);
        if (_pointer != e.Pointer) return;
        var at = ValueAt(e);
        _takes ??= at < Start ? true : at > End ? false : null;
        Drag(at);
    }

    void Drag(double at)
    {
        if (_takes is not { } start) return;
        (start ? _start : _end)?.Focus();
        Put(start, at);
    }

    /// <inheritdoc/>
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnPointerReleased(e);
        if (_pointer == e.Pointer) e.Pointer.Capture(null);
    }

    /// <inheritdoc/>
    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _pointer = null;
    }

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnKeyDown(e);
        if (e.Handled || e.Source is not RangeKnob knob) return;
        var value = knob.IsStart ? Start : End;
        var small = Math.Max(SmallChange, Step);
        double? to = e.Key switch
        {
            Key.Left or Key.Down => value - small,
            Key.Right or Key.Up => value + small,
            Key.PageDown => value - LargeChange,
            Key.PageUp => value + LargeChange,
            Key.Home => Minimum,
            Key.End => Maximum,
            _ => null,
        };
        if (to is not { } next) return;
        Put(knob.IsStart, next);
        e.Handled = true;
    }
}

[TemplatePart("PART_Width", typeof(NumericUpDown))]
[TemplatePart("PART_Height", typeof(NumericUpDown))]
public partial class SizeField
{
    NumericUpDown? _width, _height;
    // Height divided by width, from the last size that was not typed with the link on: rounding never adds up.
    double _ratio = 1;
    bool _typed;

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnApplyTemplate(e);
        (_width, _height) = (e.NameScope.Find<NumericUpDown>("PART_Width"), e.NameScope.Find<NumericUpDown>("PART_Height"));
        if (_width != null) _width.ValueChanged += (_, a) => Typed(a.NewValue, true);
        if (_height != null) _height.ValueChanged += (_, a) => Typed(a.NewValue, false);
        Capture();
        Show();
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);
        base.OnPropertyChanged(change);
        if (change.Property == IsLinkedProperty) Capture();
        if (change.Property != PixelWidthProperty && change.Property != PixelHeightProperty) return;
        if (!_typed) Capture();
        Show();
    }

    void Capture() { if (PixelWidth > 0 && PixelHeight > 0) _ratio = (double)PixelHeight / PixelWidth; }

    void Show()
    {
        if (_typed) return;
        _typed = true;
        if (_width != null) _width.Value = PixelWidth;
        if (_height != null) _height.Value = PixelHeight;
        _typed = false;
    }

    void Typed(decimal? value, bool width)
    {
        if (_typed || value is not { } number) return;
        var side = (int)Math.Clamp(Math.Round(number), 1, Maximum);
        var (own, other) = IsLinked ? SizeSums.Follow(side, width ? _ratio : 1 / _ratio, Maximum) : (side, width ? PixelHeight : PixelWidth);
        _typed = true;
        SetCurrentValue(PixelWidthProperty, width ? own : other);
        SetCurrentValue(PixelHeightProperty, width ? other : own);
        _typed = false;
        if (!IsLinked) Capture();
        Show();
    }
}

[TemplatePart("PART_Square", typeof(ColorSquare))]
[TemplatePart("PART_Hue", typeof(Slider))]
[TemplatePart("PART_Hex", typeof(TextBox))]
[TemplatePart("PART_Swatches", typeof(ListBox))]
[TemplatePart("PART_Keep", typeof(Button))]
public partial class ColorPicker
{
    ColorSquare? _square;
    Slider? _hue;
    TextBox? _hex;
    ListBox? _list;
    Button? _keep;
    Border? _now;
    Hsv _hsv;
    bool _busy;

    /// <summary>Makes a picker.</summary>
    public ColorPicker() => _hsv = Hsv.Of(Color.R, Color.G, Color.B, default);

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnApplyTemplate(e);
        _square = e.NameScope.Find<ColorSquare>("PART_Square");
        _hue = e.NameScope.Find<Slider>("PART_Hue");
        _hex = e.NameScope.Find<TextBox>("PART_Hex");
        _list = e.NameScope.Find<ListBox>("PART_Swatches");
        _keep = e.NameScope.Find<Button>("PART_Keep");
        _now = e.NameScope.Find<Border>("PART_Now");
        if (_square != null) _square.Picked += (strength, light) => Pick(_hsv with { Strength = strength, Light = light });
        if (_hue != null) _hue.ValueChanged += (_, a) => { if (!_busy) Pick(_hsv with { Hue = a.NewValue }); };
        if (_hex != null)
        {
            _hex.TextChanged += (_, _) => { if (!_busy && _hex.Text?.TrimStart('#').Length == 6) Read(); };
            _hex.LostFocus += (_, _) => { Read(); Write(); };
            _hex.KeyDown += (_, a) => { if (a.Key == Key.Enter && Hsv.Read(_hex.Text) != null) { Read(); Write(); a.Handled = true; } };
        }
        if (_list != null) _list.SelectionChanged += (_, _) => { if (!_busy && _list.SelectedItem is Color c) SetCurrentValue(ColorProperty, c); };
        if (_keep != null) _keep.Click += (_, _) => Keep();
        Show();
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);
        base.OnPropertyChanged(change);
        var p = change.Property;
        if (p == SwatchesProperty)
        {
            if (change.OldValue is INotifyCollectionChanged old) old.CollectionChanged -= Changed;
            if (change.NewValue is INotifyCollectionChanged now) now.CollectionChanged += Changed;
        }
        else if (p == ColorProperty) { if (_busy) return; _hsv = Hsv.Of(Color.R, Color.G, Color.B, _hsv); }
        else if (p != CanKeepProperty) return;
        Show();
    }

    void Changed(object? sender, NotifyCollectionChangedEventArgs e) => Show();

    void Pick(Hsv to)
    {
        _hsv = to;
        var (r, g, b) = to.Rgb;
        _busy = true;
        SetCurrentValue(ColorProperty, Color.FromArgb(Color.A, r, g, b));
        _busy = false;
        Show();
    }

    void Read()
    {
        if (Hsv.Read(_hex?.Text) is var (r, g, b)) SetCurrentValue(ColorProperty, Color.FromArgb(Color.A, r, g, b));
    }

    void Write() => _hex!.Text = $"#{Color.R:X2}{Color.G:X2}{Color.B:X2}";

    // The colour is among the swatches: take it out. Otherwise add it.
    void Keep()
    {
        if (Swatches is not IList { IsReadOnly: false, IsFixedSize: false } list) return;
        if (list.Contains(Color)) list.Remove(Color); else list.Add(Color);
        Show();
    }

    void Show()
    {
        if (_busy) return;
        _busy = true;
        _square?.Show(_hsv);
        if (_hue != null) _hue.Value = _hsv.Hue;
        if (_now != null) _now.Background = new ImmutableSolidColorBrush(Color);
        // Not while someone types in it.
        if (_hex != null && (!_hex.IsKeyboardFocusWithin || Hsv.Read(_hex.Text) != (Color.R, Color.G, Color.B))) Write();
        var kept = Swatches?.Cast<object>().Any(s => s is Color c && c == Color) == true;
        if (_list != null) _list.SelectedItem = kept ? Color : null;
        if (_keep != null)
        {
            Icon.SetLead(_keep, kept ? "minus" : "plus");
            ToolTip.SetTip(_keep, kept ? "Remove this color" : "Keep this color");
        }
        _busy = false;
    }
}

/// <summary>The square of a ColorPicker: stronger to the right, darker down.</summary>
public sealed class ColorSquare : Control
{
    Hsv _hsv;
    IPointer? _pointer;
    static readonly IBrush Strong = Fade(Colors.White, Color.FromArgb(0, 255, 255, 255), new(1, 0)), Dark = Fade(Color.FromArgb(0, 0, 0, 0), Colors.Black, new(0, 1));

    static ImmutableLinearGradientBrush Fade(Color from, Color to, Point end) =>
        new([new ImmutableGradientStop(0, from), new ImmutableGradientStop(1, to)], startPoint: new RelativePoint(0, 0, RelativeUnit.Relative), endPoint: new RelativePoint(end, RelativeUnit.Relative));

    static ColorSquare() => FocusableProperty.OverrideDefaultValue<ColorSquare>(true);

    internal event Action<double, double>? Picked;

    internal void Show(Hsv hsv)
    {
        _hsv = hsv;
        AutomationProperties.SetHelpText(this, $"Strength {hsv.Strength:P0}, brightness {hsv.Light:P0}");
        InvalidateVisual();
    }

    /// <inheritdoc/>
    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var all = new Rect(Bounds.Size);
        var (r, g, b) = new Hsv(_hsv.Hue, 1, 1).Rgb;
        context.FillRectangle(new ImmutableSolidColorBrush(Color.FromRgb(r, g, b)), all);
        context.FillRectangle(Strong, all);
        context.FillRectangle(Dark, all);
        // A white mark with a dark edge shows on every colour.
        var at = new Rect(Math.Round(_hsv.Strength * all.Width) - 7, Math.Round((1 - _hsv.Light) * all.Height) - 7, 14, 14);
        context.DrawRectangle(new ImmutablePen(new ImmutableSolidColorBrush(Color.FromArgb(102, 0, 0, 0))), at.Inflate(0.5));
        context.DrawRectangle(new ImmutablePen(Brushes.White.ToImmutable(), 2), at.Deflate(1));
    }

    void Pick(PointerEventArgs e)
    {
        var at = e.GetPosition(this);
        Picked?.Invoke(Math.Clamp(at.X / Bounds.Width, 0, 1), 1 - Math.Clamp(at.Y / Bounds.Height, 0, 1));
    }

    /// <inheritdoc/>
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        Focus();
        _pointer = e.Pointer;
        e.Pointer.Capture(this);
        e.Handled = true;
        Pick(e);
    }

    /// <inheritdoc/>
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnPointerMoved(e);
        if (_pointer == e.Pointer) Pick(e);
    }

    /// <inheritdoc/>
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnPointerReleased(e);
        if (_pointer == e.Pointer) e.Pointer.Capture(null);
    }

    /// <inheritdoc/>
    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _pointer = null;
    }

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnKeyDown(e);
        var by = e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? 0.1 : 0.01;
        var (x, y) = e.Key switch { Key.Left => (-by, 0.0), Key.Right => (by, 0.0), Key.Up => (0.0, by), Key.Down => (0.0, -by), _ => (0.0, 0.0) };
        if (x == 0 && y == 0) return;
        Picked?.Invoke(Math.Clamp(_hsv.Strength + x, 0, 1), Math.Clamp(_hsv.Light + y, 0, 1));
        e.Handled = true;
    }
}
