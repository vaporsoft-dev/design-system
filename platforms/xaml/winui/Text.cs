using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Vaporsoft;

/// <summary>
/// Capitals, as the small labels of the design system have them. The text itself stays as it was written:
/// <c>&lt;TextBlock Style="{StaticResource Vs.Text.Key}" vs:Capitals.Text="Name"/&gt;</c>.
/// </summary>
public static partial class Capitals
{
    /// <summary>Defines the Text property.</summary>
    public static readonly DependencyProperty TextProperty = DependencyProperty.RegisterAttached("Text", typeof(string), typeof(Capitals),
        new PropertyMetadata(null, (d, e) => ((TextBlock)d).Text = (e.NewValue as string)?.ToUpper(CultureInfo.CurrentCulture) ?? ""));
    /// <summary>The text of a TextBlock, shown in capitals.</summary>
    public static string? GetText(TextBlock block) => (string?)block?.GetValue(TextProperty);
    /// <summary>Sets the text of a TextBlock, shown in capitals.</summary>
    public static void SetText(TextBlock block, string? value) => block?.SetValue(TextProperty, value);
}

/// <summary>
/// <c>vs:Trim.Tip="True"</c> on a TextBlock with TextTrimming shows the whole text in a tooltip, but only when it was cut.
/// </summary>
public static partial class Trim
{
    /// <summary>Defines the Tip property.</summary>
    public static readonly DependencyProperty TipProperty = DependencyProperty.RegisterAttached("Tip", typeof(bool), typeof(Trim), new PropertyMetadata(false, (d, e) =>
    {
        var text = (TextBlock)d;
        text.IsTextTrimmedChanged -= Update;
        if (e.NewValue is true) text.IsTextTrimmedChanged += Update;
    }));
    /// <summary>Whether cut text is shown in full in a tooltip.</summary>
    public static bool GetTip(TextBlock block) => block?.GetValue(TipProperty) is true;
    /// <summary>Sets whether cut text is shown in full in a tooltip.</summary>
    public static void SetTip(TextBlock block, bool value) => block?.SetValue(TipProperty, value);

    static void Update(TextBlock text, IsTextTrimmedChangedEventArgs e) => ToolTipService.SetToolTip(text, text.IsTextTrimmed ? text.Text : null);
}
