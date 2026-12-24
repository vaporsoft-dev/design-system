using System;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Input;

namespace Vaporsoft;

/// <summary>
/// Capitals, as the small labels of the design system have them. The text itself stays as it was written:
/// <c>&lt;TextBlock Classes="key" vs:Capitals.Text="{Binding Name}"/&gt;</c>, or in a binding
/// <c>Converter={x:Static vs:Capitals.Converter}</c>.
/// </summary>
public sealed class Capitals : IValueConverter
{
    /// <summary>Turns text into capitals and leaves anything else as it is.</summary>
    public static readonly Capitals Converter = new();

    /// <summary>Defines the Text property.</summary>
    public static readonly AttachedProperty<string?> TextProperty = AvaloniaProperty.RegisterAttached<Capitals, TextBlock, string?>("Text");
    /// <summary>The text of a TextBlock, shown in capitals.</summary>
    public static string? GetText(TextBlock block) => block.GetValue(TextProperty);
    /// <summary>Sets the text of a TextBlock, shown in capitals.</summary>
    public static void SetText(TextBlock block, string? value) => block.SetValue(TextProperty, value);

    static Capitals() => TextProperty.Changed.AddClassHandler<TextBlock>((t, e) => t.SetCurrentValue(TextBlock.TextProperty, (e.NewValue as string)?.ToUpper(CultureInfo.CurrentCulture)));

    /// <inheritdoc/>
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is string s ? s.ToUpper(culture) : value;
    /// <inheritdoc/>
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => BindingOperations.DoNothing;
}

/// <summary>
/// <c>vs:Trim.Tip="True"</c> on a TextBlock with TextTrimming shows the whole text in a tooltip, but only when it was cut.
/// </summary>
public static class Trim
{
    /// <summary>Defines the Tip property.</summary>
    public static readonly AttachedProperty<bool> TipProperty = AvaloniaProperty.RegisterAttached<TextBlock, bool>("Tip", typeof(Trim));
    /// <summary>Whether cut text is shown in full in a tooltip.</summary>
    public static bool GetTip(TextBlock block) => block.GetValue(TipProperty);
    /// <summary>Sets whether cut text is shown in full in a tooltip.</summary>
    public static void SetTip(TextBlock block, bool value) => block.SetValue(TipProperty, value);

    static Trim() => TipProperty.Changed.AddClassHandler<TextBlock>((t, e) =>
    {
        t.PointerEntered -= Update;
        if (e.NewValue is true) t.PointerEntered += Update;
    });

    static void Update(object? sender, PointerEventArgs e)
    {
        var text = (TextBlock)sender!;
        var cut = false;
        foreach (var line in text.TextLayout.TextLines) cut |= line.HasCollapsed;
        ToolTip.SetTip(text, cut ? text.Text : null);
    }
}
