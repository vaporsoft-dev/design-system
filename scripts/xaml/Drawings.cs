// The controls that draw themselves (platforms/xaml/shared): each one shows what it is given, says it to a screen reader, and does
// what it says. Their rules without a window, such as what the arrow keys do in a calendar, are in platforms/xaml/tests.
#if WINUI
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using RowItem = Microsoft.UI.Xaml.Controls.ListViewItem;
using RowList = Microsoft.UI.Xaml.Controls.ListView;
#else
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using RowItem = System.Windows.Controls.ListBoxItem;
using RowList = System.Windows.Controls.ListBox;
#endif
using Vaporsoft;

sealed partial class Parts
{
    (string, Func<Task>)[] Drawings => [("Labels", Labels), ("Messages", Messages), ("Progress", Progress), ("Fields", FieldParts), ("Confirm", Confirms), ("MonthCalendar", Months), ("DateField", Dates), ("CommandPalette", Palettes), ("SearchSelect", Selects), ("CodeWindow", Codes), ("DiffView", Diffs), ("DataInspector", Data), ("Table rows and widths", Rows), ("Drawer, HoverCard and Toast", Panels), ("Motion", Moving)];

    static string Name(DependencyObject o) => AutomationProperties.GetName(o) ?? "";
    // The box that a field opens. It hangs in the field, but its content lives in a window of its own.
    static FrameworkElement Below(DependencyObject field) => (FrameworkElement)All<Popup>(field).First().Child;
    static Button Named(DependencyObject inside, string name) => All<Button>(inside).FirstOrDefault(b => Name(b) == name) ?? throw new InvalidOperationException($"There is no button named {name}, only {string.Join(" | ", All<Button>(inside).Select(Name))}.");
    static Button Like(DependencyObject inside, string part) => All<Button>(inside).FirstOrDefault(b => Name(b).Contains(part, StringComparison.Ordinal)) ?? throw new InvalidOperationException($"There is no button with {part} in its name, only {string.Join(" | ", All<Button>(inside).Select(Name))}.");

    // Each with its margin, below each other, at the left.
    static StackPanel Stack(params FrameworkElement[] parts)
    {
        var stack = new StackPanel();
        foreach (var part in parts)
        {
            part.Margin = new(0, 0, 0, 12);
            part.HorizontalAlignment = HorizontalAlignment.Left;
            stack.Children.Add(part);
        }
        return stack;
    }

    void Shows(FrameworkElement part, params string[] texts)
    {
        var shown = TextsOf(part);
        foreach (var text in texts) Expect(shown.Any(t => t.Contains(text, StringComparison.Ordinal)), $"a {part.GetType().Name} does not show {text}, but {string.Join(" | ", shown)}");
    }

    async Task Labels()
    {
        var badges = Enum.GetValues<BadgeLook>().Select(look => (FrameworkElement)new Badge { Text = "Live", Kind = BadgeKind.Ok, Look = look }).ToArray();
        var tags = Enum.GetValues<TagLook>().Select(look => (FrameworkElement)new TagChip { Text = "rain", Look = look }).ToArray();
        var avatars = Enum.GetValues<AvatarLook>().Select(look => (FrameworkElement)new Avatar { Person = "Mika Sato", Look = look, Presence = Presence.Online }).ToArray();
        var open = new TagChip { Text = "city", CanRemove = true };
        await stage.Open(Stack([.. badges, .. tags, .. avatars, open]), 420, 720);
        foreach (var part in badges.Concat(tags).Concat(avatars)) Expect(part.ActualWidth > 8 && part.ActualHeight > 8, $"{Name(part)} is {part.ActualWidth} by {part.ActualHeight}");
        Expect(Name(badges[0]).Contains("Live", StringComparison.Ordinal) && Name(tags[0]).Contains("rain", StringComparison.Ordinal) && Name(avatars[0]).Contains("Mika Sato", StringComparison.Ordinal), $"the labels are named {Name(badges[0])}, {Name(tags[0])} and {Name(avatars[0])}");
        var gone = 0;
        open.Removed += (_, _) => gone++;
        await Press(All<Button>(open).Last());
        Same(1, gone, "the cross of a tag");
        await stage.Shoot("Labels");
    }

    async Task Messages()
    {
        var calls = Enum.GetValues<CalloutLook>().Select(look => new Callout { Title = "Note", Content = "Save before you leave.", Look = look, Width = 360 }).ToArray();
        var banner = new Banner { Text = "Version 2 is here.", Action = "See it", Width = 420 };
        var line = new InlineMessage { Text = "Too short", Kind = StatusKind.Danger };
        await stage.Open(Stack([.. calls, banner, line]), 480, 640);
        foreach (var call in calls) Shows(call, "NOTE", "Save before you leave.");
        Shows(banner, "Version 2 is here.");
        Shows(line, "Too short");
        var pressed = 0;
        banner.ActionClick += (_, _) => pressed++;
        await Press(Named(banner, "See it"));
        Same(1, pressed, "the action of a banner");
        await stage.Shoot("Messages");
    }

    async Task Progress()
    {
        var steps = Enum.GetValues<StepsLook>().Select(look => new Steps { Look = look, Current = 1, Width = 520, Children = { new Step { Title = "Choose" }, new Step { Title = "Check" }, new Step { Title = "Export" } } }).ToArray();
        var lines = Enum.GetValues<TimelineLook>().Select(look => new Timeline { Look = look, Width = 360, Children = { new TimelineItem { Title = "Opened", Time = "09:00" }, new TimelineItem { Title = "Saved", Time = "09:20", IsCurrent = true, Content = "12 files" } } }).ToArray();
        var bones = Enum.GetValues<SkeletonLook>().Select(look => new Skeleton { Look = look, Lines = 2, Width = 200 }).ToArray();
        var loaders = Enum.GetValues<LoaderLook>().Select(look => new Loader { Look = look, Text = "Reading" }).ToArray();
        await stage.Open(Stack([.. steps, .. lines, .. bones, .. loaders]), 600, 1300);
        foreach (var row in steps)
        {
            var parts = All<Step>(row).ToArray();
            Same("Step 2 of 3, Check, now", Name(parts[1]), $"the second step in the look {row.Look}");
            Expect(parts.All(p => p.ActualWidth > 40 && Holds(new(0, 0, row.ActualWidth, row.ActualHeight), At(p, row))), $"a step in the look {row.Look} stands outside");
        }
        foreach (var line in lines) Shows(line, "Opened", "09:20", "12 files");
        foreach (var part in bones.Cast<FrameworkElement>().Concat(loaders)) Expect(part.ActualHeight >= 8, $"{part.GetType().Name} is {part.ActualHeight} high");
        await stage.Shoot("Progress");
    }

    async Task FieldParts()
    {
        var (unit, keys, path) = (new UnitField { Value = 59, Maximum = 60, Unit = "fps" }, new ShortcutRecorder { Shortcut = "Ctrl Shift K", Width = 280 }, new PathField { Path = "C:\\Exports", Width = 340 });
        await stage.Open(Stack(unit, keys, path), 420, 220);
        await Press(Named(unit, "More"));
        await Press(Named(unit, "More"));
        Same(60.0, unit.Value, "a number that is turned past its end");
        var box = All<TextBox>(unit).Single();
        box.Text = "24 fps";
        await stage.Key(box, "Enter");
        Expect(await Until(() => unit.Value == 24 && box.Text == "24"), $"24 fps that was typed is {unit.Value} and shows {box.Text}");
        Expect(Name(All<Button>(keys).Single()).StartsWith("Shortcut, ", StringComparison.Ordinal), $"a shortcut is named {Name(All<Button>(keys).Single())}");
        await Press(All<Button>(keys).Single());
        Shows(keys, "Press the new keys", "REC");
        await stage.Shoot("Fields");
        await stage.Key(All<Button>(keys).Single(), "F6");
        Expect(await Until(() => keys.Shortcut == "F6"), $"F6 is recorded as {keys.Shortcut}");
        All<TextBox>(path).Single().Text = "D:\\Scenes";
        Expect(await Until(() => path.Path == "D:\\Scenes"), $"the path that was typed is {path.Path}");
    }

    async Task Confirms()
    {
        var (hold, ask) = (new HoldButton { Text = "Delete" }, new ConfirmButton { Text = "Delete", Question = "Delete 3 files?" });
        await stage.Open(Stack(hold, ask), 420, 160);
        var (held, yes) = (0, 0);
        hold.Confirmed += (_, _) => held++;
        ask.Confirmed += (_, _) => yes++;
        var key = All<Button>(hold).Single();
        await Press(key);
        Same(0, held, "one press on a button to hold");
        Shows(hold, "PRESS AGAIN TO CONFIRM");
        await Press(key);
        Same(1, held, "a second press on a button to hold");
        await Press(All<Button>(ask).Single());
        Shows(ask, "Delete 3 files?");
        await stage.Shoot("Confirm");
        await Press(All<Button>(ask).First(b => b.Content as string == "Cancel"));
        Same(0, yes, "Cancel");
        await Press(All<Button>(ask).Single());
        await Press(All<Button>(ask).Last());
        Same(1, yes, "the answer yes");
    }

    static string Day(int day) => new DateTime(2026, 12, day).ToString("D", System.Globalization.CultureInfo.CurrentCulture);

    async Task Months()
    {
        var month = new MonthCalendar { IsRange = true, Date = new(2026, 12, 3), End = new(2026, 12, 4), Maximum = new(2026, 12, 28) };
        await stage.Open(month, 320, 340);
        var days = All<Button>(month).Where(b => Name(b).Contains("202", StringComparison.Ordinal) && stage.Seen(b)).ToArray();
        Expect(days.Length >= 42 && days.All(d => Holds(new(0, 0, month.ActualWidth, month.ActualHeight), At(d, month))), $"{days.Length} days show, or one stands outside");
        await Press(Like(month, Day(18)));
        await Press(Like(month, Day(9)));
        Same((new DateTime(2026, 12, 9), (DateTime?)new DateTime(2026, 12, 18)), (month.Date!.Value, month.End), "a range that is picked from its end");
        Expect(Name(Like(month, Day(12))).EndsWith("in the range", StringComparison.Ordinal), $"a day in the range is named {Name(Like(month, Day(12)))}");
        Expect(!Like(month, Day(29)).IsEnabled, "a day after the last one can be picked");
        await stage.Shoot("MonthCalendar");
        await stage.Key(Like(month, Day(9)), "PageDown");
        Expect(await Until(() => All<Button>(month).Any(b => Name(b).Contains(new DateTime(2026, 12, 28).ToString("D"), StringComparison.Ordinal))), "Page Down leads past the last day");
    }

    async Task Dates()
    {
        var field = new DateField { Date = new DateTime(2026, 12, 9, 14, 30, 0), Shows = DateParts.DateAndTime };
        await stage.Open(Stack(field), 480, 460);
        var box = All<TextBox>(field).Single();
        Same(field.Date.Value.ToString("g"), box.Text, "a date in its field");
        box.Text = "someday";
        await stage.Key(box, "Enter");
        Expect(await Until(() => Name(box).EndsWith("this can't be read", StringComparison.Ordinal)), $"a wrong date is named {Name(box)}");
        box.Text = new DateTime(2026, 12, 11, 8, 5, 0).ToString("g");
        await stage.Key(box, "Enter");
        Expect(await Until(() => field.Date == new DateTime(2026, 12, 11, 8, 5, 0)), $"the date that was typed is {field.Date}");
        field.IsOpen = true;
        await stage.Settle();
        var open = Below(field);
        Expect(await Until(() => open.ActualHeight > 200), $"the calendar is {open.ActualHeight} high");
        Same(96, All<RowItem>(open).Count() is > 0 ? All<RowList>(open).Single().Items.Count : 0, "the times of a day");
        await Press(Like(open, Day(24)));
        Expect(field.Date == new DateTime(2026, 12, 24, 8, 5, 0), $"the day that was picked is {field.Date}");
        field.IsOpen = false;
        await stage.Settle();
        Expect(!All<Popup>(field).First().IsOpen, "the calendar does not close");
    }

    async Task Palettes()
    {
        var ran = "";
        CommandItem Item(string group, string title) { var item = new CommandItem { Group = group, Title = title, Icon = "download", Shortcut = "Ctrl E" }; item.Run += (_, _) => ran = title; return item; }
        var palette = new CommandPalette { Items = { Item("Actions", "Open recipe"), Item("Actions", "Export selection"), Item("Settings", "Export folder") } };
        var button = new Button { Content = "Page" };
        await stage.Open(new Grid { Width = 800, Height = 480, Children = { button } }, 800, 480);
        palette.Open(button);
        Expect(await Until(() => palette.IsOpen && palette.ActualWidth > 0), "the palette does not open");
        Expect(Math.Abs(palette.ActualWidth - 560) < 1, $"the palette is {palette.ActualWidth} wide");
        var rows = All<RowList>(palette).Single();
        Same(5, rows.Items.Count, "the rows of the palette with their headings");
        palette.Query = "exp";
        Expect(await Until(() => rows.Items.Count == 4), $"a search leaves {rows.Items.Count} rows");
        Same("Export selection, Ctrl E", Name((RowItem)rows.SelectedItem), "the row that Enter takes");
        await stage.Shoot("CommandPalette");
        var box = All<TextBox>(palette).Single();
        await stage.Key(box, "Down");
        await stage.Key(box, "Enter");
        Expect(await Until(() => ran == "Export folder" && !palette.IsOpen), $"Enter runs {ran}, and the palette is {(palette.IsOpen ? "open" : "closed")}");
        palette.Open(button);
        await Until(() => palette.IsOpen && palette.ActualWidth > 0);
        await stage.Key(All<TextBox>(palette).Single(), "Escape");
        Expect(await Until(() => !palette.IsOpen), "Esc does not close the palette");
    }

    async Task Selects()
    {
        var rows = new Load[] { new("Kyoto", 1, 0), new("Köln", 2, 0), new("Osaka", 3, 0) };
        var select = new SearchSelect { ItemsSource = rows, TitleBinding = To("Name"), DetailBinding = To("Memory"), Width = 280 };
        var many = new SearchSelect { ItemsSource = rows, TitleBinding = To("Name"), Multiple = true, Width = 280 };
        await stage.Open(Stack(select, many), 420, 420);
        var box = All<TextBox>(select).Single();
        box.Focus(
#if WINUI
            FocusState.Keyboard
#endif
        );
        box.Text = "ko";
        Expect(await Until(() => select.IsOpen), "typing does not open the list");
        var list = All<RowList>(Below(select)).Single();
        Expect(await Until(() => list.Items.Count == 1), $"ko leaves {list.Items.Count} rows");
        await stage.Key(box, "Enter");
        Expect(await Until(() => ReferenceEquals(select.SelectedItem, rows[1]) && box.Text == "Köln" && !select.IsOpen), $"Enter takes {select.SelectedItem} and shows {box.Text}");
        many.SelectedItems.Add(rows[0]);
        many.SelectedItems.Add(rows[2]);
        await stage.Settle();
        Same("Kyoto, Osaka", All<TextBox>(many).Single().Text, "several choices in their field");
        many.IsOpen = true;
        await stage.Settle();
        Expect(Below(many).ActualWidth >= 279, $"the list is {Below(many).ActualWidth} wide");
        many.IsOpen = false;
        await stage.Settle();
    }

    async Task Codes()
    {
        var code = new CodeWindow { Title = "Export.cs", Syntax = "csharp", Highlight = "2", Text = "// Writes a scene\nvar path = \"a.png\";\n" + string.Join('\n', Enumerable.Range(3, 9000).Select(i => $"Draw({i});")), Width = 460, Height = 240 };
        var output = new Terminal { Title = "Export", Width = 460, Height = 160 };
        await stage.Open(Stack(code, output), 500, 460);
        Same("Export.cs, 9002 lines", Name(code), "the name of a code window");
        Expect(All<TextBlock>(code).Count() is > 10 and < 80, $"{All<TextBlock>(code).Count()} texts are drawn for 9,002 lines");
        await stage.Key(code, "End");
        Expect(await Until(() => TextsOf(code).Any(t => t == "9002")), $"End leads to {TextsOf(code).LastOrDefault()}");
        for (var i = 1; i <= 60; i++) output.Write($"line {i}", i % 9 == 0 ? TerminalLevel.Warn : TerminalLevel.Info);
        Expect(await Until(() => TextsOf(output).Contains("line 60")), "the last line of a terminal is not in view");
        await stage.Shoot("Code");
        await Press(Named(output, "Clear"));
        Same("Export, 0 lines", Name(output), "a terminal that is cleared");
    }

    async Task Diffs()
    {
        var before = string.Join('\n', Enumerable.Range(1, 40).Select(i => $"line {i}"));
        var view = new DiffView { Title = "notes.txt", Before = before, After = before.Replace("line 20\n", "line twenty\n", StringComparison.Ordinal), Width = 560, Height = 300 };
        await stage.Open(view, 600, 340);
        Same((1, 1), (view.Added, view.Removed), "the lines of a change");
        await Press(Like(view, "Next change"));
        Shows(view, "1 of 1", "line twenty");
        await stage.Shoot("DiffView");
        view.IsSplit = true;
        await stage.Settle();
        Shows(view, "line twenty", "line 19");
        await Press(Like(view, "show them"));
        await stage.Shoot("DiffView-split");
    }

    async Task Data()
    {
        var data = new DataInspector { Title = "scene.json", Json = "{ \"name\": \"Neon\", \"size\": [1920, 1080], \"live\": true }", Width = 420, Height = 220 };
        await stage.Open(data, 460, 260);
        Same("scene.json, 3 values", Name(data), "the name of a data inspector");
        await stage.Key(data, "Down");
        await stage.Key(data, "Down");
        Expect(await Until(() => data.SelectedPath == "$.size"), $"two steps lead to {data.SelectedPath}");
        await stage.Shoot("DataInspector");
        var rows = All<Button>(data).Count();
        await stage.Key(data, "Left");
        Expect(await Until(() => All<Button>(data).Count() == rows - 2), "a part does not fold");
    }

    async Task Rows()
    {
        var rows = Enumerable.Range(1, 40).Select(i => new Load($"process {i}", i, 0)).ToArray();
        var table = new Table { ItemsSource = rows, Multiple = true, Columns = { new Column { Title = "Name", Binding = To("Name") }, new Column { Title = "Memory", Binding = To("Memory"), IsNumber = true }, new Column { Title = "Share", Binding = To("Share") } } };
        await stage.Open(table, 620, 360);
        var changed = 0;
        table.SelectionChanged += (_, _) => changed++;
        table.SelectedItems.Add(rows[1]);
        table.SelectedItems.Add(rows[2]);
        await stage.Settle();
        Same(2, All<TableRow>(table).Count(r => r.IsSelected), "the rows that the app selects");
        Same(rows[1], (Load?)table.SelectedItem, "the first of several rows");
        var list = All<TableRows>(table).Single();
        list.SelectAll();
        await stage.Settle();
        Same((40, 3), (table.SelectedItems.Count, changed), "all rows");
        table.SelectedItem = rows[4];
        await stage.Settle();
        Same((1, 1), (table.SelectedItems.Count, All<TableRow>(table).Count(r => r.IsSelected)), "one row after many");
        var headers = All<TableHeader>(table).ToArray();
        var wide = headers.Select(h => h.ActualWidth).ToArray();
        table.Columns[1].Width = new(wide[1] + 60);
        await stage.Settle();
        Expect(Math.Abs(headers[1].ActualWidth - wide[1] - 60) < 1.5 && headers[2].ActualWidth < wide[2], $"a wider column is {headers[1].ActualWidth} and the one after it {headers[2].ActualWidth}");
        await stage.Shoot("Table-rows");
    }

    async Task Panels()
    {
        var card = new HoverCard { Content = new Button { Content = "Mika Sato" }, Card = "Draws the city at night.", Delay = 1 };
        var host = new PageHost { Content = new TextBlock { Text = "First page" } };
        var page = Stack(card, host);
        (page.Width, page.Height) = (800, 480);
        await stage.Open(page, 800, 480);
        Same("Draws the city at night.", AutomationProperties.GetHelpText(card), "what a screen reader says of a card");
        host.Content = new TextBlock { Text = "Second page" };
        await stage.Settle();
        Same("Second page", string.Join(" ", TextsOf(host)), "a page that has changed");
        var drawer = new Drawer { Title = "Layer", Content = "Neon alley" };
        var asked = Dialog.ShowAsync<bool>(page, drawer);
        await stage.Settle();
        var layer = (FrameworkElement)VisualTreeHelper.GetParent(drawer);
        var at = At(drawer, layer);
        Expect(Math.Abs(at.Right - layer.ActualWidth) < 1 && Math.Abs(at.Height - layer.ActualHeight) < 1 && Math.Abs(at.Width - 360) < 1, $"a drawer stands at {at} in {layer.ActualWidth} by {layer.ActualHeight}");
        await stage.Shoot("Drawer");
        drawer.Close(true);
        Expect(await Until(() => asked.IsCompleted) && asked.Result, "a drawer does not answer");
        Toast.Show(page, "3 files deleted", "They stay in the bin.", StatusKind.Ok, "Undo", () => { });
        await stage.Settle();
        await stage.Shoot("Toast");
    }

    // With motion a dialog is on its way at first, and it answers and gives the page back before it has faded.
    async Task Moving()
    {
        Motion.IsReduced = false;
        try
        {
            var button = new Button { Content = "Page" };
            await stage.Open(new Grid { Width = 640, Height = 400, Children = { button } }, 640, 400);
            var dialog = new Dialog { Title = "Question", Content = "Text" };
            var answer = Dialog.ShowAsync<string>(button, dialog);
            Expect(dialog.Opacity < 1, "a dialog is there at once with motion on");
            Expect(await Until(() => dialog.Opacity == 1 && dialog.ActualWidth > 0), $"a dialog stays at {dialog.Opacity}");
            dialog.Close("yes");
            Expect(await Until(() => answer.IsCompleted) && answer.Result == "yes", "a dialog that fades does not answer");
            Expect(await Until(() => VisualTreeHelper.GetParent(dialog) == null), "a dialog does not leave");
            var bone = new Skeleton { Look = SkeletonLook.Pulse, Width = 200, Height = 40 };
            await stage.Open(bone, 240, 80);
            var seen = new HashSet<double>();
            Expect(await Until(() => { seen.Add(((UIElement)VisualTreeHelper.GetChild(VisualTreeHelper.GetChild(bone, 0), 0)).Opacity); return seen.Count > 2; }), "a skeleton does not move");
        }
        finally { Motion.IsReduced = true; }
    }
}
