using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Media;
using Avalonia.Styling;

namespace Vaporsoft;

/// <summary>
/// The names of the icons, for a picker or a check in a test:
/// <c>Assert.True(Icons.Exists("search"))</c>.
/// </summary>
/// <remarks>The drawings are one small compressed file. An icon is read from it the first time it is shown.</remarks>
public static class Icons
{
    // A name as an app writes it has a prefix for every set but the glyphs; the keys in the file have the prefix of the web.
    static readonly (string Name, string Key)[] Sets = [("file/", "File."), ("folder/", "Folder."), ("place/", "Place."), ("app/", "App."), ("", "Glyph.")];

    static readonly Lazy<Dictionary<string, string>> Lines = new(Read);
    static readonly Dictionary<string, Drawing?> Drawings = [];
    static string[]? _names;

    /// <summary>The names of all icons, in alphabetical order.</summary>
    public static IReadOnlyList<string> Names => _names ??= [.. Lines.Value.Keys.Where(k => k[0] != '?').Select(NameOf).Where(n => n != null).Select(n => n!).Distinct().Order(StringComparer.Ordinal)];

    /// <summary>Whether there is an icon with this name.</summary>
    public static bool Exists(string name) => Lines.Value.ContainsKey(KeyOf(name));

    /// <summary>
    /// Adds an icon of your own, once, when the app starts: <c>Icons.Add("dice", "M4 4h16v16h-16Z")</c>. After that
    /// it works by its name like all others, in the colour of the text around it.
    /// </summary>
    /// <param name="name">Its name, in small letters and dashes. A name that is taken is refused.</param>
    /// <param name="lines">The lines, as SVG path data on a grid of 24 by 24. Keep 2 free on every side.</param>
    /// <param name="fill">Areas that are filled, on the same grid.</param>
    public static void Add(string name, string? lines, string? fill = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (Exists(name)) throw new ArgumentException($"There is an icon named \"{name}\" already.", nameof(name));
        // The same drawing with the stroke of each size, as the icons of the package have.
        foreach (var (size, width) in new[] { ("", "1.5"), ("-16", "2") })
        {
            var shapes = new[] { lines == null ? null : $";c;{width};S;;;;;{lines}", fill == null ? null : $"c;;;;;;;;{fill}" }.Where(s => s != null).ToArray();
            if (shapes.Length == 0) throw new ArgumentException("An icon needs lines or a fill.", nameof(lines));
            var line = $"{KeyOf(name)}{size}\t24 24\t{string.Join('|', shapes)}";
            _ = Drawing.Parse(line); // wrong path data fails here, not when it is shown
            Lines.Value[KeyOf(name) + size] = line;
        }
        _names = null;
    }

    /// <summary>
    /// The icons for a word, the best first: <c>Search("network")</c> gives ethernet-port, wifi and router.
    /// It looks at the words people use for an icon and at the names.
    /// </summary>
    public static IReadOnlyList<string> Search(string word)
    {
        word = word.Trim().ToLowerInvariant().Replace(' ', '-').Replace('_', '-');
        if (word.Length == 0) return [];
        var known = Lines.Value.TryGetValue("?" + word, out var line) ? line[(word.Length + 2)..].Split(' ') : [];
        return [.. Names.Where(n => n == word).Concat(known).Concat(Names.Where(n => n.Contains(word)).OrderBy(n => n.Length)).Distinct()];
    }

    /// <summary>The icon that was most likely meant by a name that does not exist.</summary>
    public static string Closest(string name)
    {
        var plain = name.ToLowerInvariant().Replace('_', '-');
        if (Names.MinBy(n => Distance(plain, n)) is { } near && Distance(plain, near) <= 2 && plain.Length > 4) return near;
        return Search(name) is [var best, ..] ? best : Names.MinBy(n => Distance(plain, n))!;
    }

    static Dictionary<string, string> Read()
    {
        using var file = typeof(Icons).Assembly.GetManifestResourceStream("Vaporsoft.icons.bin")!;
        using var text = new StreamReader(new DeflateStream(file, CompressionMode.Decompress));
        var lines = new Dictionary<string, string>(1400);
        while (text.ReadLine() is { } line)
        {
            var tab = line.IndexOf('\t');
            lines[line[..tab]] = line;
        }
        return lines;
    }

    static string KeyOf(string name)
    {
        var (prefix, key) = Sets.First(s => name.StartsWith(s.Name, StringComparison.Ordinal));
        return key + name[prefix.Length..];
    }

    // null for the drawings of other sizes and for the dark theme.
    static string? NameOf(string key)
    {
        var (name, prefix) = Sets.First(s => key.StartsWith(s.Key, StringComparison.Ordinal));
        if (key.EndsWith("@dark", StringComparison.Ordinal)) return null;
        var dash = key.LastIndexOf('-');
        if (dash > 0 && int.TryParse(key.AsSpan(dash + 1), out _) && Lines.Value.ContainsKey(key[..dash])) return null;
        return name + key[prefix.Length..];
    }

    /// <summary>The drawing of a name for a size: the one made for small sizes when there is one.</summary>
    internal static Drawing? Find(string name, double size, bool dark)
    {
        var key = KeyOf(name);
        foreach (var small in (ReadOnlySpan<int>)[16, 20, 24, 32, 48])
            if (size <= small * 1.25 && Lines.Value.ContainsKey($"{key}-{small}"))
                return Load($"{key}-{small}", dark);
        return Load(key, dark);
    }

    internal static Drawing? Load(string key, bool dark)
    {
        if (dark && Lines.Value.ContainsKey(key + "@dark")) key += "@dark";
        if (!Drawings.TryGetValue(key, out var drawing))
            Drawings[key] = drawing = Lines.Value.TryGetValue(key, out var line) ? Drawing.Parse(line) : null;
        return drawing;
    }

    static int Distance(string a, string b)
    {
        var row = Enumerable.Range(0, b.Length + 1).ToArray();
        for (var i = 1; i <= a.Length; i++)
        {
            var (corner, _) = (row[0], row[0] = i);
            for (var j = 1; j <= b.Length; j++)
                (corner, row[j]) = (row[j], Math.Min(Math.Min(row[j], row[j - 1]) + 1, corner + (a[i - 1] == b[j - 1] ? 0 : 1)));
        }
        return row[^1];
    }

    /// <summary>One icon at one size. The format is described in scripts/xaml/icon-data.mjs.</summary>
    internal sealed class Drawing(double width, double height, Shape[] shapes)
    {
        public double Width => width;
        public double Height => height;
        public Shape[] Shapes => shapes;

        public static Drawing Parse(string line)
        {
            var parts = line.Split('\t');
            var size = parts[1].Split(' ');
            return new(Number(size[0], 24), Number(size[1], 24), [.. parts[2].Split('|').Select(Shape.Parse)]);
        }
    }

    internal static double Number(string text, double otherwise) => text.Length == 0 ? otherwise : double.Parse(text, CultureInfo.InvariantCulture);

    internal sealed class Shape
    {
        // null is the colour of the text around the icon.
        (bool Drawn, IBrush? Light, IBrush? Dark) _fill, _stroke;
        double _width, _miter;
        PenLineCap _cap;
        PenLineJoin _join;
        Pen? _pen;

        public required Geometry Geometry { get; init; }
        public double Opacity { get; private init; }
        public Avalonia.Rect? Clip { get; private init; }

        public static Shape Parse(string text)
        {
            var f = text.Split(';', 9);
            return new()
            {
                _fill = Colours(f[0]),
                _stroke = Colours(f[1]),
                _width = Number(f[2], 1),
                _cap = f[3] switch { "S" => PenLineCap.Square, "R" => PenLineCap.Round, _ => PenLineCap.Flat },
                _join = f[4] switch { "R" => PenLineJoin.Round, "B" => PenLineJoin.Bevel, _ => PenLineJoin.Miter },
                _miter = Number(f[5], 4),
                Opacity = Number(f[6], 1),
                Clip = f[7].Length == 0 ? null : Avalonia.Rect.Parse(f[7]),
                Geometry = Geometry.Parse(f[8]),
            };
        }

        static (bool, IBrush?, IBrush?) Colours(string text)
        {
            if (text.Length == 0) return default;
            var themes = text.Split('/');
            return (true, Colour(themes[0]), Colour(themes[^1]));
        }

        static IBrush? Colour(string text) => text == "c" ? null : new Avalonia.Media.Immutable.ImmutableSolidColorBrush(Color.Parse(text));

        public IBrush? Fill(IBrush? text, bool dark) => _fill.Drawn ? (dark ? _fill.Dark : _fill.Light) ?? text : null;

        public IPen? Stroke(IBrush? text, bool dark)
        {
            if (!_stroke.Drawn) return null;
            var brush = (dark ? _stroke.Dark : _stroke.Light) ?? text;
            if (_pen == null || !ReferenceEquals(_pen.Brush, brush))
                _pen = new Pen(brush, _width, null, _cap, _join, _miter);
            return _pen;
        }

        public bool IsFill => _fill.Drawn && !_stroke.Drawn;
        public bool IsStroke => _stroke.Drawn;
    }
}

/// <summary>
/// Answers the resource keys of the icons (<c>Vs.Glyph.search</c>, <c>Vs.File.pdf-32</c>) when one is asked for,
/// so an app can merge all of them and pays for those it shows.
/// </summary>
/// <remarks>
/// A key gives a ControlTemplate for a ContentControl. <c>Vs.Glyph.search.Stroke</c> and <c>.Fill</c> give the
/// lines and the areas as a Geometry, for a PathIcon or a drawing of your own. In new markup use <see cref="Icon"/>.
/// </remarks>
public sealed class IconResources : ResourceProvider
{
    readonly Dictionary<string, object?> _made = [];

    /// <inheritdoc/>
    public override bool HasResources => true;

    /// <inheritdoc/>
    public override bool TryGetResource(object key, ThemeVariant? theme, out object? value)
    {
        value = null;
        if (key is not string name || !name.StartsWith("Vs.", StringComparison.Ordinal)) return false;
        if (!_made.TryGetValue(name, out value)) _made[name] = value = Make(name[3..]);
        return value != null;
    }

    static object? Make(string key)
    {
        if (Icons.Load(key, false) != null)
            return new FuncControlTemplate<ContentControl>((_, _) => new Icon { Key = key, Size = double.NaN });
        var dot = key.LastIndexOf('.');
        if (dot < 0 || key[(dot + 1)..] is not ("Stroke" or "Fill") || Icons.Load(key[..dot], false) is not { } drawing) return null;
        var shapes = drawing.Shapes.Where(s => key.EndsWith("Stroke", StringComparison.Ordinal) ? s.IsStroke : s.IsFill).ToArray();
        if (shapes.Length == 0) return null;
        if (shapes.Length == 1) return shapes[0].Geometry;
        var all = new GeometryGroup { FillRule = FillRule.NonZero };
        foreach (var s in shapes) all.Children.Add(s.Geometry);
        return all;
    }
}
