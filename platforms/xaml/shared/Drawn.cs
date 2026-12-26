#nullable enable

namespace Vaporsoft;

/// <summary>What a screen reader calls a part.</summary>
enum Role { Group, Text, Image, Progress, List, Row }

/// <summary>A key that was pressed, in the same words on every platform.</summary>
readonly record struct Stroke(string Key, string? Symbol, bool Ctrl, bool Shift, bool Alt, bool Command)
{
    /// <summary>Ctrl, or ⌘ on a Mac.</summary>
    public bool Mod => Ctrl || Command;
    public bool Plain => !Ctrl && !Alt && !Command;

    public static string Named(string key) => key switch { "Return" => "Enter", "Prior" => "PageUp", "Next" => "PageDown", "Back" => "Backspace", _ => key };

    public bool Is(string? shortcut) => KeyParts.Matches(shortcut, Key, Symbol, Ctrl, Shift, Alt, Command);
}

/// <summary>
/// A control that draws itself in code, once for Avalonia, WPF and WinUI 3. Its pieces take their colours from the theme.
/// Background, BorderBrush, BorderThickness, CornerRadius and Padding work as on any control.
/// </summary>
public abstract partial class Drawn
{
    Border? _face;
    Element? _content;
    /// <summary>What Build made.</summary>
    private protected Element? Drawing => _content;

    /// <summary>Makes what it shows, once.</summary>
    private protected abstract Element Build();
    /// <summary>Brings what it shows in line with its properties.</summary>
    private protected virtual void Redraw() { }
    /// <summary>Its pieces are there.</summary>
    private protected bool IsBuilt => _content != null;

    private protected void Refresh() { if (IsBuilt) Redraw(); }

    /// <summary>Makes its pieces anew, for a look that has others.</summary>
    private protected void Rebuild()
    {
        if (!IsBuilt) return;
        _content = null;
        Face(_face);
    }

    string _said = "";

    /// <summary>What a screen reader says, unless the app has given it a name.</summary>
    private protected void Say(params string?[] parts)
    {
        if (Chrome.NameOf(this) is { Length: > 0 } name && name != _said) return;
        Chrome.Name(this, _said = string.Join(", ", parts.Where(p => !string.IsNullOrWhiteSpace(p))), tip: false);
    }

    /// <summary>The name that the app has given it, for the part that gets the focus.</summary>
    private protected string Called(string otherwise) => Chrome.NameOf(this) is { Length: > 0 } name ? name : otherwise;

    void Face(Border? face)
    {
        if (_face != null) _face.Child = null;
        _face = face;
        if (face == null) return;
        if (_content == null) { _content = Build(); Redraw(); }
        face.Child = _content;
    }
}

/// <summary>Children beside or below each other with a gap. One of them can take the room that is left.</summary>
sealed partial class Flex : Panel
{
    public Flex(bool upright, double gap, params Element?[] children)
    {
        (_upright, _gap) = (upright, gap);
        foreach (var child in children) if (child != null) Children.Add(child);
    }

    readonly bool _upright;
    readonly double _gap;
    Element? _grows;

    public static Flex Row(double gap, params Element?[] children) => new(false, gap, children);
    public static Flex Column(double gap, params Element?[] children) => new(true, gap, children);
    /// <summary>The child that takes the room that is left.</summary>
    public Flex Grow(Element child) { _grows = child; return this; }

    /// <summary>Takes the place of all children.</summary>
    public void Hold(params Element?[] children)
    {
        Children.Clear();
        foreach (var child in children) if (child != null) Children.Add(child);
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        double along = 0, across = 0, room = _upright ? availableSize.Height : availableSize.Width;
        var first = true;
        void Take(Element child, double left)
        {
            child.Measure(_upright ? new(availableSize.Width, left) : new(left, availableSize.Height));
            if (!Chrome.Shows(child)) return;
            along += (first ? 0 : _gap) + (_upright ? child.DesiredSize.Height : child.DesiredSize.Width);
            across = Math.Max(across, _upright ? child.DesiredSize.Width : child.DesiredSize.Height);
            first = false;
        }
        foreach (var child in Children) if (child != _grows) Take((Element)child!, Math.Max(0, room - along - (first ? 0 : _gap)));
        if (_grows != null) Take(_grows, Math.Max(0, room - along - (first ? 0 : _gap)));
        return _upright ? new(across, along) : new(along, across);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        double room = _upright ? finalSize.Height : finalSize.Width, used = 0, at = 0;
        var shown = Children.Cast<Element>().Where(Chrome.Shows).ToList();
        double Long(Element child) => _upright ? child.DesiredSize.Height : child.DesiredSize.Width;
        if (_grows != null) used = shown.Where(c => c != _grows).Sum(Long) + _gap * Math.Max(0, shown.Count - 1);
        foreach (var child in shown)
        {
            var length = child == _grows ? Math.Max(0, room - used) : Long(child);
            child.Arrange(_upright ? new(0, at, finalSize.Width, length) : new(at, 0, length, finalSize.Height));
            at += length + _gap;
        }
        return finalSize;
    }
}

/// <summary>Children on top of each other.</summary>
sealed partial class Pile : Grid;

/// <summary>Pieces that several drawn controls use.</summary>
static class Pieces
{
    /// <summary>The color of a meaning.</summary>
    public static string Ink(StatusKind kind) => kind == StatusKind.Neutral ? "Soft" : kind.ToString();
    /// <summary>The ground of a meaning.</summary>
    public static string Tint(StatusKind kind) => kind == StatusKind.Neutral ? "Well" : $"{kind}Tint";
    /// <summary>The icon of a meaning.</summary>
    public static string Icon(StatusKind kind) => kind switch { StatusKind.Ok => "check", StatusKind.Warn => "warning", StatusKind.Danger => "error", StatusKind.Info => "info", _ => "bell" };

    /// <summary>What stands between the tags of a control: a text in lines, or a control as it is.</summary>
    public static Element? Of(object? content, double size, string ink) => content switch
    {
        null or "" => null,
        Element element => element,
        _ => Tall(Ui.Text(content.ToString(), size, ink, wrap: true), size * 1.5),
    };

    public static TextBlock Tall(TextBlock text, double height) { Chrome.LineHeight(text, height); return text; }

    /// <summary>A plain square or line.</summary>
    public static Border Box(double width, double height, string? fill = null) => new Border { Width = width, Height = height }.Fill(fill);
    public static Border Rule(string ink) => new Border { Height = 1 }.Fill(ink);

    /// <summary>Several elements on top of each other.</summary>
    public static Grid Over(params Element[] layers)
    {
        var grid = new Grid();
        foreach (var layer in layers) grid.Children.Add(layer);
        return grid;
    }

    /// <summary>Elements beside each other in columns: 0 is as wide as its content, any other number a share of the rest.</summary>
    public static Grid Columns(params (double Share, Element Child)[] columns)
    {
        var grid = new Grid();
        foreach (var (share, child) in columns)
        {
            Grid.SetColumn(child, grid.ColumnDefinitions.Count);
            grid.ColumnDefinitions.Add(new() { Width = share == 0 ? GridLength.Auto : new(share, GridUnitType.Star) });
            grid.Children.Add(child);
        }
        return grid;
    }

    /// <summary>A small key with an icon that takes the color of what it stands in, such as the cross of a badge.</summary>
    public static Tap Key(string icon, string name, double size, Action click, double drawing = 12, string ink = "Soft")
    {
        var glyph = new Icon { Kind = icon, Size = drawing, HorizontalAlignment = HorizontalAlignment.Center }.Ink(ink);
        var key = new Tap(click) { Content = glyph, Width = size, Height = size, VerticalAlignment = VerticalAlignment.Center, Of = ink, Shade = tap => { if (tap.Over || tap.Down) tap.Fill("Alt"); else tap.Clear(); } };
        Chrome.Name(key, name);
        return key;
    }

    /// <summary>A word that does something, with a line below it.</summary>
    public static Tap Link(string text, string ink, Action click)
    {
        var line = Rule(ink);
        line.VerticalAlignment = VerticalAlignment.Bottom;
        var tap = new Tap(click) { Content = Over(Ui.Text(text, 12, ink, weight: 500), line), Height = 24, VerticalAlignment = VerticalAlignment.Center, Shade = tap => line.Opacity = tap.Over ? 1 : 0.4 };
        Chrome.Name(tap, text, tip: false);
        return tap;
    }

    public static string Capitals(string? text) => (text ?? "").ToUpper(System.Globalization.CultureInfo.CurrentCulture);

    /// <summary>A number that is the same for a name on every computer.</summary>
    public static uint Hash(string? name)
    {
        var hash = 2166136261u;
        foreach (var letter in name ?? "") hash = (hash ^ letter) * 16777619u;
        return hash ^ (hash >> 15);
    }
}

/// <summary>Something that moves for as long as it is on the screen. Out of sight it only looks now and then whether it is back.</summary>
sealed class Loop
{
    readonly Element _on;
    readonly Func<bool> _wanted;
    readonly Action<double> _step;
    bool _runs;

    /// <param name="on">The control.</param>
    /// <param name="wanted">Whether it should move.</param>
    /// <param name="step">Draws it at a time in milliseconds since the start. A time of -1 is at rest.</param>
    public Loop(Element on, Func<bool> wanted, Action<double> step)
    {
        (_on, _wanted, _step) = (on, wanted, step);
        Ui.OnLoad(on, Run);
    }

    /// <summary>Starts it, when it should move and does not.</summary>
    public void Run()
    {
        if (_runs) return;
        if (!_wanted() || Motion.IsReduced) { _step(-1); return; }
        _runs = true;
        Ui.Frames(_on, at =>
        {
            if (double.IsInfinity(at)) return _runs = false;
            if (!_wanted() || Motion.IsReduced) { _runs = false; _step(-1); return false; }
            if (Ui.IsShown(_on)) { _step(at); return true; }
            Ui.After(500, () => { if (!Ui.IsShown(_on)) return _runs; _runs = false; Run(); return false; });
            return false;
        });
    }
}
