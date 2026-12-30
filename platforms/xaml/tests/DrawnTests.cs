using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Vaporsoft.Tests;

/// <summary>Finds the parts of a drawn control by what a screen reader calls them, as a person would.</summary>
static class Parts
{
    public static IEnumerable<T> All<T>(this Visual inside) where T : class => inside.GetVisualDescendants().OfType<T>();
    public static string Name(this Control control) => AutomationProperties.GetName(control) ?? "";
    public static T Called<T>(this Visual inside, string name) where T : Control => inside.All<T>().First(c => c.Name() == name && c.IsEffectivelyVisible);
    public static string[] Texts(this Visual inside) => [.. inside.All<TextBlock>().Where(t => t.IsEffectivelyVisible && t.Opacity > 0).Select(t => t.Inlines is { Count: > 0 } ? t.Inlines.Text ?? "" : t.Text ?? "").Where(t => t.Length > 0)];
    public static object? Focused(this Stage stage) => stage.Window.FocusManager!.GetFocusedElement();
    /// <summary>All that is on the screen.</summary>
    public static byte[] Pixels(this Stage stage)
    {
        using var frame = stage.Window.CaptureRenderedFrame()!;
        using var file = new MemoryStream();
        frame.Save(file);
        return file.ToArray();
    }
    public static void Type(this Stage stage, string text) { stage.Window.KeyTextInput(text); Stage.Run(); }

    /// <summary>Lets time pass until something is so.</summary>
    public static void Until(Func<bool> so)
    {
        for (var until = DateTime.UtcNow.AddSeconds(5); !so() && DateTime.UtcNow < until;) Wait(5);
        Assert.True(so());
    }

    /// <summary>Lets some time pass, and draws while it does.</summary>
    public static void Wait(double milliseconds)
    {
        var until = DateTime.UtcNow.AddMilliseconds(milliseconds);
        do
        {
            // The timers only run in a loop of the dispatcher.
            using var soon = new CancellationTokenSource(5);
            Dispatcher.UIThread.MainLoop(soon.Token);
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Stage.Run();
        }
        while (DateTime.UtcNow < until);
    }
}

public class LabelTests
{
    [AvaloniaFact]
    public void A_screen_reader_says_what_each_label_shows()
    {
        var (badge, tag, avatar) = (new Badge { Text = "Live", Kind = BadgeKind.Ok }, new TagChip { Text = "rain" }, new Avatar { Person = "Mika Sato" });
        var (call, line) = (new Callout { Title = "Note", Content = "Save first." }, new InlineMessage { Text = "Too short", Kind = StatusKind.Danger });
        using var stage = new Stage(new StackPanel { Children = { badge, tag, avatar, call, line } });
        Assert.Contains("Live", badge.Name());
        Assert.Contains("rain", tag.Name());
        Assert.Contains("Mika Sato", avatar.Name());
        Assert.Contains("MS", avatar.Texts());
        Assert.Equal("Note, Save first.", call.Name());
        Assert.Contains("Too short", line.Name());
        // The name that an app gives stays.
        AutomationProperties.SetName(badge, "State: live");
        badge.Text = "Off";
        Stage.Run();
        Assert.Equal("State: live", badge.Name());
    }

    [AvaloniaFact]
    public void A_tag_is_taken_away_with_its_cross()
    {
        var tag = new TagChip { Text = "rain", CanRemove = true };
        using var stage = new Stage(tag);
        var gone = 0;
        tag.Removed += (_, _) => gone++;
        stage.Click(tag.All<Button>().Single());
        Assert.Equal(1, gone);
    }

    [AvaloniaFact]
    public void Steps_say_which_are_done()
    {
        var steps = new Steps { Current = 1, Children = { new Step { Title = "Choose" }, new Step { Title = "Check" }, new Step { Title = "Export" } } };
        using var stage = new Stage(steps, width: 700);
        string[] Names() => [.. steps.Children.Select(c => c.Name())];
        Assert.Equal(["Step 1 of 3, Choose, done", "Step 2 of 3, Check, now", "Step 3 of 3, Export, to do"], Names());
        steps.Current = 2;
        Stage.Run();
        Assert.Equal("Step 2 of 3, Check, done", Names()[1]);
        foreach (var look in Enum.GetValues<StepsLook>()) { steps.Look = look; Stage.Run(); Assert.Equal(3, steps.All<Step>().Count()); }
    }

    [AvaloniaFact]
    public void A_timeline_shows_its_items_in_every_look()
    {
        var line = new Timeline { ItemsSource = new[] { new TimelineItem { Title = "Opened", Time = "09:00" }, new TimelineItem { Title = "Saved", Time = "09:20", IsCurrent = true, Content = "12 files" } } };
        using var stage = new Stage(line);
        foreach (var look in Enum.GetValues<TimelineLook>())
        {
            line.Look = look;
            Stage.Run();
            Assert.Contains("12 files", line.Texts());
        }
        Assert.Equal("Saved, 09:20, 12 files", line.All<TimelineItem>().Last().Name());
    }
}

public class FieldPartTests
{
    [AvaloniaFact]
    public void A_shortcut_is_recorded_from_the_keys()
    {
        var field = new ShortcutRecorder { Shortcut = "Ctrl S" };
        using var stage = new Stage(field);
        stage.Click(field);
        stage.Press(Key.LeftCtrl, RawInputModifiers.Control);
        Assert.Equal("Ctrl S", field.Shortcut);
        stage.Press(Key.K, RawInputModifiers.Control | RawInputModifiers.Shift);
        Assert.Equal("Ctrl Shift K", field.Shortcut);
        // It has stopped: the next keys belong to the app.
        stage.Press(Key.L, RawInputModifiers.Control);
        Assert.Equal("Ctrl Shift K", field.Shortcut);
        stage.Press(Key.Delete);
        Assert.Null(field.Shortcut);
        // Esc leaves what was there.
        field.Shortcut = "F5";
        stage.Click(field);
        stage.Press(Key.Escape);
        Assert.Equal("F5", field.Shortcut);
    }

    [AvaloniaFact]
    public void A_number_with_a_unit_takes_keys_and_typing_within_its_bounds()
    {
        var field = new UnitField { Value = 58, Unit = "fps", Maximum = 60, Minimum = 1 };
        using var stage = new Stage(field);
        var box = field.All<TextBox>().Single();
        Assert.Equal("Number, in fps", box.Name());
        stage.Focus(box);
        stage.Press(Key.Up); stage.Press(Key.Up); stage.Press(Key.Up);
        Assert.Equal(60, field.Value);
        Assert.False(field.Called<Button>("More").IsEnabled);
        box.Text = "24 fps";
        stage.Press(Key.Enter);
        Assert.Equal((24, "24"), (field.Value, box.Text));
        box.Text = "many";
        stage.Press(Key.Enter);
        Assert.Equal((24, "24"), (field.Value, box.Text));
        var fine = new UnitField { Value = 0.1, Step = 0.1 };
        using var second = new Stage(fine);
        second.Focus(fine.All<TextBox>().Single());
        second.Press(Key.Up); second.Press(Key.Up);
        Assert.Equal(0.3, fine.Value);
    }

    [AvaloniaFact]
    public void A_small_key_that_is_held_goes_on_until_it_is_let_go()
    {
        var field = new UnitField { Value = 1 };
        using var stage = new Stage(field);
        var more = field.Called<Button>("More");
        stage.Click(more);
        Assert.Equal(2, field.Value);
        var at = stage.Point(more);
        stage.Window.MouseDown(at, MouseButton.Left);
        Parts.Wait(700);
        stage.Window.MouseUp(at, MouseButton.Left);
        var reached = field.Value;
        Assert.InRange(reached, 4, 9);
        Parts.Wait(200);
        Assert.Equal(reached, field.Value);
        stage.Click(more);
        Assert.Equal(reached + 1, field.Value);
    }

    [AvaloniaFact]
    public void A_path_follows_what_is_typed()
    {
        var field = new PathField { Path = "/tmp" };
        using var stage = new Stage(field);
        field.All<TextBox>().Single().Text = "/home";
        Stage.Run();
        Assert.Equal("/home", field.Path);
        Assert.Contains(field.All<Button>(), b => b.Name().StartsWith("Browse", StringComparison.Ordinal));
    }
}

public class ConfirmTests
{
    [AvaloniaFact]
    public void A_button_to_hold_needs_the_whole_time()
    {
        // The clock is a real one, and a busy computer can take long over a click: the time is far longer than that.
        var hold = new HoldButton { Text = "Delete", Time = 60_000 };
        using var stage = new Stage(hold);
        var done = 0;
        hold.Confirmed += (_, _) => done++;
        // A short click does nothing.
        stage.Click(hold);
        Parts.Wait(100);
        Assert.Equal(0, done);
        hold.Time = 60;
        var at = stage.Point(hold);
        stage.Window.MouseDown(at, MouseButton.Left);
        Parts.Wait(200);
        stage.Window.MouseUp(at, MouseButton.Left);
        Assert.Equal(1, done);
        Parts.Wait(100);
        Assert.Equal(1, done);
    }

    [AvaloniaFact]
    public void With_the_keys_it_asks_for_a_second_press()
    {
        var hold = new HoldButton { Text = "Delete" };
        using var stage = new Stage(hold);
        var done = 0;
        hold.Confirmed += (_, _) => done++;
        stage.Focus(hold.All<Button>().Single());
        stage.Press(Key.Enter);
        Assert.Equal(0, done);
        Assert.Contains("PRESS AGAIN TO CONFIRM", hold.Texts());
        stage.Press(Key.Enter);
        Assert.Equal(1, done);
    }

    [AvaloniaFact]
    public void The_question_starts_on_the_safe_answer_and_Esc_takes_it_back()
    {
        var button = new ConfirmButton { Text = "Delete", Question = "Delete 3 files?" };
        using var stage = new Stage(button);
        var done = 0;
        button.Confirmed += (_, _) => done++;
        stage.Click(button);
        Assert.Contains("Delete 3 files?", button.Texts());
        Assert.Equal("Cancel", ((Button)stage.Focused()!).Content);
        stage.Press(Key.Escape);
        Assert.DoesNotContain("Delete 3 files?", button.Texts());
        Assert.Same(button.All<Button>().Single(), stage.Focused());
        stage.Click(button);
        stage.Click(button.All<Button>().Last());
        Assert.Equal(1, done);
        Assert.DoesNotContain("Delete 3 files?", button.Texts());
    }
}

public class DateTests
{
    static Button Day(Visual inside, int day)
    {
        var label = new DateTime(2026, 12, day).ToLongDateString();
        return inside.All<Button>().First(b => b.Name().StartsWith(label, StringComparison.Ordinal));
    }

    [AvaloniaFact]
    public void The_arrow_keys_go_from_day_to_day_and_over_the_end_of_a_month()
    {
        var month = new MonthCalendar { Date = new DateTime(2026, 12, 30, 8, 0, 0) };
        using var stage = new Stage(month, height: 420);
        Assert.Equal(42, month.All<Button>().Count(b => b.Name().Contains(" 20", StringComparison.Ordinal) && b.Content is TextBlock && b.IsEffectivelyVisible && b.Name().Any(char.IsDigit) && !b.Name().Contains("pick a month", StringComparison.Ordinal)));
        stage.Focus(Day(month, 30));
        stage.Press(Key.Left); stage.Press(Key.Up);
        Assert.Contains(new DateTime(2026, 12, 22).ToLongDateString(), ((Control)stage.Focused()!).Name());
        stage.Press(Key.PageDown);
        Assert.Contains(new DateTime(2027, 1, 22).ToLongDateString(), ((Control)stage.Focused()!).Name());
        stage.Press(Key.PageUp);
        stage.Press(Key.Enter);
        // The time of the day stays.
        Assert.Equal(new DateTime(2026, 12, 22, 8, 0, 0), month.Date);
    }

    [AvaloniaFact]
    public void Two_clicks_make_a_range_in_any_order_and_days_outside_the_bounds_cannot_be_picked()
    {
        var month = new MonthCalendar { IsRange = true, Minimum = new DateTime(2026, 12, 3), Maximum = new DateTime(2026, 12, 28), Date = new DateTime(2026, 12, 5), End = new DateTime(2026, 12, 6) };
        using var stage = new Stage(month, height: 420);
        var picked = 0;
        month.Picked += (_, _) => picked++;
        stage.Click(Day(month, 18));
        Assert.Equal((new DateTime(2026, 12, 18), null), (month.Date!.Value, month.End));
        stage.Click(Day(month, 9));
        Assert.Equal((new DateTime(2026, 12, 9), new DateTime(2026, 12, 18)), (month.Date!.Value, month.End!.Value));
        Assert.Equal(1, picked);
        Assert.Contains("in the range", Day(month, 12).Name());
        Assert.False(Day(month, 2).IsEnabled);
        Assert.False(Day(month, 29).IsEnabled);
    }

    [AvaloniaFact]
    public void The_title_leads_to_the_months_of_a_year()
    {
        var month = new MonthCalendar { Date = new DateTime(2026, 12, 9) };
        using var stage = new Stage(month, height: 420);
        stage.Click(month.All<Button>().Single(b => b.Name().EndsWith("pick a month", StringComparison.Ordinal)));
        stage.Press(Key.Up);
        stage.Press(Key.Enter);
        Assert.Contains(new DateTime(2026, 9, 1).ToString("Y", CultureInfo.CurrentCulture), month.All<TextBlock>().First().Text);
        Assert.Contains(new DateTime(2026, 9, 9).ToLongDateString(), ((Control)stage.Focused()!).Name());
    }

    [AvaloniaFact]
    public void A_date_can_be_typed_and_a_wrong_one_is_marked()
    {
        var field = new DateField { Date = new DateTime(2026, 12, 9, 14, 30, 0), Shows = DateParts.DateAndTime };
        using var stage = new Stage(field);
        var box = field.All<TextBox>().Single();
        Assert.Equal(new DateTime(2026, 12, 9, 14, 30, 0).ToString("g", CultureInfo.CurrentCulture), box.Text);
        stage.Focus(box);
        box.Text = "2026-12-24";
        stage.Press(Key.Enter);
        Assert.Equal(new DateTime(2026, 12, 24, 14, 30, 0), field.Date);
        box.Text = "someday";
        stage.Press(Key.Enter);
        Assert.Equal(new DateTime(2026, 12, 24, 14, 30, 0), field.Date);
        Assert.EndsWith("this can't be read", box.Name());
        box.Text = "";
        stage.Press(Key.Enter);
        Assert.Null(field.Date);
        var time = new DateField { Shows = DateParts.Time, Date = new DateTime(2026, 12, 9) };
        using var second = new Stage(time);
        var clock = time.All<TextBox>().Single();
        second.Focus(clock);
        foreach (var (typed, hour, minute) in new[] { ("9", 9, 0), ("1745", 17, 45), ("08:05", 8, 5) })
        {
            clock.Text = typed;
            second.Press(Key.Enter);
            Assert.Equal(new DateTime(2026, 12, 9, hour, minute, 0), time.Date);
        }
    }

    [AvaloniaFact]
    public void The_field_opens_with_the_keys_and_gives_the_focus_back()
    {
        var field = new DateField { Date = new DateTime(2026, 12, 9) };
        using var stage = new Stage(field, height: 500);
        var box = field.All<TextBox>().Single();
        stage.Focus(box);
        stage.Press(Key.Down);
        Assert.True(field.IsOpen);
        var day = (Control)stage.Focused()!;
        Assert.Contains(new DateTime(2026, 12, 9).ToLongDateString(), day.Name());
        stage.Press(Key.Right);
        stage.Press(Key.Enter);
        Assert.False(field.IsOpen);
        Assert.Equal(new DateTime(2026, 12, 10), field.Date);
        Assert.Same(box, stage.Focused());
        stage.Press(Key.Down);
        stage.Press(Key.Escape);
        Assert.False(field.IsOpen);
        Assert.Same(box, stage.Focused());
    }

    [AvaloniaFact]
    public void The_times_go_in_steps_and_keep_the_day()
    {
        var field = new DateField { Date = new DateTime(2026, 12, 9, 14, 40, 0), Shows = DateParts.Time, MinuteStep = 30 };
        using var stage = new Stage(field, height: 500);
        stage.Focus(field.All<TextBox>().Single());
        stage.Press(Key.Down);
        var row = Assert.IsType<ListBoxItem>(stage.Focused());
        Assert.Equal(new DateTime(2026, 12, 9, 14, 30, 0).ToShortTimeString(), row.Name());
        stage.Press(Key.Down);
        stage.Press(Key.Enter);
        Assert.Equal(new DateTime(2026, 12, 9, 15, 0, 0), field.Date);
    }
}

public class PaletteTests
{
    static CommandPalette Make(out List<string> ran)
    {
        var all = ran = [];
        var palette = new CommandPalette();
        foreach (var (group, title, words) in new[] { ("Actions", "Open recipe", null), ("Actions", "Export selection", "save picture"), ("Settings", "Export folder", null) })
        {
            var item = new CommandItem { Group = group, Title = title, Words = words };
            item.Run += (_, _) => all.Add(title);
            palette.Items.Add(item);
        }
        return palette;
    }

    static string[] Rows(CommandPalette palette) => [.. palette.All<ListBoxItem>().Where(r => r.IsEnabled && r.IsEffectivelyVisible).Select(r => r.Name())];

    [AvaloniaFact]
    public void The_field_in_the_window_and_its_shortcut_open_it_and_Enter_runs()
    {
        var palette = Make(out var ran);
        var (field, page) = (new CommandField { Hint = "Ctrl K", Palette = palette }, new TextBox());
        using var stage = new Stage(new StackPanel { Children = { field, page } }, width: 800, height: 600);
        stage.Focus(page);
        stage.Press(Key.K, RawInputModifiers.Control);
        Assert.True(palette.IsOpen);
        Assert.Same(palette.All<TextBox>().Single(), stage.Focused());
        Assert.Equal(["Open recipe", "Export selection", "Export folder"], Rows(palette));
        stage.Type("exp");
        Assert.Equal("exp", palette.Query);
        Assert.Equal(["Export selection", "Export folder"], Rows(palette));
        stage.Press(Key.Down);
        stage.Press(Key.Enter);
        Assert.Equal(["Export folder"], ran);
        Assert.False(palette.IsOpen);
        // The person is back where they were.
        Assert.Same(page, stage.Focused());
        stage.Click(field);
        Assert.True(palette.IsOpen);
        Assert.Equal(3, Rows(palette).Length);
        stage.Press(Key.Escape);
        Assert.False(palette.IsOpen);
        Assert.Single(ran);
    }

    [AvaloniaFact]
    public void Other_words_find_a_command_and_nothing_found_is_said()
    {
        var palette = Make(out _);
        using var stage = new Stage(palette, width: 700, height: 500);
        palette.Query = "PICTURE";
        Stage.Run();
        Assert.Equal(["Export selection"], Rows(palette));
        palette.Query = "xyz";
        Stage.Run();
        Assert.Empty(Rows(palette));
        Assert.Contains("Nothing found", palette.Texts());
        Assert.Contains("0 results", palette.Texts());
    }

    [AvaloniaFact]
    public void Commands_come_from_a_list_and_one_that_cannot_run_is_passed_over()
    {
        var palette = Make(out _);
        var more = new System.Collections.ObjectModel.ObservableCollection<CommandItem>();
        palette.ItemsSource = more;
        palette.Items[0].IsEnabled = false;
        using var stage = new Stage(palette, width: 700, height: 500);
        more.Add(new CommandItem { Title = "neon.png" });
        Stage.Run();
        Assert.Equal(4, Rows(palette).Length);
        Assert.Equal("Export selection", palette.All<ListBox>().Single().SelectedItem is ListBoxItem row ? row.Name() : "");
    }

    [AvaloniaFact]
    public void It_fits_in_a_small_window()
    {
        var palette = Make(out _);
        using var stage = new Stage(palette);
        palette.Query = "exp";
        Stage.Run();
        palette.Query = null;
        Stage.Run();
        Assert.Equal(3, Rows(palette).Length);
        var last = palette.Texts()[^1];
        Assert.EndsWith("results", last);
        Assert.True(stage.Bounds(palette.All<TextBlock>().First(t => t.Text == last)).Bottom <= 280);
    }

    [AvaloniaFact]
    public void Bindings_of_a_command_reach_the_page()
    {
        var item = new CommandItem();
        item.Bind(CommandItem.TitleProperty, new Avalonia.Data.Binding("Name"));
        var palette = new CommandPalette { Items = { item } };
        var field = new CommandField { Palette = palette, DataContext = new { Name = "From the page" } };
        using var stage = new Stage(field, width: 700, height: 500);
        stage.Click(field);
        Assert.Equal(["From the page"], Rows(palette));
    }
}

public class SearchSelectTests
{
    record City(string Name, string Land);
    static readonly City[] Cities = [new("Kyoto", "Japan"), new("Köln", "Germany"), new("Osaka", "Japan"), new("Oslo", "Norway")];

    static SearchSelect Make(bool multiple = false) => new() { ItemsSource = Cities, Multiple = multiple, TitleBinding = Avalonia.Data.CompiledBinding.Create((City c) => c.Name), DetailBinding = Avalonia.Data.CompiledBinding.Create((City c) => c.Land), VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top };
    static ListBox List(SearchSelect select) => select.All<Avalonia.Controls.Primitives.Popup>().Single().Child!.All<ListBox>().Single();
    static string[] Rows(SearchSelect select) => [.. List(select).Items.OfType<ListBoxItem>().Where(r => r.IsEnabled).Select(r => r.Name())];

    [AvaloniaFact]
    public void Typing_narrows_the_list_and_Enter_takes_a_row()
    {
        var select = Make();
        using var stage = new Stage(select, height: 500);
        var changed = 0;
        select.SelectionChanged += (_, _) => changed++;
        var box = select.All<TextBox>().Single();
        stage.Focus(box);
        Assert.False(select.IsOpen);
        stage.Type("ko");
        Assert.True(select.IsOpen);
        // Accents do not matter.
        Assert.Equal(["Köln, Germany"], Rows(select));
        stage.Press(Key.Enter);
        Assert.Equal((Cities[1], "Köln", false, 1), (select.SelectedItem, box.Text, select.IsOpen, changed));
        stage.Press(Key.Down);
        // Open again it shows them all, with the chosen one marked.
        Assert.Equal(4, Rows(select).Length);
        Assert.Equal("Köln, Germany, chosen", ((ListBoxItem)List(select).SelectedItem!).Name());
        stage.Type("jap");
        Assert.Equal(["Kyoto, Japan", "Osaka, Japan"], Rows(select));
        stage.Press(Key.Escape);
        Assert.Equal((Cities[1], "Köln", false), (select.SelectedItem, box.Text, select.IsOpen));
        stage.Press(Key.Delete);
        Assert.Null(select.SelectedItem);
        Assert.Equal("", box.Text ?? "");
    }

    [AvaloniaFact]
    public void Several_can_be_chosen_and_taken_back()
    {
        var select = Make(multiple: true);
        using var stage = new Stage(select, height: 500);
        var box = select.All<TextBox>().Single();
        stage.Click(box);
        Assert.True(select.IsOpen);
        stage.Press(Key.Enter);
        stage.Type("os");
        stage.Press(Key.Enter);
        Assert.Equal([Cities[0], Cities[2]], select.SelectedItems.ToArray());
        Assert.True(select.IsOpen);
        stage.Press(Key.Enter);
        Assert.Equal([Cities[0]], select.SelectedItems.ToArray());
        select.SelectedItems.Add(Cities[3]);
        stage.Press(Key.Escape);
        Assert.Equal("Kyoto, Oslo", box.Text);
    }

    [AvaloniaFact]
    public void A_thousand_choices_show_the_first_hundred()
    {
        var select = new SearchSelect { ItemsSource = Enumerable.Range(1, 1000).Select(i => $"Scene {i}").ToArray(), VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top };
        using var stage = new Stage(select, height: 500);
        select.IsOpen = true;
        Stage.Run();
        Assert.Equal(100, Rows(select).Length);
        stage.Focus(select.All<TextBox>().Single());
        stage.Type("999");
        Assert.Equal(["Scene 999"], Rows(select));
    }
}

public class CodeTests
{
    [AvaloniaFact]
    public void Only_the_lines_in_view_exist()
    {
        var code = new CodeWindow { Title = "long.txt", Text = string.Join('\n', Enumerable.Range(1, 50_000)), Height = 300 };
        using var stage = new Stage(code, height: 400);
        Assert.Equal("long.txt, 50000 lines", code.Name());
        Assert.InRange(code.All<TextBlock>().Count(), 20, 80);
        stage.Focus(code);
        stage.Press(Key.End);
        Assert.Contains("50000", code.Texts());
    }

    [Fact]
    public void Code_is_coloured_by_its_shape()
    {
        static string Of(string line, string language) => string.Join("|", Coloring.Of([line], language)[0].Where(p => p.Ink != null).Select(p => $"{p.Ink![4..]}:{p.Text}"));
        Assert.Equal("Keyword:var|Keyword:new|Type:Scene|String:\"a // b\"|Number:12|Comment:// end", Of("var x = new Scene [\"a // b\", 12]; // end", "csharp"));
        Assert.Equal("Type:\"name\"|String:\"Neon\"|Type:\"on\"|Keyword:true", Of("{ \"name\": \"Neon\", \"on\": true }", "json"));
        Assert.Equal("Keyword:<vs:Badge|Type:Text|String:\"New\"|Keyword:/>", Of("<vs:Badge Text=\"New\"/>", "xaml"));
        Assert.Equal("", Of("var x = 12", "unknown"));
        // A comment goes on over lines.
        var lines = Coloring.Of(["a /* b", "c */ if"], "js");
        Assert.Equal([("c */", "CodeComment"), (" ", null), ("if", "CodeKeyword")], lines[1]);
        // Nothing gets lost.
        foreach (var language in new[] { "cs", "ts", "py", "sh", "sql", "json", "css", "html", "rust", "go", "" })
        {
            var text = "x = `a \"b\" 'c' \\ // # -- /* <a b=\"c\"> 1.5e3 äö";
            Assert.Equal(text, string.Concat(Coloring.Of([text], language)[0].Select(p => p.Text)));
        }
    }

    [AvaloniaFact]
    public void A_terminal_keeps_the_last_lines_and_waits_while_it_is_paused()
    {
        var terminal = new Terminal { Title = "Export", MaximumLines = 50, Height = 200 };
        using var stage = new Stage(terminal);
        for (var i = 1; i <= 80; i++) terminal.Write($"line {i}");
        Stage.Run(); Stage.Run();
        Assert.Equal("Export, 50 lines", terminal.Name());
        // It follows the end.
        Assert.Contains("line 80", terminal.Texts());
        stage.Click(terminal.Called<Button>("Pause"));
        terminal.Write("later", TerminalLevel.Error);
        Stage.Run();
        Assert.DoesNotContain("later", terminal.Texts());
        stage.Click(terminal.Called<Button>("Go on, 1 new"));
        Stage.Run();
        Assert.Contains("later", terminal.Texts());
        Assert.EndsWith("ERROR later", terminal.ReadAll());
        stage.Click(terminal.Called<Button>("Clear"));
        Assert.Equal("Export, 0 lines", terminal.Name());
    }

    [AvaloniaFact]
    public async System.Threading.Tasks.Task Another_thread_can_write()
    {
        var terminal = new Terminal();
        using var stage = new Stage(terminal);
        await System.Threading.Tasks.Task.Run(() => terminal.Write("from far", TerminalLevel.Ok), TestContext.Current.CancellationToken);
        Stage.Run();
        Assert.Contains("from far", terminal.Texts());
    }

    [Fact]
    public void The_difference_turns_one_text_into_the_other_with_few_lines()
    {
        var random = new Random(7);
        for (var round = 0; round < 300; round++)
        {
            string[] Some() => [.. Enumerable.Range(0, random.Next(0, 14)).Select(_ => ((char)('a' + random.Next(4))).ToString())];
            var (before, after) = (Some(), Some());
            var lines = Difference.Of(before, after);
            Assert.Equal(before, lines.Where(l => !l.Added).Select(l => before[l.Before!.Value]));
            Assert.Equal(after, lines.Where(l => !l.Removed).Select(l => l.Text));
            Assert.Equal(Enumerable.Range(0, before.Length), lines.Where(l => l.Before != null).Select(l => l.Before!.Value));
            Assert.Equal(Enumerable.Range(0, after.Length), lines.Where(l => l.After != null).Select(l => l.After!.Value));
            // As many lines stay as in the longest common row of lines.
            var most = new int[before.Length + 1, after.Length + 1];
            for (var i = 1; i <= before.Length; i++) for (var k = 1; k <= after.Length; k++) most[i, k] = before[i - 1] == after[k - 1] ? most[i - 1, k - 1] + 1 : Math.Max(most[i - 1, k], most[i, k - 1]);
            Assert.Equal(most[before.Length, after.Length], lines.Count(l => l.Same));
        }
    }

    [AvaloniaFact]
    public void A_diff_folds_what_is_the_same_and_goes_from_change_to_change()
    {
        var before = string.Join('\n', Enumerable.Range(1, 60).Select(i => $"line {i}"));
        var view = new DiffView { Before = before, After = before.Replace("line 20\n", "line twenty\n", StringComparison.Ordinal).Replace("line 50\n", "", StringComparison.Ordinal), Height = 260 };
        using var stage = new Stage(view, width: 700, height: 320);
        Assert.Equal((1, 2), (view.Added, view.Removed));
        Assert.Contains("2 changes", view.Texts());
        var fold = view.All<Button>().First(b => b.Name().EndsWith("show them", StringComparison.Ordinal));
        Assert.Equal("16 lines without a change, show them", fold.Name());
        stage.Focus(view);
        stage.Press(Key.F7);
        Assert.Contains("1 of 2", view.Texts());
        Assert.Contains("line twenty", view.Texts());
        stage.Press(Key.F7);
        Assert.Contains("2 of 2", view.Texts());
        Assert.Contains("line 50", view.Texts());
        stage.Press(Key.F7, RawInputModifiers.Shift);
        Assert.Contains("1 of 2", view.Texts());
        view.IsSplit = true;
        Stage.Run();
        Assert.Contains("line twenty", view.Texts());
        stage.Focus(view);
        stage.Press(Key.Home);
        stage.Click(view.Called<Button>("16 lines without a change, show them"));
        Assert.Contains("line 2", view.Texts());
    }

    [AvaloniaFact]
    public void Data_folds_with_the_keys_and_each_value_knows_its_path()
    {
        var data = new DataInspector { Json = """{ "name": "Neon", "items": [{ "id": 1, "a b": null }], "empty": [] }""", Depth = 1 };
        using var stage = new Stage(data, width: 600, height: 400);
        Assert.Equal("Data, 3 values", data.Name());
        Assert.DoesNotContain(data.Texts(), t => t.StartsWith("id", StringComparison.Ordinal));
        stage.Focus(data);
        Assert.Equal("$", data.SelectedPath);
        stage.Press(Key.Down); stage.Press(Key.Down);
        Assert.Equal("$.items", data.SelectedPath);
        stage.Press(Key.Right); stage.Press(Key.Right); stage.Press(Key.Right); stage.Press(Key.Down); stage.Press(Key.Down);
        Assert.Equal("$.items[0][\"a b\"]", data.SelectedPath);
        stage.Press(Key.Left);
        Assert.Equal("$.items[0]", data.SelectedPath);
        stage.Press(Key.Left);
        Assert.DoesNotContain(data.Texts(), t => t.StartsWith("a b", StringComparison.Ordinal));
        data.Json = "{ \"a\": ";
        Stage.Run();
        Assert.Contains(data.Texts(), t => t.StartsWith("This is not JSON", StringComparison.Ordinal));
        data.Json = "[1, 2]";
        Stage.Run();
        data.CollapseAll();
        data.ExpandAll();
        Stage.Run();
        Assert.Contains(data.Texts(), t => t.EndsWith("1", StringComparison.Ordinal));
    }
}

public class TablePartTests
{
    record Row(string Name, int Size);

    static (Table Table, Row[] Rows) Make()
    {
        Row[] rows = [.. Enumerable.Range(1, 40).Select(i => new Row($"row {i}", 41 - i))];
        return (new Table
        {
            ItemsSource = rows, Multiple = true,
            Columns = { new Column { Title = "Name", Binding = Avalonia.Data.CompiledBinding.Create((Row r) => r.Name) }, new Column { Title = "Size", Binding = Avalonia.Data.CompiledBinding.Create((Row r) => r.Size), IsNumber = true } },
        }, rows);
    }

    static TableRow At(Table table, int index) => table.All<TableRow>().OrderBy(r => r.Bounds.Y).ElementAt(index);
    static int[] Sizes(Table table) => [.. table.SelectedItems.Cast<Row>().Select(r => r.Size)];

    static void Click(Stage stage, Visual target, RawInputModifiers held)
    {
        var at = stage.Point(target);
        stage.Window.MouseDown(at, MouseButton.Left, held);
        stage.Window.MouseUp(at, MouseButton.Left, held);
        Stage.Run();
    }

    [AvaloniaFact]
    public void Shift_and_Ctrl_select_several_rows()
    {
        var (table, rows) = Make();
        using var stage = new Stage(table);
        var changed = 0;
        table.SelectionChanged += (_, _) => changed++;
        stage.Click(At(table, 1));
        Click(stage, At(table, 3), RawInputModifiers.Shift);
        Assert.Equal([39, 38, 37], Sizes(table));
        Click(stage, At(table, 2), RawInputModifiers.Control);
        Assert.Equal([39, 37], Sizes(table));
        Assert.Equal(3, changed);
        // Sorting keeps them.
        table.SortColumn = table.Columns[1];
        Stage.Run();
        Assert.Equal([39, 37], Sizes(table));
        table.SortColumn = null;
        Stage.Run();
        stage.Press(Key.Down);
        stage.Press(Key.Down, RawInputModifiers.Shift); stage.Press(Key.Down, RawInputModifiers.Shift);
        Assert.Equal(3, table.SelectedItems.Count);
        stage.Press(Key.A, RawInputModifiers.Control);
        Assert.Equal(40, table.SelectedItems.Count);
        stage.Press(Key.Home);
        Assert.Equal([40], Sizes(table));
        Assert.Same(rows[0], table.SelectedItem);
    }

    [AvaloniaFact]
    public void An_app_can_select_rows_and_rows_that_go_are_not_selected()
    {
        var (table, rows) = Make();
        using var stage = new Stage(table);
        table.SelectedItems.Add(rows[2]);
        table.SelectedItems.Add(rows[4]);
        Stage.Run();
        Assert.Same(rows[2], table.SelectedItem);
        Assert.Equal(2, table.All<TableRow>().Count(r => r.IsSelected));
        table.ItemsSource = rows.Skip(3).ToArray();
        Stage.Run();
        Assert.Equal([36], Sizes(table));
        Assert.Equal(1, table.All<TableRow>().Count(r => r.IsSelected));
        table.Multiple = false;
        table.SelectedItem = rows[5];
        Stage.Run();
        Assert.Equal([35], Sizes(table));
    }

    [AvaloniaFact]
    public void The_edge_of_a_header_drags_the_width_and_the_others_stay()
    {
        var (table, _) = Make();
        table.Columns.Add(new Column { Title = "Third", CanResize = false });
        using var stage = new Stage(table, width: 640);
        var headers = table.All<TableHeader>().ToArray();
        double[] Widths() => [.. headers.Select(h => h.Bounds.Width)];
        var before = Widths();
        Assert.Equal(2, table.All<TableGrip>().Count());
        var at = headers[1].TranslatePoint(new(headers[1].Bounds.Width, 10), stage.Window)!.Value;
        stage.Window.MouseMove(at);
        stage.Window.MouseDown(at, MouseButton.Left);
        stage.Window.MouseMove(at + new Point(40, 0));
        stage.Window.MouseUp(at + new Point(40, 0), MouseButton.Left);
        Stage.Run();
        var after = Widths();
        Assert.Equal(before[0], after[0]);
        Assert.Equal(before[1] + 40, after[1]);
        Assert.Equal(before[2] - 40, after[2], 1.0);
        // The rows follow, and a drag does not sort.
        Assert.Equal(after[1], At(table, 0).Cells.Children[1].Bounds.Width + 24);
        Assert.Null(table.SortColumn);
        // With the keys, and to the texts by a double click.
        stage.Focus(headers[1]);
        stage.Press(Key.Left, RawInputModifiers.Shift);
        Assert.Equal(after[1] - 16, Widths()[1]);
        table.Fit(table.Columns[1]);
        Stage.Run();
        Assert.InRange(Widths()[1], 40, 80);
    }
}

public class PanelTests
{
    [AvaloniaFact]
    public void A_drawer_stands_at_the_right_edge_and_Esc_closes_it()
    {
        var button = new Button { Content = "Page" };
        using var stage = new Stage(button, width: 800, height: 500);
        stage.Focus(button);
        var drawer = new Drawer { Title = "Layer", Content = "Text" };
        _ = Dialog.ShowAsync<bool>(button, drawer);
        Stage.Run();
        Assert.Equal(new Rect(440, 0, 360, 500), stage.Bounds(drawer));
        stage.Press(Key.Escape);
        Assert.False(drawer.IsOpen);
        Assert.Same(button, stage.Focused());
    }

    [AvaloniaFact]
    public void A_card_opens_for_the_pointer_and_for_the_keys()
    {
        var inside = new Button { Content = "Mika" };
        var card = new HoverCard { Content = inside, Card = "Draws at night", Delay = 20, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top };
        using var stage = new Stage(card);
        stage.Point(inside);
        Assert.False(card.IsOpen);
        Parts.Until(() => card.IsOpen);
        stage.Window.MouseMove(new(390, 290));
        Parts.Until(() => !card.IsOpen);
        stage.Focus(inside);
        Parts.Until(() => card.IsOpen);
        stage.Press(Key.Escape);
        Assert.False(card.IsOpen);
        Assert.Equal("Draws at night", AutomationProperties.GetHelpText(card));
    }

    [AvaloniaFact]
    public void A_message_offers_a_way_back()
    {
        var page = new Border();
        using var stage = new Stage(page, width: 700);
        var undone = 0;
        Toast.Show(page, "3 files deleted", action: "Undo", act: () => undone++);
        Stage.Run();
        var toast = stage.Window.All<Toast>().Single();
        stage.Click(toast.Called<Button>("Undo"));
        Assert.Equal(1, undone);
        Assert.Empty(stage.Window.All<Toast>());
    }
}

public class MotionTests
{
    /// <summary>A stage where things move.</summary>
    static Stage Moving(Control content) { var stage = new Stage(content, width: 700, height: 500); Motion.IsReduced = false; return stage; }

    [AvaloniaFact]
    public void A_dialog_comes_and_goes_and_answers_at_once()
    {
        var button = new Button { Content = "Page" };
        using var stage = Moving(button);
        stage.Focus(button);
        var dialog = new Dialog { Title = "Question", Content = "Text" };
        var answer = Dialog.ShowAsync<string>(button, dialog);
        Stage.Run();
        Assert.True(dialog.Opacity < 1);
        Parts.Until(() => dialog.Opacity == 1);
        Assert.Equal((1.0, null), (dialog.Opacity, dialog.RenderTransform));
        dialog.Close("yes");
        Assert.False(dialog.IsOpen);
        // The page can be used while the dialog fades.
        Assert.Same(button, stage.Focused());
        Assert.NotNull(TopLevel.GetTopLevel(dialog));
        Parts.Wait(20);
        Assert.Equal("yes", answer.Result);
        // It can be shown again before it is gone.
        var again = Dialog.ShowAsync<string>(button, dialog);
        Parts.Until(() => dialog.Opacity == 1);
        Assert.True(dialog.IsOpen);
        Assert.Equal(1.0, dialog.Opacity);
        dialog.Close("no");
        Parts.Until(() => TopLevel.GetTopLevel(dialog) == null);
        Assert.Equal("no", again.Result);
    }

    [AvaloniaFact]
    public void Pages_change_over_and_are_there_at_once_with_less_motion()
    {
        var (one, two) = (new TextBlock { Text = "One" }, new TextBlock { Text = "Two" });
        var host = new PageHost { Content = one };
        using var stage = Moving(host);
        host.Content = two;
        Stage.Run();
        Assert.Equal(2, host.All<TextBlock>().Count());
        Parts.Until(() => host.All<TextBlock>().Count() == 1 && two.Opacity == 1);
        Assert.Equal(["Two"], host.Texts());
        Assert.Equal(1.0, two.Opacity);
        // Back and forth quickly ends on the last one.
        host.Content = one; host.Content = two; host.Content = one;
        Parts.Until(() => host.All<TextBlock>().Count() == 1 && one.Opacity == 1);
        Assert.Equal(["One"], host.Texts());
        Motion.IsReduced = true;
        host.Content = two;
        Stage.Run();
        Assert.Equal(["Two"], host.Texts());
        host.Content = null;
        Stage.Run();
        Assert.Empty(host.Texts());
    }

    [AvaloniaFact]
    public void A_message_rises_and_fades()
    {
        var page = new Border();
        using var stage = Moving(page);
        Toast.Show(page, "Saved");
        Stage.Run();
        var toast = stage.Window.All<Toast>().Single();
        Assert.True(toast.Opacity < 1);
        Parts.Until(() => toast.Opacity == 1);
    }

    [AvaloniaFact]
    public void A_menu_and_a_list_come_in_with_a_move()
    {
        var list = new ComboBox { ItemsSource = new[] { "One", "Two" } };
        using var stage = Moving(list);
        list.IsDropDownOpen = true;
        var inside = list.All<Avalonia.Controls.Primitives.Popup>().Single().Child!;
        Assert.True(inside.Opacity < 1);
        Parts.Until(() => inside.Opacity == 1);
        list.IsDropDownOpen = false;
        Motion.IsReduced = true;
        list.IsDropDownOpen = true;
        Assert.Equal(1.0, inside.Opacity);
    }

    [AvaloniaFact]
    public void Nothing_moves_by_itself_with_less_motion()
    {
        var (bone, loader) = (new Skeleton { Lines = 3, Width = 200 }, new Loader { Text = "Reading" });
        using var stage = new Stage(new StackPanel { Children = { bone, loader } });
        Parts.Wait(50);
        var before = stage.Pixels();
        Parts.Wait(200);
        Assert.Equal(before, stage.Pixels());
        Motion.IsReduced = false;
        loader.Look = LoaderLook.Rows;
        bone.Look = SkeletonLook.Pulse;
        Parts.Wait(200);
        before = stage.Pixels();
        Parts.Wait(300);
        Assert.NotEqual(before, stage.Pixels());
    }
}
