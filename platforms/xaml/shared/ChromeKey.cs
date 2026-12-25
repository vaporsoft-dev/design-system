using System;
using System.Collections.Generic;
using System.Globalization;
#if AVALONIA
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using Element = Avalonia.Controls.Control;
using Path = Avalonia.Controls.Shapes.Path;
using FontWeights = Avalonia.Media.FontWeight;
#elif WINUI
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Windows.UI.Text;
using Element = Microsoft.UI.Xaml.FrameworkElement;
#else
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Element = System.Windows.FrameworkElement;
#endif

namespace Vaporsoft;

/// <summary>Something that the frame of a window gives its looks to.</summary>
internal interface IChromePart
{
    /// <summary>Takes the colours of a window, or of none, and the form that it has there. Tight leaves out what an icon says too.</summary>
    void Wear(ChromeSkin? skin, KeyForm form, bool tight = false);
    /// <summary>What it can do, for the More menu when it does not fit.</summary>
    ChromeEntry[] Entries { get; }
}

/// <summary>A line in a menu that the frame fills itself. Zone is a place on the screen, in shares of it.</summary>
internal readonly record struct ChromeEntry(string? Icon, string Text, Action Run, Rect? Zone = null);

/// <summary>How a key stands with the ones beside it.</summary>
[Flags]
internal enum KeyPlace { Inside = 0, First = 1, Last = 2, Alone = First | Last }

public partial class ChromeKey : IChromePart
{
    // 12 px glyphs of the window keys, 1 px lines: the same paths as the web.
    internal const string
        Minimise = "M2,6.5 L10,6.5", Maximise = "M2.5,2.5 L9.5,2.5 L9.5,9.5 L2.5,9.5 Z", Restore = "M4.5,2.5 L9.5,2.5 L9.5,7.5 M2.5,4.5 L7.5,4.5 L7.5,9.5 L2.5,9.5 Z",
        Close = "M2.5,2.5 L9.5,9.5 M9.5,2.5 L2.5,9.5", Pin = "M4,1.5 L8,1.5 M5,1.5 L5,5.5 L3,7.5 L9,7.5 L7,5.5 L7,1.5 M6,7.5 L6,11",
        FullScreen = "M2,5 L2,2 L5,2 M7,2 L10,2 L10,5 M10,7 L10,10 L7,10 M5,10 L2,10 L2,7", ExitFullScreen = "M4.5,1.5 L4.5,4.5 L1.5,4.5 M7.5,1.5 L7.5,4.5 L10.5,4.5 M10.5,7.5 L7.5,7.5 L7.5,10.5 M1.5,7.5 L4.5,7.5 L4.5,10.5",
        Collapse = "M3,4.5 L6,7.5 L9,4.5", Expand = "M3,7.5 L6,4.5 L9,7.5", Snap = "M1.5,2.5 L5.5,2.5 L5.5,9.5 L1.5,9.5 Z M7.5,2.5 L10.5,2.5 L10.5,5 L7.5,5 Z M7.5,7 L10.5,7 L10.5,9.5 L7.5,9.5 Z";

    readonly Grid _face = new();
    readonly Grid _row = new();
    readonly List<Element> _inked = [], _marks = []; // what takes the colour of the state: its words, and its icon
    ChromeSkin _skin = Chrome.Plain;
    Border? _hover, _press, _square;
    Element? _sign;
    ChromeKey? _cross;
    bool _worn, _over, _down, _tight;
    string? _named; // the name it gave itself, when the app gave none

    // A key of the window (minimise, close and the like), and its glyph.
    internal VsWindowAction? Act { get; init; }
    internal string? Glyph { get; set { if (field == value) return; field = value; Redraw(); } }
    /// <summary>One of the three small squares shows its sign: the pointer is on one of them.</summary>
    internal bool Signs { get; set { if (field == value) return; field = value; Shade(); } }
    /// <summary>The pointer came or went.</summary>
    internal Action? Pointed { get; set; }

    /// <summary>How it shows. The row that it stands in says so.</summary>
    internal KeyForm Form { get; set { if (field == value) return; field = value; Redraw(); } } = KeyForm.Plain;
    internal KeyPlace Place { get; set { if (field == value) return; field = value; Redraw(); } } = KeyPlace.Alone;
    internal bool Selected { get; set { if (field == value) return; field = value; Redraw(); } }
    /// <summary>Its number in the pager.</summary>
    internal int Number { get; set { if (field == value) return; field = value; Redraw(); } }
    /// <summary>What its cross does, on a tab that can be closed.</summary>
    internal Action? Crossed { get; set { if (field == null == (value == null)) { field = value; return; } field = value; Redraw(); } }
    /// <summary>The small cross in a tab.</summary>
    bool IsCross { get; init; }

    /// <summary>What a subclass shows. Each is the property of the same name when it says nothing else.</summary>
    private protected virtual string? AppTitle => null;
    private protected virtual string? Letters => null;
    private protected virtual string? Lead => Icon;
    private protected virtual string? Words => Text;
    private protected virtual bool Turned => IsOn;
    private protected virtual string? Says => null;

    /// <summary>The name for a screen reader and for the More menu.</summary>
    internal string Called => Says ?? Chrome.NameOf(this) ?? Words ?? Lead ?? "";

    ChromeEntry[] IChromePart.Entries => IsEnabled ? [new(Lead, Called, Press)] : [];

    /// <summary>Does what a click does.</summary>
    internal void Press() => Chrome.Click(this);

    void Init()
    {
        // A page or a place in a list is chosen by a click, and its menu opens by the other button.
        Click += (_, _) => { Pressed(); if (Menu is { } menu && Number == 0) Chrome.Open(menu, this); };
        Loaded += (_, _) => { if (!_worn) ((IChromePart)this).Wear(Chrome.SkinAbove(this), Form); };
        Redraw();
    }

    /// <summary>What the key itself does when it is pressed.</summary>
    private protected virtual void Pressed() { }

    void IChromePart.Wear(ChromeSkin? skin, KeyForm form, bool tight)
    {
        _worn = skin != null;
        skin ??= Chrome.Plain;
        var same = skin == _skin && tight == _tight;
        _tight = tight;
        if (skin != _skin)
        {
            _skin.Changed -= Redraw;
            _skin = skin;
            _skin.Changed += Redraw;
        }
        if (Form != form) Form = form; // draws it again
        else if (!same) Redraw();
    }

    /// <summary>The pointer as Windows tells it, for the keys that Windows runs.</summary>
    internal void Point(bool over, bool down) { (_over, _down) = (over, down); Shade(); }
    internal bool IsPointedAt => _over || Chrome.Over(this);

    // ---------- drawing ----------

    /// <summary>Puts what the key shows in its template.</summary>
    void Show(Border? place) { if (place != null) place.Child = _face; }

    /// <summary>A plate of ink lies under it.</summary>
    bool OnInk => Selected && (Form is KeyForm.Segment or KeyForm.Plate or KeyForm.Under || Form == KeyForm.Line && _skin.Look.Mono);

    private protected void Redraw()
    {
        var look = _skin.Look;
        _face.Children.Clear();
        _row.Children.Clear();
        _row.ColumnDefinitions.Clear();
        _row.RowDefinitions.Clear();
        _inked.Clear();
        _marks.Clear();
        _hover = _press = _square = null;
        _sign = null;
        var words = Words;
        if (Act != null) DrawWindowKey(look);
        else words = DrawKey(look);
        if (Says is { } name) Chrome.Name(this, name);
        else if (Words is { Length: > 0 } all && Chrome.NameOf(this) is var now && (now == null || now == _named)) Chrome.Name(this, _named = all, tip: words == null);
        if (Number > 0) Chrome.Attach(this, Menu);
        Shade();
    }

    // Returns the words that it shows, or nothing when only its icon does.
    string? DrawKey(ChromeLook look)
    {
        var (form, icon, letters) = (Form, Lead, Letters);
        var title = AppTitle;
        if (form == KeyForm.Name && title == null) form = KeyForm.Plain;
        var line = form is KeyForm.Line or KeyForm.Edge or KeyForm.Number;
        var words = form switch
        {
            KeyForm.Key or KeyForm.Joined => null,
            KeyForm.Segment or KeyForm.Plate or KeyForm.Line or KeyForm.Edge when _tight && (icon != null || letters != null) => null,
            KeyForm.Name => title,
            KeyForm.Small when letters == null => Count > 0 ? Count.ToString(CultureInfo.CurrentCulture) : null,
            _ => Words,
        };
        if (words is "") words = null;
        // A column without room for names, and no icon: the first letter stands for the name.
        var first = _tight && words != null && form is KeyForm.Line or KeyForm.Edge;
        if (first) words = words![..1].ToUpper(CultureInfo.CurrentCulture);
        if (form is KeyForm.Key or KeyForm.Joined && icon == null && letters == null && Glyph == null) words = Words; // it has only words
        if (form is KeyForm.Word or KeyForm.Number or KeyForm.Step or KeyForm.Mono or KeyForm.Name || form == KeyForm.Line && look.Mono && words != null && Icon?.Contains('/') != true) icon = null;
        if (form == KeyForm.Small && letters != null) (words, letters) = (letters.ToLowerInvariant(), null);

        // Its size, the space at its ends, and between its icon and its words.
        var (high, wide, pad, gap, size) = form switch
        {
            KeyForm.Segment => (34, words == null ? 34 : double.NaN, 14, 8, 16.0),
            KeyForm.Line => (look.LineHigh, double.NaN, look.LinePad, 12, 16.0),
            KeyForm.Edge => (48, double.NaN, 16, 14, 20.0),
            KeyForm.Number => (30, double.NaN, 0, 8, 0.0),
            KeyForm.Plate => (32, words == null ? 32 : double.NaN, 12, 8, 16.0),
            KeyForm.Tab => (double.NaN, double.NaN, 16, 8, 16.0),
            KeyForm.Wide => (double.NaN, double.NaN, 16, 8, 16.0),
            KeyForm.Under => (48, double.NaN, 0, 4, 16.0),
            KeyForm.Word => (36, double.NaN, 0, 0, 0.0),
            KeyForm.Small => (double.NaN, double.NaN, 0, 6, 13.0),
            KeyForm.Step or KeyForm.Mono => (look.KeyHigh, double.NaN, 0, 0, 0.0),
            KeyForm.Field => (look.Mono ? 24 : 32, look.FieldWide, look.Mono ? 4 : 8, 8, 16.0),
            KeyForm.Name => (look.KeyHigh, double.NaN, look.Mono ? 0 : 8, 6, 12.0),
            KeyForm.Button or KeyForm.Plain => (look.KeyHigh, words == null ? look.KeyWide : double.NaN, look.Mono || form == KeyForm.Plain ? 8 : 12, 8, 14.0),
            _ => (look.KeyHigh, words == null ? look.KeyWide : double.NaN, 8, 8, look.Mono || look.KeyHigh < 32 ? 14 : 16.0),
        };
        if (IsCross) (high, wide) = (20, 20);
        var full = line || form == KeyForm.Under;
        (Height, Width) = (high, wide);
        VerticalAlignment = double.IsNaN(high) ? VerticalAlignment.Stretch : VerticalAlignment.Center;
        HorizontalAlignment = IsCross ? HorizontalAlignment.Right : full || form == KeyForm.Wide ? HorizontalAlignment.Stretch : HorizontalAlignment.Left;

        // The grounds: what it stands on, and what lies over that.
        var framed = form is KeyForm.Button or KeyForm.Joined or KeyForm.Field && !(look.Mono && form != KeyForm.Field);
        _face.Children.Add(new Border
        {
            Background = _skin[OnInk ? Hue.Plate : form == KeyForm.Field ? look == ChromeLook.Tray ? Hue.Sheet : look.Mono ? Hue.None : Hue.Well : framed ? Hue.Sheet
                : !Selected ? Hue.None : form switch { KeyForm.Tab or KeyForm.Wide or KeyForm.Edge => Hue.Page, KeyForm.Line => look == ChromeLook.Tray ? Hue.Sheet : look == ChromeLook.Section ? Hue.None : Hue.Hover, _ => Hue.None }],
            BorderBrush = _skin[form == KeyForm.Line ? Hue.Hair : Hue.Line],
            BorderThickness = form == KeyForm.Field && look.Mono ? new Thickness(0, 0, 0, 1)
                : form == KeyForm.Joined ? new Thickness(Place.HasFlag(KeyPlace.First) ? 1 : 0, 1, Place.HasFlag(KeyPlace.Last) ? 1 : 0, 1)
                : framed ? new Thickness(1)
                : Selected && form == KeyForm.Wide ? new Thickness(1, 1, 1, 0)
                : Selected && form == KeyForm.Line && look == ChromeLook.Tray ? new Thickness(1) : new Thickness(0),
        });
        if (!OnInk && form is not (KeyForm.Step or KeyForm.Mono or KeyForm.Small or KeyForm.Word or KeyForm.Number or KeyForm.Field or KeyForm.Name) && !(form == KeyForm.Line && look == ChromeLook.Section))
        {
            _face.Children.Add(_hover = new Border { Background = _skin[Hue.Hover], Opacity = 0 });
            _face.Children.Add(_press = new Border { Background = _skin[Hue.Press], Opacity = 0 });
        }

        // What it shows, from the left.
        if (form is KeyForm.Step or KeyForm.Mono && !Place.HasFlag(KeyPlace.First)) Add(Type("/", form == KeyForm.Mono ? "Mono" : "Body", form == KeyForm.Mono ? 11 : 13, 0, FontWeights.Normal), 0, form == KeyForm.Mono ? Hue.Line : Hue.Mute);
        if (form == KeyForm.Number)
        {
            var rule = new Border { Width = Selected ? 28 : 14, Height = 2, Background = _skin[Selected ? Hue.Accent : Hue.Line], HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center };
            Add(rule, 0, null, new GridLength(28));
            Add(Type(Number.ToString("00", CultureInfo.InvariantCulture), "Mono", 10, 0.1, FontWeights.Medium), 8, Selected ? Hue.On : Hue.Mute, new GridLength(32));
        }
        if (letters != null) Add(Tile(letters, look), 0, null);
        else if (Glyph != null) Add(Lines(Glyph, IsCross ? 10 : 12, 1), 0, Hue.Ink);
        else if (icon is { Length: > 0 } && size > 0)
        {
            var drawn = new Vaporsoft.Icon { Kind = icon, Size = size, VerticalAlignment = VerticalAlignment.Center };
            Add(drawn, 0, null);
            _marks.Add(drawn);
        }
        if (words != null)
        {
            if (title != null && form == KeyForm.Name) Add(Wordmark(words, _skin), 0, null);
            else
            {
                var mono = look.Mono && form is not KeyForm.Field || form is KeyForm.Small or KeyForm.Mono;
                var text = form switch
                {
                    KeyForm.Segment => Type(words, "Body", 13, 0, FontWeights.Medium),
                    KeyForm.Plate or KeyForm.Tab or KeyForm.Wide => Type(words, "Heading", 13, 0, FontWeights.Medium),
                    KeyForm.Number or KeyForm.Word => Type(words, "Body", 12, 0, FontWeights.Medium),
                    KeyForm.Under => Type(words, "Body", 11, 0, FontWeights.Medium),
                    KeyForm.Small => Type(words, "Mono", 11, 0, FontWeights.Normal),
                    KeyForm.Mono when !look.Mono => Type(words.ToUpper(CultureInfo.CurrentCulture), "Mono", 11, 0.08, FontWeights.Medium),
                    KeyForm.Line or KeyForm.Edge => Type(words, mono ? "Mono" : "Body", 13, 0, Selected && !mono ? FontWeights.Medium : FontWeights.Normal),
                    KeyForm.Step => Type(words, "Body", 13, 0, FontWeights.Normal),
                    KeyForm.Field => Type(words, look.Mono ? "Mono" : "Body", 12, 0, FontWeights.Normal),
                    _ => Type(words, mono ? "Mono" : "Body", 12, 0, FontWeights.Medium),
                };
                if (mono && look.Mono && form is not KeyForm.Small) text.Text = text.Text?.ToLower(CultureInfo.CurrentCulture);
                Add(text, _row.Children.Count == 0 ? 0 : form is KeyForm.Step ? 8 : form is KeyForm.Mono ? look.Mono ? 4 : 8 : gap, form == KeyForm.Field ? Hue.Mute : Hue.Ink, full && form != KeyForm.Under || form is KeyForm.Field or KeyForm.Wide ? new GridLength(1, GridUnitType.Star) : null, below: form == KeyForm.Under);
                Chrome.Trim(text);
            }
        }
        var named = words != null && !first;
        if (Count > 0 && named && form is KeyForm.Line or KeyForm.Edge or KeyForm.Button or KeyForm.Plain)
            if (line) Add(Type(Count.ToString(CultureInfo.CurrentCulture), "Mono", 11, 0, FontWeights.Normal), 8, OnInk ? Hue.OnPlate : Selected ? Hue.Strong : Hue.Mute);
            else Add(Badge(Count), 7, null);
        if (Hint is { Length: > 0 } hint && named && form is KeyForm.Field or KeyForm.Plain or KeyForm.Button)
        {
            var keys = Type(hint, "Mono", 10, 0, FontWeights.Medium);
            keys.Foreground = _skin[Hue.Ink];
            Add(new Border { Child = keys, Background = _skin[look.Mono ? Hue.None : Hue.Sheet], BorderBrush = _skin[Hue.Line], BorderThickness = look.Mono ? new Thickness(0) : new Thickness(1, 1, 1, 2), Height = 20, Padding = new Thickness(4, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center }, 8, null);
        }
        if (form == KeyForm.Name && Menu != null) Add(new Vaporsoft.Icon { Kind = "chevron-down", Size = 12, VerticalAlignment = VerticalAlignment.Center }, gap, Hue.Mute);
        if (Crossed != null && form is KeyForm.Tab or KeyForm.Wide or KeyForm.Line && named)
        {
            if (_cross == null)
            {
                _cross = new ChromeKey { Glyph = Close, IsCross = true, Form = KeyForm.Key };
                _cross.Click += (_, e) =>
                {
#if !WINUI
                    e.Handled = true; // the click would go on to the key around it
#endif
                    Crossed?.Invoke();
                };
            }
            Chrome.Name(_cross, $"Close {words}");
            ((IChromePart)_cross).Wear(_skin, KeyForm.Key);
            if (form == KeyForm.Wide) _cross.Margin = new Thickness(0, 0, 12, 0);
            else { _cross.Margin = new Thickness(0); Add(_cross, 6, null); }
        }

        _row.Margin = !named && !line ? new Thickness(0)
            : form == KeyForm.Tab && Crossed != null ? new Thickness(pad, 0, 6, 0) : form == KeyForm.Wide && Crossed != null ? IsNarrow ? new Thickness(12, 0, 34, 0) : new Thickness(36, 0, 36, 0) : new Thickness(pad, 0, pad, 0);
        _row.HorizontalAlignment = (full && form != KeyForm.Under || form == KeyForm.Field) && named ? HorizontalAlignment.Stretch : HorizontalAlignment.Center;
        _row.VerticalAlignment = VerticalAlignment.Center;
        _face.Children.Add(_row);
        if (form == KeyForm.Wide && Crossed != null && _cross != null) _face.Children.Add(_cross);

        // A count in the corner of a square key.
        if (Count > 0 && !named && Number == 0 && form != KeyForm.Small)
        {
            var badge = Badge(Count);
            (badge.HorizontalAlignment, badge.VerticalAlignment, badge.Margin) = (HorizontalAlignment.Right, VerticalAlignment.Top, new Thickness(0, 1, line ? 4 : 0, 0));
            _face.Children.Add(badge);
        }
        // What marks the one you are on.
        if (Selected && form is KeyForm.Tab or KeyForm.Word) Mark(new Border { Height = 2, VerticalAlignment = VerticalAlignment.Bottom, Background = _skin[Hue.Accent] });
        if (Selected && form == KeyForm.Line && look == ChromeLook.Tray) Mark(new Border { Width = 3, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 10, 0, 10), Background = _skin[Hue.Accent] });
        if (form == KeyForm.Edge)
        {
            var (open, top) = (Math.Clamp(Math.Max(Open, Selected || IsOpen ? 1 : 0), 0, 3), 8.0);
            var length = open switch { 3 => 8.0, 2 => 14.0, _ => 32.0 };
            for (var i = 0; i < open; i++, top += length + 4)
                Mark(new Border { Width = 3, Height = length, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, top, 0, 0), Background = _skin[Selected || IsCurrent ? Hue.Accent : Hue.Line] });
        }
        return named ? words : null;

        void Mark(Border mark) => _face.Children.Add(mark);

        void Add(Element element, double before, Hue? ink, GridLength? width = null, bool below = false)
        {
            if (below)
            {
                _row.RowDefinitions.Add(new() { Height = GridLength.Auto });
                _row.RowDefinitions.Add(new() { Height = GridLength.Auto });
                Grid.SetRow(element, _row.Children.Count);
                element.Margin = new Thickness(0, before, 0, 0);
                element.HorizontalAlignment = HorizontalAlignment.Center;
                if (_row.Children.Count > 0) ((Element)_row.Children[0]!).HorizontalAlignment = HorizontalAlignment.Center;
            }
            else
            {
                Grid.SetColumn(element, _row.ColumnDefinitions.Count);
                _row.ColumnDefinitions.Add(new() { Width = width ?? GridLength.Auto });
                if (_row.Children.Count > 0) element.Margin = new Thickness(before, 0, 0, 0);
            }
            _row.Children.Add(element);
            if (ink == Hue.Ink) _inked.Add(element);
            else if (ink is { } hue) Chrome.Ink(element, _skin[hue]);
        }
    }

    /// <summary>It is the current one of a list that has no selection.</summary>
    internal bool IsCurrent { get; set { if (field == value) return; field = value; Redraw(); } }
    /// <summary>A tab without the room to stand in the middle: it keeps clear of its cross.</summary>
    internal bool IsNarrow { get; set { if (field == value) return; field = value; Redraw(); } }
    /// <summary>The key for a new one, which stands after the others.</summary>
    internal bool IsAdd { get; init; }
    /// <summary>It stands for something open, such as a document.</summary>
    internal bool IsOpen { get; set { if (field == value) return; field = value; Redraw(); } }

    void DrawWindowKey(ChromeLook look)
    {
        var own = Act is VsWindowAction.Minimise or VsWindowAction.Maximise or VsWindowAction.Close;
        var (close, shape) = (Act == VsWindowAction.Close, own ? look.Shape : CaptionShape.Flat);
        HorizontalAlignment = HorizontalAlignment.Left;
        Width = own ? _tight ? look.SmallCaption : look.Caption : look.Extra;
        Height = shape == CaptionShape.Dot ? 24 : look == ChromeLook.Bench ? 28 : double.NaN;
        VerticalAlignment = double.IsNaN(Height) ? VerticalAlignment.Stretch : VerticalAlignment.Center;
        var glyph = Lines(Glyph ?? "", shape == CaptionShape.Dot ? 10 : 12, shape == CaptionShape.Dot ? 1.4 : 1);
        if (shape == CaptionShape.Dot)
        {
            _face.Children.Add(new Border { Background = _skin[Hue.None] });
            _face.Children.Add(_square = new Border { Width = 12, Height = 12, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(2) });
            Chrome.Ink(glyph, close ? _skin[Hue.OnAccent] : _skin[Hue.Strong]);
            _face.Children.Add(_sign = glyph);
            return;
        }
        _face.Children.Add(new Border { Background = _skin[shape == CaptionShape.Box ? Hue.Sheet : Hue.None], BorderBrush = _skin[Hue.Line], BorderThickness = new Thickness(shape == CaptionShape.Box ? 1 : 0) });
        _face.Children.Add(_hover = new Border { Background = close ? Chrome.Fill : _skin[Hue.Hover], Opacity = 0 });
        _face.Children.Add(_press = new Border { Background = close ? Chrome.Pressed : _skin[Hue.Press], Opacity = 0 });
        _face.Children.Add(glyph);
        _inked.Add(glyph);
    }

    // Hover, press, on and off: the layers over the ground and the colour of the ink.
    void Shade()
    {
        var (over, down) = (IsPointedAt && IsEnabled, (_down || Chrome.Down(this)) && IsEnabled);
        if (_hover != null) _hover.Opacity = over && !down ? 1 : 0;
        if (_press != null) _press.Opacity = down ? 1 : 0;
        var close = Act == VsWindowAction.Close;
        if (_square != null)
        {
            _square.Background = close ? down || over ? Chrome.Pressed : _skin[Hue.Accent] : _skin[down ? Hue.Line : Hue.Sheet];
            _square.BorderBrush = close ? _square.Background : _skin[over ? Hue.Strong : Hue.Mute];
            _sign!.Opacity = Signs || over || down ? 1 : 0;
        }
        var ink = !IsEnabled ? _skin[Hue.Line]
            : close && (over || down) ? Chrome.White
            : OnInk ? _skin[Hue.OnPlate]
            : Turned ? _skin[Hue.On]
            : over || down || Selected || IsCurrent ? _skin[Hue.Strong]
            : Form is KeyForm.Number or KeyForm.Word ? _skin[Hue.Mute] : _skin[Hue.Ink];
        foreach (var element in _inked) Chrome.Ink(element, ink);
        var mark = Selected && IsEnabled && Form is KeyForm.Line or KeyForm.Edge && !OnInk ? _skin[Hue.On] : ink;
        foreach (var element in _marks) Chrome.Ink(element, mark);
        Pointed?.Invoke();
    }

    // ---------- pieces ----------

    static TextBlock Type(string text, string font, double size, double track, FontWeight weight) => Chrome.Text(text, font, size, track, weight);

    /// <summary>The name of an app as the product marks write it: small letters, the last one in carmine. In Section it is the wide type of a title.</summary>
    internal static Element Wordmark(string name, ChromeSkin skin)
    {
        var look = skin.Look;
        if (look == ChromeLook.Section)
        {
            var wide = Type(name.ToUpper(CultureInfo.CurrentCulture), "Display", 13, 0.24, FontWeights.Normal);
            wide.Foreground = skin[Hue.Strong];
            return wide;
        }
        name = name.Trim().ToLower(CultureInfo.CurrentCulture);
        var both = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        foreach (var (part, hue) in new[] { (name[..^Math.Min(1, name.Length)], Hue.Strong), (name[^Math.Min(1, name.Length)..], Hue.On) })
        {
            var text = Type(part, look.Mono ? "Mono" : "Heading", look.Mono ? 12 : 17, look.Mono ? 0 : -0.02, FontWeights.SemiBold);
            text.Foreground = skin[hue];
            both.Children.Add(text);
        }
        return both;
    }

    internal static Path Lines(string data, double size, double thick)
    {
        var path = Chrome.Lines(data, thick);
        (path.Width, path.Height, path.HorizontalAlignment, path.VerticalAlignment) = (12, 12, HorizontalAlignment.Center, VerticalAlignment.Center);
        if (size != 12) { path.RenderTransform = new ScaleTransform { ScaleX = size / 12, ScaleY = size / 12 }; Chrome.TurnRoundMiddle(path); }
        return path;
    }

    Border Badge(int count)
    {
        var text = Type(count > 99 ? "99+" : count.ToString(CultureInfo.CurrentCulture), "Mono", 9, 0, FontWeights.SemiBold);
        (text.Foreground, text.HorizontalAlignment) = (_skin[Hue.OnAccent], HorizontalAlignment.Center);
        return new() { Child = text, Background = _skin[Hue.Accent], Height = 13, MinWidth = 13, Padding = new Thickness(2, 0, 2, 0), VerticalAlignment = VerticalAlignment.Center };
    }

    Border Tile(string letters, ChromeLook look)
    {
        var side = look.KeyHigh < 32 ? 20 : 24;
        var text = Type(letters, "Heading", side * 0.38, 0.02, FontWeights.Medium);
        (text.Foreground, text.HorizontalAlignment) = (_skin[Hue.OnPlate], HorizontalAlignment.Center);
        return new() { Child = text, Background = _skin[Hue.Plate], Width = side, Height = side, CornerRadius = new CornerRadius(2), VerticalAlignment = VerticalAlignment.Center };
    }
}
