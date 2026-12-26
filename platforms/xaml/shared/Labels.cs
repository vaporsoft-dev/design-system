#nullable enable
using System.Globalization;

namespace Vaporsoft;

// The labels: a badge, a tag and a person.

public partial class Badge
{
    readonly Border _box = new() { Height = 20, HorizontalAlignment = HorizontalAlignment.Left }, _tint = new(), _bar = new() { Width = 2 }, _plate = new() { Width = 20 };
    readonly TextBlock _sign = Ui.Text("", 12, "Bg", "Kanji", 700), _text = Ui.Text("", 10, "Soft", "Mono", 600, 0.1);
    readonly Icon _icon = new() { Size = 12 };
    Tap? _cross;

    /// <summary>The cross was pressed. The app takes the badge away.</summary>
    public event EventHandler? Removed;

    private protected override Element Build()
    {
        Ui.Rounded(_box, 2);
        _sign.HorizontalAlignment = HorizontalAlignment.Center;
        _plate.Child = _sign.Quiet();
        var inner = Flex.Row(6, _icon, _text);
        inner.Margin = new(8, 0, 8, 0);
        _cross = Pieces.Key("close", "Remove", 14, () => Removed?.Invoke(this, EventArgs.Empty), 10);
        _cross.Margin = new(-4, 0, 4, 0);
        _box.Child = Pieces.Over(_tint, Flex.Row(0, _bar, _plate, inner, _cross));
        Ui.Role(this, Role.Text);
        return _box;
    }

    private protected override void Redraw()
    {
        var plain = Kind == BadgeKind.Neutral;
        var ink = Kind switch { BadgeKind.Neutral => "Soft", BadgeKind.Brand => "Carmine", _ => Kind.ToString() };
        var full = Kind switch { BadgeKind.Neutral => "Chart6", BadgeKind.Brand => "CarmineFill", _ => ink };
        var on = Kind == BadgeKind.Brand ? "OnCarmine" : "Bg";
        var solid = Look == BadgeLook.Solid;
        (_text.Text, _icon.Kind) = (Pieces.Capitals(Text), Icon);
        _sign.Text = Kanji ?? Kind switch { BadgeKind.Ok => "安", BadgeKind.Warn => "試", BadgeKind.Danger => "誤", BadgeKind.Info => "予", BadgeKind.Brand => "版", _ => "稿" };
        Chrome.Show(_icon, !string.IsNullOrEmpty(Icon));
        Chrome.Show(_bar, Look == BadgeLook.Edge);
        Chrome.Show(_plate, Look == BadgeLook.Kanji);
        Chrome.Show(_cross!, CanRemove);
        _bar.Fill(ink);
        _plate.Fill(plain ? "Ink" : full);
        _sign.Ink(plain ? "Bg" : on);
        _tint.Fill(solid ? full : Look switch { BadgeLook.Outline => null, BadgeLook.Edge => "Well", _ => plain ? "Well" : Kind == BadgeKind.Brand ? "CarmineTint" : $"{Kind}Tint" });
        _box.Edge(Look switch { BadgeLook.Outline or BadgeLook.Kanji => plain ? "LineStrong" : ink, BadgeLook.Edge => "Line", _ => "Line" }, new(Look is BadgeLook.Soft or BadgeLook.Solid ? 0 : 1));
        foreach (var part in new Element[] { _text, _icon, (Element)_cross!.Content! }) part.Ink(solid ? on : Look == BadgeLook.Edge ? "Ink" : ink);
        Say(Text);
        Chrome.Name(_cross, $"Remove {Text}");
    }
}

public partial class TagChip
{
    readonly Border _box = new() { Height = 24, HorizontalAlignment = HorizontalAlignment.Left }, _bar = new() { Width = 2 };
    readonly TextBlock _hash = Ui.Text("#", 12, "Mute", "Mono"), _text = Ui.Text("", 12, "Soft");
    Tap? _word, _cross;

    /// <summary>The cross was pressed. The app takes the tag away.</summary>
    public event EventHandler? Removed;

    partial void Set(Prop property) { if (property == CanSwitchProperty) Rebuild(); }

    private protected override Element Build()
    {
        Ui.Rounded(_box, 2);
        (_hash.Parent as Flex)?.Children.Clear();
        var words = Flex.Row(6, _hash.Quiet(), _text);
        words.Margin = new(8, 0, 8, 0);
        _word = CanSwitch ? new Tap(() => Chrome.Set(this, IsOnProperty, !IsOn)) { Content = words, Shade = _ => Refresh() } : null;
        _cross = Pieces.Key("close", "Remove", 16, () => Removed?.Invoke(this, EventArgs.Empty), 10);
        _cross.Margin = new(-4, 0, 4, 0);
        _box.Child = Flex.Row(0, _bar, _word ?? (Element)words, _cross);
        Ui.Role(this, CanSwitch ? Role.Group : Role.Text);
        return _box;
    }

    private protected override void Redraw()
    {
        var over = _word?.Over == true;
        var ink = IsOn ? "Carmine" : over ? "Ink" : "Soft";
        _text.Text = Text ?? "";
        _text.Ink(ink);
        _hash.Ink(IsOn || Look == TagLook.Bare ? "Carmine" : "Mute");
        Chrome.Show(_hash, ShowHash && Look != TagLook.Edge);
        Chrome.Show(_bar, Look == TagLook.Edge);
        Chrome.Show(_cross!, CanRemove);
        _bar.Fill(IsOn ? "Carmine" : over ? "Ink" : "LineStrong");
        _box.Fill(Look is TagLook.Bare or TagLook.Outline ? null : IsOn ? "CarmineTint" : Look == TagLook.Edge ? "Well" : "Alt");
        var line = Look switch { TagLook.Edge => over ? "LineStrong" : "Line", _ when IsOn => "Carmine", TagLook.Outline => over ? "Ink" : "LineStrong", _ => over ? "LineStrong" : "Line" };
        _box.Edge(line, Look == TagLook.Bare ? new(0, 0, 0, IsOn ? 2 : 0) : new(1));
        ((Icon)_cross!.Content!).Ink(ink);
        Say(Text);
        Chrome.Name(_cross, $"Remove {Text}");
        if (_word != null) Chrome.Name(_word, IsOn ? $"{Text}, on" : $"{Text}, off", tip: false);
    }
}

public partial class Avatar
{
    static readonly string[] Hues = ["Ink", "CarmineFill", "Chart2", "Chart3", "Chart5", "Chart6"];

    private protected override Element Build() => new Grid();

    // It has few pieces, and most of its properties change all of them.
    private protected override void Redraw()
    {
        var s = Size;
        (Width, Height) = (s, s);
        var name = (Person ?? "").Trim();
        var letters = Initials ?? Letters(name);
        var sign = letters.Length > 0 && letters[0] > '\u2E80';
        var loom = Picture == null && Look == AvatarLook.Loom && name.Length > 0;
        var hue = Tint == AvatarTint.Auto ? sign ? 0 : (int)(Pieces.Hash(name) % 6) : (int)Tint - 1;
        var strong = hue < 2;
        var ground = new Border().Fill(loom ? "Panel" : letters.Length == 0 ? "Bg" : strong ? Hues[hue] : "Panel");
        var layers = new List<Element> { ground };
        if (Picture != null)
        {
            var picture = Ui.Image(Picture);
            picture.Quiet();
            layers.Add(picture);
        }
        else if (loom) layers.AddRange(Woven(name, s));
        else if (letters.Length == 0) layers.Add(new Icon { Kind = "user", Size = Math.Round(s * 0.45), HorizontalAlignment = HorizontalAlignment.Center }.Ink("Mute"));
        else
        {
            if (!strong) layers.Add(new Border { Opacity = 0.14 }.Fill(Hues[hue]));
            var text = Ui.Text(letters, sign ? s * 0.45 : s * 0.38, hue == 1 ? "OnCarmine" : strong ? "Bg" : Hues[hue], sign ? "Kanji" : "Heading", sign ? 700 : 500, 0.02);
            text.HorizontalAlignment = HorizontalAlignment.Center;
            layers.Add(text.Quiet());
            if (sign) layers.Add(new Border { Width = Math.Max(2, s * 0.08), Height = Math.Max(2, s * 0.08), Margin = new(0, 3, 3, 0), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top }.Fill("Carmine"));
        }
        if (Picture == null && !strong || loom || letters.Length == 0) layers.Add(new Border { Opacity = loom || letters.Length == 0 ? 1 : 0.12 }.Edge(loom || letters.Length == 0 ? "LineStrong" : "Ink", new(1)));
        if (Presence != Presence.None)
        {
            var at = Math.Max(6, Math.Round(s * 0.22));
            // The room around it cuts a notch out of the picture.
            var mark = new Border { Width = at + 2, Height = at + 2, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom }.Edge("Bg", new(2, 2, 0, 0));
            mark.Child = Presence == Presence.Offline ? new Border().Fill("Bg").Edge("Mute", new(1.5)) : new Border().Fill(Presence switch { Presence.Online => "Ok", Presence.Away => "Warn", _ => "Carmine" });
            layers.Add(mark);
        }
        if (IsLive) layers.Add(new Border { Margin = new(-5) }.Edge("Carmine", new(2)));
        var grid = (Grid)Drawing!;
        grid.Children.Clear();
        foreach (var layer in layers) grid.Children.Add(layer);
        Ui.Role(this, Role.Image);
        var there = Presence == Presence.None ? null : Presence.ToString().ToLowerInvariant();
        Say(name.Length > 0 ? name : letters, there, IsLive ? "speaking" : null);
    }

    static string Letters(string name)
    {
        var words = name.TrimStart('@').Split([' ', '-', '_', '.'], StringSplitOptions.RemoveEmptyEntries);
        return (words.Length switch { 0 => "", 1 => new StringInfo(words[0]).SubstringByTextElements(0, 1), _ => string.Concat(words[0].AsSpan(0, 1), words[^1].AsSpan(0, 1)) }).ToUpper(CultureInfo.CurrentCulture);
    }

    // Three by three squares: the sides mirror each other, and one in the middle is carmine.
    static IEnumerable<Element> Woven(string name, double size)
    {
        var hash = Pieces.Hash(name);
        double inset = Math.Round(size * 0.16), gap = Math.Max(1, Math.Round(size * 0.06)), cell = Math.Max(1, Math.Floor((size - 2 * inset - 2 * gap) / 3)), first = Math.Round((size - 3 * cell - 2 * gap) / 2);
        var lit = (int)(hash % 3);
        for (var row = 0; row < 3; row++)
            for (var column = 0; column < 3; column++)
            {
                var middle = column == 1;
                var on = middle ? row == lit || (hash >> (8 + row) & 1) == 1 : row == (int)(hash >> 5) % 3 || (hash >> (12 + row) & 1) == 1;
                if (!on) continue;
                yield return new Border { Width = cell, Height = cell, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new(first + column * (cell + gap), first + row * (cell + gap), 0, 0) }.Fill(middle && row == lit ? "Carmine" : "Ink");
            }
    }
}
