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
    /// <summary>The looks of a part that stands in no window: Tray, in the theme of the app.</summary>
    public static ChromeSkin Plain { get; } = Make();

    static ChromeSkin Make()
    {
        var skin = new ChromeSkin { Still = true };
        if (Application.Current is not { } app) return skin;
        void Dress()
        {
            Color Of(string token) => app.TryGetResource($"Vs.Brush.{token}", app.ActualThemeVariant, out var found) && found is ISolidColorBrush brush ? brush.Color : default;
            skin.Dress(ChromeLook.Tray, true, Of);
            (White.Color, Fill.Color, Pressed.Color) = (Of("OnCarmine"), Of("CarmineFill"), Of("Carmine500"));
        }
        app.ActualThemeVariantChanged += (_, _) => Dress();
        Dress();
        return skin;
    }

    public static Color Token(Control at, string token) =>
        at.TryFindResource($"Vs.Brush.{token}", at.ActualThemeVariant, out var found) && found is ISolidColorBrush brush ? brush.Color : default;

    public static ChromeSkin? SkinAbove(Control part) => part.FindAncestorOfType<VsTitleBar>()?.Skin ?? part.FindAncestorOfType<VsWindowStage>()?.Bar?.Skin;

    /// <summary>The first of a kind in what an element shows, not far below it.</summary>
    public static T? Below<T>(Visual from, int deep = 8) where T : class
    {
        foreach (var child in from.GetVisualChildren()) if ((child as T ?? (deep > 0 ? Below<T>(child, deep - 1) : null)) is { } found) return found;
        return null;
    }

    // ---------- pieces ----------

    public static TextBlock Text(string text, string font, double size, double track, FontWeight weight) => new()
    {
        Text = text, FontSize = size, LetterSpacing = track * size, FontWeight = weight, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.NoWrap,
        [!TextBlock.FontFamilyProperty] = new DynamicResourceExtension($"Vs.Font.{font}"),
    };

    public static Path Lines(string data, double thick) => new() { Data = Geometry.Parse(data), StrokeThickness = thick, StrokeLineCap = PenLineCap.Square, StrokeJoin = PenLineJoin.Miter };

    /// <summary>It lies over what stands beside it.</summary>
    public static void Above(Control element) => element.ZIndex = 1;
    public static void TurnRoundMiddle(Control element) => element.RenderTransformOrigin = RelativePoint.Center;

    /// <summary>Text that is too long ends in dots, and its tooltip has all of it.</summary>
    public static void Trim(TextBlock text) { text.TextTrimming = TextTrimming.CharacterEllipsis; Vaporsoft.Trim.SetTip(text, true); }
    public static void Font(TextBlock text, string font) => text[!TextBlock.FontFamilyProperty] = new DynamicResourceExtension($"Vs.Font.{font}");
    public static void LineHeight(TextBlock text, double height) => text.LineHeight = height;
    /// <summary>The icon before the text of a field or a button.</summary>
    public static void Lead(Control control, string icon) => Icon.SetLead(control, icon);
    public static void Mono(Control field, double size) { field[!TextBlock.FontFamilyProperty] = new DynamicResourceExtension("Vs.Font.Mono"); field.SetValue(TextBlock.FontSizeProperty, size); }
    public static void Heading(TextBlock text) => AutomationProperties.SetHeadingLevel(text, 1);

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
    /// <summary>The keyboard is in it, or in a menu that it opened.</summary>
    public static bool HasKeys(Control element) => element.IsKeyboardFocusWithin;
    /// <summary>A menu bar has no keys to list: it leaves the bar last.</summary>
    public static ChromeEntry[] EntriesOf(Control held) =>
        held is Button { IsEnabled: true } button ? [new(Icon.GetLead(button), NameOf(button) ?? button.Content?.ToString() ?? "", () => { button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); if (button.Command?.CanExecute(button.CommandParameter) == true) button.Command.Execute(button.CommandParameter); })] : [];

    // ---------- menus and windows ----------

    public static MenuFlyout Make(ChromeEntry[] entries)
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

    /// <summary>A menu that opens by the other mouse button, or by the menu key.</summary>
    public static void Attach(Control key, FlyoutBase? menu) => key.ContextFlyout = menu;

    /// <summary>The other windows of the app.</summary>
    public static (string Title, Action Show)[] Others(Control at)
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

public partial class DocumentId
{
    /// <summary>Makes one without a number.</summary>
    public DocumentId() => Init();
    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change) { base.OnPropertyChanged(change); if (change.Property.OwnerType == typeof(DocumentId)) Redraw(); }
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
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change) { base.OnPropertyChanged(change); if (change.Property == ShowAddProperty || change.Property == ShowCloseProperty) Redraw(); }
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

public sealed partial class VsWindowStage
{
    partial void Watch()
    {
        PointerMoved += (_, e) => Wake(e.GetPosition(this));
        AddHandler(PointerPressedEvent, (_, e) => Wake(e.GetPosition(this)), RoutingStrategies.Tunnel);
        AddHandler(KeyDownEvent, (_, _) => Wake(null), RoutingStrategies.Tunnel);
        PointerExited += (_, _) => Leave();
        AddHandler(ScrollViewer.ScrollChangedEvent, (_, e) => { if (e.Source is ScrollViewer page) Scrolled(page.Offset.Y, page.Extent.Height - page.Viewport.Height, page.Bounds.Width); });
    }
}
