using Avalonia.Markup.Xaml;
using Avalonia.Styling;

namespace Vaporsoft;

/// <summary>
/// The whole design system in one line of App.axaml: <c>&lt;vs:VaporsoftTheme/&gt;</c> in <c>Application.Styles</c>.
/// It holds the colours for light and dark, the fonts, the text styles, every control and every icon.
/// </summary>
public partial class VaporsoftTheme : Styles
{
    /// <summary>Loads the theme.</summary>
    public VaporsoftTheme() => AvaloniaXamlLoader.Load(this);
}
