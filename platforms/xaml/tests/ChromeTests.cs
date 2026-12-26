using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.VisualTree;
using Xunit;

namespace Vaporsoft.Tests;

public class ChromeTests
{
    static readonly WindowLook[] Looks = [.. Enum.GetValues<WindowLook>().Where(l => l != WindowLook.System)];
    public static IEnumerable<object[]> Every => from look in Looks from theme in new[] { "Light", "Dark" } select new object[] { look, theme };

    static VsWindowFrame Frame(WindowLook look, params Control[] tools)
    {
        var frame = new VsWindowFrame { Title = "Akira", Subtitle = "cpu.package", Note = "Thread cpu.package.temp, once a second", Mark = "彰", Look = look, Content = new TextBlock { Text = "Body" }, ShowSnap = true, ShowPin = true, ShowFullScreen = true, ShowCollapse = true };
        frame.Tools.AddRange(tools);
        return frame;
    }

    static Control[] Everything() =>
    [
        new AppMenu(), new HistoryKeys { CanGoBack = true }, new PathBar { ItemsSource = new[] { "Studio", "Exports" } }, new DocumentId { Text = "VS-AK-01" },
        new ViewSwitcher { ItemsSource = new[] { "Sensors", "Fans" } }, new CommandField { Hint = "Ctrl K" }, new LoomProgress { Value = 62 }, new LockSwitch(), new AlertKey { Count = 3 }, new AccountKey { Initials = "CA" },
        new Button { Content = "Help" },
    ];

    static IEnumerable<ChromeKey> Keys(Visual inside) => inside.GetVisualDescendants().OfType<ChromeKey>().Where(k => k.IsEffectivelyVisible && k.Bounds.Width > 0);
    static Rect At(Stage stage, Visual what) => new Rect(what.Bounds.Size).TransformToAABB(what.TransformToVisual(stage.Window)!.Value);
    static IEnumerable<ChromeStrip> Rows(Visual inside) => inside.GetVisualDescendants().OfType<ChromeStrip>().Where(r => r.IsEffectivelyVisible);
    static ChromeKey Key(Visual inside, string name) => Assert.Single(Keys(inside), k => AutomationProperties.GetName(k) == name);

    // No key lies over another, and none reaches out of the window.
    static void Fits(Stage stage, string where)
    {
        var room = new Rect(stage.Window.Bounds.Size).Inflate(0.6);
        var places = Keys(stage.Window).Select(k => (Name: AutomationProperties.GetName(k), At: At(stage, k))).ToList();
        for (var i = 0; i < places.Count; i++)
        {
            Assert.True(room.Contains(places[i].At), $"{where}: {places[i].Name} at {places[i].At} reaches out of {room.Size}");
            foreach (var other in places.Take(i)) Assert.False(places[i].At.Deflate(0.6).Intersects(other.At.Deflate(0.6)), $"{where}: {places[i].Name} at {places[i].At} lies over {other.Name} at {other.At}");
        }
    }

    [AvaloniaTheory, MemberData(nameof(Every))]
    public void Every_part_shows_in_every_window_and_nothing_overlaps(WindowLook look, string theme)
    {
        using var stage = new Stage(Frame(look, Everything()), theme, 1240, 720);
        var names = Keys(stage.Window).Select(AutomationProperties.GetName).ToHashSet();
        Assert.DoesNotContain("More", names);
        Assert.Superset(new HashSet<string?> { "Akira menu", "Back", "Forward", "Sensors", "Fans", "Read-only", "Alerts, 3 new", "Account", "Snap layouts", "Keep on top", "Full screen", "Collapse", "Close" }, names);
        Fits(stage, $"{look}");
    }

    [AvaloniaTheory, MemberData(nameof(Every))]
    public void What_does_not_fit_moves_under_a_More_key(WindowLook look, string theme)
    {
        var parts = Everything();
        using var stage = new Stage(Frame(look, parts), theme, 360, 640);
        Fits(stage, $"small {look}");
        Assert.NotNull(Key(stage.Window, "Close"));
        // Under More stands all that shows nowhere, and nothing that shows.
        stage.Click(Key(stage.Window, "More"));
        var menu = stage.Window.GetVisualDescendants().OfType<MenuItem>().Concat(PopupItems(stage)).Distinct().Select(m => m.Header as string).ToHashSet();
        foreach (var name in new[] { "Sensors", "Fans", "Read-only" })
            Assert.True(menu.Contains(name) != Keys(stage.Window).Any(k => AutomationProperties.GetName(k) == name), $"{look}: {name} can't be reached, or twice: {string.Join(", ", menu)}");
        if (stage.Window.GetVisualDescendants().OfType<MenuItem>().Concat(PopupItems(stage)).FirstOrDefault(m => m.Header as string == "Read-only") is { } item) item.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent));
        else Key(stage.Window, "Read-only").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Stage.Run();
        Assert.True(parts.OfType<LockSwitch>().Single().IsEditing);
        // Wide again: everything comes back.
        stage.Window.Width = 1240;
        Stage.Run();
        Assert.DoesNotContain(Keys(stage.Window), k => AutomationProperties.GetName(k) == "More");
        Assert.NotNull(Key(stage.Window, "Editing"));
    }

    [AvaloniaTheory, MemberData(nameof(Every))]
    public void A_bar_without_a_window_holds_every_part(WindowLook look, string theme)
    {
        VsTitleBar Bar(double width) { var bar = new VsTitleBar { Look = look, Title = "Akira", Subtitle = "cpu.package", Mark = "彰", Width = width, ShowPin = true, ShowFullScreen = true, ShowSnap = true }; bar.Tools.AddRange(Everything()); return bar; }
        var (wide, narrow) = (Bar(1500), Bar(420));
        using var stage = new Stage(new StackPanel { Spacing = 12, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left, Children = { wide, narrow } }, theme, 1600, 300);
        Fits(stage, $"the {look} bar");
        Assert.Superset(new HashSet<string?> { "Akira menu", "Back", "Forward", "Sensors", "Fans", "Read-only", "Alerts, 3 new", "Account", "Snap layouts", "Keep on top", "Full screen", "Close" }, Keys(wide).Select(AutomationProperties.GetName).ToHashSet());
        Assert.DoesNotContain(Keys(wide), k => AutomationProperties.GetName(k) == "More");
        Assert.NotNull(Key(narrow, "More"));
        Assert.NotNull(Key(narrow, "Close"));
    }

    [AvaloniaTheory, MemberData(nameof(Every))]
    public void The_sidebar_and_status_line_of_an_app_have_their_place(WindowLook look, string theme)
    {
        var (home, status) = (new SidebarItem { Title = "Home", Icon = "home" }, new TextBlock { Text = "312 processes" });
        var page = new Border { Background = Brushes.Red };
        var frame = Frame(look, new AppMenu(), new AlertKey());
        (frame.Sidebar, frame.Footer, frame.Content) = (new Sidebar { Items = { home, new SidebarItem { Title = "Fans", Icon = "wind" } } }, new StatusBar { Items = { status } }, page);
        using var stage = new Stage(frame, theme, 1100, 680);
        Assert.True(home.IsEffectivelyVisible && status.IsEffectivelyVisible);
        Fits(stage, $"{look}");
        var (side, sheet) = (At(stage, home), At(stage, page));
        Assert.True(side.Width > 100 && sheet.Width > 500 && sheet.Height > 300, $"{look}: the sidebar has {side}, the page {sheet}");
        Assert.False(side.Intersects(sheet), $"{look}: the sidebar at {side} lies over the page at {sheet}");
        frame.IsSidebarOpen = false;
        Stage.Run();
        Assert.False(home.IsEffectivelyVisible);
        Assert.True(At(stage, page).Width > sheet.Width);
    }

    [AvaloniaTheory, MemberData(nameof(Every))]
    public void Rolled_up_only_the_bar_is_left(WindowLook look, string theme)
    {
        var body = new TextBlock { Text = "Body" };
        var frame = Frame(look, Everything());
        frame.Content = body;
        using var stage = new Stage(frame, theme, 1100, 680);
        frame.IsCollapsed = true;
        Stage.Run();
        Assert.False(body.IsEffectivelyVisible);
        Assert.InRange(frame.RolledHeight, 30, 72);
        Assert.NotNull(Key(stage.Window, "Expand"));
        Assert.All(Keys(stage.Window), k => Assert.InRange(At(stage, k).Bottom - At(stage, frame).Top, 0, frame.RolledHeight + 0.6));
    }

    [AvaloniaFact]
    public void The_heading_of_Section_folds_into_the_bar_when_the_page_scrolls()
    {
        var frame = Frame(WindowLook.Section, Everything());
        var page = new ScrollViewer { Content = new Border { Height = 3000 } };
        frame.Content = page;
        using var stage = new Stage(frame, width: 1100, height: 680);
        TextBlock Big() => stage.Window.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == "cpu.package" && t.FontSize > 30);
        Assert.True(Big().IsEffectivelyVisible);
        var top = At(stage, page).Top;
        page.Offset = new(0, 200);
        Stage.Run();
        Assert.False(Big().IsEffectivelyVisible);
        Assert.True(At(stage, page).Top < top - 60);
        Assert.Contains(stage.Window.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == "cpu.package" && t.IsEffectivelyVisible);
        page.Offset = default;
        Stage.Run();
        Assert.True(Big().IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public async System.Threading.Tasks.Task The_instrument_of_Slide_steps_back_until_something_moves()
    {
        var frame = Frame(WindowLook.Slide, Everything());
        using var stage = new Stage(frame, width: 1100, height: 680);
        var inside = stage.Window.GetVisualDescendants().OfType<VsWindowStage>().Single();
        var usual = VsWindowStage.StepsBack;
        VsWindowStage.StepsBack = TimeSpan.FromMilliseconds(20);
        try
        {
            Assert.NotNull(Key(stage.Window, "Sensors"));
            inside.Wake(new(5, 5));
            await System.Threading.Tasks.Task.Delay(150);
            Stage.Run();
            Assert.DoesNotContain(Keys(stage.Window), k => AutomationProperties.GetName(k) == "Sensors");
            Assert.Contains(Keys(stage.Window), k => AutomationProperties.GetName(k) == "Close");
            // It stays while the keyboard is in it.
            inside.Wake(null);
            Stage.Run();
            Assert.True(Key(stage.Window, "Sensors").Focus());
            await System.Threading.Tasks.Task.Delay(150);
            Stage.Run();
            Assert.NotNull(Key(stage.Window, "Sensors"));
            VsWindowStage.StepsBack = usual;
            inside.Wake(new(5, 5));
            Stage.Run();
            Assert.NotNull(Key(stage.Window, "Sensors"));
        }
        finally { VsWindowStage.StepsBack = usual; }
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_window_keys_of_Chamber_are_alike_and_each_shows_its_sign(bool inUse)
    {
        var frame = Frame(WindowLook.Chamber, Everything());
        using var stage = new Stage(frame, width: 1100, height: 680);
        stage.Window.GetVisualDescendants().OfType<VsTitleBar>().Single().IsActive = inUse;
        Stage.Run();
        var keys = new[] { "Close", "Minimise", "Maximise" }.Select(n => Key(stage.Window, n)).ToArray();
        var squares = keys.Select(k => k.GetVisualDescendants().OfType<Border>().Single(b => b.Width == 20)).ToArray();
        Assert.All(squares, s => Assert.Equal(new Size(20, 20), s.Bounds.Size));
        Assert.All(keys, k => Assert.True(k.GetVisualDescendants().OfType<Avalonia.Controls.Shapes.Path>().Single() is { IsEffectivelyVisible: true, Opacity: 1 }));
        var colours = squares.Select(s => ((ISolidColorBrush)s.Background!).Color).ToArray();
        Assert.Equal(colours[1], colours[2]);
        Assert.Equal(inUse, colours[0] != colours[1]); // only a window in use has a carmine one
    }

    [AvaloniaFact]
    public void The_launcher_of_Rack_shows_names_when_it_is_wide()
    {
        var frame = Frame(WindowLook.Rack, Everything());
        using var stage = new Stage(frame, width: 1100, height: 680);
        bool Named() => stage.Window.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == "Fans" && t.IsEffectivelyVisible && t.Bounds.Width > 0 && At(stage, t).Left < 250);
        Assert.False(Named());
        frame.IsLauncherWide = true;
        Stage.Run();
        Assert.True(Named());
        Fits(stage, "wide Rack");
    }

    [AvaloniaTheory, InlineData(WindowLook.Bench, WindowKeys.Auto, 1), InlineData(WindowLook.Bench, WindowKeys.All, 3), InlineData(WindowLook.Tray, WindowKeys.Auto, 3), InlineData(WindowLook.Tray, WindowKeys.Close, 1), InlineData(WindowLook.Lines, WindowKeys.None, 0)]
    public void A_window_has_the_keys_it_is_given(WindowLook look, WindowKeys keys, int count)
    {
        var frame = new VsWindowFrame { Title = "Akira", Look = look, Keys = keys };
        using var stage = new Stage(frame, width: 700);
        Assert.Equal(count, Keys(stage.Window).Count(k => AutomationProperties.GetName(k) is "Minimise" or "Maximise" or "Close"));
    }

    [AvaloniaFact]
    public void A_tab_can_be_closed()
    {
        var tabs = new ChromeTabs { ShowClose = true };
        foreach (var name in new[] { "Chest", "Strongbox" }) tabs.Children.Add(new ChromeKey { Text = name });
        int closed = -1, chosen = -1;
        tabs.Closed += (_, at) => closed = at;
        tabs.Selected += (_, _) => chosen = tabs.SelectedIndex;
        using var stage = new Stage(Frame(WindowLook.Tray, tabs), width: 900);
        stage.Click(Key(stage.Window, "Close Strongbox"));
        Assert.Equal((1, -1), (closed, chosen));
    }

    static IEnumerable<MenuItem> PopupItems(Stage stage) =>
        Avalonia.Controls.TopLevel.GetTopLevel(stage.Window) is { } top ? top.GetVisualDescendants().OfType<Avalonia.Controls.Primitives.OverlayLayer>().SelectMany(l => l.GetVisualDescendants().OfType<MenuItem>()) : [];

    [AvaloniaFact]
    public void A_window_key_asks_and_Restore_takes_the_place_of_Maximise()
    {
        var frame = Frame(WindowLook.Tray);
        using var stage = new Stage(frame, width: 700);
        var asked = new List<VsWindowRequest>();
        frame.ActionRequested += asked.Add;
        foreach (var name in new[] { "Keep on top", "Full screen", "Collapse", "Minimise", "Maximise" }) stage.Click(Key(frame, name));
        frame.IsMaximised = true;
        Stage.Run();
        stage.Click(Key(frame, "Restore"));
        stage.Click(Key(frame, "Close"));
        Assert.Equal([VsWindowAction.Pin, VsWindowAction.FullScreen, VsWindowAction.Collapse, VsWindowAction.Minimise, VsWindowAction.Maximise, VsWindowAction.Restore, VsWindowAction.Close], asked.Select(a => a.Action));
    }

    [AvaloniaFact]
    public void Snap_layouts_offer_places_and_ask_with_the_zone()
    {
        var frame = Frame(WindowLook.Tray);
        using var stage = new Stage(frame, width: 700, height: 500);
        VsWindowRequest? asked = null;
        frame.ActionRequested += a => asked = a;
        stage.Click(Key(frame, "Snap layouts"));
        var items = stage.Window.GetVisualDescendants().OfType<MenuItem>().ToList();
        Assert.Equal(8, items.Count);
        items.Single(i => i.Header as string == "Right half").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent));
        Assert.Equal(VsWindowAction.Snap, asked!.Action);
        Assert.Equal(new Rect(0.5, 0, 0.5, 1), asked.Zone);
    }

    [AvaloniaFact]
    public void Tabs_choose_one_and_keep_the_add_key_last()
    {
        var tabs = new ChromeTabs { ShowAdd = true };
        foreach (var name in new[] { "Chest", "Strongbox" }) tabs.Children.Add(new ChromeKey { Text = name });
        int chosen = -1, added = 0;
        tabs.Selected += (_, _) => chosen = tabs.SelectedIndex;
        tabs.Added += (_, _) => added++;
        using var stage = new Stage(Frame(WindowLook.Tray, tabs), width: 900);
        Assert.Equal(["Chest", "Strongbox", "New"], Keys(tabs).OrderBy(k => k.Bounds.X).Select(AutomationProperties.GetName));
        stage.Click(Key(tabs, "Strongbox"));
        stage.Click(Key(tabs, "New"));
        Assert.Equal((1, 1), (chosen, added));
        tabs.Children.Add(new ChromeKey { Text = "Vault" });
        Stage.Run();
        stage.Click(Key(tabs, "Vault"));
        Assert.Equal(2, chosen);
        Assert.Equal("New", AutomationProperties.GetName(Keys(tabs).OrderBy(k => k.Bounds.X).Last()));
    }

    [AvaloniaFact]
    public void The_chrome_can_change_while_the_window_shows()
    {
        var help = new Button { Content = "Help" };
        var frame = Frame(WindowLook.Tray, [.. Everything(), help]);
        using var stage = new Stage(frame, width: 1700, height: 640);
        foreach (var look in Looks.Concat(Enumerable.Reverse(Looks)))
        {
            frame.Look = look;
            Stage.Run();
            Assert.True(help.IsEffectivelyVisible && help.Bounds.Width > 0, $"{look}");
            Assert.NotNull(Key(stage.Window, "Account"));
        }
    }

    [AvaloniaFact]
    public void The_panel_key_folds_the_sidebar_away()
    {
        var home = new SidebarItem { Title = "Home", Icon = "home" };
        var window = new AppWindow { Title = "Sample", Width = 900, Height = 500, Look = WindowLook.Chamber, ShowPanelKey = true, Sidebar = new Sidebar { Items = { home } }, Content = new Border() };
        window.Show();
        Stage.Run();
        Assert.True(home.IsEffectivelyVisible);
        var key = Key(window, "Side panel");
        key.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Stage.Run();
        Assert.False(window.IsSidebarOpen);
        Assert.False(home.IsEffectivelyVisible);
        window.Close();
    }

    [AvaloniaTheory, MemberData(nameof(Every))]
    public void The_words_in_a_bar_are_readable(WindowLook look, string theme)
    {
        var tabs = new ChromeTabs();
        foreach (var name in new[] { "Chest", "Strongbox" }) tabs.Children.Add(new ChromeKey { Text = name });
        using var stage = new Stage(Frame(look, tabs, new LockSwitch(), new CommandField(), new AlertKey { Count = 3 }), theme, 1200, 680);
        var words = Rows(stage.Window).SelectMany(r => r.GetVisualDescendants().OfType<TextBlock>()).Where(t => t.IsEffectivelyVisible && t.Text?.Length > 0).ToList();
        Assert.True(words.Count >= 4);
        Assert.All(words, t =>
        {
            var ground = Ground(t);
            Assert.True(Contrast(((ISolidColorBrush)t.Foreground!).Color, ground) >= 4.5, $"{look}: {t.Text} {t.Foreground} on {ground}");
        });
    }

    // The colour that a text stands on: the nearest one around it, or below its row.
    static Color Ground(Visual text)
    {
        static Color? Of(IBrush? brush) => (brush as ISolidColorBrush)?.Color is { A: 255 } solid ? solid : null;
        foreach (var up in text.GetVisualAncestors())
            if (Of(up switch { Border b => b.Background, Panel p => p.Background, Avalonia.Controls.Primitives.TemplatedControl c => c.Background, _ => null }) is { } color) return color;
        throw new InvalidOperationException("It stands on nothing.");
    }

    static double Contrast(Color a, Color b)
    {
        static double Light(Color c)
        {
            static double Lin(byte v) => v / 255.0 is var s && s <= 0.04045 ? v / 255.0 / 12.92 : Math.Pow((v / 255.0 + 0.055) / 1.055, 2.4);
            return 0.2126 * Lin(c.R) + 0.7152 * Lin(c.G) + 0.0722 * Lin(c.B);
        }
        var (x, y) = (Light(a), Light(b));
        return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
    }
}
