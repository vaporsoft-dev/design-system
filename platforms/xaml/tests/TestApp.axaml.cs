using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;

[assembly: AvaloniaTestApplication(typeof(Vaporsoft.Tests.TestApp))]

namespace Vaporsoft.Tests;

public class TestApp : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<TestApp>()
        .UseSkia()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}

/// <summary>A window with one control in it, for a test to look at and press keys in.</summary>
public sealed class Stage : IDisposable
{
    public Window Window { get; }

    public Stage(Control content, string theme = "Light", double width = 400, double height = 300)
    {
        // Nothing moves in a test that does not ask for it.
        Motion.IsReduced = true;
        Application.Current!.RequestedThemeVariant = theme == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;
        Window = new Window { Width = width, Height = height, Content = content, Padding = new Thickness(20), Background = Brushes.Magenta };
        Window.Show();
        Run();
    }

    public static void Run() => Dispatcher.UIThread.RunJobs();

    public void Press(Key key, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        Window.KeyPress(key, modifiers, PhysicalKey.None, null);
        Window.KeyRelease(key, modifiers, PhysicalKey.None, null);
        Run();
    }

    public void Focus(Control control)
    {
        control.Focus(NavigationMethod.Tab);
        Run();
    }

    public Point Point(Visual target)
    {
        var at = target.TranslatePoint(new Point(target.Bounds.Width / 2, target.Bounds.Height / 2), Window)!.Value;
        Window.MouseMove(at);
        Run();
        return at;
    }

    public void Click(Visual target)
    {
        var at = Point(target);
        Window.MouseDown(at, MouseButton.Left);
        Window.MouseUp(at, MouseButton.Left);
        Run();
    }

    public Rect Bounds(Visual v) => new Rect(v.Bounds.Size).TransformToAABB(v.TransformToVisual(Window)!.Value);

    public T Part<T>(Visual inside, string name) where T : Control =>
        inside.GetVisualDescendants().OfType<T>().Single(c => c.Name == name);

    /// <summary>The colour on screen at a point of the window.</summary>
    public Color Pixel(double x, double y)
    {
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
        using var frame = Window.CaptureRenderedFrame()!;
        using var pixels = new WriteableBitmap(frame.PixelSize, frame.Dpi, PixelFormat.Bgra8888, AlphaFormat.Premul);
        using var locked = pixels.Lock();
        frame.CopyPixels(new PixelRect(frame.PixelSize), locked.Address, locked.RowBytes * frame.PixelSize.Height, locked.RowBytes);
        var at = (int)y * locked.RowBytes + (int)x * 4;
        byte At(int i) => System.Runtime.InteropServices.Marshal.ReadByte(locked.Address, at + i);
        return frame.Format == PixelFormat.Rgba8888 ? Color.FromRgb(At(0), At(1), At(2)) : Color.FromRgb(At(2), At(1), At(0));
    }

    public static Color Token(string key)
    {
        var app = Application.Current!;
        Assert.True(app.TryGetResource(key, app.ActualThemeVariant, out var found), $"No resource {key}");
        return found is ISolidColorBrush b ? b.Color : (Color)found!;
    }

    public void Dispose() => Window.Close();
}
