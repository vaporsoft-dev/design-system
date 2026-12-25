using System;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Shell;

namespace Vaporsoft
{
    /// <summary>
    /// Custom window chrome for WPF, used through the window styles in Vaporsoft.Chrome.xaml:
    ///   &lt;Window Style="{StaticResource Vs.Window}" Title="Kata" vs:VsChrome.Subtitle="sensors"&gt;
    /// The seven windows of the web and Avalonia: Vs.Window (Tray), Vs.Window.Lines, Vs.Window.Bench, Vs.Window.Chamber,
    /// Vs.Window.Rack, Vs.Window.Section and Vs.Window.Slide, which only set <see cref="LookProperty"/>.
    /// The bar is a <see cref="VsTitleBar"/>. A System.Windows.Shell.WindowChrome keeps moving, double-click maximise,
    /// snapping and edge resizing the system's own. The keys run the commands below; <see cref="EnableProperty"/>,
    /// which the styles set, binds them on the window. The attached properties fill the bar:
    ///   &lt;vs:VsChrome.Tools&gt;&lt;vs:AppMenu Menu="…"/&gt;&lt;vs:LockSwitch/&gt;&lt;/vs:VsChrome.Tools&gt;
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
        /// <summary>Puts the window in a place on its screen: the parameter is a Rect in shares of the screen without the taskbar.</summary>
        public static readonly RoutedUICommand SnapCommand = new("Snap", "Snap", typeof(VsChrome));

        static DependencyProperty Of<T>(string name, object? value, PropertyChangedCallback? changed = null) => Of<T>(name, value, FrameworkPropertyMetadataOptions.None, changed);
        static DependencyProperty Of<T>(string name, object? value, FrameworkPropertyMetadataOptions options, PropertyChangedCallback? changed = null) =>
            DependencyProperty.RegisterAttached(name, typeof(T), typeof(VsChrome), new FrameworkPropertyMetadata(value, options, changed));

        /// <summary>Defines the Enable property.</summary>
        public static readonly DependencyProperty EnableProperty = Of<bool>("Enable", false, OnEnable);
        /// <summary>Whether the window runs the commands of its keys and moves by its bar. The Vs.Window styles set it.</summary>
        public static bool GetEnable(DependencyObject o) => (bool)o.GetValue(EnableProperty);
        /// <summary>Whether the window runs the commands of its keys and moves by its bar. The Vs.Window styles set it.</summary>
        public static void SetEnable(DependencyObject o, bool value) => o.SetValue(EnableProperty, value);

        /// <summary>Defines the Look property.</summary>
        public static readonly DependencyProperty LookProperty = Of<WindowLook>("Look", WindowLook.System);
        /// <summary>Which of the seven windows it is. System is the one of the computer, which is Tray here.</summary>
        public static WindowLook GetLook(DependencyObject o) => (WindowLook)o.GetValue(LookProperty);
        /// <summary>Which of the seven windows it is. System is the one of the computer, which is Tray here.</summary>
        public static void SetLook(DependencyObject o, WindowLook value) => o.SetValue(LookProperty, value);

        /// <summary>Defines the Mark property.</summary>
        public static readonly DependencyProperty MarkProperty = Of<string>("Mark", "仮");
        /// <summary>The kanji of the app, for the heading of Section. Empty shows none.</summary>
        public static string? GetMark(DependencyObject o) => (string?)o.GetValue(MarkProperty);
        /// <summary>The kanji of the app, for the heading of Section. Empty shows none.</summary>
        public static void SetMark(DependencyObject o, string? value) => o.SetValue(MarkProperty, value);

        /// <summary>Defines the Subtitle property.</summary>
        public static readonly DependencyProperty SubtitleProperty = Of<string>("Subtitle", null);
        /// <summary>The document or the page. A PathBar takes its place.</summary>
        public static string? GetSubtitle(DependencyObject o) => (string?)o.GetValue(SubtitleProperty);
        /// <summary>The document or the page. A PathBar takes its place.</summary>
        public static void SetSubtitle(DependencyObject o, string? value) => o.SetValue(SubtitleProperty, value);

        /// <summary>Defines the Note property.</summary>
        public static readonly DependencyProperty NoteProperty = Of<string>("Note", null);
        /// <summary>A sentence under the subtitle, for the heading of Chamber and Section.</summary>
        public static string? GetNote(DependencyObject o) => (string?)o.GetValue(NoteProperty);
        /// <summary>A sentence under the subtitle, for the heading of Chamber and Section.</summary>
        public static void SetNote(DependencyObject o, string? value) => o.SetValue(NoteProperty, value);

        /// <summary>Defines the Keys property.</summary>
        public static readonly DependencyProperty KeysProperty = Of<WindowKeys>("Keys", WindowKeys.Auto);
        /// <summary>Which window keys it has: Auto is close alone in Bench, and all three in the others.</summary>
        public static WindowKeys GetKeys(DependencyObject o) => (WindowKeys)o.GetValue(KeysProperty);
        /// <summary>Which window keys it has: Auto is close alone in Bench, and all three in the others.</summary>
        public static void SetKeys(DependencyObject o, WindowKeys value) => o.SetValue(KeysProperty, value);

        /// <summary>Defines the IsLauncherWide property.</summary>
        public static readonly DependencyProperty IsLauncherWideProperty = Of<bool>("IsLauncherWide", false);
        /// <summary>Whether the launcher of Rack shows names beside its icons.</summary>
        public static bool GetIsLauncherWide(DependencyObject o) => (bool)o.GetValue(IsLauncherWideProperty);
        /// <summary>Whether the launcher of Rack shows names beside its icons.</summary>
        public static void SetIsLauncherWide(DependencyObject o, bool value) => o.SetValue(IsLauncherWideProperty, value);

        /// <summary>Defines the Menu property.</summary>
        public static readonly DependencyProperty MenuProperty = Of<object>("Menu", null);
        /// <summary>A menu bar after the title.</summary>
        public static object? GetMenu(DependencyObject o) => (object?)o.GetValue(MenuProperty);
        /// <summary>A menu bar after the title.</summary>
        public static void SetMenu(DependencyObject o, object? value) => o.SetValue(MenuProperty, value);

        /// <summary>Defines the Center property.</summary>
        public static readonly DependencyProperty CenterProperty = Of<object>("Center", null);
        /// <summary>A field of your own in the middle of the bar.</summary>
        public static object? GetCenter(DependencyObject o) => (object?)o.GetValue(CenterProperty);
        /// <summary>A field of your own in the middle of the bar.</summary>
        public static void SetCenter(DependencyObject o, object? value) => o.SetValue(CenterProperty, value);

        /// <summary>Defines the Sidebar property.</summary>
        public static readonly DependencyProperty SidebarProperty = Of<object>("Sidebar", null);
        /// <summary>What stands in the side panel, usually a Sidebar. For two to six pages a ViewSwitcher in Tools does the same.</summary>
        public static object? GetSidebar(DependencyObject o) => (object?)o.GetValue(SidebarProperty);
        /// <summary>What stands in the side panel, usually a Sidebar. For two to six pages a ViewSwitcher in Tools does the same.</summary>
        public static void SetSidebar(DependencyObject o, object? value) => o.SetValue(SidebarProperty, value);

        /// <summary>Defines the SidebarWidth property.</summary>
        public static readonly DependencyProperty SidebarWidthProperty = Of<double>("SidebarWidth", 240.0);
        /// <summary>The width of the side panel with that Sidebar.</summary>
        public static double GetSidebarWidth(DependencyObject o) => (double)o.GetValue(SidebarWidthProperty);
        /// <summary>The width of the side panel with that Sidebar.</summary>
        public static void SetSidebarWidth(DependencyObject o, double value) => o.SetValue(SidebarWidthProperty, value);

        /// <summary>Defines the IsSidebarOpen property.</summary>
        public static readonly DependencyProperty IsSidebarOpenProperty = Of<bool>("IsSidebarOpen", true, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault);
        /// <summary>Whether the side panel shows.</summary>
        public static bool GetIsSidebarOpen(DependencyObject o) => (bool)o.GetValue(IsSidebarOpenProperty);
        /// <summary>Whether the side panel shows.</summary>
        public static void SetIsSidebarOpen(DependencyObject o, bool value) => o.SetValue(IsSidebarOpenProperty, value);

        /// <summary>Defines the Footer property.</summary>
        public static readonly DependencyProperty FooterProperty = Of<object>("Footer", null);
        /// <summary>What stands below the content, such as a StatusBar.</summary>
        public static object? GetFooter(DependencyObject o) => (object?)o.GetValue(FooterProperty);
        /// <summary>What stands below the content, such as a StatusBar.</summary>
        public static void SetFooter(DependencyObject o, object? value) => o.SetValue(FooterProperty, value);

        /// <summary>Defines the ShowPin property.</summary>
        public static readonly DependencyProperty ShowPinProperty = Of<bool>("ShowPin", false);
        /// <summary>Shows the key that keeps the window on top.</summary>
        public static bool GetShowPin(DependencyObject o) => (bool)o.GetValue(ShowPinProperty);
        /// <summary>Shows the key that keeps the window on top.</summary>
        public static void SetShowPin(DependencyObject o, bool value) => o.SetValue(ShowPinProperty, value);

        /// <summary>Defines the ShowFullScreen property.</summary>
        public static readonly DependencyProperty ShowFullScreenProperty = Of<bool>("ShowFullScreen", false);
        /// <summary>Shows the full screen key.</summary>
        public static bool GetShowFullScreen(DependencyObject o) => (bool)o.GetValue(ShowFullScreenProperty);
        /// <summary>Shows the full screen key.</summary>
        public static void SetShowFullScreen(DependencyObject o, bool value) => o.SetValue(ShowFullScreenProperty, value);

        /// <summary>Defines the ShowCollapse property.</summary>
        public static readonly DependencyProperty ShowCollapseProperty = Of<bool>("ShowCollapse", false);
        /// <summary>Shows the key that rolls the window up.</summary>
        public static bool GetShowCollapse(DependencyObject o) => (bool)o.GetValue(ShowCollapseProperty);
        /// <summary>Shows the key that rolls the window up.</summary>
        public static void SetShowCollapse(DependencyObject o, bool value) => o.SetValue(ShowCollapseProperty, value);

        /// <summary>Defines the ShowSnap property.</summary>
        public static readonly DependencyProperty ShowSnapProperty = Of<bool>("ShowSnap", false);
        /// <summary>Shows the key with places on the screen for the window.</summary>
        public static bool GetShowSnap(DependencyObject o) => (bool)o.GetValue(ShowSnapProperty);
        /// <summary>Shows the key with places on the screen for the window.</summary>
        public static void SetShowSnap(DependencyObject o, bool value) => o.SetValue(ShowSnapProperty, value);

        /// <summary>Defines the ShowPanelKey property.</summary>
        public static readonly DependencyProperty ShowPanelKeyProperty = Of<bool>("ShowPanelKey", false);
        /// <summary>Shows the key that folds the sidebar away.</summary>
        public static bool GetShowPanelKey(DependencyObject o) => (bool)o.GetValue(ShowPanelKeyProperty);
        /// <summary>Shows the key that folds the sidebar away.</summary>
        public static void SetShowPanelKey(DependencyObject o, bool value) => o.SetValue(ShowPanelKeyProperty, value);

        /// <summary>Defines the ShowMinimise property.</summary>
        public static readonly DependencyProperty ShowMinimiseProperty = Of<bool>("ShowMinimise", true);
        /// <summary>Shows the minimise key.</summary>
        public static bool GetShowMinimise(DependencyObject o) => (bool)o.GetValue(ShowMinimiseProperty);
        /// <summary>Shows the minimise key.</summary>
        public static void SetShowMinimise(DependencyObject o, bool value) => o.SetValue(ShowMinimiseProperty, value);

        /// <summary>Defines the ShowMaximise property.</summary>
        public static readonly DependencyProperty ShowMaximiseProperty = Of<bool>("ShowMaximise", true);
        /// <summary>Shows the maximise key.</summary>
        public static bool GetShowMaximise(DependencyObject o) => (bool)o.GetValue(ShowMaximiseProperty);
        /// <summary>Shows the maximise key.</summary>
        public static void SetShowMaximise(DependencyObject o, bool value) => o.SetValue(ShowMaximiseProperty, value);

        /// <summary>Defines the IsFullScreen property.</summary>
        public static readonly DependencyProperty IsFullScreenProperty = Of<bool>("IsFullScreen", false);
        /// <summary>Whether the window fills the screen. FullScreenCommand sets it.</summary>
        public static bool GetIsFullScreen(DependencyObject o) => (bool)o.GetValue(IsFullScreenProperty);
        /// <summary>Whether the window fills the screen. FullScreenCommand sets it.</summary>
        public static void SetIsFullScreen(DependencyObject o, bool value) => o.SetValue(IsFullScreenProperty, value);

        /// <summary>Defines the IsCollapsed property.</summary>
        public static readonly DependencyProperty IsCollapsedProperty = Of<bool>("IsCollapsed", false);
        /// <summary>Whether the window is rolled up to its title bar. CollapseCommand sets it.</summary>
        public static bool GetIsCollapsed(DependencyObject o) => (bool)o.GetValue(IsCollapsedProperty);
        /// <summary>Whether the window is rolled up to its title bar. CollapseCommand sets it.</summary>
        public static void SetIsCollapsed(DependencyObject o, bool value) => o.SetValue(IsCollapsedProperty, value);

        // Not called ToolsProperty: then XAML asks GetTools for the list and adds to it.
        static readonly DependencyProperty ListProperty = Of<ControlList>("ToolList", null);
        /// <summary>The parts of the bar, such as an AppMenu or a LockSwitch, and controls of your own before the window keys.</summary>
        public static ControlList GetTools(DependencyObject o)
        {
            if (o.GetValue(ListProperty) is ControlList list) return list;
            o.SetValue(ListProperty, list = new(_ => { }, _ => { }));
            return list;
        }
        internal static void ShareTools(Window window, ControlList tools) => window.SetValue(ListProperty, tools);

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
            w.CommandBindings.Add(new CommandBinding(FullScreenCommand, (_, _) => ToggleFullScreen(w), (_, a) => a.CanExecute = (GetShowFullScreen(w) || GetIsFullScreen(w)) && !GetIsCollapsed(w)));
            w.CommandBindings.Add(new CommandBinding(CollapseCommand, (_, _) => ToggleCollapse(w),
                (_, a) => a.CanExecute = w.WindowState == WindowState.Normal && !GetIsFullScreen(w)));
            w.CommandBindings.Add(new CommandBinding(SnapCommand, (_, a) => { if (a.Parameter is Rect zone) Snap(w, zone); },
                (_, a) => a.CanExecute = !GetIsFullScreen(w) && !GetIsCollapsed(w) && w.ResizeMode is ResizeMode.CanResize or ResizeMode.CanResizeWithGrip));
            Caption(w);
        }

        // Moving, double-click, snapping and resizing stay the system's own: it only has to know where the bar ends.
        internal static void Caption(Window w, double bottom = 48) => w.SetCurrentValue(WindowChrome.WindowChromeProperty, new WindowChrome
        {
            CaptionHeight = bottom, ResizeBorderThickness = new Thickness(6), GlassFrameThickness = new Thickness(0), CornerRadius = new CornerRadius(0), UseAeroCaptionButtons = false,
        });

        /// <summary>Puts the window in a place on the screen that it is on, in shares of that screen without the taskbar.</summary>
        public static void Snap(Window w, Rect zone)
        {
            var hwnd = new WindowInteropHelper(w).Handle;
            var screen = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
            if (hwnd == 0 || !GetMonitorInfo(MonitorFromWindow(hwnd, 2), ref screen)) return;
            w.WindowState = WindowState.Normal;
            var (x, y, width, height) = (screen.Left, screen.Top, screen.Right - screen.Left, screen.Bottom - screen.Top);
            SetWindowPos(hwnd, 0, x + (int)(zone.X * width), y + (int)(zone.Y * height), (int)Math.Round(zone.Width * width), (int)Math.Round(zone.Height * height), 0x14); // in the same order, without the focus
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MonitorInfo
        {
            public int Size;
            readonly int _left, _top, _right, _bottom; // the whole screen
            public int Left, Top, Right, Bottom;       // without the taskbar
            readonly int _flags;
        }
        [DllImport("user32.dll")] private static extern nint MonitorFromWindow(nint hwnd, int flags);
        [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")] private static extern bool GetMonitorInfo(nint monitor, ref MonitorInfo info);
        [DllImport("user32.dll")] private static extern bool SetWindowPos(nint hwnd, nint after, int x, int y, int width, int height, int flags);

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

    /// <summary>Capitals, the text-transform: uppercase of the web. Key: Vs.Files.Upper.</summary>
    public sealed class VsUpper : IValueConverter
    {
        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => (value as string)?.ToUpper(culture) ?? value;
        /// <inheritdoc/>
        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
    }

    // The bar in the template of a window: it takes the tools of the window, and asks it by its commands.
    public partial class VsTitleBar
    {
        Window? _window;

        partial void Join()
        {
            if (_window != null || TemplatedParent is not Window window) return;
            _window = window;
            var tools = VsChrome.GetTools(window);
            void Share() { Tools.Clear(); foreach (var tool in tools) Tools.Add(tool); }
            tools.CollectionChanged += (_, _) => Share();
            Share();
            if (window.Template.FindName("PART_Frame", window) is Border frame) frame.BorderBrush = Skin[Hue.Edge];
            // Down to the end of the bar the window is moved. What can be pressed there says so itself.
            if (window.Template.FindName("PART_Stage", window) is VsWindowStage stage) stage.Placed += () => VsChrome.Caption(window, stage.BarBottom);
        }

        partial void Run(VsWindowAction action, Rect? zone) => (action switch
        {
            VsWindowAction.Minimise => VsChrome.MinimiseCommand,
            VsWindowAction.Close => VsChrome.CloseCommand,
            VsWindowAction.Pin => VsChrome.PinCommand,
            VsWindowAction.FullScreen => VsChrome.FullScreenCommand,
            VsWindowAction.Collapse => VsChrome.CollapseCommand,
            VsWindowAction.Snap => VsChrome.SnapCommand,
            _ => VsChrome.MaximiseCommand,
        }).Execute(zone, this);
    }
}
