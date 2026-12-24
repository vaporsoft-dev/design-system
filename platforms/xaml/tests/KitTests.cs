using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;

namespace Vaporsoft.Tests;

public sealed class Task(string name, double load, string group = "") : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    public string Name => name;
    public string Group => group;
    public string? Note { get; init; }
    public bool IsRead { get; set; }
    public double Load { get; set { field = value; PropertyChanged?.Invoke(this, new(nameof(Load))); } } = load;
}

public class TableTests
{
    static readonly BindingBase Name = CompiledBinding.Create((Task t) => t.Name), Load = CompiledBinding.Create((Task t) => t.Load);

    static (Table, Column Name, Column Load) Make(IEnumerable<object> items)
    {
        var name = new Column { Title = "Name", Binding = Name, Width = new(2, GridUnitType.Star) };
        var load = new Column { Title = "Load", Binding = Load, IsNumber = true, Width = new(100) };
        return (new Table { Columns = { name, load }, ItemsSource = items }, name, load);
    }

    static string[] Names(Table table) => [.. table.Items.Cast<Task>().Select(t => t.Name)];
    static TableHeader Header(Table table, Column column) => table.GetVisualDescendants().OfType<TableHeader>().Single(h => h.Column == column);

    [AvaloniaFact]
    public void A_click_on_a_header_sorts_and_a_second_click_turns_the_order()
    {
        var (table, name, load) = Make([new Task("b", 1), new Task("a 10", 3), new Task("a 9", 2)]);
        using var stage = new Stage(table);
        Assert.Equal(["b", "a 10", "a 9"], Names(table));
        stage.Click(Header(table, name));
        Assert.Equal(["a 9", "a 10", "b"], Names(table));
        stage.Click(Header(table, name));
        Assert.Equal(["b", "a 10", "a 9"], Names(table));
        stage.Click(Header(table, load));
        Assert.Equal(["a 10", "a 9", "b"], Names(table));
        Assert.Equal("Load, sorted from high to low", AutomationProperties.GetName(Header(table, load)));
    }

    [AvaloniaFact]
    public void A_changed_value_moves_its_row_and_the_selection_stays_on_the_item()
    {
        var tasks = new ObservableCollection<Task> { new("one", 1), new("two", 2), new("three", 3) };
        var (table, _, load) = Make(tasks);
        load.Sort = SortOrder.Descending;
        table.SelectedItem = tasks[0];
        using var stage = new Stage(table);
        Assert.Equal(["three", "two", "one"], Names(table));
        tasks[0].Load = 9;
        Stage.Run();
        Assert.Equal(["one", "three", "two"], Names(table));
        Assert.Same(tasks[0], table.SelectedItem);
        Assert.Equal("one", Selected(table));
        tasks.RemoveAt(0);
        Stage.Run();
        Assert.Null(table.SelectedItem);
        Assert.Null(Selected(table));
    }

    static string? Selected(Table table) => table.GetVisualDescendants().OfType<TableRow>().SingleOrDefault(r => r.IsSelected)?.GetVisualDescendants().OfType<TableCell>().First().Text;

    [AvaloniaFact]
    public void Only_the_rows_in_view_exist_and_the_keys_reach_all_of_them()
    {
        var tasks = Enumerable.Range(0, 5000).Select(i => new Task($"task {i}", i)).ToArray();
        var (table, _, _) = Make(tasks);
        object? activated = null;
        table.Activated += (_, e) => activated = e.Item;
        using var stage = new Stage(table);
        Assert.InRange(table.GetVisualDescendants().OfType<TableRow>().Count(), 5, 20);
        stage.Click(table.GetVisualDescendants().OfType<TableRow>().First());
        Assert.Same(tasks[0], table.SelectedItem);
        stage.Press(Key.Down);
        Assert.Same(tasks[1], table.SelectedItem);
        stage.Press(Key.End);
        Assert.Same(tasks[^1], table.SelectedItem);
        Assert.Equal("task 4999", Selected(table));
        stage.Press(Key.Enter);
        Assert.Same(tasks[^1], activated);
        stage.Press(Key.Home);
        Assert.Same(tasks[0], table.SelectedItem);
    }

    [AvaloniaFact]
    public void The_header_stays_and_lines_up_with_the_cells()
    {
        var (table, name, load) = Make(Enumerable.Range(0, 100).Select(i => new Task($"task {i}", i)).ToArray());
        using var stage = new Stage(table);
        var before = stage.Bounds(Header(table, load));
        stage.Click(table.GetVisualDescendants().OfType<TableRow>().First());
        stage.Press(Key.End);
        Assert.Equal(before, stage.Bounds(Header(table, load)));
        var cell = table.GetVisualDescendants().OfType<TableRow>().Single(r => r.IsSelected).GetVisualDescendants().OfType<TableCell>().Last();
        Assert.Equal(before.Right - 12, stage.Bounds(cell).Right);
        Assert.True(stage.Bounds(Header(table, name)).Width > 200);
    }

    [AvaloniaFact]
    public void An_empty_table_says_so()
    {
        var (table, _, _) = Make([]);
        table.EmptyTitle = "No tasks";
        using var stage = new Stage(table, height: 500);
        Assert.Contains(table.GetVisualDescendants().OfType<TextBlock>(), t => t.IsEffectivelyVisible && t.Text == "No tasks");
    }

    [AvaloniaFact]
    public void A_refresh_of_all_values_makes_no_new_rows()
    {
        var tasks = Enumerable.Range(0, 300).Select(i => new Task($"task {i}", i)).ToArray();
        var (table, _, load) = Make(tasks);
        load.Sort = SortOrder.Descending;
        using var stage = new Stage(table);
        var rows = table.GetVisualDescendants().OfType<TableRow>().ToHashSet();
        foreach (var t in tasks) t.Load = 300 - t.Load;
        Stage.Run();
        Assert.Equal("task 0", Names(table)[0]);
        Assert.Equal(rows, table.GetVisualDescendants().OfType<TableRow>().ToHashSet());
        Assert.Equal("300", table.GetVisualDescendants().OfType<TableRow>().OrderBy(r => r.Bounds.Y).First().GetVisualDescendants().OfType<TableCell>().Last().Text);
    }
}

public class KitTests
{
    static readonly BindingBase Name = CompiledBinding.Create((Task t) => t.Name), Group = CompiledBinding.Create((Task t) => t.Group);
    static string[] Texts(Visual v) => [.. v.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible && !string.IsNullOrEmpty(t.Text)).Select(t => t.Text!)];

    [AvaloniaFact]
    public void A_sidebar_from_a_list_has_headings_and_moves_with_the_keys()
    {
        var sidebar = new Sidebar { ItemsSource = new[] { new Task("Home", 0, "App"), new Task("Settings", 0, "App"), new Task("Disk", 0, "System") }, TitleBinding = Name, GroupBinding = Group };
        using var stage = new Stage(sidebar);
        Assert.Equal(["APP", "Home", "Settings", "SYSTEM", "Disk"], Texts(sidebar));
        Assert.Equal(0, sidebar.SelectedIndex);
        stage.Focus(sidebar.ContainerFromIndex(0)!);
        stage.Press(Key.Down);
        stage.Press(Key.Down);
        Assert.Equal(2, sidebar.SelectedIndex);
        Assert.Equal("Disk", AutomationProperties.GetName(sidebar.ContainerFromIndex(2)!));
    }

    [AvaloniaFact]
    public void A_detail_list_from_a_list_groups_its_rows_and_trims_long_values()
    {
        var list = new DetailList
        {
            ItemsSource = new[] { new Task(new string('w', 200), 0, "First") { Note = "Why" }, new Task("b", 0, "Second") },
            TitleBinding = Group, ValueBinding = Name, GroupBinding = Group, NoteBinding = CompiledBinding.Create((Task t) => t.Note),
        };
        using var stage = new Stage(list);
        Assert.Equal(["FIRST", "FIRST", new string('w', 200), "SECOND", "SECOND", "b"], Texts(list));
        var value = list.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text?.Length == 200);
        Assert.True(stage.Bounds(value).Right <= stage.Bounds(list).Right);
        var whole = list.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == "b");
        stage.Point(value);
        Assert.Equal(value.Text, ToolTip.GetTip(value));
        stage.Point(whole);
        Assert.Null(ToolTip.GetTip(whole));
        Assert.Equal("Why", ToolTip.GetTip(list.GetVisualDescendants().OfType<Icon>().Single(i => i.IsEffectivelyVisible)));
    }

    [AvaloniaFact]
    public void Segments_hold_one_choice()
    {
        var segments = new Segments { ItemsSource = new[] { "Day", "Week", "Month" }, SelectedIndex = 0 };
        using var stage = new Stage(segments);
        stage.Click(segments.ContainerFromIndex(2)!);
        Assert.Equal("Month", segments.SelectedItem);
        Assert.Single(segments.GetVisualDescendants().OfType<Segment>(), s => s.IsSelected);
        stage.Press(Key.Left);
        Assert.Equal("Week", segments.SelectedItem);
    }

    [AvaloniaFact]
    public void A_theme_switch_changes_the_app_and_shows_one_choice()
    {
        var theme = new ThemeSwitch();
        using var stage = new Stage(theme, "Light");
        Assert.Equal(ThemeChoice.Light, theme.Choice);
        stage.Click(theme.GetVisualDescendants().OfType<Segment>().Last());
        Assert.Equal(ThemeChoice.Dark, theme.Choice);
        Assert.Equal(ThemeVariant.Dark, Application.Current!.ActualThemeVariant);
        theme.Choice = ThemeChoice.System;
        Assert.Equal(ThemeVariant.Default, Application.Current.RequestedThemeVariant);
        Assert.Equal("System", theme.GetVisualDescendants().OfType<Segment>().Single(s => s.IsSelected).Title);
    }

    [AvaloniaTheory, InlineData("Light"), InlineData("Dark")]
    public void High_contrast_draws_lines_and_quiet_text_in_ink(string variant)
    {
        var theme = Application.Current!.Styles.OfType<VaporsoftTheme>().Single();
        var key = variant == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;
        Color Brush(string name) => theme.TryGetResource("Vs.Brush." + name, key, out var found) ? ((ISolidColorBrush)found!).Color : default;
        var line = Brush("Line");
        theme.HighContrast = true;
        Assert.All(["Line", "LineStrong", "Mute", "Soft"], name => Assert.Equal(Brush("Ink"), Brush(name)));
        theme.HighContrast = false;
        Assert.Equal(line, Brush("Line"));
    }

    [AvaloniaFact]
    public void A_settings_row_names_its_control_and_opens()
    {
        var toggle = new ToggleSwitch();
        var row = new SettingsRow { Title = "Start with the computer", Help = "In the tray", Items = { toggle }, Details = { new TextBlock { Text = "More" } } };
        using var stage = new Stage(new Section { Items = { row } });
        Assert.Equal("Start with the computer", AutomationProperties.GetName(toggle));
        Assert.Equal("In the tray", AutomationProperties.GetHelpText(toggle));
        Assert.DoesNotContain("More", Texts(row));
        stage.Click(row.GetVisualDescendants().OfType<ToggleButton>().Single(b => b.Name == "Toggle"));
        Assert.True(row.IsExpanded);
        Assert.Contains("More", Texts(row));
    }

    [AvaloniaFact]
    public void A_settings_row_holds_controls_beside_each_other()
    {
        var folder = new TextBox { Width = 200 };
        var choose = new Button { Content = "Choose" };
        var row = new SettingsRow { Title = "Folder", Items = { folder, choose, new TextBlock { Text = "days" } } };
        using var stage = new Stage(new Section { Items = { row } });
        Rect field = stage.Bounds(folder), button = stage.Bounds(choose);
        Assert.Equal(field.Right + 8, button.Left);
        Assert.Equal(field.Center.Y, button.Center.Y);
        Assert.Equal("Folder", AutomationProperties.GetName(folder));
        Assert.Null(AutomationProperties.GetName(choose));
    }

    [AvaloniaTheory, InlineData(""), InlineData("small"), InlineData("large"), InlineData("ghost"), InlineData("danger-quiet"), InlineData("ghost small")]
    public void An_icon_alone_is_in_the_middle_of_its_button(string classes)
    {
        var button = new Button { HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top };
        button.Classes.AddRange(classes.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        Icon.SetLead(button, "trash");
        using var stage = new Stage(button);
        Rect box = stage.Bounds(button), icon = stage.Bounds(button.GetVisualDescendants().OfType<Icon>().Single());
        Assert.Equal(box.Width, box.Height);
        Assert.Equal(box.Center, icon.Center);
    }

    [AvaloniaTheory, InlineData(50, "Vs.Brush.CarmineFill"), InlineData(80, "Vs.Brush.Warn"), InlineData(96, "Vs.Brush.Danger")]
    public void A_meter_takes_the_colour_of_its_limits(double value, string brush)
    {
        var meter = new Meter { Value = value, WarnAt = 80, DangerAt = 95, Width = 200, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top };
        using var stage = new Stage(meter);
        var r = stage.Bounds(meter);
        Assert.Equal(Stage.Token(brush), stage.Pixel(r.Left + 10, r.Top + 2));
        Assert.Equal(Stage.Token("Vs.Brush.Line"), stage.Pixel(r.Right - 3, r.Top + 2));
    }

    [AvaloniaFact]
    public void A_line_chart_follows_its_list()
    {
        var values = new ObservableCollection<double> { 0, 0, 0 };
        var chart = new LineChart { Height = 100, ShowAxis = false, Series = { new LineSeries { Values = values } }, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top };
        using var stage = new Stage(chart);
        var r = stage.Bounds(chart);
        Color[] Column() => [.. Enumerable.Range(0, 20).Select(i => stage.Pixel(r.Center.X, r.Top + i))];
        Assert.DoesNotContain(Stage.Token("Vs.Brush.Chart1"), Column());
        for (var i = 0; i < 3; i++) values[i] = 95;
        Stage.Run();
        Assert.Contains(Stage.Token("Vs.Brush.Chart1"), Column());
    }

    [AvaloniaFact]
    public void Notifications_count_and_can_all_be_read()
    {
        var items = new[] { new Task("One", 0), new Task("Two", 0) { IsRead = true } };
        var list = new NotificationList { ItemsSource = items, TitleBinding = Name, IsReadBinding = CompiledBinding.Create((Task t) => t.IsRead, mode: BindingMode.TwoWay) };
        using var stage = new Stage(list, width: 500);
        Assert.Equal(1, list.Unread);
        stage.Click(stage.Part<Button>(list, "PART_ReadAll"));
        Assert.Equal(0, list.Unread);
        Assert.True(items[0].IsRead);
        list.ItemsSource = null;
        Stage.Run();
        Assert.Contains(list.EmptyText!, Texts(list));
    }

    [AvaloniaFact]
    public void An_icon_with_an_unknown_name_shows_a_crossed_box_and_names_the_closest()
    {
        Assert.False(Icons.Exists("serach"));
        Assert.Equal("search", Icons.Closest("serach"));
        Assert.Equal("ethernet-port", Icons.Closest("network"));
        Assert.Equal("minimise", Icons.Closest("minimize"));
        var icon = new Icon { Kind = "serach", Size = 24, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top };
        using var stage = new Stage(icon);
        var r = stage.Bounds(icon);
        Assert.NotEqual(Colors.Magenta, stage.Pixel(r.Center.X, r.Center.Y));
    }

    [AvaloniaFact]
    public void Icons_are_found_by_the_words_people_use()
    {
        Assert.Equal(["ethernet-port", "wifi", "router"], Icons.Search("network").Take(3));
        Assert.Equal("settings", Icons.Search("Preferences")[0]);
        Assert.Equal("file/pdf", Icons.Search("pdf")[0]);
        Assert.Empty(Icons.Search("qqqq"));
    }

    [AvaloniaFact]
    public void Every_icon_can_be_drawn()
    {
        Assert.InRange(Icons.Names.Count, 600, 2000);
        foreach (var name in Icons.Names)
            foreach (var size in new[] { 16.0, 64 })
                foreach (var dark in new[] { false, true })
                    Assert.NotEmpty(Icons.Find(name, size, dark)!.Shapes);
    }

    [AvaloniaFact]
    public void An_icon_button_is_square_and_named_by_its_tooltip()
    {
        var button = new Button();
        Icon.SetLead(button, "search");
        ToolTip.SetTip(button, "Search");
        using var stage = new Stage(button);
        Assert.Equal(new Size(32, 32), button.Bounds.Size);
        Assert.Equal("Search", AutomationProperties.GetName(button));
    }

    [AvaloniaFact]
    public void A_toast_shows_in_the_corner_of_the_window()
    {
        using var stage = new Stage(new TextBlock());
        Toast.Show(stage.Window, "Saved", "12 files", StatusKind.Ok);
        Stage.Run();
        var toast = stage.Window.GetVisualDescendants().OfType<Toast>().Single();
        Assert.Equal(["Saved", "12 files"], Texts(toast));
        Assert.Equal(400 - 16, stage.Bounds(toast).Right);
    }

    [AvaloniaTheory, InlineData("Display", "Michroma", "a"), InlineData("Heading", "Space Grotesk", "a"), InlineData("Body", "Inter", "a"), InlineData("Mono", "JetBrains Mono", "a"), InlineData("Kanji", "Noto Sans JP", "彩")]
    public void The_fonts_come_with_the_package(string key, string family, string character)
    {
        Application.Current!.TryGetResource("Vs.Font." + key, null, out var font);
        Assert.True(FontManager.Current.TryGetGlyphTypeface(new Typeface((FontFamily)font!, FontStyle.Normal, key == "Kanji" ? FontWeight.Bold : FontWeight.Normal), out var glyphs));
        Assert.StartsWith(family, glyphs.FamilyName);
        Assert.True(glyphs.CharacterToGlyphMap.TryGetGlyph(char.ConvertToUtf32(character, 0), out _));
    }

    [AvaloniaTheory, InlineData("tr-TR", "ISTANBUL İŞ"), InlineData("en-US", "ISTANBUL IŞ")]
    public void Capitals_follow_the_language(string culture, string expected)
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new(culture);
            var text = new TextBlock();
            Capitals.SetText(text, culture == "tr-TR" ? "ıstanbul iş" : "istanbul iş");
            Assert.Equal(expected, text.Text);
        }
        finally { CultureInfo.CurrentCulture = before; }
    }

    [AvaloniaTheory, InlineData("Light"), InlineData("Dark")]
    public void A_window_holds_its_parts_and_a_menu_opens_in_it(string theme)
    {
        var menu = new MenuItem { Header = "File", Items = { new MenuItem { Header = "New", Icon = "plus", InputGesture = new(Key.N, KeyModifiers.Control) } } };
        var window = new AppWindow
        {
            Title = "Sample", Width = 800, Height = 500, Menu = new Menu { Items = { menu } }, StatusBar = new StatusBar { End = "1.0" },
            Sidebar = new Sidebar { Items = { new SidebarItem { Title = "Home", Icon = "home" } } }, Content = new AppPage { Title = "Overview" },
        };
        Application.Current!.RequestedThemeVariant = theme == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;
        window.Show();
        Stage.Run();
        Assert.Superset(new HashSet<string> { "Sample", "Home", "Overview", "1.0" }, Texts(window).ToHashSet());
        menu.Open();
        Stage.Run();
        var item = (MenuItem)menu.Items[0]!;
        Assert.True(item.IsEffectivelyVisible);
        Assert.Contains("New", Texts(item));
        Assert.Contains(Texts(item), t => t.EndsWith('N') && t.Length > 1);
        Assert.Single(item.GetVisualDescendants().OfType<Icon>(), i => i.IsEffectivelyVisible);
        window.Close();
    }

    [AvaloniaFact]
    public void A_button_in_the_studio_bar_is_light_in_the_light_theme()
    {
        var help = new Button { Content = "Help", Classes = { "ghost", "small" } };
        var window = new AppWindow { Title = "Sample", Width = 800, Height = 500, Look = WindowLook.Studio, Tools = { help } };
        Application.Current!.RequestedThemeVariant = ThemeVariant.Light;
        window.Show();
        Stage.Run();
        Assert.True(help.IsEffectivelyVisible && help.Bounds.Width > 0);
        Assert.True(((ISolidColorBrush)help.Foreground!).Color.R > 128);
        window.Look = WindowLook.Windows;
        Stage.Run();
        Assert.True(((ISolidColorBrush)help.Foreground!).Color.R < 128);
        window.Close();
    }
}

public class MeterTests
{
    [AvaloniaFact]
    public void The_loom_fills_one_square_after_the_other()
    {
        // Half way through the fifth of nine squares.
        var loom = new Meter { Look = MeterLook.Loom, Value = 50, Width = 96, Height = 96, Fill = Brushes.Black, Track = Brushes.White };
        using var stage = new Stage(loom);
        var at = stage.Bounds(loom);
        Color Square(int i) => stage.Pixel(at.X + 16 + i % 3 * 33, at.Y + 16 + i / 3 * 33);
        Assert.Equal([Colors.Black, Colors.Black, Colors.Black, Colors.Black], Enumerable.Range(0, 4).Select(Square));
        Assert.InRange(Square(4).R, 120, 135);
        Assert.Equal([Colors.White, Colors.White, Colors.White, Colors.White], Enumerable.Range(5, 4).Select(Square));
    }
}
