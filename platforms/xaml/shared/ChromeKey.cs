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
using Element = Microsoft.UI.Xaml.FrameworkElement;
#else
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Element = System.Windows.FrameworkElement;
#endif

namespace Vaporsoft;

/// <summary>Something that a chrome gives its looks to.</summary>
internal interface IChromePart
{
    /// <summary>Takes the looks of a bar, or of none.</summary>
    void Wear(ChromeSkin? skin);
    /// <summary>What it can do, for the More menu when it does not fit.</summary>
    IEnumerable<ChromeEntry> Entries { get; }
}

/// <summary>A line in a menu that a chrome fills itself. Zone is a place on the screen, in shares of it.</summary>
internal readonly record struct ChromeEntry(string? Icon, string Text, Action Run, Rect? Zone = null);

/// <summary>How a key stands with the ones beside it.</summary>
internal enum KeyPlace { Alone, First, Next }

/// <summary>What a key is in its group.</summary>
internal enum KeyRole { Key, View, Tab, Step }

public partial class ChromeKey : IChromePart
{
    // 12 px glyphs of the window keys, 1 px lines: the same paths as the web.
    internal const string
        Minimise = "M2,6.5 L10,6.5", Maximise = "M2.5,2.5 L9.5,2.5 L9.5,9.5 L2.5,9.5 Z", Restore = "M4.5,2.5 L9.5,2.5 L9.5,7.5 M2.5,4.5 L7.5,4.5 L7.5,9.5 L2.5,9.5 Z",
        Close = "M2.5,2.5 L9.5,9.5 M9.5,2.5 L2.5,9.5", Pin = "M4,1.5 L8,1.5 M5,1.5 L5,5.5 L3,7.5 L9,7.5 L7,5.5 L7,1.5 M6,7.5 L6,11",
        FullScreen = "M2,5 L2,2 L5,2 M7,2 L10,2 L10,5 M10,7 L10,10 L7,10 M5,10 L2,10 L2,7", ExitFullScreen = "M4.5,1.5 L4.5,4.5 L1.5,4.5 M7.5,1.5 L7.5,4.5 L10.5,4.5 M10.5,7.5 L7.5,7.5 L7.5,10.5 M1.5,7.5 L4.5,7.5 L4.5,10.5",
        Collapse = "M3,4.5 L6,7.5 L9,4.5", Expand = "M3,7.5 L6,4.5 L9,7.5", Snap = "M1.5,2.5 L5.5,2.5 L5.5,9.5 L1.5,9.5 Z M7.5,2.5 L10.5,2.5 L10.5,5 L7.5,5 Z M7.5,7 L10.5,7 L10.5,9.5 L7.5,9.5 Z",
        Plus = "M6,2 L6,10 M2,6 L10,6";

    readonly Grid _face = new();
    readonly Grid _row = new() { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    readonly List<Element> _inked = []; // what takes the colour of the state
    ChromeSkin _skin = Chrome.Plain;
    Border? _hover, _press, _light;
    bool _worn, _over, _down;
    string? _named; // the name it gave itself, when the app gave none

    // A key of the window (minimise, close and the like), and its glyph.
    internal VsWindowAction? Act { get; init; }
    internal string? Glyph { get; set { if (field == value) return; field = value; Redraw(); } }
    /// <summary>One of the three square lights of the Shoji chrome.</summary>
    internal bool Light { get; init; }
    /// <summary>Without a ground and a frame, on the sidebar that runs up through a Shoji bar.</summary>
    internal bool Bare { get; set { if (field == value) return; field = value; Redraw(); } }
    internal KeyPlace Place { get; set { if (field == value) return; field = value; Redraw(); } }
    internal KeyRole Role { get; set { if (field == value) return; field = value; Redraw(); } }
    internal bool Selected { get; set { if (field == value) return; field = value; Redraw(); } }
    /// <summary>Shows only the icon, in a bar that gets narrow.</summary>
    internal bool Tight { get; set { if (field == value) return; field = value; Redraw(); } }

    /// <summary>What a subclass shows. Each is the property of the same name when it says nothing else.</summary>
    private protected virtual string? Kanji => null;
    private protected virtual string? Letters => null;
    private protected virtual string? Lead => Icon;
    private protected virtual string? Words => Text;
    private protected virtual bool Turned => IsOn;
    private protected virtual bool Field => false;
    private protected virtual string? Says => null;

    /// <summary>The name for a screen reader and for the More menu.</summary>
    internal string Called => Says ?? Chrome.NameOf(this) ?? Words ?? Lead ?? "";

    IEnumerable<ChromeEntry> IChromePart.Entries => IsEnabled ? [new(Lead, Called, Press)] : [];

    /// <summary>Does what a click does.</summary>
    internal void Press() => Chrome.Click(this);

    void Init()
    {
        Click += (_, _) => { Pressed(); if (Menu is { } menu) Chrome.Open(menu, this); };
        Loaded += (_, _) => { if (!_worn) ((IChromePart)this).Wear(Chrome.SkinAbove(this)); };
        Redraw();
    }

    /// <summary>What the key itself does when it is pressed.</summary>
    private protected virtual void Pressed() { }

    void IChromePart.Wear(ChromeSkin? skin)
    {
        _worn = skin != null;
        skin ??= Chrome.Plain;
        if (skin == _skin) return;
        _skin.Changed -= Redraw;
        _skin = skin;
        _skin.Changed += Redraw;
        Redraw();
    }

    /// <summary>The pointer as Windows tells it, for the keys that Windows runs.</summary>
    internal void Point(bool over, bool down) { (_over, _down) = (over, down); Shade(); }
    internal bool IsPointedAt => _over || Chrome.Over(this);

    // ---------- drawing ----------

    /// <summary>Puts what the key shows in its template.</summary>
    void Show(Border? place) { if (place != null) place.Child = _face; }

    private protected void Redraw()
    {
        var look = _skin.Look;
        _face.Children.Clear();
        _row.Children.Clear();
        _row.ColumnDefinitions.Clear();
        _row.RowDefinitions.Clear();
        _inked.Clear();
        _light = null;
        if (Act != null) DrawWindowKey(look);
        else DrawKey(look);
        if (Says is { } name) Chrome.Name(this, name);
        else if (Words is { Length: > 0 } words && Chrome.NameOf(this) is var now && (now == null || now == _named)) Chrome.Name(this, _named = words, tip: false);
        Shade();
    }

    void DrawKey(ChromeLook look)
    {
        var (words, mark, letters) = (Words, Kanji, Letters);
        if (look.Upright || (Tight && Role == KeyRole.View && Lead != null)) words = null;
        var square = string.IsNullOrEmpty(words) && mark == null;
        var plate = look.Cells;
        var fill = double.IsNaN(look.Key) || Role == KeyRole.Tab || (Role == KeyRole.View && look == ChromeLook.Perch);
        Height = Field ? Math.Min(look.Key is > 0 ? look.Key : 26, look == ChromeLook.Perch ? 32 : 26) : fill ? double.NaN : mark != null && look.Upright ? 62 : look.Key;
        VerticalAlignment = fill && !Field ? VerticalAlignment.Stretch : VerticalAlignment.Center;
        HorizontalAlignment = look.Upright ? HorizontalAlignment.Stretch : HorizontalAlignment.Left;
        Width = look.Upright ? look.Wide : Field ? 240 : square ? Glyph != null && Role == KeyRole.Tab ? 32 : look.Wide : double.NaN;

        // Grounds: the cell with its frame, and what lies over it.
        var bare = Bare || Role is KeyRole.Step or KeyRole.Tab || (Role == KeyRole.View && look == ChromeLook.Perch);
        var framed = !plate && !look.Upright && (Field || Role == KeyRole.View && look != ChromeLook.Perch || (look == ChromeLook.Shoji && !bare));
        _face.Children.Add(new Border
        {
            Background = _skin[Field ? Hue.Field : Selected && !(bare && (look.Dark || Role != KeyRole.Tab)) ? Hue.Select : bare ? Hue.Clear : Hue.Cell],
            BorderBrush = _skin[Field && look == ChromeLook.Perch ? Hue.Field : Hue.Line],
            BorderThickness = Role == KeyRole.Tab ? new Thickness(Place == KeyPlace.First && !look.Dark ? 1 : 0, 0, look.Dark || Glyph != null ? 0 : 1, 0)
                : framed ? new Thickness(Place == KeyPlace.Next ? 0 : 1, 1, 1, 1)
                : plate && Role == KeyRole.View && Place == KeyPlace.Next ? new Thickness(1, 0, 0, 0) : new Thickness(0),
        });
        _hover = new Border { Background = _skin[Hue.Hover], Opacity = 0 };
        _press = new Border { Background = _skin[Hue.Press], Opacity = 0 };
        _face.Children.Add(_hover);
        _face.Children.Add(_press);

        // A step of a path has an arrow before it.
        if (Role == KeyRole.Step && Place == KeyPlace.Next) Add(Chevron("chevron-right", 10), 0, Hue.Mute);
        if (mark is { Length: > 0 }) Add(Seal(mark, _skin), 0, null);
        if (letters != null) Add(Tile(letters, look), 0, null);
        else if (Glyph != null) Add(Lines(Glyph, 12, 1.2), 0, Hue.Ink);
        else if (Lead is { Length: > 0 } icon) Add(new Vaporsoft.Icon { Kind = icon, Size = look.Icon, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(look.Upright ? 3 : 0, 0, 0, 0) }, 7, Hue.Ink);
        if (words is { Length: > 0 })
        {
            var title = mark != null;
            var tab = Role == KeyRole.Tab && look.Dark;
            var text = Chrome.Text(title && look.Capitals || tab ? words.ToUpper(CultureInfo.CurrentCulture) : words, title ? look.TitleFont : look.Font, title ? look.TitleSize : look.FontSize,
                title ? look.TitleTrack : tab ? 0.1 : look.Track, title && look.TitleFont == "Heading" || (Selected && (Role == KeyRole.Step || look == ChromeLook.Perch)) ? FontWeights.SemiBold : look.Font == "Mono" || (title && look.TitleFont == "Mono") ? FontWeights.Medium : FontWeights.Normal);
            Add(text, 7, title ? Hue.Strong : Field ? Hue.Mute : Hue.Ink, star: Field);
            if (Field) text.HorizontalAlignment = HorizontalAlignment.Left;
        }
        if (!square && Count > 0) Add(Badge(Count, 15, 10, Hue.Strong, Hue.Tile), 7, null);
        if (Hint is { Length: > 0 } hint && !look.Upright && !square)
        {
            var keys = Chrome.Text(hint, "Mono", 10, 0, FontWeights.Normal);
            keys.Foreground = _skin[Hue.Mute];
            Add(new Border { Child = keys, BorderBrush = _skin[Hue.Line], BorderThickness = new Thickness(1), Height = look == ChromeLook.Tool ? 14 : 18, Padding = new Thickness(5, 0, 5, 0), VerticalAlignment = VerticalAlignment.Center }, 8, null);
        }
        if (Menu != null && mark != null) Add(Chevron("chevron-down", 12), 7, Hue.Strong, 0.75, below: look.Upright);

        _row.Margin = square ? new Thickness(0)
            : mark != null ? look.Upright ? new Thickness(0) : plate ? new Thickness(0, 0, 11, 0) : new Thickness(4, 0, 8, 0)
            : Role == KeyRole.Step ? new Thickness(Place == KeyPlace.Next ? 0 : 6, 0, 6, 0)
            : Field ? new Thickness(8, 0, 4, 0)
            : Role == KeyRole.Tab ? new Thickness(look.Pad + 3, 0, look.Pad + 3, 0)
            : new Thickness(look.Pad, 0, look.Pad, 0);
        _row.HorizontalAlignment = Field ? HorizontalAlignment.Stretch : HorizontalAlignment.Center;
        _face.Children.Add(_row);

        if (square && Count > 0)
        {
            var small = look == ChromeLook.Tool;
            var badge = Badge(Count, small ? 10 : 12, small ? 8 : 9, Hue.Accent, null);
            (badge.HorizontalAlignment, badge.VerticalAlignment) = (HorizontalAlignment.Right, VerticalAlignment.Top);
            badge.Margin = plate || look == ChromeLook.Selvedge ? new Thickness(0, 5, 6, 0) : look.Upright ? new Thickness(0, 6, 7, 0) : look == ChromeLook.Shoji ? new Thickness(0, 3, 3, 0) : small ? new Thickness(0) : new Thickness(0, 1, 1, 0);
            _face.Children.Add(badge);
        }
        // The carmine line under the page or the document you are on, and in Plate under a switch in words.
        if ((Selected && Role is KeyRole.View or KeyRole.Tab) || plate && Turned && words is { Length: > 0 })
        {
            var inset = Role == KeyRole.Tab && look.Dark ? 14 : 0;
            _face.Children.Add(look.Upright
                ? new Border { Width = 2, HorizontalAlignment = HorizontalAlignment.Right, Background = _skin[Hue.Accent] }
                : new Border { Height = 2, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(inset, 0, inset, 0), Background = _skin[Hue.Accent] });
        }

        void Add(Element element, double before, Hue? ink, double strength = 1, bool star = false, bool below = false)
        {
            if (below)
            {
                _row.RowDefinitions.Add(new() { Height = GridLength.Auto });
                _row.RowDefinitions.Add(new() { Height = GridLength.Auto });
                Grid.SetRow(element, 1);
                element.Margin = new Thickness(3, -6, 0, 0);
                element.HorizontalAlignment = HorizontalAlignment.Center;
            }
            else
            {
                Grid.SetColumn(element, _row.ColumnDefinitions.Count);
                _row.ColumnDefinitions.Add(new() { Width = star ? new GridLength(1, GridUnitType.Star) : GridLength.Auto });
                if (_row.Children.Count > 0) element.Margin = new Thickness(before + (mark != null && plate && before > 0 ? 4 : 0), 0, 0, 0);
            }
            _row.Children.Add(element);
            if (ink == Hue.Ink) _inked.Add(element);
            else if (ink is { } hue) Chrome.Ink(element, _skin[hue]);
            element.Opacity = strength;
        }
    }

    void DrawWindowKey(ChromeLook look)
    {
        HorizontalAlignment = HorizontalAlignment.Left;
        var solid = look == ChromeLook.Perch && Act == VsWindowAction.Close;
        if (Light)
        {
            (Width, Height, VerticalAlignment) = (23, 28, VerticalAlignment.Center);
            var close = Act == VsWindowAction.Close;
            var box = new Grid { Width = 14, Height = 14, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            box.Children.Add(new Border { Background = _skin[close ? _skin.Active ? Hue.Accent : Hue.Bar : Hue.Bar], BorderBrush = _skin[close ? Hue.Accent : Hue.Strong], BorderThickness = new Thickness(1) });
            _light = new Border { Background = _skin[close ? Hue.On : Hue.Line], Opacity = 0, Margin = new Thickness(1) };
            box.Children.Add(_light);
            if (close) { var cross = Lines(Close, 12, 1.3); box.Children.Add(cross); Chrome.Ink(cross, _skin.Active ? Chrome.White : _skin[Hue.Mute]); }
            else box.Children.Add(new Border { Width = 8, Height = Act == VsWindowAction.Minimise ? 3 : 8, Background = _skin[Hue.Strong], HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = Act == VsWindowAction.Minimise ? VerticalAlignment.Bottom : VerticalAlignment.Center, Margin = new Thickness(0, 0, 0, Act == VsWindowAction.Minimise ? 3 : 0) });
            _hover = _press = null;
            _face.Children.Add(new Border { Background = _skin[Hue.Clear] });
            _face.Children.Add(box);
            return;
        }
        var extra = Act is not (VsWindowAction.Minimise or VsWindowAction.Maximise or VsWindowAction.Close);
        Width = extra && look.Cells ? look.Wide : look.Caption;
        Height = look.CaptionHeight;
        VerticalAlignment = double.IsNaN(look.CaptionHeight) ? VerticalAlignment.Stretch : VerticalAlignment.Center;
        _face.Children.Add(new Border
        {
            Background = _skin[solid && _skin.Active ? Hue.Strong : Hue.Cell], BorderBrush = _skin[Hue.Line],
            BorderThickness = look == ChromeLook.Shoji ? new Thickness(Place == KeyPlace.Next ? 0 : 1, 1, 1, 1) : new Thickness(0),
        });
        _hover = new Border { Background = Act == VsWindowAction.Close ? Chrome.Fill : _skin[Hue.Hover], Opacity = 0 };
        _press = new Border { Background = Act == VsWindowAction.Close ? Chrome.Pressed : _skin[Hue.Press], Opacity = 0 };
        _face.Children.Add(_hover);
        _face.Children.Add(_press);
        var glyph = Lines(Glyph ?? "", look == ChromeLook.Tool ? 10 : 12, 1);
        (glyph.HorizontalAlignment, glyph.VerticalAlignment) = (HorizontalAlignment.Center, VerticalAlignment.Center);
        _face.Children.Add(glyph);
        _inked.Add(glyph);
        // The small carmine square that marks the top right of a Selvedge window.
        if (look == ChromeLook.Selvedge && Act == VsWindowAction.Close)
            _face.Children.Add(new Border { Width = 6, Height = 6, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Background = _skin[Hue.Accent] });
    }

    // Hover, press, on and off: the layers over the ground and the colour of the ink.
    void Shade()
    {
        var (over, down) = (IsPointedAt && IsEnabled, (_down || Chrome.Down(this)) && IsEnabled);
        if (_hover != null) _hover.Opacity = over && !down ? 1 : 0;
        if (_press != null) _press.Opacity = down ? 1 : 0;
        if (_light != null) _light.Opacity = down ? 1 : over ? 0.7 : 0;
        var close = Act == VsWindowAction.Close;
        var ink = !IsEnabled ? _skin[Hue.Line]
            : close && (over || down) ? Chrome.White
            : close && _skin.Look == ChromeLook.Perch && _skin.Active ? _skin[Hue.Tile]
            : Turned ? _skin[Hue.On]
            : over || down || (Selected && Glyph == null) ? _skin[Hue.Strong] : _skin[Hue.Ink];
        foreach (var element in _inked) Chrome.Ink(element, ink);
    }

    // ---------- pieces ----------

    /// <summary>The seal of an app: kanji on ink with a carmine dot, in the size that the chrome has for it.</summary>
    internal static Border Seal(string mark, ChromeSkin skin)
    {
        var look = skin.Look;
        var text = Chrome.Text(mark, "Kanji", look.Kanji, 0, FontWeights.Bold);
        (text.Foreground, text.HorizontalAlignment) = (skin[Hue.SealInk], HorizontalAlignment.Center);
        text.Margin = new Thickness(look.Upright ? 3 : 0, 0, 0, 0);
        var both = new Grid();
        both.Children.Add(text);
        if (look.Cells) both.Children.Add(new Border { Width = 3, HorizontalAlignment = HorizontalAlignment.Left, Background = skin[Hue.Accent] });
        if (!look.Upright) both.Children.Add(new Border
        {
            Width = look.Cells ? 4 : 3, Height = look.Cells ? 4 : 3, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top,
            Margin = look.Cells ? new Thickness(0, 4, 4, 0) : new Thickness(0, 2, 2, 0), Background = skin[Hue.Dot],
        });
        return new() { Child = both, Background = skin[Hue.Seal], Width = look.Seal, Height = look.Cells ? look.Height - 1 : look.Seal, VerticalAlignment = VerticalAlignment.Center };
    }

    static Vaporsoft.Icon Chevron(string name, double size) => new() { Kind = name, Size = size, VerticalAlignment = VerticalAlignment.Center };

    internal static Path Lines(string data, double size, double thick)
    {
        var path = Chrome.Lines(data, thick);
        (path.Width, path.Height, path.HorizontalAlignment, path.VerticalAlignment) = (12, 12, HorizontalAlignment.Center, VerticalAlignment.Center);
        if (size != 12) { path.RenderTransform = new ScaleTransform { ScaleX = size / 12, ScaleY = size / 12 }; Chrome.TurnRoundMiddle(path); }
        return path;
    }

    Border Badge(int count, double height, double size, Hue ground, Hue? ink)
    {
        var text = Chrome.Text(count > 99 ? "99+" : count.ToString(CultureInfo.CurrentCulture), "Mono", size, 0, FontWeights.SemiBold);
        text.Foreground = ink is { } hue ? _skin[hue] : Chrome.White;
        text.HorizontalAlignment = HorizontalAlignment.Center;
        return new() { Child = text, Background = _skin[ground], Height = height, MinWidth = height, Padding = new Thickness(2, 0, 2, 0), VerticalAlignment = VerticalAlignment.Center };
    }

    Border Tile(string letters, ChromeLook look)
    {
        var small = look == ChromeLook.Tool;
        var text = Chrome.Text(letters, "Mono", small ? 7 : 9, 0.02, FontWeights.SemiBold);
        text.Foreground = _skin[Hue.Tile];
        text.HorizontalAlignment = HorizontalAlignment.Center;
        return new() { Child = text, Background = _skin[Hue.Strong], Width = small ? 14 : 20, Height = small ? 14 : 20, Margin = new Thickness(look.Upright ? 3 : 0, 0, 0, 0) };
    }
}
