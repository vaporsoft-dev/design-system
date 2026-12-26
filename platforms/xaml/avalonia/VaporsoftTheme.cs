using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Styling;

namespace Vaporsoft;

/// <summary>
/// The whole design system in one line of App.axaml: <c>&lt;vs:VaporsoftTheme/&gt;</c> in <c>Application.Styles</c>.
/// It holds the colours for light and dark, the fonts, the text styles, every control and every icon.
/// </summary>
public partial class VaporsoftTheme : Styles
{
    ResourceDictionary? _contrast;

    // Menus, lists, tips and cards come in with a short move, from the side of what they belong to.
    static VaporsoftTheme() => Popup.IsOpenProperty.Changed.AddClassHandler<Popup>((popup, e) =>
    {
        if (e.NewValue is not true || popup.Child is not { Opacity: 1, RenderTransform: null } child) return;
        var tip = child is ToolTip;
        Moves.Enter(child, y: tip ? 0 : popup.Placement is PlacementMode.Top or PlacementMode.TopEdgeAlignedLeft or PlacementMode.TopEdgeAlignedRight ? 4 : -4, time: Moves.Quick);
    });

    /// <summary>Loads the theme.</summary>
    public VaporsoftTheme()
    {
        AvaloniaXamlLoader.Load(this);
        if (Application.Current?.PlatformSettings is not { } computer) return;
        Follow(computer.GetColorValues());
        computer.ColorValuesChanged += (_, colors) => Follow(colors);
        void Follow(PlatformColorValues colors) => HighContrast = colors.ContrastPreference == ColorContrastPreference.High;
    }

    /// <summary>Draws lines and quiet text in the main text colour. Follows the high contrast setting of the computer; set it to offer the choice in your app.</summary>
    public bool HighContrast
    {
        get => _contrast != null;
        set
        {
            if (value == HighContrast) return;
            var all = Resources.MergedDictionaries;
            if (!value) { all.Remove(_contrast!); _contrast = null; return; }
            var contrast = new ResourceDictionary();
            foreach (var theme in new[] { ThemeVariant.Light, ThemeVariant.Dark })
            {
                var brushes = new ResourceDictionary();
                TryGetResource("Vs.Brush.Ink", theme, out var ink);
                foreach (var name in new[] { "Soft", "Mute", "Line", "LineStrong" }) brushes[$"Vs.Brush.{name}"] = ink as IBrush;
                contrast.ThemeDictionaries[theme] = brushes;
            }
            all.Add(_contrast = contrast);
        }
    }
}
