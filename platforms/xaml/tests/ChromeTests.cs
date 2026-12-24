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
        var frame = new VsWindowFrame { Title = "Akira", Subtitle = "cpu.package", Mark = "彰", Look = look, Content = new TextBlock { Text = "Body" }, ShowSnap = true, ShowPin = true, ShowFullScreen = true, ShowCollapse = true };
        frame.Tools.AddRange(tools);
        return frame;
    }

    static Control[] Everything() =>
    [
        new AppMenu(), new HistoryKeys { CanGoBack = true }, new PathBar { ItemsSource = new[] { "Studio", "Exports" } }, new PlateId { Text = "VS-AK-01" },
        new ViewSwitcher { ItemsSource = new[] { "Sensors", "Fans" } }, new CommandField { Hint = "Ctrl K" }, new LoomProgress { Value = 62 }, new LockSwitch(), new AlertKey { Count = 3 }, new AccountKey { Initials = "CA" },
        new Button { Content = "Help" },
    ];

    static IEnumerable<ChromeKey> Keys(Visual inside) => inside.GetVisualDescendants().OfType<ChromeKey>().Where(k => k.IsEffectivelyVisible && k.Bounds.Width > 0);
    static ChromeKey Key(Visual inside, string name) => Assert.Single(Keys(inside), k => AutomationProperties.GetName(k) == name);

    [AvaloniaTheory, MemberData(nameof(Every))]
    public void Every_part_shows_in_every_chrome_and_nothing_overlaps(WindowLook look, string theme)
    {
        using var stage = new Stage(Frame(look, Everything()), theme, 1700, 640);
        var bar = stage.Window.GetVisualDescendants().OfType<VsTitleBar>().Single();
        Assert.DoesNotContain(Keys(bar), k => AutomationProperties.GetName(k) == "More");
        var names = Keys(stage.Window).Select(AutomationProperties.GetName).ToHashSet();
        Assert.Superset(new HashSet<string?> { "Akira menu", "Back", "Forward", "Sensors", "Fans", "Read-only", "Alerts, 3 new", "Account", "Snap layouts", "Keep on top", "Full screen", "Collapse", "Close" }, names);
        var places = bar.Children.Where(c => c is Border { Child: not null } && c.IsVisible && c.Bounds.Width > 0).Select(c => c.Bounds).OrderBy(b => b.X).ToList();
        for (var i = 1; i < places.Count; i++) Assert.True(places[i].X >= places[i - 1].Right - 0.6, $"{places[i - 1]} and {places[i]}");
        Assert.True(places[^1].Right <= bar.Bounds.Width + 0.6);
    }

    [AvaloniaTheory, MemberData(nameof(Every))]
    public void What_does_not_fit_moves_under_a_More_key(WindowLook look, string theme)
    {
        var parts = Everything();
        using var stage = new Stage(Frame(look, parts), theme, 420, 640);
        var bar = stage.Window.GetVisualDescendants().OfType<VsTitleBar>().Single();
        Assert.All(bar.Children.Where(c => c is Border { Child: not null } && c.IsVisible), c => Assert.InRange(c.Bounds.Right, 0, bar.Bounds.Width + 0.6));
        Assert.NotNull(Key(bar, "Close"));
        stage.Click(Key(bar, "More"));
        var menu = stage.Window.GetVisualDescendants().OfType<MenuItem>().Concat(PopupItems(stage)).Distinct().ToList();
        var item = Assert.Single(menu, m => m.Header as string == "Read-only");
        item.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent));
        Stage.Run();
        Assert.True(parts.OfType<LockSwitch>().Single().IsEditing);
        // Wide again: everything comes back.
        stage.Window.Width = 1700;
        Stage.Run();
        Assert.DoesNotContain(Keys(bar), k => AutomationProperties.GetName(k) == "More");
        Assert.NotNull(Key(stage.Window, "Editing"));
    }

    static IEnumerable<MenuItem> PopupItems(Stage stage) =>
        Avalonia.Controls.TopLevel.GetTopLevel(stage.Window) is { } top ? top.GetVisualDescendants().OfType<Avalonia.Controls.Primitives.OverlayLayer>().SelectMany(l => l.GetVisualDescendants().OfType<MenuItem>()) : [];

    [AvaloniaFact]
    public void A_window_key_asks_and_Restore_takes_the_place_of_Maximise()
    {
        var frame = Frame(WindowLook.Plate);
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
        var frame = Frame(WindowLook.Plate);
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
        using var stage = new Stage(Frame(WindowLook.Plate, tabs), width: 900);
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
        var frame = Frame(WindowLook.Plate, [.. Everything(), help]);
        using var stage = new Stage(frame, width: 1700, height: 640);
        foreach (var look in Looks.Concat(Looks.Reverse()))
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
        var window = new AppWindow { Title = "Sample", Width = 900, Height = 500, Look = WindowLook.Shoji, ShowPanelKey = true, Sidebar = new Sidebar { Items = { home } }, Content = new Border() };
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
        using var stage = new Stage(Frame(look, tabs, new LockSwitch(), new CommandField()), theme, 1200);
        var bar = stage.Window.GetVisualDescendants().OfType<VsTitleBar>().Single();
        var ground = ((ISolidColorBrush)bar.Background!).Color;
        var words = bar.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible && t.Text?.Length > 0).ToList();
        Assert.True(words.Count >= 4);
        Assert.All(words.Where(t => t.Text != "彰"), t => Assert.True(Contrast(((ISolidColorBrush)t.Foreground!).Color, ground) >= 4.5, $"{t.Text} {t.Foreground} on {ground}"));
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
