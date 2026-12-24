using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Input;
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
    /// <summary>Defines the Text property.</summary>
    public static readonly AttachedProperty<string?> TextProperty = AvaloniaProperty.RegisterAttached<Button, string?>("Text", typeof(Copy));
    /// <summary>The text that the button copies.</summary>
    public static string? GetText(Button b) => b.GetValue(TextProperty);
    /// <summary>Sets the text that the button copies.</summary>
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
    /// <summary>Defines the Digits property.</summary>
    public static readonly AttachedProperty<bool> DigitsProperty = AvaloniaProperty.RegisterAttached<TextBox, bool>("Digits", typeof(Code));
    /// <summary>Whether the field takes digits only and shows them in the boxes beside it.</summary>
    public static bool GetDigits(TextBox t) => t.GetValue(DigitsProperty);
    /// <summary>Sets whether the field takes digits only and shows them in the boxes beside it.</summary>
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

/// <summary>
/// vs:Disclosure.IsOpen on a Button opens and closes the element after it
/// (an accordion section), on click and on Enter or Space; parts of the
/// button with vs:Disclosure.Turn (a chevron) turn that many degrees while
/// it is open, as on the web.
/// </summary>
public static class Disclosure
{
    /// <summary>Defines the IsOpen property.</summary>
    public static readonly AttachedProperty<bool?> IsOpenProperty = AvaloniaProperty.RegisterAttached<Button, bool?>("IsOpen", typeof(Disclosure));
    /// <summary>Whether the element after the button is open. Null leaves the button alone.</summary>
    public static bool? GetIsOpen(Button b) => b.GetValue(IsOpenProperty);
    /// <summary>Sets whether the element after the button is open. Null leaves the button alone.</summary>
    public static void SetIsOpen(Button b, bool? v) => b.SetValue(IsOpenProperty, v);

    /// <summary>Defines the Turn property.</summary>
    public static readonly AttachedProperty<double?> TurnProperty = AvaloniaProperty.RegisterAttached<Control, double?>("Turn", typeof(Disclosure));
    /// <summary>How many degrees this part turns while the section is open.</summary>
    public static double? GetTurn(Control c) => c.GetValue(TurnProperty);
    /// <summary>Sets how many degrees this part turns while the section is open.</summary>
    public static void SetTurn(Control c, double? v) => c.SetValue(TurnProperty, v);

    static Disclosure() => IsOpenProperty.Changed.AddClassHandler<Button>((b, e) =>
    {
        if (e.OldValue == null) b.Click += (_, _) => SetIsOpen(b, !(GetIsOpen(b) ?? false));
        else Apply(b);
    });

    static void Apply(Button b)
    {
        var open = GetIsOpen(b) ?? false;
        if (b.Parent is Panel p)
        {
            var i = p.Children.IndexOf(b);
            if (i >= 0 && i + 1 < p.Children.Count) p.Children[i + 1].IsVisible = open;
        }
        foreach (var c in b.GetVisualDescendants().OfType<Control>().Append(b))
            if (GetTurn(c) is double t) c.RenderTransform = open ? new RotateTransform(t) : null;
    }
}

/// <summary>
/// vs:Tags.Input on the TextBox of a tag field (its chips are an ItemsControl
/// of strings beside the text): Enter or a comma adds what was typed, unless
/// that tag is already there; Backspace in an empty field removes the last
/// tag; a chip's button removes its tag. As the page script does on the web.
/// </summary>
public static class Tags
{
    /// <summary>Defines the Input property.</summary>
    public static readonly AttachedProperty<bool> InputProperty = AvaloniaProperty.RegisterAttached<TextBox, bool>("Input", typeof(Tags));
    /// <summary>Whether Enter and a comma turn the typed text into a tag.</summary>
    public static bool GetInput(TextBox t) => t.GetValue(InputProperty);
    /// <summary>Sets whether Enter and a comma turn the typed text into a tag.</summary>
    public static void SetInput(TextBox t, bool v) => t.SetValue(InputProperty, v);

    static Tags() => InputProperty.Changed.AddClassHandler<TextBox>((box, e) =>
    {
        if (e.NewValue is not true) return;
        box.AddHandler(InputElement.KeyDownEvent, OnKey, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        box.AddHandler(InputElement.TextInputEvent, OnText, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        box.AttachedToVisualTree += (_, _) =>
        {
            if (List(box) is { } list && !list.Classes.Contains("vs-tags"))
            {
                list.Classes.Add("vs-tags");
                list.AddHandler(Button.ClickEvent, (_, a) =>
                {
                    if (a.Source is Control c && c.DataContext is string tag) { list.Items.Remove(tag); box.Focus(); a.Handled = true; }
                });
            }
        };
    });

    static ItemsControl? List(TextBox box) => box.InnerLeftContent as ItemsControl ?? box.GetVisualDescendants().OfType<ItemsControl>().FirstOrDefault();

    /// <summary>Adds a tag to the field of the box. False when it is empty or there already.</summary>
    public static bool Add(TextBox box, string text)
    {
        text = text.Replace(",", "").Trim();
        if (List(box) is not { } list || text.Length == 0 || list.Items.OfType<string>().Any(t => string.Equals(t, text, StringComparison.OrdinalIgnoreCase))) return false;
        list.Items.Add(text);
        return true;
    }

    static void OnKey(object? sender, Avalonia.Input.KeyEventArgs e)
    {
        if (sender is not TextBox box) return;
        if (e.Key == Avalonia.Input.Key.Enter && !string.IsNullOrWhiteSpace(box.Text)) { Add(box, box.Text!); box.Text = ""; e.Handled = true; }
        else if (e.Key == Avalonia.Input.Key.Back && string.IsNullOrEmpty(box.Text) && List(box) is { ItemCount: > 0 } list) { list.Items.RemoveAt(list.ItemCount - 1); e.Handled = true; }
    }

    static void OnText(object? sender, Avalonia.Input.TextInputEventArgs e)
    {
        if (sender is not TextBox box || e.Text != ",") return;
        if (!string.IsNullOrWhiteSpace(box.Text)) { Add(box, box.Text!); box.Text = ""; }
        e.Handled = true;
    }
}

/// <summary>The look of a GridSplitter: two lines on its middle, and one on each side. Used by its template.</summary>
public sealed class SplitHandle : Control
{
    /// <summary>Defines the <see cref="Background"/> property.</summary>
    public static readonly StyledProperty<IBrush?> BackgroundProperty = AvaloniaProperty.Register<SplitHandle, IBrush?>(nameof(Background));
    /// <summary>Defines the <see cref="BorderBrush"/> property.</summary>
    public static readonly StyledProperty<IBrush?> BorderBrushProperty = AvaloniaProperty.Register<SplitHandle, IBrush?>(nameof(BorderBrush));
    /// <summary>Defines the <see cref="Foreground"/> property.</summary>
    public static readonly StyledProperty<IBrush?> ForegroundProperty = AvaloniaProperty.Register<SplitHandle, IBrush?>(nameof(Foreground));

    /// <summary>The ground.</summary>
    public IBrush? Background { get => GetValue(BackgroundProperty); set => SetValue(BackgroundProperty, value); }
    /// <summary>The lines on its sides.</summary>
    public IBrush? BorderBrush { get => GetValue(BorderBrushProperty); set => SetValue(BorderBrushProperty, value); }
    /// <summary>The two lines on its middle.</summary>
    public IBrush? Foreground { get => GetValue(ForegroundProperty); set => SetValue(ForegroundProperty, value); }

    static SplitHandle() => AffectsRender<SplitHandle>(BackgroundProperty, BorderBrushProperty, ForegroundProperty);

    /// <inheritdoc/>
    public override void Render(DrawingContext context)
    {
        var (w, h) = (Bounds.Width, Bounds.Height);
        // Between two rows it lies flat: the same drawing with the axes swapped.
        var flat = w > h;
        var (across, along) = flat ? (h, w) : (w, h);
        void Fill(IBrush? brush, double x, double y, double width, double height)
        {
            if (brush != null) context.FillRectangle(brush, flat ? new(y, x, height, width) : new(x, y, width, height));
        }
        Fill(Background, 0, 0, across, along);
        Fill(BorderBrush, 0, 0, 1, along);
        Fill(BorderBrush, across - 1, 0, 1, along);
        var (x, y) = (Math.Floor(across / 2) - 1, Math.Floor((along - 24) / 2));
        Fill(Foreground, x, y, 1, 24);
        Fill(Foreground, x + 2, y, 1, 24);
    }
}
