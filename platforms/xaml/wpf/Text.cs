using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Vaporsoft;

/// <summary>
/// Capitals, as the small labels of the design system have them. The text itself stays as it was written:
/// <c>&lt;TextBlock Style="{StaticResource Vs.Text.Key}" vs:Capitals.Text="{Binding Name}"/&gt;</c>.
/// </summary>
public static class Capitals
{
    /// <summary>Defines the Text property.</summary>
    public static readonly DependencyProperty TextProperty = DependencyProperty.RegisterAttached("Text", typeof(string), typeof(Capitals),
        new FrameworkPropertyMetadata(null, (d, e) => d.SetCurrentValue(TextBlock.TextProperty, (e.NewValue as string)?.ToUpper(CultureInfo.CurrentCulture) ?? "")));
    /// <summary>The text of a TextBlock, shown in capitals.</summary>
    public static string? GetText(TextBlock block) => (string?)block.GetValue(TextProperty);
    /// <summary>Sets the text of a TextBlock, shown in capitals.</summary>
    public static void SetText(TextBlock block, string? value) => block.SetValue(TextProperty, value);
}

/// <summary>
/// <c>vs:Trim.Tip="True"</c> on a TextBlock with TextTrimming shows the whole text in a tooltip, but only when it was cut.
/// </summary>
public static class Trim
{
    /// <summary>Defines the Tip property.</summary>
    public static readonly DependencyProperty TipProperty = DependencyProperty.RegisterAttached("Tip", typeof(bool), typeof(Trim), new FrameworkPropertyMetadata(false, (d, e) =>
    {
        var text = (TextBlock)d;
        text.MouseEnter -= Update;
        if (e.NewValue is true) text.MouseEnter += Update;
    }));
    /// <summary>Whether cut text is shown in full in a tooltip.</summary>
    public static bool GetTip(TextBlock block) => (bool)block.GetValue(TipProperty);
    /// <summary>Sets whether cut text is shown in full in a tooltip.</summary>
    public static void SetTip(TextBlock block, bool value) => block.SetValue(TipProperty, value);

    static void Update(object sender, MouseEventArgs e)
    {
        var text = (TextBlock)sender;
        text.ToolTip = IsCut(text) ? text.Text : null;
    }

    internal static bool IsCut(TextBlock text)
    {
        if (text.TextTrimming == TextTrimming.None) return false;
        var whole = new FormattedText(text.Text, CultureInfo.CurrentCulture, text.FlowDirection, new Typeface(text.FontFamily, text.FontStyle, text.FontWeight, text.FontStretch), text.FontSize, Brushes.Black, VisualTreeHelper.GetDpi(text).PixelsPerDip);
        return whole.Width > text.ActualWidth + 0.5;
    }
}
