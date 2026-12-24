// npm run check:wpf (Windows only): opens every components/*/snippet.wpf.xaml in a window with the
// package's dictionaries, in light and dark, and fails if one does not load.
//   dotnet run --project scripts/xaml/wpfcheck -- <repo> [--only Name,Name] [--shots folder]
//   dotnet run --project scripts/xaml/wpfcheck -- <repo> --file page.xaml --shots folder [--size 640x400]
// In a page, the element named Focused gets the keyboard focus and shows its focus ring.
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        string? Option(string name) { var i = Array.IndexOf(args, name); return i < 0 ? null : args[i + 1]; }
        var repo = Path.GetFullPath(args.Length > 0 && !args[0].StartsWith("--") ? args[0] : ".");
        var only = Option("--only")?.Split(',').ToHashSet();
        var shots = Option("--shots");
        var size = (Option("--size") ?? "1280x900").Split('x').Select(double.Parse).ToArray();
        if (shots != null) Directory.CreateDirectory(shots);

        var pages = Option("--file") is { } file
            ? [file]
            : Directory.GetFiles(Path.Combine(repo, "components"), "snippet.wpf.xaml", SearchOption.AllDirectories).Order().ToArray();
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var errors = new List<string>();
        var count = 0;
        foreach (var theme in new[] { "Light", "Dark" })
        {
            app.Resources = new Vaporsoft.VaporsoftTheme { Choice = Enum.Parse<Vaporsoft.ThemeChoice>(theme) };
            if (only == null && Option("--file") == null) errors.AddRange(Plain(app).Select(e => $"plain controls ({theme.ToLower()}): {e}"));
            foreach (var page in pages)
            {
                var name = page.EndsWith("snippet.wpf.xaml") ? Path.GetFileName(Path.GetDirectoryName(page))! : Path.GetFileNameWithoutExtension(page);
                if (only != null && !only.Contains(name)) continue;
                count++;
                try { Render(File.ReadAllText(page), size, shots == null ? null : Path.Combine(shots, $"{name}-{theme.ToLower()}.png")); }
                catch (Exception e) { errors.Add($"{name} ({theme.ToLower()}): {(e.InnerException ?? e).Message.Split('\n')[0]}"); }
            }
        }
        foreach (var e in errors) Console.WriteLine("✗ " + e);
        Console.WriteLine($"{(errors.Count == 0 ? "PASS" : "FAIL")}: {errors.Count} errors in {count} WPF renders.");
        return errors.Count == 0 ? 0 : 1;
    }

    // Controls without a style have the look, variants have readable names, icons come by name, and the theme can change.
    static IEnumerable<string> Plain(Application app)
    {
        foreach (var (type, key) in new[] { (typeof(Button), "Button"), (typeof(CheckBox), "CheckBox"), (typeof(RadioButton), "RadioButton"), (typeof(TextBox), "TextBox"), (typeof(ComboBox), "ComboBox"), (typeof(Slider), "Slider") })
            if (app.TryFindResource(type) is not Style style || style.BasedOn == null || app.TryFindResource("Vs." + key) is not Style named || named.BasedOn != style.BasedOn)
                yield return $"{key} has no style of its own";
        if (app.TryFindResource("Vs.Button.Primary.Small") is not Style) yield return "no Vs.Button.Primary.Small";

        var icons = new StackPanel();
        foreach (var kind in new[] { "search", "file/pdf", "folder/music", "place/trash", "app/akira-win", "serach" })
            foreach (var size in new[] { 16.0, 32, 64 }) icons.Children.Add(new Vaporsoft.Icon { Kind = kind, Size = size });
        var window = new Window { Left = -20000, Top = -20000, ShowInTaskbar = false, ShowActivated = false, Content = icons };
        window.Show();
        window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        foreach (Vaporsoft.Icon icon in icons.Children)
            if (VisualTreeHelper.GetChildrenCount(icon) == 0 || icon.ActualWidth != icon.Size) yield return $"icon {icon.Kind} at {icon.Size} draws nothing";
        window.Close();

        var theme = (Vaporsoft.VaporsoftTheme)app.Resources;
        var before = (theme.Choice, ((SolidColorBrush)app.FindResource("Vs.Brush.Bg")).Color);
        theme.Choice = before.Choice == Vaporsoft.ThemeChoice.Dark ? Vaporsoft.ThemeChoice.Light : Vaporsoft.ThemeChoice.Dark;
        if (((SolidColorBrush)app.FindResource("Vs.Brush.Bg")).Color == before.Color) yield return "the theme does not change";
        theme.Choice = before.Choice;
        theme.HighContrast = true;
        if (((SolidColorBrush)app.FindResource("Vs.Brush.Line")).Color != ((SolidColorBrush)app.FindResource("Vs.Brush.Ink")).Color) yield return "HighContrast does not draw the lines in ink";
        theme.HighContrast = false;
    }

    static void Render(string xaml, double[] size, string? shot)
    {
        // Snippets are pasted into a page, so they carry no namespaces of their own.
        var context = new ParserContext();
        context.XmlnsDictionary.Add("", "http://schemas.microsoft.com/winfx/2006/xaml/presentation");
        context.XmlnsDictionary.Add("x", "http://schemas.microsoft.com/winfx/2006/xaml");
        context.XmlnsDictionary.Add("vs", "clr-namespace:Vaporsoft;assembly=Vaporsoft.DesignSystem.Wpf");
        var root = (FrameworkElement)XamlReader.Parse(xaml, context);
        var frame = new Border { Padding = new Thickness(32), Child = root };
        frame.SetResourceReference(Border.BackgroundProperty, "Vs.Brush.Bg");
        var window = new Window
        {
            Width = size[0], Height = size[1], Left = -20000, Top = -20000, WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, ShowActivated = false, Content = frame,
        };
        window.Show();
        if (root.FindName("Focused") is IInputElement focus) ShowFocus(focus);
        window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        if (shot != null)
        {
            const double scale = 1.5;
            var picture = new RenderTargetBitmap((int)(size[0] * scale), (int)(size[1] * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32);
            // The window's root visual holds the adorners, so focus rings are in the picture.
            picture.Render((Visual)VisualTreeHelper.GetChild(window, 0));
            var png = new PngBitmapEncoder { Frames = { BitmapFrame.Create(picture) } };
            using var stream = File.Create(shot);
            png.Save(stream);
        }
        window.Close();
    }

    // The focus ring shows only after a key press; WPF keeps that in an internal switch.
    static void ShowFocus(IInputElement element)
    {
        typeof(KeyboardNavigation).GetProperty("AlwaysShowFocusVisual", BindingFlags.NonPublic | BindingFlags.Static)?.SetValue(null, true);
        Keyboard.Focus(element);
    }
}
