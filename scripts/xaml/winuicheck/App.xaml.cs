// Options: the folder of the repository, --theme Light|Dark, --shots <folder>.
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Vaporsoft;
using Windows.Graphics.Imaging;

namespace WinUiCheck;

public partial class App : Application
{
    static readonly string[] Args = Environment.GetCommandLineArgs()[1..];
    static readonly string Repo = Args.FirstOrDefault(a => !a.StartsWith('-')) ?? ".";
    static readonly string? Shots = Option("--shots");
    static readonly string Theme = Option("--theme") ?? "Light";

    readonly List<string> _faults = [];
    Window? _last;
    string _doing = "the start";

    static string? Option(string name) => Array.IndexOf(Args, name) is >= 0 and var i && i + 1 < Args.Length ? Path.GetFullPath(Args[i + 1]) is var full && name == "--shots" ? full : Args[i + 1] : null;

    public App()
    {
        InitializeComponent();
        DispatcherShutdownMode = DispatcherShutdownMode.OnExplicitShutdown;
        DebugSettings.IsBindingTracingEnabled = true;
        DebugSettings.BindingFailed += (_, e) => Fault(e.Message);
        DebugSettings.IsXamlResourceReferenceTracingEnabled = true;
        DebugSettings.XamlResourceReferenceFailed += (_, e) => Fault(e.Message.Split('\n')[0].Replace("Beginning search for resource with key", "no resource named"));
        UnhandledException += (_, e) => { e.Handled = true; Fault($"after {_doing}: {e.Exception}"); Finish(); };
    }

    void Fault(string what) { if (!_faults.Contains(what)) { _faults.Add(what); Console.WriteLine($"  FAIL {what}"); } }

    void Finish()
    {
        Console.WriteLine(_faults.Count == 0 ? $"winui {Theme}: OK" : $"winui {Theme}: {_faults.Count} faults");
        Console.Out.Flush();
        Environment.Exit(_faults.Count == 0 ? 0 : 1);
    }

    protected override async void OnLaunched(LaunchActivatedEventArgs args)
    {
        // Nothing is on its way when a check looks. Drawings.cs turns motion on for its own part.
        Motion.IsReduced = true;
        VaporsoftTheme.OfApp!.Choice = Enum.Parse<ThemeChoice>(Theme);
        try
        {
            if (Option("--parts") is { } part) await new Parts(new WinUiStage(this)).Run(part);
            else { await Gallery(); await Files(); await Kit(); await new Parts(new WinUiStage(this)).Run(); }
        }
        catch (Exception e) { Fault(e.ToString()); }
        Finish();
    }

    /// <summary>Shows a part in a window outside the screen.</summary>
    async Task<Window> Open(UIElement part, double width, double height, double padding = 24)
    {
        if (part is FrameworkElement { Parent: Border old }) old.Child = null;
        var window = new Window { Content = new Border { Padding = new(padding), Child = part, Background = Brush("Bg") } };
        VaporsoftTheme.Follow(window);
        await Show(window, width, height);
        return window;
    }

    static Brush Brush(string token)
    {
        var colors = VaporsoftTheme.OfApp!.MergedDictionaries.Single(d => d.ThemeDictionaries.TryGetValue("Light", out var l) && ((ResourceDictionary)l).ContainsKey("Vs.Brush.Bg"));
        return (Brush)((ResourceDictionary)colors.ThemeDictionaries[Theme == "Dark" ? "Default" : "Light"])["Vs.Brush." + token];
    }

    async Task Show(Window window, double width, double height)
    {
        _doing = window is Vaporsoft.AppWindow own ? $"the {own.Look} window" : $"a window with {((window.Content as Border)?.Child ?? window.Content)?.GetType().Name}";
        // A private non-input QA desktop has no task switcher. Keep the standard path unchanged.
        if (!Args.Contains("--no-switcher-api")) window.AppWindow.IsShownInSwitchers = false;
        window.AppWindow.Move(new(-20000, -20000));
        window.Activate();
        var scale = window.Content.XamlRoot?.RasterizationScale ?? 1;
        window.AppWindow.Resize(new((int)(width * scale), (int)(height * scale)));
        // The app would end with its last window, so the one before closes when the next is there.
        _last?.Close();
        _last = window;
        await Settle();
    }

    /// <summary>Waits until bindings, layout and drawing are done.</summary>
    static async Task Settle()
    {
        var queue = DispatcherQueue.GetForCurrentThread();
        for (var i = 0; i < 3; i++)
        {
            var done = new TaskCompletionSource();
            queue.TryEnqueue(DispatcherQueuePriority.Low, () => done.SetResult());
            await done.Task;
            await Task.Delay(40);
        }
    }

    // The buttons that are not level with the field beside them.
    static IEnumerable<string> Uneven(DependencyObject root)
    {
        static bool Field(DependencyObject e) => e is TextBox or PasswordBox or ComboBox or NumberBox;
        bool Whole(DependencyObject e)
        {
            for (var up = VisualTreeHelper.GetParent(e); up != null; up = VisualTreeHelper.GetParent(up)) if (Field(up) || up is ButtonBase) return false;
            return true;
        }
        Level.Box At(FrameworkElement e)
        {
            // A field can have a header; its box is what the button stands beside.
            var box = All<Border>(e).FirstOrDefault(b => b.Name is "Box" or "Background") ?? e;
            var r = box.TransformToVisual(null).TransformBounds(new(0, 0, box.ActualWidth, box.ActualHeight));
            return new(e, e is ButtonBase { Content: string text } ? text : e.Name, r.Left, r.Top, r.Right, r.Bottom);
        }
        double Row(object a, object b)
        {
            var up = (DependencyObject)a;
            do up = VisualTreeHelper.GetParent(up); while (!All<FrameworkElement>(up).Contains(b));
            return ((FrameworkElement)up).ActualHeight;
        }
        var whole = All<FrameworkElement>(root).Where(e => (Field(e) || e is ButtonBase and not (CheckBox or RadioButton)) && Seen(e) && Whole(e)).ToArray();
        return Level.Faults(whole.Where(Field).Select(At).ToArray(), whole.Where(e => e is ButtonBase).Select(At), Row);
    }

    async Task Shoot(UIElement element, string name, nint window = 0)
    {
        foreach (var fault in Uneven(element)) Fault($"{name}: {fault}");
        if (Shots == null) return;
        Directory.CreateDirectory(Shots);
        // A menu is a window of its own, so it is drawn by itself.
        var (pixels, width, height) = element is MenuFlyoutPresenter ? await Drawn(element) : Picture.Of(window != 0 ? window : WinRT.Interop.WindowNative.GetWindowHandle(_last!));
        using var file = File.Create(Path.Combine(Shots, $"{name}-{Theme}.png"));
        var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, file.AsRandomAccessStream());
        encoder.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied, (uint)width, (uint)height, 96, 96, pixels);
        await encoder.FlushAsync();
    }

    static async Task<(byte[], int, int)> Drawn(UIElement element)
    {
        var picture = new RenderTargetBitmap();
        await picture.RenderAsync(element);
        return ((await picture.GetPixelsAsync()).ToArray(), picture.PixelWidth, picture.PixelHeight);
    }

    static double XamlScale(UIElement e) => e.XamlRoot.RasterizationScale;

    static IEnumerable<T> All<T>(DependencyObject inside)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(inside); i++)
        {
            var child = VisualTreeHelper.GetChild(inside, i);
            if (child is T found) yield return found;
            foreach (var deeper in All<T>(child)) yield return deeper;
        }
    }

    // Shown, with everything around it.
    static bool Seen(FrameworkElement e)
    {
        for (DependencyObject? at = e; at != null; at = VisualTreeHelper.GetParent(at)) if (at is UIElement { Visibility: Visibility.Collapsed }) return false;
        // A list keeps the rows it does not need far outside itself.
        return e.ActualWidth > 0 && e.TransformToVisual(null).TransformPoint(new()).Y > -1000;
    }

    static string[] TextsOf(DependencyObject o) => [.. All<TextBlock>(o).Where(Seen).Select(t => t.Text)];
}
