using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;

namespace Vaporsoft
{
    /// <summary>
    /// Custom window chrome for WPF, used through the window styles in Vaporsoft.Chrome.xaml:
    ///   &lt;Window Style="{StaticResource Vs.Window}" Title="Kata" vs:VsChrome.Subtitle="sensors"&gt;
    /// Five looks, as on the web and in Avalonia: Vs.Window (Windows), Vs.Window.Mac, Vs.Window.Gnome,
    /// Vs.Window.Studio and Vs.Window.Tool. Each sets a System.Windows.Shell.WindowChrome (its own caption
    /// height, 6 px resize border, no glass), so moving, double-click maximise, snapping and edge resizing
    /// stay the system's own, and a <see cref="BarTemplateProperty"/> that draws its title bar.
    /// The caption keys run the commands below; <see cref="EnableProperty"/>, which the styles set, binds them
    /// on the window. Attached properties fill the bar: Mark (the seal's kanji), Subtitle, TitleContent
    /// (a menu bar or tabs after the title), Tools (keys before the caption keys), Tabs and PlateId (Studio),
    /// ShowBack, BackCommand and MainMenu (GNOME), and which caption keys show.
    /// </summary>
    public static class VsChrome
    {
        /// <summary>Minimises the window.</summary>
        public static readonly RoutedUICommand MinimiseCommand = new("Minimise", "Minimise", typeof(VsChrome));
        /// <summary>Maximises the window, or restores it.</summary>
        public static readonly RoutedUICommand MaximiseCommand = new("Maximise", "Maximise", typeof(VsChrome));
        /// <summary>Closes the window.</summary>
        public static readonly RoutedUICommand CloseCommand = new("Close", "Close", typeof(VsChrome));
        /// <summary>Keeps the window on top, or lets it go.</summary>
        public static readonly RoutedUICommand PinCommand = new("Keep on top", "Pin", typeof(VsChrome));
        /// <summary>Fills the screen, or goes back.</summary>
        public static readonly RoutedUICommand FullScreenCommand = new("Full screen", "FullScreen", typeof(VsChrome), new InputGestureCollection { new KeyGesture(Key.F11) });
        /// <summary>Folds the window to its title bar and back (tool palettes).</summary>
        public static readonly RoutedUICommand CollapseCommand = new("Collapse", "Collapse", typeof(VsChrome));
        /// <summary>Opens <see cref="MainMenuProperty"/> under the key that ran it (the GNOME menu plate).</summary>
        public static readonly RoutedUICommand MainMenuCommand = new("Main menu", "MainMenu", typeof(VsChrome));

        /// <summary>Defines the Enable property.</summary>
        public static readonly DependencyProperty EnableProperty = DependencyProperty.RegisterAttached(
            "Enable", typeof(bool), typeof(VsChrome), new PropertyMetadata(false, OnEnable));
        /// <summary>Whether the window runs the commands of the caption keys. The Vs.Window styles set it.</summary>
        public static bool GetEnable(DependencyObject o) => (bool)o.GetValue(EnableProperty);
        /// <summary>Whether the window runs the commands of the caption keys. The Vs.Window styles set it.</summary>
        public static void SetEnable(DependencyObject o, bool value) => o.SetValue(EnableProperty, value);

        /// <summary>The title bar: a ControlTemplate for a Control. The window styles set it; set your own to draw another bar in the same frame.</summary>
        public static readonly DependencyProperty BarTemplateProperty = DependencyProperty.RegisterAttached(
            "BarTemplate", typeof(ControlTemplate), typeof(VsChrome), new FrameworkPropertyMetadata(null));
        /// <summary>The template of the title bar, set by each Vs.Window style.</summary>
        public static ControlTemplate? GetBarTemplate(DependencyObject o) => (ControlTemplate?)o.GetValue(BarTemplateProperty);
        /// <summary>The template of the title bar, set by each Vs.Window style.</summary>
        public static void SetBarTemplate(DependencyObject o, ControlTemplate? value) => o.SetValue(BarTemplateProperty, value);

        /// <summary>The kanji in the app seal. Empty hides the seal.</summary>
        public static readonly DependencyProperty MarkProperty = DependencyProperty.RegisterAttached(
            "Mark", typeof(string), typeof(VsChrome), new FrameworkPropertyMetadata("仮"));
        /// <summary>The kanji on the seal.</summary>
        public static string? GetMark(DependencyObject o) => (string?)o.GetValue(MarkProperty);
        /// <summary>The kanji on the seal.</summary>
        public static void SetMark(DependencyObject o, string? value) => o.SetValue(MarkProperty, value);

        /// <summary>Defines the Subtitle property.</summary>
        public static readonly DependencyProperty SubtitleProperty = DependencyProperty.RegisterAttached(
            "Subtitle", typeof(string), typeof(VsChrome), new FrameworkPropertyMetadata(null));
        /// <summary>Small text after the title.</summary>
        public static string? GetSubtitle(DependencyObject o) => (string?)o.GetValue(SubtitleProperty);
        /// <summary>Small text after the title.</summary>
        public static void SetSubtitle(DependencyObject o, string? value) => o.SetValue(SubtitleProperty, value);

        /// <summary>The plate id in the Studio bar (for example VS-AK-01), between corner marks.</summary>
        public static readonly DependencyProperty PlateIdProperty = DependencyProperty.RegisterAttached(
            "PlateId", typeof(string), typeof(VsChrome), new FrameworkPropertyMetadata(null));
        /// <summary>The document id in the Studio title bar.</summary>
        public static string? GetPlateId(DependencyObject o) => (string?)o.GetValue(PlateIdProperty);
        /// <summary>The document id in the Studio title bar.</summary>
        public static void SetPlateId(DependencyObject o, string? value) => o.SetValue(PlateIdProperty, value);

        /// <summary>Defines the TitleContent property.</summary>
        public static readonly DependencyProperty TitleContentProperty = DependencyProperty.RegisterAttached(
            "TitleContent", typeof(object), typeof(VsChrome), new FrameworkPropertyMetadata(null));
        /// <summary>What stands in place of the title.</summary>
        public static object? GetTitleContent(DependencyObject o) => o.GetValue(TitleContentProperty);
        /// <summary>What stands in place of the title.</summary>
        public static void SetTitleContent(DependencyObject o, object? value) => o.SetValue(TitleContentProperty, value);

        /// <summary>What stands left of the content of the window, in a column of its own.</summary>
        public static readonly DependencyProperty SidebarProperty = DependencyProperty.RegisterAttached(
            "Sidebar", typeof(object), typeof(VsChrome), new FrameworkPropertyMetadata(null));
        /// <summary>What stands left of the content of the window, in a column of its own.</summary>
        public static object? GetSidebar(DependencyObject o) => o.GetValue(SidebarProperty);
        /// <summary>What stands left of the content of the window, in a column of its own.</summary>
        public static void SetSidebar(DependencyObject o, object? value) => o.SetValue(SidebarProperty, value);

        /// <summary>The width of the sidebar.</summary>
        public static readonly DependencyProperty SidebarWidthProperty = DependencyProperty.RegisterAttached(
            "SidebarWidth", typeof(double), typeof(VsChrome), new FrameworkPropertyMetadata(240.0));
        /// <summary>The width of the sidebar.</summary>
        public static double GetSidebarWidth(DependencyObject o) => (double)o.GetValue(SidebarWidthProperty);
        /// <summary>The width of the sidebar.</summary>
        public static void SetSidebarWidth(DependencyObject o, double value) => o.SetValue(SidebarWidthProperty, value);

        /// <summary>What stands below the content, such as a StatusBar.</summary>
        public static readonly DependencyProperty FooterProperty = DependencyProperty.RegisterAttached(
            "Footer", typeof(object), typeof(VsChrome), new FrameworkPropertyMetadata(null));
        /// <summary>What stands below the content, such as a StatusBar.</summary>
        public static object? GetFooter(DependencyObject o) => o.GetValue(FooterProperty);
        /// <summary>What stands below the content, such as a StatusBar.</summary>
        public static void SetFooter(DependencyObject o, object? value) => o.SetValue(FooterProperty, value);

        /// <summary>Tabs in the bar: RadioButtons with Style="{StaticResource Vs.ChromeTab}", or Vs.ChromeTab.Studio in the Studio bar.</summary>
        public static readonly DependencyProperty TabsProperty = DependencyProperty.RegisterAttached(
            "Tabs", typeof(object), typeof(VsChrome), new FrameworkPropertyMetadata(null));
        /// <summary>Tabs in the title bar.</summary>
        public static object? GetTabs(DependencyObject o) => o.GetValue(TabsProperty);
        /// <summary>Tabs in the title bar.</summary>
        public static void SetTabs(DependencyObject o, object? value) => o.SetValue(TabsProperty, value);

        /// <summary>Defines the Tools property.</summary>
        public static readonly DependencyProperty ToolsProperty = DependencyProperty.RegisterAttached(
            "Tools", typeof(object), typeof(VsChrome), new FrameworkPropertyMetadata(null));
        /// <summary>Buttons before the caption keys.</summary>
        public static object? GetTools(DependencyObject o) => o.GetValue(ToolsProperty);
        /// <summary>Buttons before the caption keys.</summary>
        public static void SetTools(DependencyObject o, object? value) => o.SetValue(ToolsProperty, value);

        /// <summary>The GNOME back plate at the left of the bar; it runs <see cref="BackCommandProperty"/>.</summary>
        public static readonly DependencyProperty ShowBackProperty = DependencyProperty.RegisterAttached(
            "ShowBack", typeof(bool), typeof(VsChrome), new FrameworkPropertyMetadata(false));
        /// <summary>Shows the back key of the GNOME title bar.</summary>
        public static bool GetShowBack(DependencyObject o) => (bool)o.GetValue(ShowBackProperty);
        /// <summary>Shows the back key of the GNOME title bar.</summary>
        public static void SetShowBack(DependencyObject o, bool value) => o.SetValue(ShowBackProperty, value);

        /// <summary>Defines the BackCommand property.</summary>
        public static readonly DependencyProperty BackCommandProperty = DependencyProperty.RegisterAttached(
            "BackCommand", typeof(ICommand), typeof(VsChrome), new FrameworkPropertyMetadata(null));
        /// <summary>What the back key runs.</summary>
        public static ICommand? GetBackCommand(DependencyObject o) => (ICommand?)o.GetValue(BackCommandProperty);
        /// <summary>What the back key runs.</summary>
        public static void SetBackCommand(DependencyObject o, ICommand? value) => o.SetValue(BackCommandProperty, value);

        /// <summary>The GNOME main menu: set it and the menu plate shows, opening this menu under itself.</summary>
        public static readonly DependencyProperty MainMenuProperty = DependencyProperty.RegisterAttached(
            "MainMenu", typeof(ContextMenu), typeof(VsChrome), new FrameworkPropertyMetadata(null));
        /// <summary>The menu of the GNOME title bar.</summary>
        public static ContextMenu? GetMainMenu(DependencyObject o) => (ContextMenu?)o.GetValue(MainMenuProperty);
        /// <summary>The menu of the GNOME title bar.</summary>
        public static void SetMainMenu(DependencyObject o, ContextMenu? value) => o.SetValue(MainMenuProperty, value);

        /// <summary>Defines the ShowPin property.</summary>
        public static readonly DependencyProperty ShowPinProperty = DependencyProperty.RegisterAttached(
            "ShowPin", typeof(bool), typeof(VsChrome), new FrameworkPropertyMetadata(false));
        /// <summary>Shows the key that keeps the window on top.</summary>
        public static bool GetShowPin(DependencyObject o) => (bool)o.GetValue(ShowPinProperty);
        /// <summary>Shows the key that keeps the window on top.</summary>
        public static void SetShowPin(DependencyObject o, bool value) => o.SetValue(ShowPinProperty, value);

        /// <summary>Defines the ShowFullScreen property.</summary>
        public static readonly DependencyProperty ShowFullScreenProperty = DependencyProperty.RegisterAttached(
            "ShowFullScreen", typeof(bool), typeof(VsChrome), new FrameworkPropertyMetadata(false));
        /// <summary>Shows the full screen key.</summary>
        public static bool GetShowFullScreen(DependencyObject o) => (bool)o.GetValue(ShowFullScreenProperty);
        /// <summary>Shows the full screen key.</summary>
        public static void SetShowFullScreen(DependencyObject o, bool value) => o.SetValue(ShowFullScreenProperty, value);

        /// <summary>Defines the ShowCollapse property.</summary>
        public static readonly DependencyProperty ShowCollapseProperty = DependencyProperty.RegisterAttached(
            "ShowCollapse", typeof(bool), typeof(VsChrome), new FrameworkPropertyMetadata(false));
        /// <summary>Shows the key that folds the window to its title bar.</summary>
        public static bool GetShowCollapse(DependencyObject o) => (bool)o.GetValue(ShowCollapseProperty);
        /// <summary>Shows the key that folds the window to its title bar.</summary>
        public static void SetShowCollapse(DependencyObject o, bool value) => o.SetValue(ShowCollapseProperty, value);

        /// <summary>Defines the ShowMinimise property.</summary>
        public static readonly DependencyProperty ShowMinimiseProperty = DependencyProperty.RegisterAttached(
            "ShowMinimise", typeof(bool), typeof(VsChrome), new FrameworkPropertyMetadata(true));
        /// <summary>Shows the minimise key.</summary>
        public static bool GetShowMinimise(DependencyObject o) => (bool)o.GetValue(ShowMinimiseProperty);
        /// <summary>Shows the minimise key.</summary>
        public static void SetShowMinimise(DependencyObject o, bool value) => o.SetValue(ShowMinimiseProperty, value);

        /// <summary>Defines the ShowMaximise property.</summary>
        public static readonly DependencyProperty ShowMaximiseProperty = DependencyProperty.RegisterAttached(
            "ShowMaximise", typeof(bool), typeof(VsChrome), new FrameworkPropertyMetadata(true));
        /// <summary>Shows the maximise key.</summary>
        public static bool GetShowMaximise(DependencyObject o) => (bool)o.GetValue(ShowMaximiseProperty);
        /// <summary>Shows the maximise key.</summary>
        public static void SetShowMaximise(DependencyObject o, bool value) => o.SetValue(ShowMaximiseProperty, value);

        /// <summary>Set by <see cref="FullScreenCommand"/>; the bars show the exit glyph and hide maximise.</summary>
        public static readonly DependencyProperty IsFullScreenProperty = DependencyProperty.RegisterAttached(
            "IsFullScreen", typeof(bool), typeof(VsChrome), new FrameworkPropertyMetadata(false));
        /// <summary>Whether the window fills the screen.</summary>
        public static bool GetIsFullScreen(DependencyObject o) => (bool)o.GetValue(IsFullScreenProperty);
        /// <summary>Whether the window fills the screen.</summary>
        public static void SetIsFullScreen(DependencyObject o, bool value) => o.SetValue(IsFullScreenProperty, value);

        /// <summary>Set by <see cref="CollapseCommand"/>; the frame hides the body and the key shows the expand glyph.</summary>
        public static readonly DependencyProperty IsCollapsedProperty = DependencyProperty.RegisterAttached(
            "IsCollapsed", typeof(bool), typeof(VsChrome), new FrameworkPropertyMetadata(false));
        /// <summary>Whether the window is folded to its title bar.</summary>
        public static bool GetIsCollapsed(DependencyObject o) => (bool)o.GetValue(IsCollapsedProperty);
        /// <summary>Whether the window is folded to its title bar.</summary>
        public static void SetIsCollapsed(DependencyObject o, bool value) => o.SetValue(IsCollapsedProperty, value);

        /// <summary>Stroke of the caption glyphs, inherited from the key (the macOS keys draw them at 9 px with a 1.2 stroke, as the web does).</summary>
        public static readonly DependencyProperty GlyphStrokeProperty = DependencyProperty.RegisterAttached(
            "GlyphStroke", typeof(double), typeof(VsChrome), new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.Inherits));
        /// <summary>The thickness of the lines in a caption key.</summary>
        public static double GetGlyphStroke(DependencyObject o) => (double)o.GetValue(GlyphStrokeProperty);
        /// <summary>The thickness of the lines in a caption key.</summary>
        public static void SetGlyphStroke(DependencyObject o, double value) => o.SetValue(GlyphStrokeProperty, value);

        private sealed record Before(WindowStyle Style, ResizeMode Resize, WindowState State);
        private static readonly DependencyProperty BeforeProperty = DependencyProperty.RegisterAttached(
            "Before", typeof(Before), typeof(VsChrome), new PropertyMetadata(null));
        private sealed record Folded(double Height, double MinHeight, SizeToContent Size);
        private static readonly DependencyProperty FoldedProperty = DependencyProperty.RegisterAttached(
            "Folded", typeof(Folded), typeof(VsChrome), new PropertyMetadata(null));

        private static void OnEnable(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not Window w || e.NewValue is not true) return;
            w.CommandBindings.Add(new CommandBinding(MinimiseCommand, (_, _) => w.WindowState = WindowState.Minimized));
            w.CommandBindings.Add(new CommandBinding(MaximiseCommand,
                (_, _) => w.WindowState = w.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized,
                (_, a) => a.CanExecute = !GetIsFullScreen(w) && !GetIsCollapsed(w) && w.ResizeMode is ResizeMode.CanResize or ResizeMode.CanResizeWithGrip));
            w.CommandBindings.Add(new CommandBinding(CloseCommand, (_, _) => w.Close()));
            w.CommandBindings.Add(new CommandBinding(PinCommand, (_, _) => w.Topmost = !w.Topmost));
            w.CommandBindings.Add(new CommandBinding(FullScreenCommand, (_, _) => ToggleFullScreen(w), (_, a) => a.CanExecute = GetShowFullScreen(w) && !GetIsCollapsed(w)));
            w.CommandBindings.Add(new CommandBinding(CollapseCommand, (_, _) => ToggleCollapse(w),
                (_, a) => a.CanExecute = w.WindowState == WindowState.Normal && !GetIsFullScreen(w)));
            w.CommandBindings.Add(new CommandBinding(MainMenuCommand, (_, a) =>
            {
                if (GetMainMenu(w) is not { } menu) return;
                menu.PlacementTarget = a.OriginalSource as UIElement ?? w;
                menu.Placement = PlacementMode.Bottom;
                menu.IsOpen = true;
            }, (_, a) => a.CanExecute = GetMainMenu(w) != null));
        }

        /// <summary>Full screen: no frame, no resize, the whole monitor. Again to go back to how it was.</summary>
        public static void ToggleFullScreen(Window w)
        {
            if (w.GetValue(BeforeProperty) is Before b)
            {
                w.WindowStyle = b.Style;
                w.ResizeMode = b.Resize;
                w.WindowState = b.State == WindowState.Minimized ? WindowState.Normal : b.State;
                w.ClearValue(BeforeProperty);
                SetIsFullScreen(w, false);
                return;
            }
            w.SetValue(BeforeProperty, new Before(w.WindowStyle, w.ResizeMode, w.WindowState));
            w.WindowState = WindowState.Normal; // so the monitor is taken whole on the next line
            w.WindowStyle = WindowStyle.None;
            w.ResizeMode = ResizeMode.NoResize;
            w.WindowState = WindowState.Maximized;
            SetIsFullScreen(w, true);
        }

        /// <summary>Folds the window to its title bar (the body hides and the height follows the bar). Again to unfold to the old height.</summary>
        public static void ToggleCollapse(Window w)
        {
            if (w.GetValue(FoldedProperty) is Folded f)
            {
                SetIsCollapsed(w, false);
                w.SizeToContent = f.Size;
                w.MinHeight = f.MinHeight;
                if (f.Size is SizeToContent.Manual or SizeToContent.Width) w.Height = f.Height;
                w.ClearValue(FoldedProperty);
                return;
            }
            w.SetValue(FoldedProperty, new Folded(w.ActualHeight, w.MinHeight, w.SizeToContent));
            SetIsCollapsed(w, true);
            w.MinHeight = 0;
            w.SizeToContent = w.SizeToContent is SizeToContent.Width or SizeToContent.WidthAndHeight ? SizeToContent.WidthAndHeight : SizeToContent.Height;
        }
    }

    /// <summary>Visible for true, a non-empty string or any other value; collapsed for false, null and "". Key: Vs.Chrome.Visible.</summary>
    public sealed class VsVisible : IValueConverter
    {
        /// <inheritdoc/>
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch
        {
            null => Visibility.Collapsed,
            bool b => b ? Visibility.Visible : Visibility.Collapsed,
            string s => s.Length > 0 ? Visibility.Visible : Visibility.Collapsed,
            _ => Visibility.Visible,
        };
        /// <inheritdoc/>
        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
    }

    /// <summary>Capitals, for the Studio and Tool titles and Studio tabs (the web's text-transform: uppercase). Key: Vs.Chrome.Upper.</summary>
    public sealed class VsUpper : IValueConverter
    {
        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => (value as string)?.ToUpper(culture) ?? value;
        /// <inheritdoc/>
        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
    }
}
