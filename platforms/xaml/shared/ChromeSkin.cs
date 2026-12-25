using System;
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

/// <summary>What a colour in the frame of a window is for. Every one is a token, so the frame follows the theme.</summary>
internal enum Hue
{
    /// <summary>The grounds: the page, the frame round it, what lies on either, and a field to type in.</summary>
    Page, Frame, Sheet, Well,
    /// <summary>What is written: quiet, in full, in carmine, and beside the rest.</summary>
    Ink, Strong, On, Mute,
    /// <summary>The lines: round a thing, between two things, and round the window.</summary>
    Line, Hair, Edge,
    /// <summary>Over a ground while the pointer is on it, or presses it.</summary>
    Hover, Press,
    /// <summary>Carmine as a ground, and what stands on it.</summary>
    Accent, OnAccent,
    /// <summary>Ink as a ground, and what stands on it.</summary>
    Plate, OnPlate,
    /// <summary>Nothing.</summary>
    None,
}

/// <summary>
/// The skin of one window: a brush for each of its colours. The brushes stay, and only their colours change with the
/// theme and with whether the window is in use. Not in use, all of its marks go grey.
/// </summary>
internal sealed class ChromeSkin
{
    // The name of a token, or a token and its strength in percent.
    static string Token(Hue hue, bool active) => hue switch
    {
        Hue.Page => "Bg", Hue.Frame => "Alt", Hue.Sheet => "Panel", Hue.Well => "Well",
        Hue.Mute => "Mute", Hue.Line => "LineStrong", Hue.Hair => "Line", Hue.Edge => active ? "LineStrong" : "Line",
        Hue.Hover => "Ink 8", Hue.Press => "Ink 14", Hue.OnPlate => "Bg", Hue.None => "",
        _ when !active => hue == Hue.OnAccent ? "Bg" : "Mute",
        Hue.Ink => "Soft", Hue.Strong or Hue.Plate => "Ink", Hue.On => "Carmine", Hue.Accent => "CarmineFill", _ => "OnCarmine",
    };

    readonly SolidColorBrush[] _brushes = Array.ConvertAll(Enum.GetValues<Hue>(), _ => new SolidColorBrush());

    public ChromeLook Look { get; private set; } = ChromeLook.Tray;
    public bool Active { get; private set; } = true;
    public SolidColorBrush this[Hue hue] => _brushes[(int)hue];

    /// <summary>It never changes its look, so nobody has to listen, and it keeps nobody alive.</summary>
    public bool Still { get; init; }

    /// <summary>The look changed, or whether the window is in use: every part draws itself again.</summary>
    public event Action? Changed { add { if (!Still) _changed += value; } remove => _changed -= value; }
    Action? _changed;

    /// <param name="look">The look.</param>
    /// <param name="active">Whether the window is in use.</param>
    /// <param name="token">The colour of a token in the theme of the window.</param>
    public void Dress(ChromeLook look, bool active, Func<string, Color> token)
    {
        var other = look != Look || active != Active;
        (Look, Active) = (look, active);
        for (var i = 0; i < _brushes.Length; i++) _brushes[i].Color = Read(Token((Hue)i, active), token);
        if (other) _changed?.Invoke();
    }

    static Color Read(string text, Func<string, Color> token)
    {
        if (text.Length == 0) return Color.FromArgb(0, 0, 0, 0);
        var parts = text.Split(' ');
        var color = token(parts[0]);
        return parts.Length == 1 ? color : Color.FromArgb((byte)(255 * int.Parse(parts[1], CultureInfo.InvariantCulture) / 100), color.R, color.G, color.B);
    }
}
