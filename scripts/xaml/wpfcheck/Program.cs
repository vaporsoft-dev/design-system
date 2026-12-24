// npm run check:wpf (Windows only): opens every components/*/snippet.wpf.xaml in a window with the
// package's dictionaries, in light and dark, and fails if one does not load.
//   dotnet run --project scripts/xaml/wpfcheck -- <repo> [--only Name,Name | --kit] [--theme Light] [--shots folder]
//   dotnet run --project scripts/xaml/wpfcheck -- <repo> --file page.xaml --shots folder [--size 640x400]
// Kit.cs checks the controls for whole pages, with the recipes and examples of agent/.
// In a page, the element named Focused gets the keyboard focus and shows its focus ring.
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

static partial class Program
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
        var kit = args.Contains("--kit");
        foreach (var theme in new[] { "Light", "Dark" }.Where(t => (Option("--theme") ?? t) == t))
        {
            app.Resources = new Vaporsoft.VaporsoftTheme { Choice = Enum.Parse<Vaporsoft.ThemeChoice>(theme) };
            var all = only == null && !kit && Option("--file") == null;
            if (all) errors.AddRange(Plain(app).Select(e => $"plain controls ({theme.ToLower()}): {e}"));
            if (all) errors.AddRange(Files(shots, theme).Select(e => $"files ({theme.ToLower()}): {e}"));
            if (all || kit) errors.AddRange(Kit(repo, shots, theme).Select(e => $"kit ({theme.ToLower()}): {e}"));
            foreach (var page in pages)
            {
                var name = page.EndsWith("snippet.wpf.xaml") ? Path.GetFileName(Path.GetDirectoryName(page))! : Path.GetFileNameWithoutExtension(page);
                if (kit || only?.Contains(name) == false) continue;
                count++;
                try { errors.AddRange(Render(File.ReadAllText(page), size, shots == null ? null : Path.Combine(shots, $"{name}-{theme.ToLower()}.png")).Select(e => $"{name} ({theme.ToLower()}): {e}")); }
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

        // Text stands in the middle of its line, as in CSS, and not a pixel or two low.
        foreach (var key in ((ResourceDictionary)app.Resources).MergedDictionaries.SelectMany(d => d.Keys.OfType<string>()).Where(k => k.StartsWith("Vs.Text.")).Distinct())
        {
            var text = new TextBlock { Text = "Hx", Style = (Style)app.FindResource(key) };
            text.Measure(new Size(1000, 1000));
            var stands = text.BaselineOffset + text.RenderTransform.Value.OffsetY;
            var natural = new TextBlock { Text = "Hx", FontFamily = text.FontFamily, FontSize = text.FontSize, FontWeight = text.FontWeight };
            natural.Measure(new Size(1000, 1000));
            var should = (text.DesiredSize.Height - natural.DesiredSize.Height) / 2 + natural.BaselineOffset;
            if (Math.Abs(stands - should) > 0.6) yield return $"the text of {key} stands {Math.Abs(stands - should):0.#} px too {(stands > should ? "low" : "high")}";
        }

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

    // The drop area takes, refuses and sends again; the picker lists, sorts, names and answers.
    static IEnumerable<string> Files(string? shots, string theme)
    {
        var folder = Directory.CreateTempSubdirectory("vaporsoft-").FullName;
        string At(string name) => Path.Combine(folder, name);
        Directory.CreateDirectory(At("Drafts"));
        foreach (var (name, size) in new[] { ("scan 10.png", 1536), ("scan 9.png", 3 * 1048576), ("notes.pdf", 20), ("setup.exe", 30) }) File.WriteAllBytes(At(name), new byte[size]);
        try
        {
            var drop = new Vaporsoft.FileDrop { Accept = "Images: .png; Documents: .pdf", MaxSize = 2, Hint = "PNG or PDF, up to 2 MB" };
            var added = new List<Vaporsoft.DroppedFile>();
            drop.Added += (_, e) => added.AddRange(e.Files);
            var window = Open(drop, 640, 620);
            drop.Add([At("scan 10.png"), At("notes.pdf"), At("scan 9.png"), At("setup.exe")]);
            if (string.Join("; ", drop.Files.Where(f => f.IsFailed).Select(f => f.Note)) != "Larger than 2 MB; That file type is not allowed") yield return "the drop area takes a file it should refuse";
            added[0].Progress = .54;
            added[1].Fail("The server did not answer");
            Settle(window);
            if (Find<Button>(drop, "Retry").FirstOrDefault(b => b.IsVisible) is not { } retry) yield return "no Retry on a failed file";
            else { Press(retry); if (added.Count != 3) yield return "Retry does not send the file again"; }
            added[1].Done();
            Settle(window);
            Shoot(window, shots, $"FileDrop-{theme}");
            window.Close();

            IReadOnlyList<string> paths = [];
            var picker = new Vaporsoft.FilePicker { Path = folder, Accept = "Images: .png; Documents: .pdf", Multiple = true, BorderThickness = new Thickness(1) };
            picker.Accepted += (_, e) => paths = e.Paths;
            window = Open(picker, 760, 520);
            var list = Find<ListBox>(picker, "PART_List").Single();
            if (!Until(window, () => list.Items.Count > 0)) { yield return "the picker lists nothing"; yield break; }
            string Names() => string.Join(", ", list.Items.Cast<object>());
            if (Names() != "Drafts, notes.pdf, scan 9.png, scan 10.png") yield return $"the picker lists {Names()}";
            Press(Find<Button>(picker, "BySize").Single());
            Settle(window);
            if (Names() != "Drafts, scan 9.png, scan 10.png, notes.pdf") yield return $"sorted by size it lists {Names()}";
            list.SelectedItems.Add(list.Items[1]);
            list.SelectedItems.Add(list.Items[2]);
            Settle(window);
            Shoot(window, shots, $"FilePicker-{theme}");
            if (picker.FileName != "\"scan 9.png\" \"scan 10.png\"") yield return $"two selected files are named {picker.FileName}";
            Press(Find<Button>(picker, "Accept").Single());
            if (!paths.SequenceEqual([At("scan 9.png"), At("scan 10.png")])) yield return $"Open answers {string.Join(", ", paths)}";
            Find<TextBox>(picker, "PART_Name").Single().Text = "nothing.png";
            Press(Find<Button>(picker, "Accept").Single());
            Settle(window);
            if (list.SelectedItems.Count > 0 || !Find<TextBlock>(picker, "Note").Single().IsVisible) yield return "a name that is not there is not refused";
            list.SelectedItem = list.Items[0];
            Press(Find<Button>(picker, "Accept").Single());
            if (!Until(window, () => picker.Path == At("Drafts") && Find<Button>(picker, "Back").Single().IsEnabled)) yield return "Open on a folder does not go into it";
            window.Close();

            // ShowAsync waits in a window of its own.
            var owner = Open(new TextBlock(), 300, 200);
            var asked = new Vaporsoft.FilePicker { Mode = Vaporsoft.FilePickerMode.Save, Path = folder, FileName = "new", Accept = "PDF: .pdf" };
            asked.Loaded += (_, _) => asked.Dispatcher.BeginInvoke(() => Press(Find<Button>(asked, "Accept").Single()), DispatcherPriority.ApplicationIdle);
            var answer = Vaporsoft.FilePicker.ShowAsync(owner, asked).Result;
            if (!answer.SequenceEqual([At("new.pdf")])) yield return $"Save answers {string.Join(", ", answer)}";
            owner.Close();
        }
        finally { Directory.Delete(folder, true); }
    }

    static Window Open(FrameworkElement content, double width, double height)
    {
        var window = new Window { Width = width, Height = height, Left = -20000, Top = -20000, WindowStyle = WindowStyle.None, ShowInTaskbar = false, ShowActivated = false, Content = new Border { Padding = new Thickness(16), Child = content } };
        window.SetResourceReference(Control.BackgroundProperty, "Vs.Brush.Bg");
        window.Show();
        Settle(window);
        return window;
    }

    static void Settle(Window window) => window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);

    static bool Until(Window window, Func<bool> done)
    {
        for (var i = 0; i < 200 && !done(); i++) { Thread.Sleep(20); Settle(window); }
        return done();
    }

    static void Press(Button button) => button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));

    static IEnumerable<T> Find<T>(DependencyObject inside, string name) where T : FrameworkElement
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(inside); i++)
        {
            var child = VisualTreeHelper.GetChild(inside, i);
            if (child is T found && found.Name == name) yield return found;
            foreach (var deeper in Find<T>(child, name)) yield return deeper;
        }
    }

    static void Shoot(Window window, string? shots, string name)
    {
        // The window's root visual holds the adorners, so focus rings are in the picture.
        Save((Visual)VisualTreeHelper.GetChild(window, 0), window.Width, window.Height, shots, name);
    }

    static void ShootElement(FrameworkElement element, string? shots, string name) => Save(element, element.ActualWidth, element.ActualHeight, shots, name);

    static void Save(Visual visual, double width, double height, string? shots, string name)
    {
        if (shots == null) return;
        const double scale = 1.5;
        var picture = new RenderTargetBitmap((int)(width * scale), (int)(height * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32);
        picture.Render(visual);
        var png = new PngBitmapEncoder { Frames = { BitmapFrame.Create(picture) } };
        using var stream = File.Create(Path.Combine(shots, name + ".png"));
        png.Save(stream);
    }

    // The buttons that are not level with the field beside them.
    static string[] Uneven(Window window)
    {
        Level.Box At(FrameworkElement e)
        {
            var r = e.TransformToAncestor(window).TransformBounds(new Rect(e.RenderSize));
            return new(e, e is ButtonBase { Content: string text } ? text : e.Name, r.Left, r.Top, r.Right, r.Bottom);
        }
        var seen = All<FrameworkElement>(window).Where(e => e.IsVisible && e.ActualWidth > 0).ToArray();
        bool Whole(FrameworkElement e)
        {
            for (var up = VisualTreeHelper.GetParent(e); up != null; up = VisualTreeHelper.GetParent(up)) if (up is TextBoxBase or PasswordBox or ComboBox or ButtonBase) return false;
            return true;
        }
        double Row(object a, object b)
        {
            var up = (DependencyObject)a;
            while (!((Visual)up).IsAncestorOf((DependencyObject)b)) up = VisualTreeHelper.GetParent(up);
            return ((FrameworkElement)up).ActualHeight;
        }
        return [.. Level.Faults([.. seen.Where(e => e is TextBoxBase or PasswordBox or ComboBox && Whole(e)).Select(At)], seen.Where(e => e is ButtonBase and not (CheckBox or RadioButton) && Whole(e)).Select(At), Row)];
    }

    static object Parse(string xaml)
    {
        var context = new ParserContext();
        context.XmlnsDictionary.Add("", "http://schemas.microsoft.com/winfx/2006/xaml/presentation");
        context.XmlnsDictionary.Add("x", "http://schemas.microsoft.com/winfx/2006/xaml");
        context.XmlnsDictionary.Add("vs", "clr-namespace:Vaporsoft;assembly=Vaporsoft.DesignSystem.Wpf");
        return XamlReader.Parse(xaml, context);
    }

    static string[] Render(string xaml, double[] size, string? shot)
    {
        // Snippets are pasted into a page, so they carry no namespaces of their own.
        var root = (FrameworkElement)Parse(xaml);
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
        Shoot(window, Path.GetDirectoryName(shot), Path.GetFileNameWithoutExtension(shot) ?? "");
        var uneven = Uneven(window);
        window.Close();
        return uneven;
    }

    // The focus ring shows only after a key press; WPF keeps that in an internal switch.
    static void ShowFocus(IInputElement element)
    {
        typeof(KeyboardNavigation).GetProperty("AlwaysShowFocusVisual", BindingFlags.NonPublic | BindingFlags.Static)?.SetValue(null, true);
        Keyboard.Focus(element);
    }
}
