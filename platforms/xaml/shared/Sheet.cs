#nullable enable

namespace Vaporsoft;

/// <summary>Gives a list that scrolls a height where there is none to fill, such as in a stack.</summary>
sealed partial class Room : Panel
{
    readonly Element _inside;
    readonly double _most;

    public Room(Element inside, double most) { (_inside, _most) = (inside, most); Children.Add(inside); }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        _inside.Measure(double.IsInfinity(availableSize.Height) ? new(availableSize.Width, _most) : availableSize);
        return _inside.DesiredSize;
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        _inside.Arrange(new(0, 0, finalSize.Width, finalSize.Height));
        return finalSize;
    }
}

/// <summary>Rows of one height, of which only those in view exist. A hundred thousand lines cost as much as forty.</summary>
sealed partial class Lines : Panel
{
    const int Beyond = 6;

    readonly double _height;
    readonly Func<int, Element> _make;
    readonly Dictionary<int, Element> _rows = [];
    int _count;
    double _width;

    /// <param name="height">The height of a row.</param>
    /// <param name="make">Makes the row with this index.</param>
    /// <param name="most">How many rows show at most where there is no height to fill.</param>
    public Lines(double height, Func<int, Element> make, int most = 24)
    {
        (_height, _make) = (height, make);
        Scroll = Ui.Scroll(this, sideways: true);
        View = new Room(Scroll, most * height);
        Ui.OnScroll(Scroll, () => { _ending &= !AtEnd; Show(); });
    }

    public ScrollViewer Scroll { get; }
    /// <summary>What stands in the control.</summary>
    public Element View { get; }

    /// <summary>Shows other rows.</summary>
    /// <param name="count">How many there are.</param>
    /// <param name="width">The widest of them.</param>
    public void Fill(int count, double width)
    {
        (_count, _width) = (count, width);
        _rows.Clear();
        Children.Clear();
        Show();
        InvalidateMeasure();
    }

    /// <summary>Rows were added at the end, and some may be gone from the start.</summary>
    public void Grow(int count, int gone, double width)
    {
        if (gone > 0) { Fill(count, width); return; }
        (_count, _width) = (count, Math.Max(width, _width));
        Show();
        InvalidateMeasure();
    }

    /// <summary>Draws a row again.</summary>
    public void Renew(int index)
    {
        if (!_rows.Remove(index, out var old)) return;
        Children.Remove(old);
        Children.Add(_rows[index] = _make(index));
    }

    // On the way to the last row, which takes a moment.
    bool _ending;
    bool AtEnd => Ui.View(Scroll) is var view && view.Y + view.Height >= _count * _height - _height;
    /// <summary>Whether the last row is in view, or will be.</summary>
    public bool IsAtEnd => _ending || AtEnd;
    public void ToEnd()
    {
        _ending = true;
        Ui.Later(this, () =>
        {
            // The new rows count once they have their place.
            Scroll.UpdateLayout();
            Ui.ScrollTo(Scroll, null, _count * _height);
            _ending = !AtEnd;
        });
    }

    /// <summary>Scrolls until a row is in view, with some rows around it.</summary>
    public void Reveal(int index, int around = 1)
    {
        var view = Ui.View(Scroll);
        var (top, bottom) = ((index - around) * _height, (index + 1 + around) * _height);
        if (top < view.Y) Ui.ScrollTo(Scroll, null, top);
        else if (bottom > view.Y + view.Height) Ui.ScrollTo(Scroll, null, bottom - view.Height);
    }

    /// <summary>Scrolls with the keys.</summary>
    public bool Keys(Stroke key)
    {
        if (key.Alt || key.Command) return false;
        var view = Ui.View(Scroll);
        double? y = key.Key switch { "Up" => view.Y - _height, "Down" => view.Y + _height, "PageUp" => view.Y - view.Height + _height, "PageDown" => view.Y + view.Height - _height, "Home" => 0, "End" => _count * _height, _ => null };
        double? x = key.Key switch { "Left" => view.X - 40, "Right" => view.X + 40, _ => null };
        if (x == null && y == null) return false;
        Ui.ScrollTo(Scroll, x, y);
        return true;
    }

    void Show()
    {
        var view = Ui.View(Scroll);
        var first = Math.Max(0, (int)(view.Y / _height) - Beyond);
        var last = Math.Min(_count - 1, (int)((view.Y + view.Height) / _height) + Beyond);
        foreach (var far in _rows.Keys.Where(i => i < first || i > last).ToArray()) { Children.Remove(_rows[far]); _rows.Remove(far); }
        for (var i = first; i <= last; i++) if (!_rows.ContainsKey(i)) Children.Add(_rows[i] = _make(i));
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        foreach (var row in _rows.Values) row.Measure(new(double.PositiveInfinity, _height));
        return new(_width, _count * _height);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (var (index, row) in _rows) row.Arrange(new(0, index * _height, finalSize.Width, _height));
        return finalSize;
    }
}

/// <summary>What the four windows with rows of code have in common.</summary>
static class CodeRows
{
    /// <summary>The height of a line, and the size of its letters.</summary>
    public const double Height = 22, Size = 13;

    /// <summary>The width of a letter of the code font.</summary>
    public static double Letter
    {
        get
        {
            if (field > 0) return field;
            var probe = Ui.Text(new string('0', 100), Size, font: "Mono");
            probe.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
            // The font comes with the theme, which is not there before the first window.
            return probe.DesiredSize.Width > 0 ? field = probe.DesiredSize.Width / 100 : Size * 0.62;
        }
    }

    // A tab is as wide as two letters. Letters of East Asia are twice as wide as the others.
    public static string Flat(string line) => line.Replace("\t", "  ", StringComparison.Ordinal);
    public static double WidthOf(string line) { double wide = 0; foreach (var letter in line) wide += letter >= '\u1100' ? 2 : 1; return wide * Letter; }
    public static string[] Split(string? text) => string.IsNullOrEmpty(text) ? [] : text.Replace("\r\n", "\n", StringComparison.Ordinal).TrimEnd('\n').Split('\n').Select(Flat).ToArray();

    /// <summary>The bar with three squares, a name and what stands at its end.</summary>
    public static Border Bar(TextBlock title, params Element?[] end)
    {
        var dots = Flex.Row(4, Dot(true), Dot(false), Dot(false));
        dots.VerticalAlignment = VerticalAlignment.Center;
        title.VerticalAlignment = VerticalAlignment.Center;
        Chrome.Trim(title);
        var row = Flex.Row(12, [dots, title, .. end]).Grow(title);
        row.Margin = new(12, 0, 8, 0);
        return new Border { Height = 38, Child = row }.Fill("CodeBar").Edge("Line", new(0, 0, 0, 1));
    }

    static Border Dot(bool first) => Pieces.Box(7, 7, first ? "Carmine" : null).Edge(first ? "Carmine" : "LineStrong", new(1));
    public static TextBlock Title() => Ui.Text("", 12, "Soft", "Mono", 500);

    /// <summary>A small key with a word in a bar.</summary>
    public static Tap Key(string? text, string? icon, string name, Action click)
    {
        var word = text == null ? null : Ui.Text(text, 11, "Soft", "Mono", 500);
        var glyph = icon == null ? null : new Icon { Kind = icon, Size = 14 }.Ink("Soft");
        foreach (var part in new Element?[] { word, glyph }) if (part != null) part.VerticalAlignment = VerticalAlignment.Center;
        var tap = new Tap(click)
        {
            Content = Flex.Row(6, glyph?.Quiet(), word?.Quiet()), Height = 28, Padding = new(text == null ? 7 : 10, 0, text == null ? 7 : 10, 0), VerticalAlignment = VerticalAlignment.Center,
            Shade = key => key.Fill(key.Over ? "Panel" : null).Edge(key.Over ? "LineStrong" : "CodeBar", new(1)),
        };
        Chrome.Name(tap, name, tip: text == null);
        return tap;
    }

    /// <summary>A key that copies, and says so for a moment.</summary>
    public static Tap Copy(Func<string> text)
    {
        Tap? key = null;
        Action? stop = null;
        key = Key("Copy", "copy", "Copy", async () =>
        {
            if (!await Ui.CopyText(key!, text())) return;
            Say("Copied", "check", "Ok");
            stop?.Invoke();
            stop = Ui.After(1600, () => { Say("Copy", "copy", "Soft"); return false; });
        });
        void Say(string word, string icon, string ink)
        {
            var parts = (Flex)key!.Content!;
            ((Icon)parts.Children[0]!).Kind = icon;
            ((Icon)parts.Children[0]!).Ink(ink);
            ((TextBlock)parts.Children[1]!).Text = word;
            ((TextBlock)parts.Children[1]!).Ink(ink);
            Chrome.Name(key, word, tip: false);
        }
        Ui.Speaks(key);
        return key;
    }

    public static TextBlock Text(string? text, string ink = "CodeInk")
    {
        var block = Ui.Text(text, Size, ink, "Mono");
        block.VerticalAlignment = VerticalAlignment.Center;
        return block;
    }

    /// <summary>A number before a line.</summary>
    public static TextBlock Number(int? number, double width)
    {
        var block = Text(number?.ToString(System.Globalization.CultureInfo.InvariantCulture), "CodeComment").Quiet();
        (block.Width, block.Opacity, block.TextAlignment) = (width, 0.7, TextAlignment.Right);
        return block;
    }

    /// <summary>The ground of a row, and the line at its left edge.</summary>
    public static Element Row(Element content, string? ground = null, string? edge = null)
    {
        content.HorizontalAlignment = HorizontalAlignment.Left;
        var box = new Border { Child = content }.Fill(ground);
        return edge == null ? box : Pieces.Over(box, new Border { Width = 2, HorizontalAlignment = HorizontalAlignment.Left }.Fill(edge));
    }
}
