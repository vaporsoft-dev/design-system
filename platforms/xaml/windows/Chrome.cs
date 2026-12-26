using System;
using System.Collections.Generic;
using System.Linq;
#if WINUI
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Windows.UI;
using Windows.UI.Text;
using Menu = Microsoft.UI.Xaml.Controls.MenuFlyout;
#else
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Shell;
using Menu = System.Windows.Controls.ContextMenu;
#endif

namespace Vaporsoft;

/// <summary>What the title bar in shared/ needs from WPF and WinUI 3. avalonia/Chrome.cs has the same for Avalonia.</summary>
static class Chrome
{
    /// <summary>The colours of the close key, in every chrome.</summary>
    public static readonly SolidColorBrush White = new(), Fill = new(), Pressed = new();
    /// <summary>The looks of a part that stands in no window: Tray, in the theme of the app.</summary>
    public static ChromeSkin Plain { get; } = Make();

    static ChromeSkin Make()
    {
        var skin = new ChromeSkin { Still = true };
        void Dress()
        {
            skin.Dress(ChromeLook.Tray, true, OfApp);
            (White.Color, Fill.Color, Pressed.Color) = (OfApp("OnCarmine"), OfApp("CarmineFill"), OfApp("Carmine500"));
        }
        VaporsoftTheme.Recoloured += Dress;
        Dress();
        return skin;
    }

#if WINUI
    static Color OfApp(string token) => ColorOf(VaporsoftTheme.BrushOf(token, VaporsoftTheme.Shown));
    public static Color Token(FrameworkElement at, string token) => ColorOf(VaporsoftTheme.BrushOf(token, at.ActualTheme));
#else
    static Color OfApp(string token) => ColorOf(Application.Current?.TryFindResource($"Vs.Brush.{token}"));
    public static Color Token(FrameworkElement at, string token) => ColorOf(at.TryFindResource($"Vs.Brush.{token}"));
#endif
    static Color ColorOf(object? brush) => (brush as SolidColorBrush)?.Color ?? default;

    public static ChromeSkin? SkinAbove(FrameworkElement part) => Kit.Above<VsTitleBar>(part)?.Skin ?? Kit.Above<VsWindowStage>(part)?.Bar?.Skin;

    /// <summary>The first of a kind in what an element shows, not far below it.</summary>
    public static T? Below<T>(DependencyObject from, int deep = 8) where T : class
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(from); i++)
            if (VisualTreeHelper.GetChild(from, i) is var child && (child as T ?? (deep > 0 ? Below<T>(child, deep - 1) : null)) is { } found) return found;
        return null;
    }

    // ---------- pieces ----------

    public static TextBlock Text(string text, string font, double size, double track, FontWeight weight)
    {
        var block = new TextBlock { Text = text, FontSize = size, FontWeight = weight, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.NoWrap };
#if WINUI
        block.CharacterSpacing = (int)(track * 1000); // WPF can't space letters
#endif
        Font(block, font);
        return block;
    }

#if WINUI
    // WinUI reads path data only in XAML, and a geometry belongs to one shape at a time.
    static Geometry Parse(string data)
    {
        var path = (Path)XamlReader.Load($"<Path xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" Data=\"{data}\"/>");
        var drawn = path.Data;
        path.Data = null;
        return drawn;
    }
#else
    static Geometry Parse(string data) => Geometry.Parse(data);
#endif

    public static Path Lines(string data, double thick) => new()
    {
        Data = Parse(data), StrokeThickness = thick, StrokeStartLineCap = PenLineCap.Square, StrokeEndLineCap = PenLineCap.Square, StrokeLineJoin = PenLineJoin.Miter,
    };

    /// <summary>It lies over what stands beside it.</summary>
#if WINUI
    public static void Above(FrameworkElement element) => Canvas.SetZIndex(element, 1);
#else
    public static void Above(FrameworkElement element) => Panel.SetZIndex(element, 1);
#endif
    /// <summary>Text that is too long ends in dots, and its tooltip has all of it.</summary>
    public static void Trim(TextBlock text) { text.TextTrimming = TextTrimming.CharacterEllipsis; Vaporsoft.Trim.SetTip(text, true); }
    public static void LineHeight(TextBlock text, double height) { text.LineHeight = height; text.LineStackingStrategy = LineStackingStrategy.BlockLineHeight; }
    public static void Heading(TextBlock text) => AutomationProperties.SetHeadingLevel(text, AutomationHeadingLevel.Level1);
    public static void Font(TextBlock block, string font)
    {
#if WINUI
        if (Application.Current.Resources.TryGetValue($"Vs.Font.{font}", out var family)) block.FontFamily = (FontFamily)family;
#else
        block.SetResourceReference(TextBlock.FontFamilyProperty, $"Vs.Font.{font}");
#endif
    }

    /// <summary>The icon before the text of a field or a button.</summary>
    public static void Lead(Control control, string icon) => Icon.SetLead(control, icon);
    public static void Mono(Control field, double size)
    {
        field.FontSize = size;
#if WINUI
        if (Application.Current.Resources.TryGetValue("Vs.Font.Mono", out var family)) field.FontFamily = (FontFamily)family;
#else
        field.SetResourceReference(Control.FontFamilyProperty, "Vs.Font.Mono");
#endif
    }

    public static void TurnRoundMiddle(FrameworkElement element) => element.RenderTransformOrigin = new(0.5, 0.5);

    public static void Ink(FrameworkElement element, Brush brush)
    {
        if (element is TextBlock text) text.Foreground = brush;
        else if (element is Icon icon) icon.Foreground = brush;
        else if (element is Shape shape) shape.Stroke = brush;
    }

    // ---------- elements ----------

    public static void Show(FrameworkElement element, bool on) => element.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
    public static bool Shows(FrameworkElement element) => element.Visibility == Visibility.Visible;
    /// <summary>Whether the pointer can use it. The keyboard stays in the dialog that is open.</summary>
    public static void Enable(FrameworkElement element, bool on) => element.IsHitTestVisible = on;
    public static void Set(DependencyObject on, DependencyProperty property, object? value) => Kit.Write(on, property, value);
#if WINUI
    public static bool Over(ChromeKey key) => key.IsPointerOver;
    public static void Click(ChromeKey key) => new ButtonAutomationPeer(key).Invoke();
#else
    public static bool Over(ChromeKey key) => key.IsMouseOver;
    public static void Click(ChromeKey key) => key.Do();
#endif
    public static bool Down(ChromeKey key) => key.IsPressed;

    public static void Name(FrameworkElement element, string name, bool tip = true)
    {
        AutomationProperties.SetName(element, name);
        if (tip) ToolTipService.SetToolTip(element, name);
    }
    public static string? NameOf(FrameworkElement element) => AutomationProperties.GetName(element) is { Length: > 0 } name ? name : ToolTipService.GetToolTip(element) as string;

    /// <summary>The element that shows what an app put in the bar.</summary>
    public static FrameworkElement Hold(object content) => content as FrameworkElement ?? new ContentControl { Content = content };
    public static void Release(FrameworkElement held) { if (held is ContentControl { Content: { } } plain && plain.GetType() == typeof(ContentControl)) plain.Content = null; }

    /// <summary>The box round a part of the bar.</summary>
#if WINUI
    public static Border Box() => new();
    /// <summary>Whether it takes the pointer: VsChrome asks the bar itself.</summary>
    public static void Take(FrameworkElement element, bool on) { }
#else
    public static Border Box() => new ChromeBox();
    /// <summary>Whether it takes the pointer. The rest of the caption moves the window.</summary>
    public static void Take(FrameworkElement element, bool on)
    {
        WindowChrome.SetIsHitTestVisibleInChrome(element, on);
        // What belongs to the window inherits it from there, not from its box.
        if (element is ChromeBox { Child: { } child }) WindowChrome.SetIsHitTestVisibleInChrome(child, on);
    }

#endif
    public static void Empty(FrameworkElement box) { if (box is Border border) { if (border.Child is Grid both) both.Children.Clear(); border.Child = null; } }

    /// <summary>The keyboard is in it, or a menu is open.</summary>
#if WINUI
    public static bool HasKeys(FrameworkElement element)
    {
        if (element.XamlRoot is not { } root) return false;
        for (var at = FocusManager.GetFocusedElement(root) as DependencyObject; at != null; at = VisualTreeHelper.GetParent(at)) if (at == element) return true;
        return VisualTreeHelper.GetOpenPopupsForXamlRoot(root).Count > 0;
    }
#else
    public static bool HasKeys(FrameworkElement element) => element.IsKeyboardFocusWithin || Keyboard.FocusedElement is MenuItem or System.Windows.Controls.ContextMenu;
#endif

    /// <summary>A menu bar has no keys to list: it leaves the bar last.</summary>
    public static ChromeEntry[] EntriesOf(FrameworkElement held) =>
        held is Button { IsEnabled: true } button ? [new(Icon.GetLead(button), NameOf(button) ?? button.Content?.ToString() ?? "", () => Press(button))] : [];

#if WINUI
    static void Press(Button button) => new ButtonAutomationPeer(button).Invoke();
#else
    static void Press(Button button)
    {
        button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, button));
        if (button.Command?.CanExecute(button.CommandParameter) == true) button.Command.Execute(button.CommandParameter);
    }
#endif

    // ---------- menus and windows ----------

    /// <summary>A menu that opens by the other mouse button, or by the menu key.</summary>
#if WINUI
    public static void Attach(ChromeKey key, FlyoutBase? menu) => key.ContextFlyout = menu;
#else
    public static void Attach(ChromeKey key, ContextMenu? menu) => key.ContextMenu = menu;
#endif

    public static Menu Make(ChromeEntry[] entries)
    {
        var menu = new Menu();
        foreach (var entry in entries)
        {
#if WINUI
            var item = new MenuFlyoutItem { Text = entry.Text };
            if (entry.Zone is { } zone) item.Icon = new PathIcon { Data = Parse(ZoneOf(zone)) };
            else if (entry.Icon is { } icon) Icon.SetLead(item, icon);
#else
            var item = new MenuItem { Header = entry.Text };
            if (entry.Zone is { } zone)
            {
                var drawing = new Path { Data = Parse(ZoneOf(zone)), Width = 16, Height = 12 };
                drawing.SetResourceReference(Shape.FillProperty, "Vs.Brush.Soft");
                item.Icon = drawing;
            }
            else if (entry.Icon is { } icon) item.Icon = new Icon { Kind = icon };
#endif
            item.Click += (_, _) => entry.Run();
            menu.Items.Add(item);
        }
        return menu;
    }

    // A small screen with the place filled: the frame, the hole in it and the place, each inside out.
    static string ZoneOf(Rect zone)
    {
        double left = 1 + Math.Round(zone.X * 14), top = 1 + Math.Round(zone.Y * 10), right = left + Math.Round(zone.Width * 14), bottom = top + Math.Round(zone.Height * 10);
        return FormattableString.Invariant($"F0 M0,0 H16 V12 H0 Z M1,1 H15 V11 H1 Z M{left},{top} H{right} V{bottom} H{left} Z");
    }

#if WINUI
    public static void Open(FlyoutBase menu, FrameworkElement at) => menu.ShowAt(at, new() { Placement = FlyoutPlacementMode.BottomEdgeAlignedRight });

    /// <summary>The other windows of the app: those that follow its theme.</summary>
    public static (string Title, Action Show)[] Others(FrameworkElement at) =>
        [.. VaporsoftTheme.Open.Where(w => at.XamlRoot != null && w.Content?.XamlRoot != at.XamlRoot).Select(w => (w.Title, (Action)w.Activate))];
#else
    public static void Open(ContextMenu menu, FrameworkElement at) => (menu.PlacementTarget, menu.Placement, menu.IsOpen) = (at, PlacementMode.Bottom, true);

    /// <summary>The other windows of the app.</summary>
    public static (string Title, Action Show)[] Others(FrameworkElement at)
    {
        var mine = Window.GetWindow(at);
        return Application.Current is not { } app ? [] : [.. app.Windows.OfType<Window>().Where(w => w != mine && w.IsVisible && w.Owner == null).Select(w => (w.Title, (Action)(() =>
        {
            if (w.WindowState == WindowState.Minimized) w.WindowState = WindowState.Normal;
            w.Activate();
        })))];
    }
#endif
}

#if !WINUI
/// <summary>A border round something that can belong to another element, such as a control in the tools of a window.</summary>
sealed class ChromeBox : Border
{
    UIElement? _child;

    /// <inheritdoc/>
    public override UIElement? Child
    {
        get => _child;
        set
        {
            if (_child == value) return;
            if (_child != null) RemoveVisualChild(_child);
            _child = value;
            if (value != null) AddVisualChild(value);
            InvalidateMeasure();
        }
    }

    /// <inheritdoc/>
    protected override int VisualChildrenCount => _child == null ? 0 : 1;
    /// <inheritdoc/>
    protected override Visual GetVisualChild(int index) => _child ?? throw new ArgumentOutOfRangeException(nameof(index));
}
#endif

public partial class ChromeKey
{
    partial void Made()
    {
        Init();
        IsEnabledChanged += (_, _) => Shade();
#if WINUI
        RegisterPropertyChangedCallback(IsPressedProperty, (_, _) => Shade());
        RegisterPropertyChangedCallback(IsPointerOverProperty, (_, _) => Shade());
#endif
    }
    partial void Changed(DependencyPropertyChangedEventArgs e) => Redraw();

#if WINUI
    /// <inheritdoc/>
    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        Show(GetTemplateChild("PART_Face") as Border);
    }
#else
    /// <inheritdoc/>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        Show(GetTemplateChild("PART_Face") as Border);
    }

    /// <inheritdoc/>
    protected override void OnIsPressedChanged(DependencyPropertyChangedEventArgs e) { base.OnIsPressedChanged(e); Shade(); }
    /// <inheritdoc/>
    protected override void OnMouseEnter(MouseEventArgs e) { base.OnMouseEnter(e); Shade(); }
    /// <inheritdoc/>
    protected override void OnMouseLeave(MouseEventArgs e) { base.OnMouseLeave(e); Shade(); }
    internal void Do() => OnClick();
#endif
}

// A key with a job of its own draws itself again when one of its own properties changes.
public partial class LockSwitch { partial void Changed(DependencyPropertyChangedEventArgs e) => Redraw(); }
public partial class AccountKey { partial void Changed(DependencyPropertyChangedEventArgs e) => Redraw(); }

public partial class LoomProgress
{
    partial void Made() => Init();
    partial void Changed(DependencyPropertyChangedEventArgs e) => Redraw();
}

public partial class DocumentId
{
    partial void Made() => Init();
    partial void Changed(DependencyPropertyChangedEventArgs e) => Redraw();
}

public partial class HistoryKeys
{
    partial void Made() => Init();
    partial void Changed(DependencyPropertyChangedEventArgs e) => Redraw();
}

public partial class ChromeGroup
{
    partial void Made() => Init();
    partial void Changed(DependencyPropertyChangedEventArgs e)
    {
        if (e.Property == ItemsSourceProperty) Fill();
        Redraw();
    }
}

public partial class ChromeTabs { partial void Changed(DependencyPropertyChangedEventArgs e) => Redraw(); }

public partial class VsTitleBar
{
    partial void Made()
    {
        Init();
#if WINUI
        ActualThemeChanged += (_, _) => Dress();
#else
        SetResourceReference(ProbeProperty, "Vs.Brush.Mute");
#endif
    }

#if !WINUI
    // It changes whenever the colours of the app do.
    static readonly DependencyProperty ProbeProperty = DependencyProperty.Register("Probe", typeof(Brush), typeof(VsTitleBar), new PropertyMetadata(null, (d, _) => ((VsTitleBar)d).Dress()));

    // What stands in the bar can belong to its window, for names and the data context.
    /// <inheritdoc/>
    protected override UIElementCollection CreateUIElementCollection(FrameworkElement logicalParent) => new(this, null);
#endif

    // The names of the properties are the same on all three platforms.
    partial void Changed(DependencyPropertyChangedEventArgs e) => Refresh(Names[e.Property]);
    // Made when it is first asked for: by then every property is there.
    static Dictionary<DependencyProperty, string> Names => field ??= new()
    {
        [LookProperty] = nameof(Look), [TitleProperty] = nameof(Title), [SubtitleProperty] = nameof(Subtitle), [MarkProperty] = nameof(Mark), [MenuProperty] = nameof(Menu), [CenterProperty] = nameof(Center),
        [NoteProperty] = nameof(Note), [KeysProperty] = nameof(Keys), [IsLauncherWideProperty] = nameof(IsLauncherWide),
        [ShowMinimiseProperty] = nameof(ShowMinimise), [ShowMaximiseProperty] = nameof(ShowMaximise), [ShowCloseProperty] = nameof(ShowClose), [ShowPinProperty] = nameof(ShowPin), [ShowFullScreenProperty] = nameof(ShowFullScreen),
        [ShowCollapseProperty] = nameof(ShowCollapse), [ShowSnapProperty] = nameof(ShowSnap), [ShowPanelKeyProperty] = nameof(ShowPanelKey), [SidebarWidthProperty] = nameof(SidebarWidth), [IsSidebarOpenProperty] = nameof(IsSidebarOpen),
        [IsActiveProperty] = nameof(IsActive), [IsMaximisedProperty] = nameof(IsMaximised), [IsFullScreenProperty] = nameof(IsFullScreen), [IsPinnedProperty] = nameof(IsPinned), [IsCollapsedProperty] = nameof(IsCollapsed),
    };
}

// What stands in a row can belong to its window, for names and the data context.
sealed partial class ChromeStrip
{
#if !WINUI
    /// <inheritdoc/>
    protected override UIElementCollection CreateUIElementCollection(FrameworkElement logicalParent) => new(this, null);
#endif
}

public sealed partial class VsWindowStage
{
#if WINUI
    ScrollViewer? _scrolls;

    partial void Watch()
    {
        AddHandler(PointerMovedEvent, new PointerEventHandler((_, e) => Wake(e.GetCurrentPoint(this).Position)), true);
        AddHandler(PointerPressedEvent, new PointerEventHandler((_, e) => Wake(e.GetCurrentPoint(this).Position)), true);
        AddHandler(KeyDownEvent, new KeyEventHandler((_, _) => { Wake(null); Follow(); }), true);
        // A page tells nobody above it that it scrolls, so it is found when somebody starts to.
        AddHandler(PointerWheelChangedEvent, new PointerEventHandler((_, _) => Follow()), true);
        PointerEntered += (_, _) => Follow();
        PointerExited += (_, _) => Leave();
    }

    void Follow()
    {
        if (Look != ChromeLook.Section || _page == null || Chrome.Below<ScrollViewer>(_page, 12) is not { } page || page == _scrolls) return;
        if (_scrolls != null) _scrolls.ViewChanged -= OnScroll;
        _scrolls = page;
        page.ViewChanged += OnScroll;
    }

    void OnScroll(object? sender, ScrollViewerViewChangedEventArgs e) { if (sender is ScrollViewer page) Scrolled(page.VerticalOffset, page.ScrollableHeight, page.ActualWidth); }
#else
    partial void Watch()
    {
        PreviewMouseMove += (_, e) => Wake(e.GetPosition(this));
        PreviewMouseDown += (_, e) => Wake(e.GetPosition(this));
        PreviewKeyDown += (_, _) => Wake(null);
        MouseLeave += (_, _) => Leave();
        AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler((_, e) => { if (e.OriginalSource is ScrollViewer page) Scrolled(page.VerticalOffset, page.ScrollableHeight, page.ActualWidth); }));
    }
#endif
}
