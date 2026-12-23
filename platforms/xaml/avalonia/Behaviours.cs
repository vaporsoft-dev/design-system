using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Vaporsoft;

/// <summary>
/// vs:Copy.Text on a Button copies that text when the button is pressed, and
/// the button's "Copy" label reads "Copied" for a moment, as on the web.
/// The component snippets set it on the copy buttons of code blocks.
/// </summary>
public static class Copy
{
    public static readonly AttachedProperty<string?> TextProperty = AvaloniaProperty.RegisterAttached<Button, string?>("Text", typeof(Copy));
    public static string? GetText(Button b) => b.GetValue(TextProperty);
    public static void SetText(Button b, string? v) => b.SetValue(TextProperty, v);

    static Copy() => TextProperty.Changed.AddClassHandler<Button>((b, e) =>
    {
        b.Click -= OnClick;
        if (e.NewValue != null) b.Click += OnClick;
    });

    static async void OnClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button b || GetText(b) is not { Length: > 0 } text) return;
        var clipboard = TopLevel.GetTopLevel(b)?.Clipboard;
        if (clipboard == null) return;
        await clipboard.SetTextAsync(text);
        // The label that says Copy (in any case) says Copied for 1.6 s.
        var label = b.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault(t => string.Equals(t.Text, "copy", StringComparison.OrdinalIgnoreCase));
        if (label == null) return;
        var was = label.Text!;
        label.Text = was == "COPY" ? "COPIED" : "Copied";
        DispatcherTimer.RunOnce(() => label.Text = was, TimeSpan.FromSeconds(1.6));
    }
}

/// <summary>
/// vs:Code.Digits on the hidden TextBox of a code input: it takes digits
/// only, and shows each one in the code's boxes (the empty, box-shaped
/// Borders beside it), as the web's one-time-code field does.
/// </summary>
public static class Code
{
    public static readonly AttachedProperty<bool> DigitsProperty = AvaloniaProperty.RegisterAttached<TextBox, bool>("Digits", typeof(Code));
    public static bool GetDigits(TextBox t) => t.GetValue(DigitsProperty);
    public static void SetDigits(TextBox t, bool v) => t.SetValue(DigitsProperty, v);

    static Code() => DigitsProperty.Changed.AddClassHandler<TextBox>((t, e) =>
    {
        t.TextChanged -= OnChanged;
        if (e.NewValue is true) t.TextChanged += OnChanged;
    });

    static void OnChanged(object? sender, TextChangedEventArgs e)
    {
        if (sender is not TextBox box) return;
        var digits = new string((box.Text ?? "").Where(char.IsDigit).ToArray());
        if (digits != box.Text) { box.Text = digits; return; }
        // The boxes: empty Borders in the same layer, taller than they are wide.
        var host = box.GetVisualParent();
        if (host == null) return;
        var cells = host.GetVisualDescendants().OfType<Border>()
            .Where(c => !c.GetVisualAncestors().Contains(box) && (c.Child == null || c.Tag as string == "vs-digit") && c.Bounds.Height >= c.Bounds.Width && c.Bounds.Height > 16)
            .OrderBy(c => c.TranslatePoint(default, host)?.X ?? 0).ToList();
        for (int i = 0; i < cells.Count; i++)
        {
            var ch = i < digits.Length ? digits[i].ToString() : null;
            if (ch == null) { cells[i].Child = null; cells[i].Tag = null; continue; }
            if (cells[i].Child is not TextBlock tb)
            {
                tb = new TextBlock { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, FontSize = Math.Round(cells[i].Bounds.Height * 0.42) };
                if (box.TryFindResource("Vs.Font.Mono", out var f) && f is FontFamily ff) tb.FontFamily = ff;
                if (box.TryFindResource("Vs.Brush.Ink", out var ink) && ink is IBrush b) tb.Foreground = b;
                cells[i].Child = tb;
                cells[i].Tag = "vs-digit";
            }
            tb.Text = ch;
        }
    }
}
