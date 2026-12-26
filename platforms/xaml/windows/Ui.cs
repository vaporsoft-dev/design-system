global using System;
global using System.Collections.Generic;
global using System.Linq;
global using System.Threading.Tasks;
#if WINUI
global using Microsoft.UI.Xaml;
global using Microsoft.UI.Xaml.Controls;
global using Microsoft.UI.Xaml.Media;
global using Windows.Foundation;
global using Element = Microsoft.UI.Xaml.FrameworkElement;
global using Prop = Microsoft.UI.Xaml.DependencyProperty;
global using RowList = Microsoft.UI.Xaml.Controls.ListView;
global using RowItem = Microsoft.UI.Xaml.Controls.ListViewItem;
global using Picture = Microsoft.UI.Xaml.Media.ImageSource;
global using BindingBase = Microsoft.UI.Xaml.Data.Binding;
#else
global using System.Windows;
global using System.Windows.Controls;
global using System.Windows.Media;
global using Element = System.Windows.FrameworkElement;
global using Prop = System.Windows.DependencyProperty;
global using RowList = System.Windows.Controls.ListBox;
global using RowItem = System.Windows.Controls.ListBoxItem;
global using Picture = System.Windows.Media.ImageSource;
global using BindingBase = System.Windows.Data.BindingBase;
#endif

using System.Diagnostics;
#if WINUI
using Microsoft.UI.Text;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Shapes;
using Windows.ApplicationModel.DataTransfer;
using Windows.UI.Text;
using KeyEventArgs = Microsoft.UI.Xaml.Input.KeyRoutedEventArgs;
#else
using System.Runtime.InteropServices;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Shapes;
using System.Windows.Threading;
#endif

namespace Vaporsoft;

/// <summary>What the drawn controls in shared/ need from WPF and WinUI 3, beside what is in Chrome. avalonia/Ui.cs has the same for Avalonia.</summary>
static class Ui
{
    // ---------- colours: the name of a token, which follows the theme ----------

#if WINUI
    // Code has no ThemeResource: each element knows its tokens, and takes the brushes again when its theme changes.
    static readonly DependencyProperty TintsProperty = DependencyProperty.RegisterAttached("Tints", typeof(object), typeof(Ui), new PropertyMetadata(null));

    static void Tint(FrameworkElement on, DependencyProperty property, string? token)
    {
        if (on.GetValue(TintsProperty) is not Dictionary<DependencyProperty, string> tints)
        {
            on.SetValue(TintsProperty, tints = []);
            void Dress() { foreach (var (p, name) in tints) on.SetValue(p, VaporsoftTheme.BrushOf(name, on.ActualTheme)); }
            on.ActualThemeChanged += (_, _) => Dress();
            on.Loaded += (_, _) => Dress();
        }
        if (token == null) { tints.Remove(property); on.ClearValue(property); }
        else { tints[property] = token; on.SetValue(property, VaporsoftTheme.BrushOf(token, on.ActualTheme)); }
    }
#else
    static void Tint(FrameworkElement on, DependencyProperty property, string? token)
    {
        if (token == null) on.ClearValue(property);
        else on.SetResourceReference(property, $"Vs.Brush.{token}");
    }
#endif

    static DependencyProperty Ground(FrameworkElement of) => of switch { Shape => Shape.FillProperty, Panel => Panel.BackgroundProperty, Control => Control.BackgroundProperty, _ => Border.BackgroundProperty };

    /// <summary>The ground of a box or a shape. null takes it away.</summary>
    public static T Fill<T>(this T on, string? token) where T : Element { Tint(on, Ground(on), token); return on; }
    /// <summary>A ground that can't be seen, and takes the pointer.</summary>
    public static T Clear<T>(this T on) where T : Element { Tint(on, Ground(on), null); on.SetValue(Ground(on), Nothing); return on; }
    /// <summary>The colour of a text, an icon or a line.</summary>
    public static T Ink<T>(this T on, string token) where T : Element { Tint(on, on switch { Shape => Shape.StrokeProperty, TextBlock => TextBlock.ForegroundProperty, _ => Control.ForegroundProperty }, token); return on; }
    /// <summary>The line around a box.</summary>
    public static T Edge<T>(this T on, string token, Thickness thick) where T : Element
    {
        Tint(on, on is Control ? Control.BorderBrushProperty : Border.BorderBrushProperty, token);
        on.SetValue(on is Control ? Control.BorderThicknessProperty : Border.BorderThicknessProperty, thick);
        return on;
    }

#if WINUI
    public static Brush Nothing => new SolidColorBrush(Microsoft.UI.Colors.Transparent);
    static FontWeight Weight(int weight) => new((ushort)weight);
#else
    public static Brush Nothing => Brushes.Transparent;
    static FontWeight Weight(int weight) => FontWeight.FromOpenTypeWeight(weight);
#endif

    static GradientStop Stop(Element at, string token, double strength, double offset)
    {
        var color = Chrome.Token(at, token);
        color.A = (byte)(255 * strength);
        return new() { Color = color, Offset = offset };
    }

    /// <summary>A light that is strongest in its middle, in the color a token has now.</summary>
    public static Brush Glow(Element at, string token, double strength) => new LinearGradientBrush
    {
        StartPoint = new(0, 0), EndPoint = new(1, 0), GradientStops = { Stop(at, token, 0, 0), Stop(at, token, strength, 0.5), Stop(at, token, 0, 1) },
    };

    /// <summary>Slanted lines, eight pixels apart.</summary>
    public static Brush Hatching(Element at, string token, double strength) => new LinearGradientBrush
    {
        StartPoint = new(0, 0), EndPoint = new(4, 4), MappingMode = BrushMappingMode.Absolute, SpreadMethod = GradientSpreadMethod.Repeat,
        GradientStops = { Stop(at, token, strength, 0), Stop(at, token, strength, 0.18), Stop(at, token, 0, 0.18), Stop(at, token, 0, 1) },
    };

    /// <summary>Gives a control the line of its theme again.</summary>
    public static void Unedge(Element on) { Tint(on, Control.BorderBrushProperty, null); on.ClearValue(Control.BorderThicknessProperty); }

    // ---------- pieces ----------

    public static TextBlock Text(string? text, double size = 13, string ink = "Ink", string font = "Body", int weight = 400, double track = 0, bool wrap = false)
    {
        var block = Chrome.Text(text ?? "", font, size, track, Weight(weight)).Ink(ink);
        if (wrap) block.TextWrapping = TextWrapping.Wrap;
        return block;
    }

    public static void Size(TextBlock text, double size) => text.FontSize = size;
    public static void Weigh(TextBlock text, int weight) => text.FontWeight = Weight(weight);

    /// <summary>A text in pieces, each with its own colour. null is the colour of the text.</summary>
    public static void Runs(TextBlock block, IEnumerable<(string Text, string? Ink, bool Bold)> pieces)
    {
        block.Inlines.Clear();
#if WINUI
        var inks = new List<(Run, string)>();
#endif
        foreach (var (text, ink, bold) in pieces)
        {
            var run = new Run { Text = text };
            if (bold) run.FontWeight = Weight(600);
            if (ink != null)
            {
#if WINUI
                run.Foreground = VaporsoftTheme.BrushOf(ink, block.ActualTheme);
                inks.Add((run, ink));
#else
                run.SetResourceReference(TextElement.ForegroundProperty, $"Vs.Brush.{ink}");
#endif
            }
            block.Inlines.Add(run);
        }
#if WINUI
        if (block.GetValue(InksProperty) == null)
        {
            void Dress() { foreach (var (run, ink) in (List<(Run, string)>)block.GetValue(InksProperty)) run.Foreground = VaporsoftTheme.BrushOf(ink, block.ActualTheme); }
            block.ActualThemeChanged += (_, _) => Dress();
            block.Loaded += (_, _) => Dress();
        }
        block.SetValue(InksProperty, inks);
#endif
    }
#if WINUI
    static readonly DependencyProperty InksProperty = DependencyProperty.RegisterAttached("Inks", typeof(object), typeof(Ui), new PropertyMetadata(null));
#endif

    public static Image Image(Picture? picture) => new() { Source = picture, Stretch = Stretch.UniformToFill };

    /// <summary>A button of the design system. Its look is primary, ghost, danger or none.</summary>
    public static Button Button(string? text, Action click, string? look = null, string? icon = null, bool small = false, string? name = null)
    {
        var button = new Button();
        VaporsoftTheme.Dress(button, "Vs.Button" + (look == null ? "" : $".{char.ToUpperInvariant(look[0])}{look[1..]}") + (small ? ".Small" : "") + (text == null ? ".Icon" : ""));
        button.Content = text == null ? new Icon { Kind = icon! } : text;
        if (text != null && icon != null) Icon.SetLead(button, icon);
        if (name != null) Chrome.Name(button, name, tip: text == null);
        button.Click += (_, _) => click();
        return button;
    }

    public static TextBox Field(string name, string? hint = null)
    {
        var field = new TextBox();
#if !WINUI
        VaporsoftTheme.Dress(field, "Vs.TextBox");
#endif
        Hint(field, hint);
        AutomationProperties.SetName(field, name);
        return field;
    }
#if WINUI
    public static void Hint(TextBox field, string? hint) => field.PlaceholderText = hint ?? "";
#else
    public static void Hint(TextBox field, string? hint) => Vs.SetPlaceholder(field, hint);
#endif

    /// <summary>A field without a box of its own, for one that stands in another box.</summary>
    public static void Bare(TextBox field)
    {
        (field.BorderThickness, field.Padding, field.MinHeight) = (new(0), new(0), 0);
#if WINUI
        // In place of the template, which draws its box: the text and the hint alone.
        field.Template = (ControlTemplate)XamlReader.Load("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="TextBox"><Grid Background="Transparent">
              <ScrollViewer x:Name="ContentElement" VerticalAlignment="Center" IsTabStop="False" ZoomMode="Disabled" AutomationProperties.AccessibilityView="Raw" HorizontalScrollMode="{TemplateBinding ScrollViewer.HorizontalScrollMode}" HorizontalScrollBarVisibility="Hidden" VerticalScrollMode="Disabled" VerticalScrollBarVisibility="Hidden"/>
              <TextBlock x:Name="PlaceholderTextContentPresenter" Text="{TemplateBinding PlaceholderText}" Foreground="{ThemeResource Vs.Brush.Mute}" VerticalAlignment="Center" TextTrimming="CharacterEllipsis" IsHitTestVisible="False"/>
            </Grid></ControlTemplate>
            """);
        field.UseSystemFocusVisuals = false;
#else
        field.Template = (ControlTemplate)XamlReader.Parse("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" xmlns:vs="urn:vaporsoft" TargetType="TextBox"><Grid Background="Transparent">
              <TextBlock x:Name="Hint" Text="{TemplateBinding vs:Vs.Placeholder}" Foreground="{DynamicResource Vs.Brush.Mute}" VerticalAlignment="Center" Margin="2,0" TextTrimming="CharacterEllipsis" IsHitTestVisible="False" Visibility="Collapsed"/>
              <ScrollViewer x:Name="PART_ContentHost" VerticalAlignment="Center" Focusable="False" HorizontalScrollBarVisibility="Hidden" VerticalScrollBarVisibility="Hidden"/>
            </Grid><ControlTemplate.Triggers><Trigger Property="Text" Value=""><Setter TargetName="Hint" Property="Visibility" Value="Visible"/></Trigger></ControlTemplate.Triggers></ControlTemplate>
            """);
        field.FocusVisualStyle = null;
#endif
    }

    /// <summary>A box that floats over the page.</summary>
    public static Element Card(Element content, Thickness inner = default)
    {
        var box = new Border { Child = content, Padding = inner, CornerRadius = new(2) }.Fill("Panel").Edge("LineStrong", new(1));
#if WINUI
        box.Shadow = new ThemeShadow();
        box.Translation = new(0, 0, 32);
        return box;
#else
        // The shadow is a box of its own, so that the texts stay sharp, and the room around it keeps it whole in a popup.
        var shadow = new Border();
        shadow.SetResourceReference(FrameworkElement.StyleProperty, "Vs.Menu.Shadow");
        return new Grid { Margin = new(24, 0, 24, 32), Children = { shadow, box } };
#endif
    }

    /// <summary>A list with one choice, whose rows are made with <see cref="Row"/>.</summary>
    public static RowList List(string name)
    {
#if WINUI
        var list = new ListView();
        VaporsoftTheme.Dress(list, "Vs.List");
#else
        var list = new ListBox { Focusable = false, BorderThickness = new(0), Background = Nothing, Padding = new(0) };
        ScrollViewer.SetHorizontalScrollBarVisibility(list, ScrollBarVisibility.Disabled);
#endif
        AutomationProperties.SetName(list, name);
        return list;
    }

    /// <summary>A row of a list. The theme draws its ground and the edge of the chosen one.</summary>
    public static RowItem Row(Element content, double height, string name)
    {
        var row = new RowItem { Content = content, Height = height, MinHeight = 0, HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Center };
#if WINUI
        VaporsoftTheme.Dress(row, "Vs.List.Row");
        content.Margin = new(12, 0, 12, 0);
#else
        row.Padding = new(12, 0, 12, 0);
#endif
        AutomationProperties.SetName(row, name);
        return row;
    }

    /// <summary>What a click on a row does.</summary>
#if WINUI
    public static void OnRow(RowList list, Action<RowItem> act) => list.Tapped += (_, e) => { if (Tree.Above<ListViewItem>(e.OriginalSource) is { IsEnabled: true } row) act(row); };
#else
    public static void OnRow(RowList list, Action<RowItem> act) => list.MouseLeftButtonUp += (_, e) => { if (Tree.Above<ListBoxItem>(e.OriginalSource) is { IsEnabled: true } row) act(row); };
#endif

    public static ScrollViewer Scroll(Element content, bool sideways = false) => new()
    {
        Content = content, HorizontalScrollBarVisibility = sideways ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
#if WINUI
        HorizontalScrollMode = sideways ? ScrollMode.Auto : ScrollMode.Disabled, IsTabStop = false,
#else
        Focusable = false,
#endif
    };
#if WINUI
    public static void OnScroll(ScrollViewer on, Action act) { on.ViewChanged += (_, _) => act(); on.SizeChanged += (_, _) => act(); }
    public static void ScrollTo(ScrollViewer on, double? x, double? y) => on.ChangeView(x, y, null, true);
    public static void Reveal(Element element) => element.StartBringIntoView(new() { AnimationDesired = false });
    public static void Clip(Element element) => Tree.Clip(element);
#else
    public static void OnScroll(ScrollViewer on, Action act) => on.ScrollChanged += (_, _) => act();
    public static void ScrollTo(ScrollViewer on, double? x, double? y) { if (x is { } left) on.ScrollToHorizontalOffset(left); if (y is { } top) on.ScrollToVerticalOffset(top); }
    public static void Reveal(Element element) => element.BringIntoView();
    /// <summary>What lies outside the element does not show.</summary>
    public static void Clip(Element element) => element.ClipToBounds = true;
#endif
    public static (double X, double Y, double Width, double Height) View(ScrollViewer of) => (of.HorizontalOffset, of.VerticalOffset, of.ViewportWidth, of.ViewportHeight);
    public static (double Width, double Height) SizeOf(Element of) => (of.ActualWidth, of.ActualHeight);
    public static void Rounded(Border box, double radius) => box.CornerRadius = new(radius);

    // ---------- what a screen reader hears ----------

    static AutomationControlType Of(Role role) => role switch
    {
        Vaporsoft.Role.Group => AutomationControlType.Group, Vaporsoft.Role.Text => AutomationControlType.Text, Vaporsoft.Role.Image => AutomationControlType.Image, Vaporsoft.Role.Progress => AutomationControlType.ProgressBar,
        Vaporsoft.Role.List => AutomationControlType.List, _ => AutomationControlType.ListItem,
    };
#if WINUI
    public static void Role(Element element, Role role) => AutomationProperties.SetAutomationControlType(element, Of(role));
    /// <summary>It says nothing by itself: what stands around it says it.</summary>
    public static T Quiet<T>(this T element) where T : Element { AutomationProperties.SetAccessibilityView(element, AccessibilityView.Raw); return element; }
#else
    static readonly DependencyProperty RoleProperty = DependencyProperty.RegisterAttached("Role", typeof(Role?), typeof(Ui));
    public static void Role(Element element, Role role) => element.SetValue(RoleProperty, role);
    /// <summary>Says what a drawn control is. WPF has no property for it.</summary>
    public static AutomationPeer PeerOf(FrameworkElement element) => new Peer(element);
    sealed class Peer(FrameworkElement of) : FrameworkElementAutomationPeer(of)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => Owner.GetValue(RoleProperty) is Role role ? Ui.Of(role) : AutomationControlType.Custom;
        protected override string GetClassNameCore() => Owner.GetType().Name;
    }
    /// <summary>It says nothing by itself: what stands around it says it.</summary>
    public static T Quiet<T>(this T element) where T : Element => element;
#endif
    /// <summary>It is read out when it changes.</summary>
    public static void Speaks(Element element, bool at = false) => AutomationProperties.SetLiveSetting(element, at ? AutomationLiveSetting.Assertive : AutomationLiveSetting.Polite);
    public static void Help(Element element, string text) => AutomationProperties.SetHelpText(element, text);

    // ---------- keys and the pointer ----------

    static void Handle(KeyEventArgs e, Func<Stroke, bool> act) { if (!e.Handled && act(Of(e))) e.Handled = true; }
    static Stroke Of(KeyEventArgs e) => new(Stroke.Named(Keys.Name(e)), Keys.Symbol(e), Held.Control, Held.Shift, Held.Alt, Held.Windows);
    /// <summary>A key that was pressed in the element, before a control in it gets it. The answer is whether it was used.</summary>
    public static void OnKey(UIElement on, Func<Stroke, bool> act) => on.PreviewKeyDown += (_, e) => Handle(e, act);
    /// <summary>A key that nothing in the element wanted.</summary>
    public static void OnKeyLeft(UIElement on, Func<Stroke, bool> act) => on.KeyDown += (_, e) => Handle(e, act);

    /// <summary>The left button is held on an element and moved. moved gets how far it is from where it started.</summary>
    public static void OnDrag(Element on, Action begin, Action<double> moved, Action end, Action twice)
    {
        double from = 0;
        _ = new Pointers(on, () => RootOf(on))
        {
            Pressed = (at, button) => { if (button != Press.Left) return false; from = at.X; begin(); return true; },
            Dragged = at => moved(at.X - from), Released = _ => end(), Lost = end, Twice = twice,
        };
    }

    /// <summary>A shortcut that works in the whole window of the element while it is on the screen.</summary>
    public static void OnWindowKey(Element on, Func<Stroke, bool> act)
    {
        UIElement? window = null;
        void Pressed(object sender, KeyEventArgs e) { if (on is not Control { IsEnabled: false }) Handle(e, act); }
        void Leave() { if (window != null) window.PreviewKeyDown -= Pressed; window = null; }
        on.Loaded += (_, _) => { Leave(); window = RootOf(on); if (window != null) window.PreviewKeyDown += Pressed; };
        on.Unloaded += (_, _) => Leave();
    }

#if WINUI
    static UIElement? RootOf(Element of) => of.XamlRoot?.Content;
    /// <summary>A drawn control that takes the keys itself.</summary>
    public static void Stand(Drawn control) => (control.IsTabStop, control.UseSystemFocusVisuals, control.FocusVisualPrimaryThickness, control.FocusVisualSecondaryThickness, control.FocusVisualMargin, control.FocusVisualPrimaryBrush) = (true, true, new(2), new(0), new(0), VaporsoftTheme.BrushOf("Focus", control.ActualTheme));
    public static void Stop(Element control, bool on = true) { if (control is Control c) c.IsTabStop = on; }
    /// <summary>Whether Tab stops at it. The keys of its owner still reach it.</summary>
    // WinUI gives the focus only to what Tab stops at.
    public static void TabStop(Element control, bool on) { if (control is Control c) c.IsTabStop = on; }
    public static void Focus(Element control) => (control as Control)?.Focus(FocusState.Keyboard);
    public static bool HasFocus(Element element) => element.XamlRoot is { } root && Tree.IsIn(FocusManager.GetFocusedElement(root), element);
    public static void OnHover(Element on, Action<bool> act) { on.PointerEntered += (_, _) => act(true); on.PointerExited += (_, _) => act(false); }
    public static bool IsShown(Element element) => element.IsLoaded && element.ActualWidth > 0;
    public static void Hand(Element on) { }
#else
    static UIElement? RootOf(Element of) => Window.GetWindow(of);
    /// <summary>A drawn control that takes the keys itself.</summary>
    public static void Stand(Drawn control) { Stop(control); control.IsTabStop = true; control.SetResourceReference(FrameworkElement.FocusVisualStyleProperty, "Vs.Focus.Inside"); }
    public static void Stop(Element control, bool on = true) { control.Focusable = on; KeyboardNavigation.SetIsTabStop(control, on); }
    /// <summary>Whether Tab stops at it. The keys of its owner still reach it.</summary>
    public static void TabStop(Element control, bool on) => KeyboardNavigation.SetIsTabStop(control, on);
    public static void Focus(Element control) => control.Focus();
    public static bool HasFocus(Element element) => element.IsKeyboardFocusWithin;
    public static void OnHover(Element on, Action<bool> act) { on.MouseEnter += (_, _) => act(true); on.MouseLeave += (_, _) => act(false); }
    public static bool IsShown(Element element) => element.IsVisible;
    public static void Hand(Element on) => on.Cursor = Cursors.Hand;
#endif
    public static void OnFocus(Element on, Action<bool> act) { on.GotFocus += (_, _) => act(true); on.LostFocus += (_, _) => Later(on, () => act(HasFocus(on))); }
    public static void Later(Element on, Action act) => Tree.Later(on, act);
    public static void OnLoad(Element on, Action act) => on.Loaded += (_, _) => act();
    public static void OnGone(Element on, Action act) => on.Unloaded += (_, _) => act();
    /// <summary>The pointer goes down on it, also when a control in it wants that for itself.</summary>
#if WINUI
    public static void OnPress(Element on, Action act) => on.AddHandler(UIElement.PointerPressedEvent, new PointerEventHandler((_, _) => act()), true);
#else
    public static void OnPress(Element on, Action act) => on.AddHandler(UIElement.MouseLeftButtonDownEvent, new MouseButtonEventHandler((_, _) => act()), true);
#endif
    /// <summary>What the bindings of an element read from, unless it has something of its own.</summary>
    public static void HandContext(Element from, Element to)
    {
        if (to.ReadLocalValue(FrameworkElement.DataContextProperty) == DependencyProperty.UnsetValue) to.SetBinding(FrameworkElement.DataContextProperty, new Binding { Source = from, Path = new("DataContext") });
    }
    public static void ToEnd(TextBox field) => field.Select(field.Text?.Length ?? 0, 0);
    /// <summary>How many letters are selected.</summary>
    public static int Selected(TextBox field) => field.SelectionLength;

    public static Task<bool> CopyText(Element at, string text)
    {
#if WINUI
        var package = new DataPackage();
        package.SetText(text);
        Clipboard.SetContent(package);
        return Task.FromResult(true);
#else
        try { Clipboard.SetText(text); return Task.FromResult(true); }
        catch (COMException) { return Task.FromResult(false); }
#endif
    }

    // ---------- time ----------

    /// <summary>Calls once for each picture that is drawn, with the time since the start in milliseconds, until the answer is false or the element is gone.</summary>
    public static void Frames(Element on, Func<double, bool> step)
    {
        var clock = Stopwatch.StartNew();
        void Next(object? sender, object e)
        {
            var gone = !on.IsLoaded;
            if (step(gone ? double.PositiveInfinity : clock.Elapsed.TotalMilliseconds) && !gone) return;
            CompositionTarget.Rendering -= Next;
        }
        CompositionTarget.Rendering += Next;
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
        if (x == 0 && y == 0 && scale == 1) { element.ClearValue(UIElement.RenderTransformProperty); return; }
        element.RenderTransformOrigin = new(0.5, 0.5);
        if (element.RenderTransform is not TransformGroup { Children: [ScaleTransform grown, TranslateTransform moved] })
            element.RenderTransform = new TransformGroup { Children = { (grown = new()), (moved = new()) } };
        (grown.ScaleX, grown.ScaleY, moved.X, moved.Y) = (scale, scale, x, y);
    }

    // ---------- templates ----------

    /// <summary>A dialog that is no more than what stands in it.</summary>
    public static void Unframe(Dialog dialog) => dialog.Template = Template("ContentControl", "<ContentPresenter/>");

    internal static ControlTemplate Template(string type, string inside)
    {
#if WINUI
        const string head = "<ControlTemplate xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\"";
        return (ControlTemplate)XamlReader.Load($"{head} TargetType=\"{type}\">{inside}</ControlTemplate>");
#else
        const string head = "<ControlTemplate xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\"";
        return (ControlTemplate)XamlReader.Parse($"{head} TargetType=\"{type}\">{inside}</ControlTemplate>");
#endif
    }
}

/// <summary>An edge that can be dragged to the left and to the right.</summary>
abstract partial class Grip : Grid
{
#if WINUI
    protected Grip() => ProtectedCursor = Microsoft.UI.Input.InputSystemCursor.Create(Microsoft.UI.Input.InputSystemCursorShape.SizeWestEast);
#else
    protected Grip() => Cursor = Cursors.SizeWE;
#endif
}

/// <summary>A button without a look: the control that has it colours it. <see cref="Shade"/> runs when the pointer, a press or the focus changes something.</summary>
sealed partial class Tap : Button
{
    static ControlTemplate Plain => field ??= Ui.Template("Button", """
        <Border Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="{TemplateBinding BorderThickness}" Padding="{TemplateBinding Padding}">
          <ContentPresenter HorizontalAlignment="{TemplateBinding HorizontalContentAlignment}" VerticalAlignment="{TemplateBinding VerticalContentAlignment}"/>
        </Border>
        """);

    public Tap(Action? click = null)
    {
        (Template, Background, BorderThickness, Padding) = (Plain, Ui.Nothing, new(0), new(0));
        (HorizontalContentAlignment, VerticalContentAlignment) = (HorizontalAlignment.Center, VerticalAlignment.Center);
        (HorizontalAlignment, VerticalAlignment, MinWidth, MinHeight) = (HorizontalAlignment.Stretch, VerticalAlignment.Stretch, 0, 0);
        if (click != null) Click += (_, _) => click();
        IsEnabledChanged += (_, _) => Shade?.Invoke(this);
        GotFocus += (_, _) => Shade?.Invoke(this);
        LostFocus += (_, _) => Shade?.Invoke(this);
#if WINUI
        (UseSystemFocusVisuals, FocusVisualPrimaryThickness, FocusVisualSecondaryThickness, FocusVisualMargin) = (true, new(2), new(0), new(0));
        FocusVisualPrimaryBrush = VaporsoftTheme.BrushOf("Focus", ActualTheme);
        RegisterPropertyChangedCallback(IsPressedProperty, (_, _) => Shade?.Invoke(this));
        RegisterPropertyChangedCallback(IsPointerOverProperty, (_, _) => Shade?.Invoke(this));
#else
        Cursor = Cursors.Hand;
        SetResourceReference(FocusVisualStyleProperty, "Vs.Focus.Inside");
#endif
    }

    /// <summary>Colours it.</summary>
    public Action<Tap>? Shade { get; init { field = value; value?.Invoke(this); } }
    /// <summary>What it stands for.</summary>
    public object? Of { get; set; }
    public bool Down => IsPressed;
#if WINUI
    public bool Over => IsPointerOver;
#else
    public bool Over => IsMouseOver;
    /// <inheritdoc/>
    protected override void OnIsPressedChanged(DependencyPropertyChangedEventArgs e) { base.OnIsPressedChanged(e); Shade?.Invoke(this); }
    /// <inheritdoc/>
    protected override void OnMouseEnter(MouseEventArgs e) { base.OnMouseEnter(e); Shade?.Invoke(this); }
    /// <inheritdoc/>
    protected override void OnMouseLeave(MouseEventArgs e) { base.OnMouseLeave(e); Shade?.Invoke(this); }
#endif
}

public abstract partial class Drawn : Control
{
    static ControlTemplate Plain => field ??= Ui.Template("Control", """
        <Border x:Name="PART_Face" Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="{TemplateBinding BorderThickness}" Padding="{TemplateBinding Padding}"/>
        """);

    private protected Drawn()
    {
        Template = Plain;
        IsTabStop = false;
#if WINUI
        (HorizontalContentAlignment, VerticalContentAlignment) = (HorizontalAlignment.Stretch, VerticalAlignment.Stretch);
#else
        Focusable = false;
#endif
    }

#if WINUI
    /// <inheritdoc/>
    protected override void OnApplyTemplate()
#else
    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => Ui.PeerOf(this);

    /// <inheritdoc/>
    public override void OnApplyTemplate()
#endif
    {
        base.OnApplyTemplate();
        Face(GetTemplateChild("PART_Face") as Border);
    }
}

#if !WINUI
// What stands in them can belong to another element already, for names and the data context.
sealed partial class Flex
{
    /// <inheritdoc/>
    protected override UIElementCollection CreateUIElementCollection(FrameworkElement logicalParent) => new(this, null);
}
sealed partial class Pile
{
    /// <inheritdoc/>
    protected override UIElementCollection CreateUIElementCollection(FrameworkElement logicalParent) => new(this, null);
}
#endif

/// <summary>A box that opens below a control and closes when the person goes elsewhere. The focus stays where it is.</summary>
sealed partial class Drop
{
    readonly Element _at;
    readonly Popup _popup;

    /// <summary>It has closed, by itself or not.</summary>
    public event Action? Closed;
    public bool IsOpen => _popup.IsOpen;
    public void Close() => _popup.IsOpen = false;

#if WINUI
    UIElement? _root;

    /// <param name="at">The control it opens below.</param>
    /// <param name="content">What it shows.</param>
    /// <param name="wide">At least as wide as the control.</param>
    /// <param name="host">A panel in the control that it belongs to.</param>
    public Drop(Element at, Element content, bool wide = false, Panel? host = null)
    {
        _at = at;
        _popup = new() { Child = content, PlacementTarget = at, DesiredPlacement = PopupPlacementMode.BottomEdgeAlignedLeft, ShouldConstrainToRootBounds = false, VerticalOffset = 4 };
        host?.Children.Add(_popup);
        _popup.Opened += (_, _) => { if (wide) content.MinWidth = at.ActualWidth; };
        _popup.Closed += (_, _) => { Watch(null); Closed?.Invoke(); };
        at.Unloaded += (_, _) => Close();
    }

    public void Open()
    {
        if (IsOpen || _at.XamlRoot is not { } root) return;
        (_popup.XamlRoot, ((FrameworkElement)_popup.Child).RequestedTheme) = (root, _at.ActualTheme);
        Watch(root.Content);
        _popup.IsOpen = true;
        Moves.Enter((FrameworkElement)_popup.Child, y: -4, time: Moves.Quick);
    }

    void Watch(UIElement? root)
    {
        _root?.RemoveHandler(UIElement.PointerPressedEvent, _beside);
        if (_root?.XamlRoot is { } old) old.Changed -= Moved;
        _root = root;
        root?.AddHandler(UIElement.PointerPressedEvent, _beside, true);
        if (root?.XamlRoot is { } now) now.Changed += Moved;
    }

    PointerEventHandler _beside => field ??= (_, e) => { if (!Tree.IsIn(e.OriginalSource, _at)) Close(); };
    void Moved(XamlRoot sender, XamlRootChangedEventArgs args) { if (!sender.IsHostVisible) Close(); }
#else
    Window? _window;

    /// <param name="at">The control it opens below.</param>
    /// <param name="content">What it shows.</param>
    /// <param name="wide">At least as wide as the control.</param>
    /// <param name="host">A panel in the control that it belongs to.</param>
    public Drop(Element at, Element content, bool wide = false, Panel? host = null)
    {
        _at = at;
        // The box has room around it for its shadow, so it stands that much further to the left.
        _popup = new() { Child = content, PlacementTarget = at, Placement = PlacementMode.Bottom, AllowsTransparency = true, StaysOpen = true, VerticalOffset = 4, HorizontalOffset = -24, Focusable = false };
        host?.Children.Add(_popup);
        _popup.Opened += (_, _) => { if (wide) content.MinWidth = at.ActualWidth + 48; };
        _popup.Closed += (_, _) => { Watch(null); Closed?.Invoke(); };
        at.Unloaded += (_, _) => Close();
    }

    public void Open()
    {
        if (IsOpen || Window.GetWindow(_at) is not { } window) return;
        Watch(window);
        _popup.IsOpen = true;
        Moves.Enter((FrameworkElement)_popup.Child, y: -4, time: Moves.Quick);
    }

    void Watch(Window? window)
    {
        if (_window != null) { _window.PreviewMouseDown -= Beside; _window.Deactivated -= Away; _window.LocationChanged -= Away; }
        _window = window;
        if (window != null) { window.PreviewMouseDown += Beside; window.Deactivated += Away; window.LocationChanged += Away; }
    }

    void Away(object? sender, EventArgs e) => Close();
    void Beside(object sender, MouseButtonEventArgs e) { if (!Tree.IsIn(e.OriginalSource, _at)) Close(); }
#endif
}
