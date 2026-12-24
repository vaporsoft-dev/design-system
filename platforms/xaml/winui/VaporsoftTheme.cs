using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace Vaporsoft;

/// <summary>
/// The whole design system in one line. In App.xaml:
/// <code>&lt;Application.Resources&gt;&lt;vs:VaporsoftTheme/&gt;&lt;/Application.Resources&gt;</code>
/// with <c>xmlns:vs="using:Vaporsoft"</c>. It holds the resources of WinUI, the colours, text styles, icons, control
/// styles and window chrome. Set <see cref="Choice"/> at any time to change the theme of the running app.
/// </summary>
public sealed partial class VaporsoftTheme : ResourceDictionary
{
    // The brushes behind the controls of WinUI, and the colour each gets. A control without a look of its own here
    // keeps the look of WinUI in these colours.
    static readonly (string Token, double Opacity, string[] Brushes)[] Fluent =
    [
        ("Ink", 1, ["TextFillColorPrimaryBrush", "SystemControlForegroundBaseHighBrush", "SystemControlHighlightAltBaseHighBrush", "SystemControlPageTextBaseHighBrush", "ControlStrongFillColorDefaultBrush"]),
        ("Soft", 1, ["TextFillColorSecondaryBrush", "SystemControlForegroundBaseMediumHighBrush", "SystemControlForegroundBaseMediumBrush"]),
        ("Mute", 1, ["TextFillColorTertiaryBrush", "SystemControlPageTextBaseMediumBrush"]),
        ("Ink", 0.4, ["TextFillColorDisabledBrush", "SystemControlDisabledBaseMediumLowBrush", "ControlStrongFillColorDisabledBrush"]),
        ("OnCarmine", 1, ["TextOnAccentFillColorPrimaryBrush", "TextOnAccentFillColorSecondaryBrush", "TextOnAccentFillColorDisabledBrush"]),
        ("CarmineFill", 1, ["AccentFillColorDefaultBrush", "SystemControlHighlightAccentBrush", "SystemControlBackgroundAccentBrush", "SystemControlForegroundAccentBrush"]),
        ("CarmineFill", 0.9, ["AccentFillColorSecondaryBrush"]),
        ("CarmineFill", 0.8, ["AccentFillColorTertiaryBrush"]),
        ("CarmineFill", 0.4, ["AccentFillColorDisabledBrush"]),
        ("Carmine", 1, ["AccentTextFillColorPrimaryBrush", "AccentTextFillColorSecondaryBrush", "AccentTextFillColorTertiaryBrush", "SystemControlHyperlinkTextBrush"]),
        ("CarmineTint", 1, ["AccentFillColorSelectedTextBackgroundBrush"]),
        ("Panel", 1, ["ControlFillColorDefaultBrush", "ControlSolidFillColorDefaultBrush", "SolidBackgroundFillColorTertiaryBrush", "CardBackgroundFillColorDefaultBrush", "SystemControlBackgroundChromeMediumLowBrush"]),
        ("Alt", 1, ["ControlFillColorSecondaryBrush", "SubtleFillColorSecondaryBrush", "CardBackgroundFillColorSecondaryBrush", "SolidBackgroundFillColorSecondaryBrush", "SystemControlHighlightListLowBrush"]),
        ("Well", 1, ["ControlFillColorTertiaryBrush", "SubtleFillColorTertiaryBrush", "ControlFillColorDisabledBrush", "ControlAltFillColorSecondaryBrush", "ControlAltFillColorTertiaryBrush", "ControlAltFillColorQuarternaryBrush", "SystemControlHighlightListMediumBrush"]),
        ("Bg", 1, ["SolidBackgroundFillColorBaseBrush", "ApplicationPageBackgroundThemeBrush"]),
        ("Well", 1, ["ControlFillColorInputActiveBrush"]),
        ("LineStrong", 1, ["ControlStrokeColorDefaultBrush", "ControlStrongStrokeColorDefaultBrush", "CardStrokeColorDefaultBrush", "SurfaceStrokeColorFlyoutBrush", "SurfaceStrokeColorDefaultBrush"]),
        ("Line", 1, ["DividerStrokeColorDefaultBrush", "ControlStrongStrokeColorDisabledBrush"]),
        ("Focus", 1, ["FocusStrokeColorOuterBrush", "SystemControlFocusVisualPrimaryBrush"]),
        ("Ok", 1, ["SystemFillColorSuccessBrush"]),
        ("Warn", 1, ["SystemFillColorCautionBrush"]),
        ("Danger", 1, ["SystemFillColorCriticalBrush"]),
    ];

    static readonly List<WeakReference<Window>> Windows = [];

    readonly ResourceDictionary _colors = File("Theme"), _glyphs = File("Glyphs"), _own = new(), _light = File("Icons.Light"), _dark = File("Icons.Dark");
    ThemeChoice _choice;

    /// <summary>Makes the dictionary, in the theme of the computer.</summary>
    public VaporsoftTheme()
    {
        var fluent = new XamlControlsResources();
        MergedDictionaries.Add(fluent);
        Recolour(fluent, "Light");
        Recolour(fluent, "Default");
        MergedDictionaries.Add(_colors);
        MergedDictionaries.Add(File("Tokens"));
        MergedDictionaries.Add(_glyphs);
        MergedDictionaries.Add(_own);
        MergedDictionaries.Add(new ResourceDictionary { ThemeDictionaries = { ["Light"] = _light, ["Default"] = _dark } });
        foreach (var name in new[] { "Controls", "Base" }) MergedDictionaries.Add(File(name));
    }

    /// <summary>Light, dark or the theme of the computer, which is the default. It reaches every <see cref="AppWindow"/>, and other windows given to <see cref="Follow"/>.</summary>
    public ThemeChoice Choice
    {
        get => _choice;
        set
        {
            _choice = value;
            foreach (var open in Windows.ToArray())
                if (open.TryGetTarget(out var window)) Dress(window);
                else Windows.Remove(open);
            Recoloured?.Invoke();
        }
    }

    /// <summary>The colours of the app changed.</summary>
    internal static event Action? Recoloured;
    /// <summary>The windows of the app that follow its theme.</summary>
    internal static IEnumerable<Window> Open => Windows.ToArray().Select(w => w.TryGetTarget(out var window) ? window : null).OfType<Window>();
    /// <summary>The theme of the app itself, for what is in no window yet.</summary>
    internal static ElementTheme Shown => (OfApp?.Choice, Application.Current?.RequestedTheme) is (ThemeChoice.Dark, _) or (ThemeChoice.System or null, ApplicationTheme.Dark) ? ElementTheme.Dark : ElementTheme.Light;

    /// <summary>The theme in the resources of the running app, or null.</summary>
    public static VaporsoftTheme? OfApp => field ??= Find(Application.Current?.Resources);

    /// <summary>Gives a window the chosen theme, now and when it changes. An <see cref="AppWindow"/> does this by itself. Call it after the window has its content.</summary>
    public static void Follow(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        var mine = new WeakReference<Window>(window);
        Windows.Add(mine);
        window.Closed += (_, _) => Windows.Remove(mine);
        OfApp?.Dress(window);
    }

    void Dress(Window window)
    {
        if (window.Content is FrameworkElement root) root.RequestedTheme = _choice switch { ThemeChoice.Light => ElementTheme.Light, ThemeChoice.Dark => ElementTheme.Dark, _ => ElementTheme.Default };
    }

    static VaporsoftTheme? Find(ResourceDictionary? resources) =>
        resources as VaporsoftTheme ?? resources?.MergedDictionaries.Select(Find).FirstOrDefault(t => t != null);

    /// <summary>Adds an icon of the app. A dictionary that comes from a file takes nothing more, so these have their own.</summary>
    internal bool Add(string key, ControlTemplate drawing) => !_glyphs.ContainsKey(key) && _own.TryAdd(key, drawing);

    /// <summary>Gives an element made in code a style of the theme.</summary>
    internal static void Dress(FrameworkElement element, string style) => element.Style = Application.Current.Resources[style] as Style;

    /// <summary>A brush for the theme an element is in.</summary>
    internal static Brush? BrushOf(string token, ElementTheme theme) =>
        ((ResourceDictionary?)OfApp?._colors.ThemeDictionaries[theme == ElementTheme.Dark ? "Default" : "Light"])?[$"Vs.Brush.{token}"] as Brush;

    /// <summary>The drawing of an icon for the theme an element is in.</summary>
    internal static ControlTemplate? Drawing(string key, ElementTheme theme)
    {
        if (OfApp is not { } app) return null;
        var from = key.StartsWith("Vs.Glyph.", StringComparison.Ordinal) ? app._glyphs : theme == ElementTheme.Dark ? app._dark : app._light;
        return from.TryGetValue(key, out var drawing) || app._own.TryGetValue(key, out drawing) ? drawing as ControlTemplate : null;
    }

    void Recolour(ResourceDictionary fluent, string theme)
    {
        if (Themed(fluent, theme) is not { } brushes) return;
        var colors = (ResourceDictionary)_colors.ThemeDictionaries[theme];
        foreach (var (token, opacity, names) in Fluent)
        {
            var color = (Color)colors[$"Vs.Color.{token}"];
            foreach (var name in names)
                if (brushes.TryGetValue(name, out var found) && found is SolidColorBrush brush)
                {
                    brush.Color = color;
                    brush.Opacity = opacity;
                }
        }
    }

    static ResourceDictionary? Themed(ResourceDictionary from, string theme) =>
        from.ThemeDictionaries.TryGetValue(theme, out var found) ? (ResourceDictionary)found : from.MergedDictionaries.Select(d => Themed(d, theme)).FirstOrDefault(d => d != null);

    static ResourceDictionary File(string name) => new() { Source = new($"ms-appx:///Vaporsoft.DesignSystem.WinUI/Vaporsoft.{name}.xaml") };
}
