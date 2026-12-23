using System.Windows;
using System.Windows.Input;

namespace Vaporsoft
{
    /// <summary>
    /// Custom window chrome for WPF, used through the Vs.Window style in Vaporsoft.Chrome.xaml:
    ///   &lt;Window Style="{StaticResource Vs.Window}" Title="Kata" vs:VsChrome.Subtitle="sensors"&gt;
    /// The style sets a System.Windows.Shell.WindowChrome (36 px caption, 6 px resize border, no glass),
    /// so moving, double-click maximise, snapping and edge resizing stay the system's own. The caption keys
    /// run the commands below; <see cref="EnableProperty"/>, which the style sets, binds them on the window.
    /// Attached properties fill the bar: Mark (the seal's kanji), Subtitle, TitleContent (a menu bar or
    /// tabs after the title), Tools (keys before the caption keys), ShowPin and ShowFullScreen.
    /// </summary>
    public static class VsChrome
    {
        public static readonly RoutedUICommand MinimiseCommand = new("Minimise", "Minimise", typeof(VsChrome));
        public static readonly RoutedUICommand MaximiseCommand = new("Maximise", "Maximise", typeof(VsChrome));
        public static readonly RoutedUICommand CloseCommand = new("Close", "Close", typeof(VsChrome));
        public static readonly RoutedUICommand PinCommand = new("Keep on top", "Pin", typeof(VsChrome));
        public static readonly RoutedUICommand FullScreenCommand = new("Full screen", "FullScreen", typeof(VsChrome), new InputGestureCollection { new KeyGesture(Key.F11) });

        public static readonly DependencyProperty EnableProperty = DependencyProperty.RegisterAttached(
            "Enable", typeof(bool), typeof(VsChrome), new PropertyMetadata(false, OnEnable));
        public static bool GetEnable(DependencyObject o) => (bool)o.GetValue(EnableProperty);
        public static void SetEnable(DependencyObject o, bool value) => o.SetValue(EnableProperty, value);

        public static readonly DependencyProperty MarkProperty = DependencyProperty.RegisterAttached(
            "Mark", typeof(string), typeof(VsChrome), new FrameworkPropertyMetadata("仮"));
        public static string? GetMark(DependencyObject o) => (string?)o.GetValue(MarkProperty);
        public static void SetMark(DependencyObject o, string? value) => o.SetValue(MarkProperty, value);

        public static readonly DependencyProperty SubtitleProperty = DependencyProperty.RegisterAttached(
            "Subtitle", typeof(string), typeof(VsChrome), new FrameworkPropertyMetadata(null));
        public static string? GetSubtitle(DependencyObject o) => (string?)o.GetValue(SubtitleProperty);
        public static void SetSubtitle(DependencyObject o, string? value) => o.SetValue(SubtitleProperty, value);

        public static readonly DependencyProperty TitleContentProperty = DependencyProperty.RegisterAttached(
            "TitleContent", typeof(object), typeof(VsChrome), new FrameworkPropertyMetadata(null));
        public static object? GetTitleContent(DependencyObject o) => o.GetValue(TitleContentProperty);
        public static void SetTitleContent(DependencyObject o, object? value) => o.SetValue(TitleContentProperty, value);

        public static readonly DependencyProperty ToolsProperty = DependencyProperty.RegisterAttached(
            "Tools", typeof(object), typeof(VsChrome), new FrameworkPropertyMetadata(null));
        public static object? GetTools(DependencyObject o) => o.GetValue(ToolsProperty);
        public static void SetTools(DependencyObject o, object? value) => o.SetValue(ToolsProperty, value);

        public static readonly DependencyProperty ShowPinProperty = DependencyProperty.RegisterAttached(
            "ShowPin", typeof(bool), typeof(VsChrome), new FrameworkPropertyMetadata(false));
        public static bool GetShowPin(DependencyObject o) => (bool)o.GetValue(ShowPinProperty);
        public static void SetShowPin(DependencyObject o, bool value) => o.SetValue(ShowPinProperty, value);

        public static readonly DependencyProperty ShowFullScreenProperty = DependencyProperty.RegisterAttached(
            "ShowFullScreen", typeof(bool), typeof(VsChrome), new FrameworkPropertyMetadata(false));
        public static bool GetShowFullScreen(DependencyObject o) => (bool)o.GetValue(ShowFullScreenProperty);
        public static void SetShowFullScreen(DependencyObject o, bool value) => o.SetValue(ShowFullScreenProperty, value);

        /// <summary>Set by <see cref="FullScreenCommand"/>; the template shows the exit glyph and hides maximise.</summary>
        public static readonly DependencyProperty IsFullScreenProperty = DependencyProperty.RegisterAttached(
            "IsFullScreen", typeof(bool), typeof(VsChrome), new FrameworkPropertyMetadata(false));
        public static bool GetIsFullScreen(DependencyObject o) => (bool)o.GetValue(IsFullScreenProperty);
        public static void SetIsFullScreen(DependencyObject o, bool value) => o.SetValue(IsFullScreenProperty, value);

        private sealed record Before(WindowStyle Style, ResizeMode Resize, WindowState State);
        private static readonly DependencyProperty BeforeProperty = DependencyProperty.RegisterAttached(
            "Before", typeof(Before), typeof(VsChrome), new PropertyMetadata(null));

        private static void OnEnable(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not Window w || e.NewValue is not true) return;
            w.CommandBindings.Add(new CommandBinding(MinimiseCommand, (_, _) => w.WindowState = WindowState.Minimized));
            w.CommandBindings.Add(new CommandBinding(MaximiseCommand,
                (_, _) => w.WindowState = w.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized,
                (_, a) => a.CanExecute = !GetIsFullScreen(w) && w.ResizeMode is ResizeMode.CanResize or ResizeMode.CanResizeWithGrip));
            w.CommandBindings.Add(new CommandBinding(CloseCommand, (_, _) => w.Close()));
            w.CommandBindings.Add(new CommandBinding(PinCommand, (_, _) => w.Topmost = !w.Topmost));
            w.CommandBindings.Add(new CommandBinding(FullScreenCommand, (_, _) => ToggleFullScreen(w), (_, a) => a.CanExecute = GetShowFullScreen(w)));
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
    }
}
