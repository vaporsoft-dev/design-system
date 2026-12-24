using System;
using System.Collections;
using System.Collections.Specialized;
using System.Globalization;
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
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Windows.UI;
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
using System.Windows.Shapes;
using System.Windows.Threading;
#endif

namespace Vaporsoft;

/// <summary><c>vs:SliderTrack.Brush</c> on a Slider shows a brush in its track, such as the colours that it goes through.</summary>
public static class SliderTrack
{
    /// <summary>Defines the Brush property.</summary>
    public static readonly DependencyProperty BrushProperty = DependencyProperty.RegisterAttached("Brush", typeof(Brush), typeof(SliderTrack), new PropertyMetadata(null, (d, e) =>
    {
#if WINUI
        // WinUI 3 has no template trigger for it, so such a slider has a style of its own.
        if (d is Slider slider && e.OldValue == null) VaporsoftTheme.Dress(slider, "Vs.Slider.Ramp");
#endif
    }));
    /// <summary>The brush in the track.</summary>
    public static Brush? GetBrush(DependencyObject slider) => (Brush?)slider.GetValue(BrushProperty);
    /// <summary>Sets the brush in the track.</summary>
    public static void SetBrush(DependencyObject slider, Brush? value) => slider.SetValue(BrushProperty, value);
}

/// <summary>One end of a RangeSlider: it takes the focus, and a screen reader reads its value.</summary>
public sealed partial class RangeKnob : Control
{
    internal RangeSlider? Owner { get; set; }
    internal bool IsStart { get; set; }

    /// <summary>Makes an end.</summary>
    public RangeKnob() => DefaultStyleKey = typeof(RangeKnob);

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    sealed partial class Peer(RangeKnob knob) : FrameworkElementAutomationPeer(knob), IRangeValueProvider
    {
        public bool IsReadOnly => knob.Owner?.IsEnabled != true;
        public double Minimum => knob.Owner?.Minimum ?? 0;
        public double Maximum => knob.Owner?.Maximum ?? 0;
        public double Value => (knob.IsStart ? knob.Owner?.Start : knob.Owner?.End) ?? 0;
        public double SmallChange => knob.Owner?.SmallChange ?? 0;
        public double LargeChange => knob.Owner?.LargeChange ?? 0;
        public void SetValue(double value) => knob.Owner?.Put(knob.IsStart, value);
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Slider;
        protected override string GetNameCore() => AutomationProperties.GetName(knob) is { Length: > 0 } own ? own : knob.IsStart ? "From" : "To";
#if WINUI
        protected override object? GetPatternCore(PatternInterface patternInterface) => patternInterface == PatternInterface.RangeValue ? this : base.GetPatternCore(patternInterface);
#else
        public override object? GetPattern(PatternInterface patternInterface) => patternInterface == PatternInterface.RangeValue ? this : base.GetPattern(patternInterface);
#endif
    }
}

[TemplatePart(Name = "PART_Rail", Type = typeof(Canvas))]
[TemplatePart(Name = "PART_Start", Type = typeof(RangeKnob))]
[TemplatePart(Name = "PART_End", Type = typeof(RangeKnob))]
[TemplatePart(Name = "PART_Fill", Type = typeof(FrameworkElement))]
[TemplatePart(Name = "PART_Before", Type = typeof(FrameworkElement))]
[TemplatePart(Name = "PART_After", Type = typeof(FrameworkElement))]
public partial class RangeSlider
{
    Canvas? _rail;
    RangeKnob? _start, _end;
    FrameworkElement? _fill, _before, _after;
    // The end that is dragged. null while both are at one place and the pointer has not moved.
    bool? _takes;

    partial void Made()
    {
        IsTabStop = false;
        _ = new Pointers(this, () => _rail)
        {
            Pressed = (at, button) =>
            {
                if (button != Press.Left || !IsEnabled) return false;
                _takes = RangeSums.TakesStart(ValueAt(at), Start, End);
                Drag(ValueAt(at));
                return true;
            },
            Dragged = p =>
            {
                var at = ValueAt(p);
                _takes ??= at < Start ? true : at > End ? false : null;
                Drag(at);
            },
        };
    }

    partial void Changed(DependencyPropertyChangedEventArgs e) => Place();

    /// <inheritdoc/>
#if WINUI
    protected
#else
    public
#endif
    override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _rail = GetTemplateChild("PART_Rail") as Canvas;
        (_fill, _before, _after) = (GetTemplateChild("PART_Fill") as FrameworkElement, GetTemplateChild("PART_Before") as FrameworkElement, GetTemplateChild("PART_After") as FrameworkElement);
        (_start, _end) = (GetTemplateChild("PART_Start") as RangeKnob, GetTemplateChild("PART_End") as RangeKnob);
        if (_start != null) (_start.Owner, _start.IsStart) = (this, true);
        if (_end != null) _end.Owner = this;
        if (_rail != null) _rail.SizeChanged += (_, _) => Place();
        Place();
    }

    double At(double value) => Maximum > Minimum ? Math.Clamp((value - Minimum) / (Maximum - Minimum), 0, 1) * _rail!.ActualWidth : 0;

    void Place()
    {
        if (_rail == null || _start == null || _end == null) return;
        var (from, to) = (At(Math.Min(Start, End)), At(Math.Max(Start, End)));
        Canvas.SetLeft(_start, from - _start.Width / 2);
        Canvas.SetLeft(_end, to - _end.Width / 2);
        if (_fill != null) { Canvas.SetLeft(_fill, from); _fill.Width = to - from; }
        if (_before != null) _before.Width = from;
        if (_after != null) { Canvas.SetLeft(_after, to); _after.Width = Math.Max(0, _rail.ActualWidth - to); }
    }

    // Moves one end. It stops at the other one.
    internal void Put(bool start, double value)
    {
        value = RangeSums.Snap(value, Minimum, Maximum, Step);
        if (start) Kit.Write(this, StartProperty, Math.Min(value, Math.Max(Start, End)));
        else Kit.Write(this, EndProperty, Math.Max(value, Math.Min(Start, End)));
    }

    double ValueAt(Point at) => _rail is { ActualWidth: > 0 } ? Minimum + (Maximum - Minimum) * Math.Clamp(at.X / _rail.ActualWidth, 0, 1) : Minimum;

    void Drag(double at)
    {
        if (_takes is not { } start) return;
#if WINUI
        (start ? _start : _end)?.Focus(FocusState.Pointer);
#else
        (start ? _start : _end)?.Focus();
#endif
        Put(start, at);
    }

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnKeyDown(e);
        if (e.Handled || Tree.Above<RangeKnob>(e.OriginalSource) is not { } knob) return;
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

[TemplatePart(Name = "PART_Width", Type = typeof(TextBox))]
[TemplatePart(Name = "PART_Height", Type = typeof(TextBox))]
public partial class SizeField
{
    TextBox? _width, _height;
    // Height divided by width, from the last size that was not typed with the link on: rounding never adds up.
    double _ratio = 1;
    bool _typed;

    partial void Made() => IsTabStop = false;

    /// <inheritdoc/>
#if WINUI
    protected
#else
    public
#endif
    override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        (_width, _height) = (GetTemplateChild("PART_Width") as TextBox, GetTemplateChild("PART_Height") as TextBox);
        Listen(_width, true);
        Listen(_height, false);
        Capture();
        Show();
    }

    void Listen(TextBox? field, bool width)
    {
        if (field == null) return;
        int Side() => width ? PixelWidth : PixelHeight;
        // While someone types only a number counts, and the field keeps what they wrote.
        field.TextChanged += (_, _) => { if (Number(field) is { } side && side != Side()) Typed(side, width, field); };
        field.LostFocus += (_, _) => Show();
        field.PreviewKeyDown += (_, e) =>
        {
            var by = e.Key switch { Key.Up => 1, Key.Down => -1, Key.PageUp => 10, Key.PageDown => -10, _ => 0 };
            if (by != 0) Typed(Side() + by, width, null);
            else if (e.Key == Key.Enter) Show();
            // Enter still reaches the dialog around it.
            e.Handled = by != 0;
        };
    }

    static int? Number(TextBox field) => int.TryParse(field.Text, NumberStyles.Integer | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out var side) && side > 0 ? side : null;

    partial void Changed(DependencyPropertyChangedEventArgs e)
    {
        if (e.Property == IsLinkedProperty) Capture();
        if (_typed || (e.Property != PixelWidthProperty && e.Property != PixelHeightProperty)) return;
        Capture();
        Show();
    }

    void Capture() { if (PixelWidth > 0 && PixelHeight > 0) _ratio = (double)PixelHeight / PixelWidth; }

    // Writes the sizes in the fields, but not in the one that someone types in.
    void Show(TextBox? typing = null)
    {
        void Write(TextBox? field, int side) { if (field != null && field != typing && Number(field) != side) field.Text = side.ToString(CultureInfo.CurrentCulture); }
        Write(_width, PixelWidth);
        Write(_height, PixelHeight);
    }

    void Typed(int side, bool width, TextBox? typing)
    {
        side = Math.Clamp(side, 1, Math.Max(1, Maximum));
        var (own, other) = IsLinked ? SizeSums.Follow(side, width ? _ratio : 1 / _ratio, Maximum) : (side, width ? PixelHeight : PixelWidth);
        _typed = true;
        Kit.Write(this, PixelWidthProperty, width ? own : other);
        Kit.Write(this, PixelHeightProperty, width ? other : own);
        _typed = false;
        if (!IsLinked) Capture();
        Show(typing);
    }
}

[TemplatePart(Name = "PART_Square", Type = typeof(ColorSquare))]
[TemplatePart(Name = "PART_Hue", Type = typeof(RangeBase))]
[TemplatePart(Name = "PART_Hex", Type = typeof(TextBox))]
[TemplatePart(Name = "PART_Swatches", Type = typeof(Selector))]
[TemplatePart(Name = "PART_Keep", Type = typeof(ButtonBase))]
[TemplatePart(Name = "PART_Now", Type = typeof(Border))]
public partial class ColorPicker
{
    ColorSquare? _square;
    RangeBase? _hue;
    TextBox? _hex;
    Selector? _list;
    ButtonBase? _keep;
    Border? _now;
    Hsv _hsv;
    bool _busy;

    /// <summary>Defines the <see cref="IsKept"/> property.</summary>
    public static readonly DependencyProperty IsKeptProperty = Kit.State<ColorPicker>(nameof(IsKept));
    /// <summary>Whether the colour is one of the swatches.</summary>
    public bool IsKept => (bool)GetValue(IsKeptProperty);

    partial void Made()
    {
        IsTabStop = false;
        _hsv = Hsv.Of(Color.R, Color.G, Color.B, default);
    }

    /// <inheritdoc/>
#if WINUI
    protected
#else
    public
#endif
    override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _square = GetTemplateChild("PART_Square") as ColorSquare;
        _hue = GetTemplateChild("PART_Hue") as RangeBase;
        _hex = GetTemplateChild("PART_Hex") as TextBox;
        _list = GetTemplateChild("PART_Swatches") as Selector;
        _keep = GetTemplateChild("PART_Keep") as ButtonBase;
        _now = GetTemplateChild("PART_Now") as Border;
        if (_square != null) _square.Picked += (strength, light) => Pick(_hsv with { Strength = strength, Light = light });
        if (_hue != null) _hue.ValueChanged += (_, a) => { if (!_busy) Pick(_hsv with { Hue = a.NewValue }); };
        if (_hex != null)
        {
            _hex.TextChanged += (_, _) => { if (!_busy && _hex.Text.TrimStart('#').Length == 6) Read(); };
            _hex.LostFocus += (_, _) => { Read(); Write(); };
            _hex.KeyDown += (_, a) => { if (a.Key == Key.Enter && Hsv.Read(_hex.Text) != null) { Read(); Write(); a.Handled = true; } };
        }
        if (_list != null) _list.SelectionChanged += (_, _) => { if (!_busy && _list.SelectedItem is Color c) Kit.Write(this, ColorProperty, c); };
        if (_keep != null) _keep.Click += (_, _) => Keep();
        Show();
    }

    partial void Changed(DependencyPropertyChangedEventArgs e)
    {
        if (e.Property == SwatchesProperty)
        {
            if (e.OldValue is INotifyCollectionChanged old) old.CollectionChanged -= ListChanged;
            if (e.NewValue is INotifyCollectionChanged now) now.CollectionChanged += ListChanged;
        }
        else if (e.Property == ColorProperty) { if (_busy) return; _hsv = Hsv.Of(Color.R, Color.G, Color.B, _hsv); }
        Show();
    }

    void ListChanged(object? sender, NotifyCollectionChangedEventArgs e) => Show();

    void Pick(Hsv to)
    {
        _hsv = to;
        var (r, g, b) = to.Rgb;
        _busy = true;
        Kit.Write(this, ColorProperty, Color.FromArgb(Color.A, r, g, b));
        _busy = false;
        Show();
    }

    void Read() { if (Hsv.Read(_hex?.Text) is var (r, g, b)) Kit.Write(this, ColorProperty, Color.FromArgb(Color.A, r, g, b)); }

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
        if (_now != null) _now.Background = new SolidColorBrush(Color);
        // Not while someone types in it.
        if (_hex != null && Hsv.Read(_hex.Text) != (Color.R, Color.G, Color.B)) Write();
        object? kept = Swatches?.Cast<object>().FirstOrDefault(s => s is Color c && c == Color);
        if (_list != null) _list.SelectedItem = kept;
        SetValue(IsKeptProperty, kept != null);
        if (_list != null) _list.Visibility = Swatches?.Cast<object>().Any() == true ? Visibility.Visible : Visibility.Collapsed;
        if (_keep != null)
        {
            var name = kept != null ? "Remove this color" : "Keep this color";
            AutomationProperties.SetName(_keep, name);
            ToolTipService.SetToolTip(_keep, name);
        }
        _busy = false;
    }
}

/// <summary>The square of a ColorPicker: stronger to the right, darker down.</summary>
public sealed partial class ColorSquare : Grid
{
    const double Size = 14;

    readonly SolidColorBrush _color = new();
    readonly TranslateTransform _at = new();
    Hsv _hsv;

    /// <summary>Makes the square.</summary>
    public ColorSquare()
    {
        IsTabStopped();
        AutomationProperties.SetName(this, "Strength and brightness");
        Children.Add(new Rectangle { Fill = _color });
        Children.Add(new Rectangle { Fill = Fade(Color.FromArgb(255, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), new(1, 0)) });
        Children.Add(new Rectangle { Fill = Fade(Color.FromArgb(0, 0, 0, 0), Color.FromArgb(255, 0, 0, 0), new(0, 1)) });
        // A white mark with a dark edge shows on every colour.
        Children.Add(new Border
        {
            Width = Size + 2, Height = Size + 2, BorderThickness = new(1), BorderBrush = new SolidColorBrush(Color.FromArgb(102, 0, 0, 0)),
            Child = new Border { BorderThickness = new(2), BorderBrush = new SolidColorBrush(Color.FromArgb(255, 255, 255, 255)) },
            HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, RenderTransform = _at, IsHitTestVisible = false,
        });
        SizeChanged += (_, _) => Place();
        KeyDown += Keyed;
        _ = new Pointers(this)
        {
            Pressed = (at, button) =>
            {
                if (button != Press.Left) return false;
                TakeFocus();
                Pick(at);
                return true;
            },
            Dragged = Pick,
        };
    }

#if WINUI
    void IsTabStopped() => (IsTabStop, UseSystemFocusVisuals) = (true, true);
    void TakeFocus() => Focus(FocusState.Pointer);
#else
    void IsTabStopped() => (Focusable, ClipToBounds) = (true, true);
    void TakeFocus() => Focus();
#endif

    static LinearGradientBrush Fade(Color from, Color to, Point end) => new() { StartPoint = new(0, 0), EndPoint = end, GradientStops = { new() { Color = from, Offset = 0 }, new() { Color = to, Offset = 1 } } };

    internal event Action<double, double>? Picked;

    internal void Show(Hsv hsv)
    {
        _hsv = hsv;
        var (r, g, b) = new Hsv(hsv.Hue, 1, 1).Rgb;
        _color.Color = Color.FromArgb(255, r, g, b);
        AutomationProperties.SetHelpText(this, $"Strength {hsv.Strength:P0}, brightness {hsv.Light:P0}");
        Place();
    }

    void Place() => (_at.X, _at.Y) = (Math.Round(_hsv.Strength * ActualWidth) - Size / 2 - 1, Math.Round((1 - _hsv.Light) * ActualHeight) - Size / 2 - 1);

    void Pick(Point at) { if (ActualWidth > 0 && ActualHeight > 0) Picked?.Invoke(Math.Clamp(at.X / ActualWidth, 0, 1), 1 - Math.Clamp(at.Y / ActualHeight, 0, 1)); }

    void Keyed(object sender, KeyEventArgs e)
    {
        var by = Held.Shift ? 0.1 : 0.01;
        var (x, y) = e.Key switch { Key.Left => (-by, 0.0), Key.Right => (by, 0.0), Key.Up => (0.0, by), Key.Down => (0.0, -by), _ => (0.0, 0.0) };
        if (x == 0 && y == 0) return;
        Picked?.Invoke(Math.Clamp(_hsv.Strength + x, 0, 1), Math.Clamp(_hsv.Light + y, 0, 1));
        e.Handled = true;
    }
}
