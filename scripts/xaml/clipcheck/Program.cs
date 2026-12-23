using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Shapes;
using Avalonia.Headless;
using Avalonia.Markup.Xaml;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avalonia.Themes.Fluent;
using System.Text.RegularExpressions;

// The Avalonia side of the clipping check (scripts/clip-detect.js is the web
// side). Loads the generated theme the way an app would (Fluent, then the
// Vaporsoft resources and styles), renders every components/*/snippet.avalonia.axaml
// in light and dark, and measures text (by its ink), shapes (with their
// stroke) and borders against every ancestor that clips. It also catches text
// that got less room than it needs. It also renders the hand-written window
// chrome (VsWindowFrame, Vaporsoft.Chrome.axaml) from chrome-sample.xml. Usage:
//   dotnet run --project scripts/xaml/clipcheck -- <repo> [screenshot dir] [Name,Name]

class App : Application { }

static class P
{
    static Window win;
    static readonly List<string> found = new();

    static int Main(string[] args)
    {
        var repo = args[0];
        var shots = args.Length > 1 ? args[1] : null;
        var only = args.Length > 2 ? new HashSet<string>(args[2].Split(',')) : null;
        AppBuilder.Configure<App>().UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false }).SetupWithoutStarting();
        var app = Application.Current!;
        var av = System.IO.Path.Combine(repo, "platforms/xaml/avalonia");
        app.Styles.Add(new FluentTheme());
        foreach (var f in new[] { "Vaporsoft.Theme.axaml", "Vaporsoft.Tokens.axaml", "Vaporsoft.Glyphs.axaml", "Vaporsoft.Icons.Light.axaml" })
            app.Resources.MergedDictionaries.Add((IResourceProvider)AvaloniaRuntimeXamlLoader.Load(File.ReadAllText(System.IO.Path.Combine(av, f))));
        foreach (var f in new[] { "Vaporsoft.Text.axaml", "Vaporsoft.Controls.axaml" })
            app.Styles.Add((IStyle)AvaloniaRuntimeXamlLoader.Load(File.ReadAllText(System.IO.Path.Combine(av, f))));
        // The window chrome is compiled into the package, so it is loaded as an app would.
        _ = typeof(Vaporsoft.VsWindowFrame);
        app.Styles.Add(new StyleInclude(new Uri("avares://ClipCheck/")) { Source = new Uri("avares://Vaporsoft.DesignSystem.Avalonia/Vaporsoft.Chrome.axaml") });

        int count = 0;
        foreach (var dir in Directory.GetDirectories(System.IO.Path.Combine(repo, "components")).OrderBy(d => d))
        {
            var file = System.IO.Path.Combine(dir, "snippet.avalonia.axaml");
            var name = System.IO.Path.GetFileName(dir);
            if (!File.Exists(file) || (only != null && !only.Contains(name))) continue;
            foreach (var theme in new[] { ThemeVariant.Light, ThemeVariant.Dark })
            {
                app.RequestedThemeVariant = theme;
                var xaml = File.ReadAllText(file);
                xaml = Regex.Replace(xaml, @"^(\s*(?:<!--[\s\S]*?-->\s*)*<[\w:.]+)", "$1 xmlns=\"https://github.com/avaloniaui\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\"");
                Control root;
                try { root = (Control)AvaloniaRuntimeXamlLoader.Load(xaml); }
                catch (Exception e) { found.Add($"{name}: does not load: {e.Message.Split('\n')[0]}"); continue; }
                root.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top;
                win = new Window { Width = 1280, Height = 900, SizeToContent = SizeToContent.Height, Padding = new Thickness(32), Content = root };
                if (app.TryGetResource("Vs.Brush.Bg", theme, out var bg)) win.Background = bg as IBrush;
                win.Show();
                Dispatcher.UIThread.RunJobs();
                var frame = win.CaptureRenderedFrame();
                if (shots != null && theme == ThemeVariant.Light) frame?.Save(System.IO.Path.Combine(shots, name + ".png"));
                Walk(name + (theme == ThemeVariant.Dark ? " (dark)" : ""), root);
                win.Close();
                count++;
            }
        }
        if (only == null || only.Contains("WindowChrome"))
        {
            var sample = File.ReadAllText(System.IO.Path.Combine(AppContext.BaseDirectory, "chrome-sample.xml"));
            foreach (var theme in new[] { ThemeVariant.Light, ThemeVariant.Dark })
            {
                app.RequestedThemeVariant = theme;
                Control root;
                try { root = (Control)AvaloniaRuntimeXamlLoader.Load(sample); }
                catch (Exception e) { found.Add($"WindowChrome: does not load: {e.Message.Split('\n')[0]}"); break; }
                win = new Window { Width = 1180, Height = 1500, Padding = new Thickness(40), Content = root };
                if (app.TryGetResource("Vs.Brush.Bg", theme, out var bg)) win.Background = bg as IBrush;
                win.Show();
                Dispatcher.UIThread.RunJobs();
                var frame = win.CaptureRenderedFrame();
                if (shots != null) frame?.Save(System.IO.Path.Combine(shots, theme == ThemeVariant.Dark ? "WindowChrome-dark.png" : "WindowChrome.png"));
                Walk("WindowChrome" + (theme == ThemeVariant.Dark ? " (dark)" : ""), root);
                win.Close();
                count++;
            }
        }
        foreach (var f in found.Distinct()) Console.WriteLine("✗ " + f);
        Console.WriteLine($"{(found.Count == 0 ? "PASS" : "FAIL")}: {found.Distinct().Count()} cut-off spots in {count} Avalonia renders.");
        return found.Count == 0 ? 0 : 1;
    }

    static bool Visible(IBrush br) => br != null && !(br is ISolidColorBrush sc && sc.Color.A == 0) && br.Opacity > 0;

    static Rect ToWin(Visual v, Rect r)
    {
        var m = v.TransformToVisual(win);
        return m.HasValue ? r.TransformToAABB(m.Value) : r;
    }

    static string Describe(Visual v)
    {
        var parts = new List<string>();
        for (var e = v; e != null && e != win && parts.Count < 4; e = e.GetVisualParent())
        {
            var s = e.GetType().Name;
            if (e is StyledElement se && se.Classes.Count > 0) s += "." + string.Join(".", se.Classes.Where(c => !c.StartsWith(":")));
            if (e is TextBlock tb && !string.IsNullOrEmpty(tb.Text)) s += $" \"{tb.Text}\"";
            parts.Insert(0, s);
        }
        return string.Join(" > ", parts);
    }

    static void Walk(string name, Visual root)
    {
        foreach (var v in root.GetSelfAndVisualDescendants())
        {
            if (!v.IsEffectivelyVisible || v.Bounds.Width <= 0 && v.Bounds.Height <= 0) continue;
            // A part that an animation moves (a shimmer sweeping across) is cut by its box on purpose.
            if (v.GetSelfAndVisualAncestors().Any(a => a is StyledElement se && se.Classes.Any(c => c.StartsWith("vs-anim")) && a is Visual av && av.RenderTransform is TransformGroup)) continue;
            Rect? paint = null;
            string what = null;
            if (v is TextBlock tb && !string.IsNullOrEmpty(tb.Text))
            {
                // A text block that got less room than it needs is cut (trimming aside).
                if (tb.TextTrimming == TextTrimming.None && tb.TextWrapping == TextWrapping.NoWrap && tb.DesiredSize.Width - tb.Margin.Left - tb.Margin.Right > tb.Bounds.Width + 0.5 && tb.Bounds.Width > 0)
                    found.Add($"{name}: text {Describe(v)} needs {tb.DesiredSize.Width:0.#} px, has {tb.Bounds.Width:0.#}");
                var tl = tb.TextLayout;
                // Ink: the overhangs are the gaps between the layout box and the first and last black pixels.
                var bottom = tl.Height + tl.OverhangAfter;
                var ink = new Rect(new Point(tl.OverhangLeading, bottom - tl.Extent), new Point(tl.Width - tl.OverhangTrailing, bottom));
                paint = ToWin(v, ink.Translate(new Vector(tb.Padding.Left, tb.Padding.Top)));
                what = "text";
            }
            else if (v is Shape sh && sh.RenderedGeometry != null)
            {
                var pen = new Pen(Brushes.Black, sh.Stroke == null ? 0 : sh.StrokeThickness, null, sh.StrokeLineCap, sh.StrokeJoin, 4);
                paint = ToWin(v, sh.RenderedGeometry.GetRenderBounds(pen));
                what = "shape";
            }
            else if (v is Border b && (Visible(b.Background) || Visible(b.BorderBrush) && b.BorderThickness != default))
            {
                paint = ToWin(v, new Rect(v.Bounds.Size));
                what = "box";
            }
            if (paint == null) continue;
            var p = paint.Value;
            for (var a = v.GetVisualParent(); a != null && a != win; a = a.GetVisualParent())
            {
                if (!a.ClipToBounds) continue;
                var c = ToWin(a, new Rect(a.Bounds.Size));
                if (p.Right <= c.Left || p.Left >= c.Right || p.Bottom <= c.Top || p.Top >= c.Bottom) break; // hidden on purpose
                var tol = what == "box" ? 1.0 : 0.5;
                var cuts = new[] { ("left", c.Left - p.Left), ("right", p.Right - c.Right), ("top", c.Top - p.Top), ("bottom", p.Bottom - c.Bottom) };
                // A scroll box clips only along axes that have nothing to scroll: past the edge is where scrolling reaches.
                if (a is ScrollContentPresenter sp)
                {
                    var scrollsX = sp.Extent.Width > sp.Viewport.Width + 0.5;
                    var scrollsY = sp.Extent.Height > sp.Viewport.Height + 0.5;
                    cuts = cuts.Where(x => !(scrollsX && (x.Item1 == "left" || x.Item1 == "right")) && !(scrollsY && (x.Item1 == "top" || x.Item1 == "bottom"))).ToArray();
                    if (cuts.Length == 0) continue;
                }
                var cut = cuts.OrderByDescending(x => x.Item2).First();
                if (cut.Item2 > tol) { found.Add($"{name}: {what} {Describe(v)} cut {cut.Item1} {cut.Item2:0.#} px by {Describe(a)}"); break; }
                p = p.Intersect(c);
            }
        }
    }
}
