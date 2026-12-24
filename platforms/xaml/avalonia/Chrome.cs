using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;

using Path = Avalonia.Controls.Shapes.Path;

namespace Vaporsoft;

/// <summary>What the title bar in shared/ needs from Avalonia. windows/Chrome.cs has the same for WPF and WinUI 3.</summary>
static class Chrome
{
    /// <summary>The colours of the close key, in every chrome.</summary>
    public static readonly SolidColorBrush White = new(Colors.White), Fill = new(), Pressed = new();
    /// <summary>The looks of a part that stands in no bar: Plate, in the theme of the app.</summary>
    public static ChromeSkin Plain { get; } = Make();

    static ChromeSkin Make()
    {
        var skin = new ChromeSkin { Still = true };
        if (Application.Current is not { } app) return skin;
        void Dress()
        {
            Color Of(string token) => app.TryGetResource($"Vs.Brush.{token}", app.ActualThemeVariant, out var found) && found is ISolidColorBrush brush ? brush.Color : default;
            skin.Dress(ChromeLook.Plate, true, Of);
            (White.Color, Fill.Color, Pressed.Color) = (Of("OnCarmine"), Of("CarmineFill"), Of("Carmine500"));
        }
        app.ActualThemeVariantChanged += (_, _) => Dress();
        Dress();
        return skin;
    }

    public static Color Token(Control at, string token) =>
        at.TryFindResource($"Vs.Brush.{token}", at.ActualThemeVariant, out var found) && found is ISolidColorBrush brush ? brush.Color : default;

    public static ChromeSkin? SkinAbove(Control part) => part.FindAncestorOfType<VsTitleBar>()?.Skin ?? part.FindAncestorOfType<VsSpine>()?.Skin;

    // ---------- pieces ----------

    public static TextBlock Text(string text, string font, double size, double track, FontWeight weight) => new()
    {
        Text = text, FontSize = size, LetterSpacing = track * size, FontWeight = weight, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.NoWrap,
        [!TextBlock.FontFamilyProperty] = new DynamicResourceExtension($"Vs.Font.{font}"),
    };

    public static Path Lines(string data, double thick) => new() { Data = Geometry.Parse(data), StrokeThickness = thick, StrokeLineCap = PenLineCap.Square, StrokeJoin = PenLineJoin.Miter };

    public static Path Dots(IBrush brush) => new()
    {
        Data = Geometry.Parse("M0,0 H1 V1 H0 Z M4,0 H5 V1 H4 Z M0,4 H1 V5 H0 Z M4,4 H5 V5 H4 Z M0,8 H1 V9 H0 Z M4,8 H5 V9 H4 Z"), Fill = brush, Width = 5, Height = 9, VerticalAlignment = VerticalAlignment.Center,
    };

    public static void TurnRoundMiddle(Control element) => element.RenderTransformOrigin = RelativePoint.Center;
    public static void TurnRoundCorner(Control element) => element.RenderTransformOrigin = RelativePoint.TopLeft;

    public static void Ink(Control element, IBrush brush)
    {
        if (element is TextBlock text) text.Foreground = brush;
        else if (element is Icon icon) icon.Foreground = brush;
        else if (element is Shape shape) shape.Stroke = brush;
    }

    // ---------- elements ----------

    public static void Show(Control element, bool on) => element.IsVisible = on;
    public static bool Shows(Control element) => element.IsVisible;
    public static void Enable(Control element, bool on) => element.IsEnabled = on;
    public static void Set(AvaloniaObject on, AvaloniaProperty property, object? value) => on.SetCurrentValue(property, value);
    public static bool Over(ChromeKey key) => key.IsPointerOver;
    public static bool Down(ChromeKey key) => key.IsPressed;
    public static void Click(ChromeKey key) => key.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    public static void Name(Control element, string name, bool tip = true)
    {
        AutomationProperties.SetName(element, name);
        if (tip) ToolTip.SetTip(element, name);
    }
    public static string? NameOf(Control element) => AutomationProperties.GetName(element) is { Length: > 0 } name ? name : ToolTip.GetTip(element) as string;

    /// <summary>The element that shows what an app put in the bar.</summary>
    public static Control Hold(object content) => content as Control ?? new ContentControl { Content = content };
    public static void Release(Control held) { }
    /// <summary>The box round a part of the bar.</summary>
    public static Border Box() => new();
    public static void Empty(Control box) { if (box is Border border) { if (border.Child is Grid both) both.Children.Clear(); border.Child = null; } }
    /// <summary>Whether it takes the pointer; the frame finds that out itself.</summary>
    public static void Take(Control element, bool on) { }
    /// <summary>Gives an app's own control the dark colours, on a bar that is ink in both themes.</summary>
    public static void Shade(Control held, bool dark)
    {
        if (dark) held.SetValue(ThemeVariantScope.RequestedThemeVariantProperty, ThemeVariant.Dark); else held.ClearValue(ThemeVariantScope.RequestedThemeVariantProperty);
    }
    /// <summary>A menu bar has no keys to list: it leaves the bar last.</summary>
    public static IEnumerable<ChromeEntry> EntriesOf(Control held) =>
        held is Button { IsEnabled: true } button ? [new(Icon.GetLead(button), NameOf(button) ?? button.Content?.ToString() ?? "", () => { button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); if (button.Command?.CanExecute(button.CommandParameter) == true) button.Command.Execute(button.CommandParameter); })] : [];

    // ---------- menus and windows ----------

    public static MenuFlyout Make(IReadOnlyList<ChromeEntry> entries)
    {
        var menu = new MenuFlyout { Placement = PlacementMode.BottomEdgeAlignedRight };
        foreach (var entry in entries)
        {
            var item = new MenuItem { Header = entry.Text, Icon = entry.Zone is { } zone ? ZoneOf(zone) : entry.Icon is { } icon ? new Icon { Kind = icon } : null };
            item.Click += (_, _) => entry.Run();
            menu.Items.Add(item);
        }
        return menu;
    }

    // A small screen with the place filled.
    static Control ZoneOf(Rect zone)
    {
        var screen = new Canvas { Width = 16, Height = 12 };
        var place = new Border { Width = Math.Round(zone.Width * 14), Height = Math.Round(zone.Height * 10), [!Border.BackgroundProperty] = new DynamicResourceExtension("Vs.Brush.CarmineFill") };
        Canvas.SetLeft(place, 1 + Math.Round(zone.X * 14));
        Canvas.SetTop(place, 1 + Math.Round(zone.Y * 10));
        screen.Children.Add(place);
        screen.Children.Add(new Border { Width = 16, Height = 12, BorderThickness = new(1), [!Border.BorderBrushProperty] = new DynamicResourceExtension("Vs.Brush.Soft") });
        return screen;
    }

    public static void Open(FlyoutBase menu, Control at) => menu.ShowAt(at);

    /// <summary>The other windows of the app.</summary>
    public static IReadOnlyList<(string Title, Action Show)> Others(Control at)
    {
        var mine = TopLevel.GetTopLevel(at);
        return Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime app
            ? [.. app.Windows.Where(w => w != mine && w.IsVisible && w.Owner == null).Select(w => (w.Title ?? "", (Action)w.Activate))] : [];
    }
}

public partial class ChromeKey
{
    /// <summary>Makes a key.</summary>
    public ChromeKey() => Init();

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        Show(e.NameScope.Find<Border>("PART_Face"));
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        var p = change.Property;
        if (p == IsPointerOverProperty || p == IsPressedProperty || p == IsEnabledProperty || p == IsEffectivelyEnabledProperty) Shade();
        else if (p.OwnerType.IsAssignableTo(typeof(ChromeKey))) Redraw();
    }
}

// The same three lines for each part: make it, and draw it again when one of its own properties changes.

public partial class LoomProgress
{
    /// <summary>Makes one at 0.</summary>
    public LoomProgress() => Init();
    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change) { base.OnPropertyChanged(change); if (change.Property.OwnerType == typeof(LoomProgress)) Redraw(); }
}

public partial class PlateId
{
    /// <summary>Makes one without a number.</summary>
    public PlateId() => Init();
    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change) { base.OnPropertyChanged(change); if (change.Property.OwnerType == typeof(PlateId)) Redraw(); }
}

public partial class HistoryKeys
{
    /// <summary>Makes both keys.</summary>
    public HistoryKeys() => Init();
    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change) { base.OnPropertyChanged(change); if (change.Property.OwnerType == typeof(HistoryKeys)) Redraw(); }
}

public partial class ChromeGroup
{
    /// <summary>Makes an empty one.</summary>
    public ChromeGroup() => Init();
    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ItemsSourceProperty) Fill();
        if (change.Property.OwnerType.IsAssignableTo(typeof(ChromeGroup))) Redraw();
    }
}

public partial class ChromeTabs
{
    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change) { base.OnPropertyChanged(change); if (change.Property == ShowAddProperty) Redraw(); }
}

public partial class VsTitleBar
{
    /// <summary>Makes a bar without a title.</summary>
    public VsTitleBar()
    {
        Init();
        ActualThemeVariantChanged += (_, _) => Dress();
    }
    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change) { base.OnPropertyChanged(change); if (change.Property.OwnerType == typeof(VsTitleBar)) Refresh(change.Property.Name); }
}
