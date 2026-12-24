using System;
using System.Collections.Generic;
using System.Globalization;
#if AVALONIA
using Avalonia.Media;
#elif WINUI
using Microsoft.UI.Xaml.Media;
using Windows.UI;
#else
using System.Windows.Media;
#endif

namespace Vaporsoft;

/// <summary>What a colour of a chrome is for. The same names as the --k-* variables of the web, in css/src/70-chrome.css.</summary>
internal enum Hue
{
    Bar, BarLine, Rule, Frame,
    Ink, Strong, On, Mute, Line, Hair,
    Clear, Cell, Hover, Press, Field, Select,
    Accent, Seal, SealInk, Dot, Tile,
    LoomOff, LoomOn,
}

/// <summary>
/// How a chrome looks: its sizes, its type and its colours. The web draws a part once and each chrome sets a few
/// variables; this is the same table for Avalonia, WPF and WinUI 3. A colour is the name of a token, a token and its
/// strength in percent, or a value that is the same in both themes. "" is none.
/// </summary>
internal sealed record ChromeLook
{
    // Sizes. A key of height NaN is as high as the bar.
    public double Height { get; init; } = 36;
    public double Before { get; init; }
    public double After { get; init; }
    public double Gap { get; init; }
    public double Key { get; init; } = 28;
    public double Wide { get; init; } = 28;
    public double Pad { get; init; } = 9;
    public double Icon { get; init; } = 14;
    public double Seal { get; init; } = 20;
    public double Kanji { get; init; } = 11;
    public double Caption { get; init; } = 46;
    public double CaptionHeight { get; init; } = double.NaN;
    public double CaptionGap { get; init; }

    // Type of the parts, and of the name of the app.
    public string Font { get; init; } = "Body";
    public double FontSize { get; init; } = 12;
    public double Track { get; init; }
    public string TitleFont { get; init; } = "Heading";
    public double TitleSize { get; init; } = 12;
    public double TitleTrack { get; init; } = 0.02;
    public bool Capitals { get; init; }

    /// <summary>What sets the chrome apart: cells split by hairlines, and keys that share one frame.</summary>
    public bool Cells { get; init; }
    public bool Joined { get; init; }
    public bool Upright { get; init; }
    /// <summary>Ink in both themes, so what an app puts in it takes the dark colours.</summary>
    public bool Dark { get; init; }

    // Colours of the window in use, and those that differ while it is not.
    public Dictionary<Hue, string> Use { get; init; } = [];
    public Dictionary<Hue, string> Quiet { get; init; } = [];

    static readonly Dictionary<Hue, string> InUse = new()
    {
        [Hue.Bar] = "Alt", [Hue.BarLine] = "Line", [Hue.Rule] = "CarmineFill", [Hue.Frame] = "LineStrong",
        [Hue.Ink] = "Soft", [Hue.Strong] = "Ink", [Hue.On] = "Carmine", [Hue.Mute] = "Mute", [Hue.Line] = "LineStrong", [Hue.Hair] = "Line",
        [Hue.Clear] = "", [Hue.Cell] = "", [Hue.Hover] = "Ink 8", [Hue.Press] = "Ink 14", [Hue.Field] = "Well", [Hue.Select] = "Ink 8",
        [Hue.Accent] = "CarmineFill", [Hue.Seal] = "Ink", [Hue.SealInk] = "Bg", [Hue.Dot] = "Carmine", [Hue.Tile] = "Bg",
        [Hue.LoomOff] = "LineStrong", [Hue.LoomOn] = "CarmineFill",
    };
    static readonly Dictionary<Hue, string> NotInUse = new()
    {
        [Hue.Bar] = "Bg", [Hue.Rule] = "LineStrong", [Hue.Frame] = "LineStrong", [Hue.Ink] = "Mute", [Hue.Strong] = "Mute", [Hue.On] = "Mute",
        [Hue.Accent] = "LineStrong", [Hue.Seal] = "LineStrong", [Hue.SealInk] = "Panel", [Hue.Dot] = "Mute", [Hue.LoomOn] = "Mute",
    };

    public string Of(Hue hue, bool active) =>
        !active && (Quiet.TryGetValue(hue, out var c) || !Dark && NotInUse.TryGetValue(hue, out c)) ? c : Use.TryGetValue(hue, out c) ? c : InUse[hue];

    static readonly Dictionary<Hue, string> Night = new()
    {
        [Hue.Bar] = "BrandInk", [Hue.BarLine] = "CarmineFill", [Hue.Rule] = "", [Hue.Ink] = "#B9B6B0", [Hue.Strong] = "BrandPaper", [Hue.On] = "Carmine200", [Hue.Mute] = "#8B8A86",
        [Hue.Line] = "#2C2D35", [Hue.Hair] = "#2C2D35", [Hue.Cell] = "#16171C", [Hue.Hover] = "#24252C", [Hue.Press] = "#2C2D35", [Hue.Field] = "#16171C", [Hue.Select] = "#24252C",
        [Hue.Seal] = "CarmineFill", [Hue.SealInk] = "BrandPaper", [Hue.Dot] = "BrandPaper", [Hue.Tile] = "BrandInk", [Hue.LoomOff] = "#33343D", [Hue.LoomOn] = "Carmine300",
    };
    static readonly Dictionary<Hue, string> NightQuiet = new()
    {
        [Hue.Bar] = "#1B1C21", [Hue.BarLine] = "#2C2D35", [Hue.Ink] = "#8B8A86", [Hue.Strong] = "#8B8A86", [Hue.On] = "#8B8A86", [Hue.Cell] = "#1B1C21",
        [Hue.Accent] = "#4A4B54", [Hue.Seal] = "#2C2D35", [Hue.SealInk] = "#8B8A86", [Hue.Dot] = "#8B8A86", [Hue.LoomOn] = "#8B8A86",
    };
    static Dictionary<Hue, string> With(Dictionary<Hue, string> from, params (Hue Hue, string Color)[] own)
    {
        var all = new Dictionary<Hue, string>(from);
        foreach (var (hue, color) in own) all[hue] = color;
        return all;
    }

    public static readonly ChromeLook
        Plate = new()
        {
            Key = double.NaN, Wide = 38, Pad = 12, Seal = 36, Kanji = 17, Cells = true, Joined = true,
            Use = new() { [Hue.Rule] = "", [Hue.Frame] = "CarmineFill", [Hue.Seal] = "BrandInk", [Hue.SealInk] = "BrandPaper", [Hue.Dot] = "CarmineFill" },
            Quiet = new() { [Hue.Rule] = "" },
        },
        Shoji = new()
        {
            Height = 52, After = 12, Gap = 10, Wide = 32, Pad = 10, Caption = 32, CaptionHeight = 28, TitleSize = 14, TitleTrack = 0, Joined = true,
            Use = new() { [Hue.Bar] = "Panel", [Hue.Cell] = "Panel", [Hue.Hover] = "Alt" },
        },
        Perch = new()
        {
            Height = 48, Before = 8, After = 8, Gap = 8, Key = 32, Wide = 32, Pad = 11, Seal = 24, Kanji = 13, Caption = 28, CaptionHeight = 28, CaptionGap = 4, TitleSize = 13,
            Use = new() { [Hue.Bar] = "Panel", [Hue.BarLine] = "", [Hue.Rule] = "", [Hue.Cell] = "Ink 6", [Hue.Hover] = "Ink 12", [Hue.Press] = "Ink 18", [Hue.Field] = "Ink 6" },
            Quiet = new() { [Hue.Rule] = "" },
        },
        Selvedge = new()
        {
            Key = double.NaN, Wide = 38, Pad = 11, Caption = 40, Font = "Mono", FontSize = 11, Track = 0.02, Joined = true,
            Use = new() { [Hue.Bar] = "Panel", [Hue.Rule] = "" },
            Quiet = new() { [Hue.Rule] = "" },
        },
        Studio = new()
        {
            Height = 42, Before = 14, After = 8, Gap = 10, Caption = 28, CaptionHeight = 28, CaptionGap = 1, Font = "Mono", FontSize = 11, Track = 0.06,
            TitleFont = "Display", TitleTrack = 0.24, Capitals = true, Dark = true, Use = Night, Quiet = NightQuiet,
        },
        Tool = new()
        {
            Height = 26, Before = 8, Gap = 5, Key = 20, Wide = 22, Pad = 6, Icon = 12, Seal = 14, Kanji = 8, Caption = 26, Font = "Mono", FontSize = 10, Track = 0.04,
            TitleFont = "Mono", TitleSize = 10, TitleTrack = 0.14, Capitals = true,
            Use = new() { [Hue.Bar] = "Well", [Hue.Rule] = "LineStrong" },
        },
        Spine = new()
        {
            Height = 46, Key = 40, Wide = 46, Icon = 16, Seal = 46, Kanji = 20, Upright = true, Font = "Mono", FontSize = 11, TitleFont = "Display", TitleSize = 11, TitleTrack = 0.26, Capitals = true, Dark = true,
            Use = With(Night, (Hue.Cell, ""), (Hue.Hover, "#1B1C22"), (Hue.Select, "#1B1C22"), (Hue.Seal, ""), (Hue.Hair, "#24252C")),
            Quiet = With(NightQuiet, (Hue.Cell, ""), (Hue.Seal, "")),
        };

    public static ChromeLook For(WindowLook look) => look switch
    {
        WindowLook.Shoji => Shoji,
        WindowLook.Perch => Perch,
        WindowLook.Selvedge => Selvedge,
        WindowLook.Studio => Studio,
        WindowLook.Tool => Tool,
        WindowLook.System => For(Natural),
        _ => Plate,
    };

    /// <summary>The chrome of the computer the app runs on.</summary>
    public static WindowLook Natural => OperatingSystem.IsMacOS() ? WindowLook.Shoji : OperatingSystem.IsWindows() ? WindowLook.Plate : WindowLook.Perch;
}

/// <summary>The skin of one bar: the look it has and a brush for each of its colours. The brushes stay, and only their colours change with the theme and the window.</summary>
internal sealed class ChromeSkin
{
    readonly SolidColorBrush[] _brushes = Array.ConvertAll(Enum.GetValues<Hue>(), _ => new SolidColorBrush());

    public ChromeLook Look { get; private set; } = ChromeLook.Plate;
    public bool Active { get; private set; } = true;
    public SolidColorBrush this[Hue hue] => _brushes[(int)hue];

    /// <summary>It never changes its look, so nobody has to listen, and it keeps nobody alive.</summary>
    public bool Still { get; init; }

    /// <summary>The look changed, or whether the window is in use: every part draws itself again.</summary>
    public event Action? Changed { add { if (!Still) _changed += value; } remove => _changed -= value; }
    Action? _changed;

    /// <param name="look">The look.</param>
    /// <param name="active">Whether the window is in use.</param>
    /// <param name="token">The colour of a token in the theme of the bar.</param>
    public void Dress(ChromeLook look, bool active, Func<string, Color> token)
    {
        var other = look != Look || active != Active;
        (Look, Active) = (look, active);
        for (var i = 0; i < _brushes.Length; i++) _brushes[i].Color = Read(look.Of((Hue)i, active), token);
        if (other) _changed?.Invoke();
    }

    internal static Color Read(string text, Func<string, Color> token)
    {
        if (text.Length == 0) return Color.FromArgb(0, 0, 0, 0);
        if (text[0] == '#') { var v = uint.Parse(text.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture); return Color.FromArgb(255, (byte)(v >> 16), (byte)(v >> 8), (byte)v); }
        var parts = text.Split(' ');
        var color = token(parts[0]);
        return parts.Length == 1 ? color : Color.FromArgb((byte)(255 * int.Parse(parts[1], CultureInfo.InvariantCulture) / 100), color.R, color.G, color.B);
    }
}
