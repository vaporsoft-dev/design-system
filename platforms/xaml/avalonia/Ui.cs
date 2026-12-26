global using Avalonia;
global using Avalonia.Controls;
global using Avalonia.Layout;
global using Avalonia.Media;
global using Element = Avalonia.Controls.Control;
global using Prop = Avalonia.AvaloniaProperty;
global using RowList = Avalonia.Controls.ListBox;
global using RowItem = Avalonia.Controls.ListBoxItem;
global using Picture = Avalonia.Media.IImage;
global using BindingBase = Avalonia.Data.BindingBase;

using System.Runtime.CompilerServices;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Vaporsoft;

/// <summary>What the drawn controls in shared/ need from Avalonia, beside what is in Chrome. windows/Ui.cs has the same for WPF and WinUI 3.</summary>
static class Ui
{
    // ---------- colours: the name of a token, which follows the theme ----------

    static void Tint(AvaloniaObject on, AvaloniaProperty property, string? token)
    {
        if (token == null) on.ClearValue(property);
        else on[!property] = new DynamicResourceExtension($"Vs.Brush.{token}");
    }

    /// <summary>The ground of a box or a shape. null takes it away.</summary>
    public static T Fill<T>(this T on, string? token) where T : Element { Tint(on, on is Shape ? Shape.FillProperty : Border.BackgroundProperty, token); return on; }
    /// <summary>A ground that can't be seen, and takes the pointer.</summary>
    public static T Clear<T>(this T on) where T : Element { on.SetValue(Border.BackgroundProperty, Brushes.Transparent); return on; }
    /// <summary>The colour of a text, an icon or a line.</summary>
    public static T Ink<T>(this T on, string token) where T : Element { Tint(on, on is Shape ? Shape.StrokeProperty : TextElement.ForegroundProperty, token); return on; }
    /// <summary>The line around a box.</summary>
    public static T Edge<T>(this T on, string token, Thickness thick) where T : Element { Tint(on, Border.BorderBrushProperty, token); on.SetValue(Border.BorderThicknessProperty, thick); return on; }

    static Color Faint(Element at, string token, double strength) { var color = Chrome.Token(at, token); return Color.FromArgb((byte)(255 * strength), color.R, color.G, color.B); }

    /// <summary>A light that is strongest in its middle, in the color a token has now.</summary>
    public static IBrush Glow(Element at, string token, double strength) => new LinearGradientBrush
    {
        StartPoint = new(0, 0, RelativeUnit.Relative), EndPoint = new(1, 0, RelativeUnit.Relative),
        GradientStops = { new(Faint(at, token, 0), 0), new(Faint(at, token, strength), 0.5), new(Faint(at, token, 0), 1) },
    };

    /// <summary>Slanted lines, eight pixels apart.</summary>
    public static IBrush Hatching(Element at, string token, double strength) => new LinearGradientBrush
    {
        StartPoint = new(0, 0, RelativeUnit.Absolute), EndPoint = new(4, 4, RelativeUnit.Absolute), SpreadMethod = GradientSpreadMethod.Repeat,
        GradientStops = { new(Faint(at, token, strength), 0), new(Faint(at, token, strength), 0.18), new(Faint(at, token, 0), 0.18), new(Faint(at, token, 0), 1) },
    };

    /// <summary>Gives a control the line of its theme again.</summary>
    public static void Unedge(Element on) { on.ClearValue(Border.BorderBrushProperty); on.ClearValue(Border.BorderThicknessProperty); }

    // ---------- pieces ----------

    public static TextBlock Text(string? text, double size = 13, string ink = "Ink", string font = "Body", int weight = 400, double track = 0, bool wrap = false)
    {
        var block = Chrome.Text(text ?? "", font, size, track, (FontWeight)weight).Ink(ink);
        if (wrap) block.TextWrapping = TextWrapping.Wrap;
        return block;
    }

    public static void Size(TextBlock text, double size) => text.FontSize = size;
    public static void Weigh(TextBlock text, int weight) => text.FontWeight = (FontWeight)weight;

    /// <summary>A text in pieces, each with its own colour. null is the colour of the text.</summary>
    public static void Runs(TextBlock block, IEnumerable<(string Text, string? Ink, bool Bold)> pieces)
    {
        block.Inlines!.Clear();
        foreach (var (text, ink, bold) in pieces)
        {
            var run = new Run(text);
            if (bold) run.FontWeight = FontWeight.SemiBold;
            if (ink != null) Tint(run, TextElement.ForegroundProperty, ink);
            block.Inlines.Add(run);
        }
    }

    public static Image Image(Picture? picture) => new() { Source = picture, Stretch = Stretch.UniformToFill };

    /// <summary>A button of the design system. Its look is primary, ghost, danger or none.</summary>
    public static Button Button(string? text, Action click, string? look = null, string? icon = null, bool small = false, string? name = null)
    {
        var button = new Button { Content = text };
        if (look != null) button.Classes.Add(look);
        if (small) button.Classes.Add("small");
        if (icon != null) Icon.SetLead(button, icon);
        if (name != null) Chrome.Name(button, name, tip: text == null);
        button.Click += (_, _) => click();
        return button;
    }

    public static TextBox Field(string name, string? hint = null)
    {
        var field = new TextBox { PlaceholderText = hint };
        AutomationProperties.SetName(field, name);
        return field;
    }
    public static void Hint(TextBox field, string? hint) => field.PlaceholderText = hint;
    /// <summary>A field without a box of its own, for one that stands in another box.</summary>
    public static void Bare(TextBox field) => (field.BorderThickness, field.Background, field.Padding, field.MinHeight, field.FocusAdorner) = (new(0), Brushes.Transparent, new(0), 0, null);

    /// <summary>A box that floats over the page.</summary>
    public static Element Card(Element content, Thickness inner = default)
    {
        var box = new Border { Child = content, Padding = inner, CornerRadius = new(2) }.Fill("Panel").Edge("LineStrong", new(1));
        box[!Border.BoxShadowProperty] = new DynamicResourceExtension("Vs.Shadow.Lift");
        return box;
    }

    /// <summary>A list with one choice, whose rows are made with <see cref="Row"/>.</summary>
    public static RowList List(string name)
    {
        var list = new ListBox { Focusable = false, BorderThickness = new(0), Padding = new(0), CornerRadius = new(0), Background = Brushes.Transparent, AutoScrollToSelectedItem = true };
        AutomationProperties.SetName(list, name);
        return list;
    }
    /// <summary>A row of a list. The theme draws its ground and the edge of the chosen one.</summary>
    public static RowItem Row(Element content, double height, string name)
    {
        var row = new ListBoxItem { Content = content, Height = height, MinHeight = 0, Padding = new(12, 0), HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Center };
        AutomationProperties.SetName(row, name);
        return row;
    }
    /// <summary>What a click on a row does.</summary>
    public static void OnRow(RowList list, Action<RowItem> act) => list.AddHandler(InputElement.TappedEvent, (_, e) => { if ((e.Source as Visual)?.FindAncestorOfType<ListBoxItem>(true) is { IsEffectivelyEnabled: true } row) act(row); });

    public static ScrollViewer Scroll(Element content, bool sideways = false) => new()
    {
        Content = content, HorizontalScrollBarVisibility = sideways ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
    };
    public static void OnScroll(ScrollViewer on, Action act) => on.ScrollChanged += (_, _) => act();
    public static (double X, double Y, double Width, double Height) View(ScrollViewer of) => (of.Offset.X, of.Offset.Y, of.Viewport.Width, of.Viewport.Height);
    public static void ScrollTo(ScrollViewer on, double? x, double? y) => on.Offset = new(Math.Max(0, x ?? on.Offset.X), Math.Max(0, y ?? on.Offset.Y));
    public static void Reveal(Element element) => element.BringIntoView();
    /// <summary>What lies outside the element does not show.</summary>
    public static void Clip(Element element) => element.ClipToBounds = true;
    public static (double Width, double Height) SizeOf(Element of) => (of.Bounds.Width, of.Bounds.Height);
    public static void Rounded(Border box, double radius) => box.CornerRadius = new(radius);

    // ---------- what a screen reader hears ----------

    public static void Role(Element element, Role role) => AutomationProperties.SetControlTypeOverride(element, role switch
    {
        Vaporsoft.Role.Group => AutomationControlType.Group, Vaporsoft.Role.Text => AutomationControlType.Text, Vaporsoft.Role.Image => AutomationControlType.Image, Vaporsoft.Role.Progress => AutomationControlType.ProgressBar,
        Vaporsoft.Role.List => AutomationControlType.List, _ => AutomationControlType.ListItem,
    });
    /// <summary>It is read out when it changes.</summary>
    public static void Speaks(Element element, bool at = false) => AutomationProperties.SetLiveSetting(element, at ? AutomationLiveSetting.Assertive : AutomationLiveSetting.Polite);
    /// <summary>It says nothing by itself: what stands around it says it.</summary>
    public static T Quiet<T>(this T element) where T : Element { AutomationProperties.SetAccessibilityView(element, AccessibilityView.Raw); return element; }
    public static void Help(Element element, string text) => AutomationProperties.SetHelpText(element, text);

    // ---------- keys and the pointer ----------

    /// <summary>A key that was pressed in the element, before a control in it gets it. The answer is whether it was used.</summary>
    public static void OnKey(InputElement on, Func<Stroke, bool> act) => on.AddHandler(InputElement.KeyDownEvent, (_, e) => { if (!e.Handled && act(Of(e))) e.Handled = true; }, RoutingStrategies.Tunnel);
    /// <summary>A key that nothing in the element wanted.</summary>
    public static void OnKeyLeft(InputElement on, Func<Stroke, bool> act) => on.AddHandler(InputElement.KeyDownEvent, (_, e) => { if (!e.Handled && act(Of(e))) e.Handled = true; });
    static Stroke Of(KeyEventArgs e) => new(Stroke.Named(e.Key.ToString()), e.KeySymbol, e.KeyModifiers.HasFlag(KeyModifiers.Control), e.KeyModifiers.HasFlag(KeyModifiers.Shift), e.KeyModifiers.HasFlag(KeyModifiers.Alt), e.KeyModifiers.HasFlag(KeyModifiers.Meta));

    /// <summary>A shortcut that works in the whole window of the element while it is on the screen.</summary>
    public static void OnWindowKey(Element on, Func<Stroke, bool> act)
    {
        TopLevel? window = null;
        void Pressed(object? sender, KeyEventArgs e) { if (!e.Handled && on.IsEffectivelyEnabled && act(Of(e))) e.Handled = true; }
        on.AttachedToVisualTree += (_, _) => { window = TopLevel.GetTopLevel(on); window?.AddHandler(InputElement.KeyDownEvent, Pressed, RoutingStrategies.Tunnel); };
        on.DetachedFromVisualTree += (_, _) => { window?.RemoveHandler(InputElement.KeyDownEvent, Pressed); window = null; };
    }

    public static void Stop(Element control, bool on = true) { control.Focusable = on; KeyboardNavigation.SetIsTabStop(control, on); }
    /// <summary>A drawn control that takes the keys itself.</summary>
    public static void Stand(Drawn control) { control.Focusable = true; control.FocusAdorner = Tap.Ring; }
    /// <summary>Whether Tab stops at it. The keys of its owner still reach it.</summary>
    public static void TabStop(Element control, bool on) => KeyboardNavigation.SetIsTabStop(control, on);
    public static void Focus(Element control) => control.Focus(NavigationMethod.Directional);
    public static bool HasFocus(Element element) => element.IsKeyboardFocusWithin;
    public static void OnFocus(Element on, Action<bool> act) { on.GotFocus += (_, _) => act(true); on.LostFocus += (_, _) => Later(on, () => act(on.IsKeyboardFocusWithin)); }
    /// <summary>The left button is held on an element and moved. moved gets how far it is from where it started.</summary>
    public static void OnDrag(Element on, Action begin, Action<double> moved, Action end, Action twice)
    {
        double? from = null;
        Visual Place() => TopLevel.GetTopLevel(on)!;
        void End() { if (from == null) return; from = null; end(); }
        on.PointerPressed += (_, e) =>
        {
            if (!e.GetCurrentPoint(on).Properties.IsLeftButtonPressed) return;
            e.Handled = true;
            if (e.ClickCount == 2) { End(); twice(); return; }
            from = e.GetPosition(Place()).X;
            e.Pointer.Capture(on);
            begin();
        };
        on.PointerMoved += (_, e) => { if (from is { } start) moved(e.GetPosition(Place()).X - start); };
        on.PointerReleased += (_, _) => End();
        on.PointerCaptureLost += (_, _) => End();
    }
    public static void OnHover(Element on, Action<bool> act) { on.PointerEntered += (_, _) => act(true); on.PointerExited += (_, _) => act(false); }
    public static void Later(Element on, Action act) => Dispatcher.UIThread.Post(act, DispatcherPriority.Loaded);
    public static bool IsShown(Element element) => element.IsEffectivelyVisible && TopLevel.GetTopLevel(element) != null;
    public static void OnLoad(Element on, Action act) => on.AttachedToVisualTree += (_, _) => act();
    public static void OnGone(Element on, Action act) => on.DetachedFromVisualTree += (_, _) => act();
    /// <summary>The pointer goes down on it, also when a control in it wants that for itself.</summary>
    public static void OnPress(Element on, Action act) => on.AddHandler(InputElement.PointerPressedEvent, (_, _) => act(), RoutingStrategies.Bubble, handledEventsToo: true);
    /// <summary>What the bindings of an element read from, unless it has something of its own.</summary>
    public static void HandContext(Element from, Element to) { if (!to.IsSet(StyledElement.DataContextProperty)) to[!StyledElement.DataContextProperty] = from[!StyledElement.DataContextProperty]; }
    public static void ToEnd(TextBox field) => field.CaretIndex = field.Text?.Length ?? 0;
    /// <summary>How many letters are selected.</summary>
    public static int Selected(TextBox field) => Math.Abs(field.SelectionEnd - field.SelectionStart);
    public static void Hand(Element on) => on.Cursor = new(StandardCursorType.Hand);

    public static async Task<bool> CopyText(Element at, string text)
    {
        if (TopLevel.GetTopLevel(at)?.Clipboard is not { } clipboard) return false;
        await clipboard.SetTextAsync(text);
        return true;
    }

    // ---------- time ----------

    /// <summary>Calls once for each picture that is drawn, with the time since the start in milliseconds, until the answer is false or the element is gone.</summary>
    public static void Frames(Element on, Func<double, bool> step)
    {
        TimeSpan? start = null;
        void Next(TimeSpan now)
        {
            start ??= now;
            if (!step((now - start.Value).TotalMilliseconds)) return;
            // Avalonia draws no other picture after one in which nothing has changed, and this would wait for ever.
            on.InvalidateVisual();
            Ask();
        }
        void Ask() { if (TopLevel.GetTopLevel(on) is { } window) window.RequestAnimationFrame(Next); else step(double.PositiveInfinity); }
        Ask();
    }

    /// <summary>Calls after some time, again and again while the answer is true.</summary>
    public static Action After(double milliseconds, Func<bool> act)
    {
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(milliseconds) };
        timer.Tick += (_, _) => { if (!act()) timer.Stop(); };
        timer.Start();
        return timer.Stop;
    }

    /// <summary>How strong an element shows, how far it stands from its place and how large it is.</summary>
    public static void Pose(Element element, double opacity, double x, double y, double scale)
    {
        element.Opacity = opacity;
        element.RenderTransform = x == 0 && y == 0 && scale == 1 ? null : new MatrixTransform(new Matrix(scale, 0, 0, scale, x, y));
    }

    static readonly FuncControlTemplate<Dialog> Frameless = new((dialog, scope) =>
    {
        var box = new Border { Child = new ContentPresenter { Name = "PART_ContentPresenter", [!ContentPresenter.ContentProperty] = dialog[!ContentControl.ContentProperty] }.RegisterInNameScope(scope) };
        box[!Border.BoxShadowProperty] = new DynamicResourceExtension("Vs.Shadow.Lift");
        return box;
    });
    /// <summary>A dialog that is no more than what stands in it.</summary>
    public static void Unframe(Dialog dialog) => dialog.Template = Frameless;
}

/// <summary>An edge that can be dragged to the left and to the right.</summary>
abstract class Grip : Panel
{
    protected Grip() => Cursor = new(StandardCursorType.SizeWestEast);
}

/// <summary>A button without a look: the control that has it colours it. <see cref="Shade"/> runs when the pointer, a press or the focus changes something.</summary>
sealed class Tap : Button
{
    static readonly FuncControlTemplate<Tap> Plain = new((tap, scope) => new ContentPresenter
    {
        Name = "PART_ContentPresenter", [!ContentPresenter.ContentProperty] = tap[!ContentProperty], [!ContentPresenter.BackgroundProperty] = tap[!BackgroundProperty], [!ContentPresenter.PaddingProperty] = tap[!PaddingProperty],
        [!ContentPresenter.BorderBrushProperty] = tap[!BorderBrushProperty], [!ContentPresenter.BorderThicknessProperty] = tap[!BorderThicknessProperty], [!ContentPresenter.CornerRadiusProperty] = tap[!CornerRadiusProperty],
        [!ContentPresenter.HorizontalContentAlignmentProperty] = tap[!HorizontalContentAlignmentProperty], [!ContentPresenter.VerticalContentAlignmentProperty] = tap[!VerticalContentAlignmentProperty],
    }.RegisterInNameScope(scope));
    internal static readonly FuncTemplate<Control> Ring = new(() => new Border { BorderThickness = new(2) }.Edge("Focus", new(2)));

    /// <inheritdoc/>
    protected override Type StyleKeyOverride => typeof(Tap);

    public Tap(Action? click = null)
    {
        (Template, FocusAdorner, Background) = (Plain, Ring, Brushes.Transparent);
        (HorizontalContentAlignment, VerticalContentAlignment) = (HorizontalAlignment.Center, VerticalAlignment.Center);
        Cursor = new(StandardCursorType.Hand);
        if (click != null) Click += (_, _) => click();
    }

    /// <summary>Colours it.</summary>
    public Action<Tap>? Shade { get; init { field = value; value?.Invoke(this); } }
    /// <summary>What it stands for.</summary>
    public object? Of { get; set; }
    public bool Over => IsPointerOver;
    public bool Down => IsPressed;

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsPointerOverProperty || change.Property == IsPressedProperty || change.Property == IsEffectivelyEnabledProperty || change.Property == IsFocusedProperty) Shade?.Invoke(this);
    }
}

public abstract partial class Drawn : TemplatedControl
{
    static readonly FuncControlTemplate<Drawn> Plain = new((control, scope) => new Border
    {
        Name = "PART_Face", [!Border.BackgroundProperty] = control[!BackgroundProperty], [!Border.PaddingProperty] = control[!PaddingProperty], [!Border.CornerRadiusProperty] = control[!CornerRadiusProperty],
        [!Border.BorderBrushProperty] = control[!BorderBrushProperty], [!Border.BorderThicknessProperty] = control[!BorderThicknessProperty],
    }.RegisterInNameScope(scope));

    static Drawn() => FocusableProperty.OverrideDefaultValue<Drawn>(false);

    private protected Drawn() => SetCurrentValue(TemplateProperty, Plain);

    /// <summary>A class of your own that derives from this one keeps its look.</summary>
    protected override Type StyleKeyOverride => typeof(Drawn);

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnApplyTemplate(e);
        Face(e.NameScope.Find<Border>("PART_Face"));
    }
}

/// <summary>A box that opens below a control and closes when the person goes elsewhere. The focus stays where it is.</summary>
sealed class Drop
{
    readonly Element _at;
    readonly Popup _popup;
    TopLevel? _window;

    /// <param name="at">The control it opens below.</param>
    /// <param name="content">What it shows.</param>
    /// <param name="wide">At least as wide as the control.</param>
    /// <param name="host">A panel in the control that it belongs to.</param>
    public Drop(Element at, Element content, bool wide = false, Panel? host = null)
    {
        _at = at;
        _popup = new Popup { PlacementTarget = at, Child = content, Placement = PlacementMode.BottomEdgeAlignedLeft, VerticalOffset = 4, WindowManagerAddShadowHint = false, Focusable = false };
        if (host != null) host.Children.Add(_popup); else ((ISetLogicalParent)_popup).SetParent(at);
        if (wide) _popup.Opened += (_, _) => content.MinWidth = at.Bounds.Width;
        _popup.Closed += (_, _) => { Watch(false); Closed?.Invoke(); };
        at.DetachedFromVisualTree += (_, _) => Close();
    }

    /// <summary>It has closed, by itself or not.</summary>
    public event Action? Closed;
    public bool IsOpen => _popup.IsOpen;

    public void Open()
    {
        if (IsOpen || TopLevel.GetTopLevel(_at) == null) return;
        Watch(true);
        _popup.IsOpen = true;
    }

    public void Close() => _popup.IsOpen = false;

    void Watch(bool on)
    {
        if (_window is Window old) old.Deactivated -= Away;
        _window?.RemoveHandler(InputElement.PointerPressedEvent, Beside);
        _window = on ? TopLevel.GetTopLevel(_at) : null;
        _window?.AddHandler(InputElement.PointerPressedEvent, Beside, RoutingStrategies.Tunnel, handledEventsToo: true);
        if (_window is Window now) now.Deactivated += Away;
    }

    void Away(object? sender, EventArgs e) => Close();

    void Beside(object? sender, PointerPressedEventArgs e)
    {
        if (e.Source is Visual pressed && (_at.IsVisualAncestorOf(pressed) || pressed == _at || _popup.Child is { } child && (child == pressed || child.IsVisualAncestorOf(pressed)))) return;
        Close();
    }
}
