// The controls for whole pages: every recipe opens, every example of agent/index.json loads, and the controls do
// what they say. A binding that finds nothing is an error too.
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using Vaporsoft;

static partial class Program
{
    static IEnumerable<string> Kit(string repo, string? shots, string theme)
    {
        using var complaints = new Complaints();
        IEnumerable<string> Said(string where) => complaints.Take().Select(c => $"{where}: {c}");

        // ---------- the recipes ----------
        foreach (var (name, make) in new (string, Func<UIElement>)[] { ("Dashboard", () => new Sample.DashboardPage()), ("ListDetails", () => new Sample.ListDetailsPage()), ("States", () => new Sample.StatesPage()), ("SignIn", () => new Sample.SignInPage()), ("Editor", () => new Sample.EditorPage()), ("Settings", () => new Sample.SettingsPage()) })
        {
            var page = (FrameworkElement)make();
            var at = OpenBare(page, 860, 640);
            Shoot(at, shots, $"kit-{name}-{theme}");
            if (page is Sample.StatesPage)
                foreach (var state in Enumerable.Range(1, 3))
                {
                    All<Segments>(page).First().SelectedIndex = state;
                    Settle(at);
                    if (state == 1) Shoot(at, shots, $"kit-States-empty-{theme}");
                    if (All<EmptyState>(page).Count(e => e.IsVisible) != 1) yield return $"state {state} does not show";
                }
            if (page is Sample.SettingsPage)
            {
                All<SettingsRow>(page).Single(r => r.Title == "Warn me").IsExpanded = true;
                Settle(at);
                if (All<Slider>(page).Count(s => s.IsVisible) != 2) yield return "an open settings row does not show its details";
                Shoot(at, shots, $"kit-Settings-open-{theme}");
                var toggle = All<CheckBox>(page).First();
                if (AutomationProperties.GetName(toggle) != "Start with the computer") yield return $"the switch of a settings row is named \"{AutomationProperties.GetName(toggle)}\"";
            }
            if (page is Sample.ListDetailsPage)
            {
                ((Sample.Devices)page.DataContext).Query = "zzz";
                Settle(at);
                if (All<TableRow>(page).Any(r => r.IsVisible) || !All<Table>(page).Single().IsEmpty) yield return "a table without rows does not say so";
                if (!All<EmptyState>(page).Any(e => e.IsVisible && e.Title == "No device selected")) yield return "nothing selected does not show";
                Shoot(at, shots, $"kit-ListDetails-empty-{theme}");
            }
            foreach (var c in Said(name)) yield return c;
            foreach (var u in Uneven(at)) yield return $"{name}: {u}";
            at.Close();
        }

        foreach (var look in Enum.GetValues<WindowLook>())
        {
            var window = new Sample.MainWindow { Look = look, Left = -20000, Top = -20000, ShowInTaskbar = false, ShowActivated = false, Tools = { new Button { Style = (Style)Application.Current.FindResource("Vs.Button.Ghost.Small"), Content = "Help" } } };
            window.Show();
            Settle(window);
            if (!All<Sidebar>(window).Any(s => s.IsVisible) || !All<Vaporsoft.StatusBar>(window).Any(s => s.IsVisible)) yield return $"the {look} window has no sidebar or status bar";
            var sidebar = All<Sidebar>(window).First();
            if (All<SidebarItem>(sidebar).Count(i => i.StartsGroup) != 2) yield return "the sidebar does not show two groups";
            if (All<VsSpine>(window).Any(s => s.IsVisible) != (look == WindowLook.Selvedge)) yield return $"the {look} window: the spine shows in the wrong chrome";
            sidebar.SelectedIndex = 5;
            Settle(window);
            if (!All<Sample.SettingsPage>(window).Any()) yield return "the sidebar does not change the page";
            if (look == WindowLook.System)
            {
                Toast.Show(sidebar, "Exported", "readings.csv is in Documents.", StatusKind.Ok);
                Settle(window);
                if (!All<Toast>(window).Any(t => t.IsVisible)) yield return "a toast does not show";
            }
            foreach (var u in Unreadable(window)) yield return $"the {look} window: {u}";
            Shoot(window, shots, $"kit-Window-{look}-{theme}");
            window.IsSidebarOpen = false;
            Settle(window);
            if (All<Sidebar>(window).Any(s => s.IsVisible)) yield return $"the sidebar of the {look} window does not fold away";
            VsChrome.ToggleCollapse(window);
            Settle(window);
            if (window.ActualHeight > 60) yield return $"the {look} window rolls up to {window.ActualHeight}";
            VsChrome.ToggleCollapse(window);
            Settle(window);
            if (window.ActualHeight < 300) yield return $"the {look} window does not roll down again";
            foreach (var c in Said($"window {look}")) yield return c;
            window.Close();
        }

        // ---------- the examples ----------
        using (var index = JsonDocument.Parse(File.ReadAllText(Path.Combine(repo, "agent", "index.json"))))
            foreach (var example in index.RootElement.GetProperty("wpf").GetProperty("examples").EnumerateObject())
            {
                string? wrong = null;
                Window? at = null;
                try
                {
                    var made = Parse(example.Value.GetString()!);
                    if (made is Window window) { window.Left = window.Top = -20000; window.ShowInTaskbar = window.ShowActivated = false; at = window; window.Show(); Settle(window); }
                    else if (made is FrameworkElement element) at = Open(element, 700, 420);
                }
                catch (Exception e) { wrong = (e.InnerException ?? e).Message.Split('\n')[0]; }
                if (wrong != null) yield return $"the example of {example.Name}: {wrong}";
                if (at != null && example.Name != "vs:AppWindow") Shoot(at, shots, $"example-{example.Name[3..]}-{theme}");
                at?.Close();
                // The examples bind to an app that is not there; one of them sets the theme.
                foreach (var c in complaints.Take().Where(c => c.Contains("no icon named"))) yield return $"the example of {example.Name}: {c}";
                ((VaporsoftTheme)Application.Current.Resources).Choice = Enum.Parse<ThemeChoice>(theme);
            }

        // ---------- table ----------
        var rows = new ObservableCollection<Process>(Enumerable.Range(1, 1000).Select(i => new Process($"process {i}", i * 7 % 1000)));
        var table = new Table { ItemsSource = rows };
        table.Columns.Add(new Column { Title = "Name", Binding = new Binding("Name") });
        table.Columns.Add(new Column { Title = "Memory", Binding = new Binding("Memory"), Format = "{0:N0} MB", IsNumber = true, Width = new GridLength(120) });
        object? opened = null;
        table.Activated += (_, e) => opened = e.Item;
        var tableWindow = Open(table, 520, 400);
        var count = All<TableRow>(table).Count();
        if (count is 0 or > 40) yield return $"a table of 1000 rows makes {count}";
        var headers = All<TableHeader>(table).ToArray();
        Press(headers[1]);
        Settle(tableWindow);
        if (((Process)table.Items.First()!).Memory != 999) yield return "a number does not sort from high to low first";
        if (AutomationProperties.GetName(headers[1]) != "Memory, sorted from high to low") yield return $"a sorted header is named \"{AutomationProperties.GetName(headers[1])}\"";
        if (!TextsOf(All<TableRow>(table).First()).Contains($"{999:N0} MB")) yield return "a cell does not use its format";
        var last = rows.Single(p => p.Memory == 3);
        last.Memory = 5000;
        Settle(tableWindow);
        if (table.Items.First() != last) yield return "a changed value does not move its row";
        table.SelectedItem = rows.Single(p => p.Memory == 500);
        Settle(tableWindow);
        if (!All<TableRow>(table).Any(r => r.IsSelected && TextsOf(r).Contains("500 MB"))) yield return "the selected row is not brought into view";
        Shoot(tableWindow, shots, $"kit-Table-{theme}");
        var selected = All<TableRow>(table).Single(r => r.IsSelected);
        selected.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(table)!, 0, Key.Enter) { RoutedEvent = Keyboard.PreviewKeyDownEvent });
        if (opened != table.SelectedItem) yield return "Enter does not activate the row";
        // Rows are not made anew when values change.
        rows.Remove(last);
        Settle(tableWindow);
        if (table.SelectedItem == null || table.Items.Count() != 999) yield return "removing a row loses the selection";
        rows.Clear();
        Settle(tableWindow);
        if (table.SelectedItem != null) yield return "a cleared table keeps its selection";
        tableWindow.Close();
        foreach (var c in Said("table")) yield return c;

        // ---------- the rest ----------
        var messages = new[] { new Message("Update ready", false), new Message("Disk almost full", false), new Message("Backup made", true) };
        var notifications = new NotificationList { ItemsSource = messages, TitleBinding = new Binding("Title"), IsReadBinding = new Binding("Read") { Mode = BindingMode.TwoWay } };
        var segments = new Segments { Items = { new Segment { Title = "List", Icon = "list" }, new Segment { Title = "Grid", Icon = "grid" } } };
        var stat = new Stat { Title = "Load", Value = 41.6, Format = "{0:0}", Unit = "%" };
        var meter = new Meter { Value = 85, WarnAt = 80, DangerAt = 95 };
        var details = new DetailList { ItemsSource = messages, TitleBinding = new Binding("Title"), ValueBinding = new Binding("Read") };
        var choice = new ThemeSwitch();
        var loom = new Meter { Look = MeterLook.Loom, Value = 54, HorizontalAlignment = HorizontalAlignment.Left };
        var plain = new PageStack
        {
            Spacing = 16,
            Children =
            {
                notifications, segments, stat, meter, loom, details, choice,
                new TabControl { Items = { new TabItem { Header = "One", Content = new ProgressBar { Value = 40 } }, new TabItem { Header = "Two" } } },
                new Expander { Header = "More", Content = new TextBlock { Text = "Text" }, IsExpanded = true },
                new ListBox { Items = { "First", "Second" }, SelectedIndex = 0 },
            },
        };
        var rest = Open(plain, 480, 1000);
        if (notifications.Unread != 2) yield return $"{notifications.Unread} unread instead of 2";
        Shoot(rest, shots, $"kit-Rest-{theme}");
        notifications.MarkAllRead();
        if (notifications.Unread != 0 || messages.Any(m => !m.Read)) yield return "marking all as read does not reach the items";
        if (segments.SelectedIndex != 0) yield return "no segment is chosen at first";
        segments.SelectedIndex = -1;
        if (segments.SelectedIndex != 0) yield return "a segment can be left without a choice";
        if (stat.ValueText != "42") yield return $"a number is written as {stat.ValueText}";
        if (!meter.IsWarning || meter.IsDanger) yield return "a meter does not warn";
        if (UIElementAutomationPeer.CreatePeerForElement(meter).GetPattern(PatternInterface.RangeValue) is not System.Windows.Automation.Provider.IRangeValueProvider { Value: 85 }) yield return "a meter does not say its value";
        if (All<Detail>(details).Count() != 3) yield return "a detail list does not list its items";
        var before = (Application.Current.Resources as VaporsoftTheme)!.Choice;
        if (choice.Choice != before) yield return "the theme switch does not start at the theme of the app";
        choice.Choice = before == ThemeChoice.Dark ? ThemeChoice.Light : ThemeChoice.Dark;
        if ((Application.Current.Resources as VaporsoftTheme)!.Choice == before) yield return "the theme switch does not change the theme";
        choice.Choice = before;
        Settle(rest);
        rest.Close();
        foreach (var c in Said("the rest")) yield return c;

        // What is typed stands where the placeholder stood.
        foreach (var style in new[] { "Vs.TextBox", "Vs.TextArea" })
        {
            var field = new TextBox { Style = (Style)Application.Current.FindResource(style), Text = "Text", Width = 200 };
            var at = Open(field, 300, 200);
            var left = field.GetRectFromCharacterIndex(0).Left;
            if (Math.Abs(left - field.Padding.Left - 1) > .6) yield return $"the text of {style} starts at {left:0.#}, not at {field.Padding.Left + 1}";
            at.Close();
        }

        // The names of a menu, and what they open.
        var menu = new Menu { Items = { new MenuItem { Header = "_File", Items = { new MenuItem { Header = "_Open", Icon = "folder", InputGestureText = "Ctrl+O" }, new Separator(), new MenuItem { Header = "Dark", IsCheckable = true, IsChecked = true }, new MenuItem { Header = "Recent", Items = { new MenuItem { Header = "scan.png" } } } } } } };
        var menuWindow = Open(menu, 400, 300);
        var file = (MenuItem)menu.Items[0];
        file.IsSubmenuOpen = true;
        Settle(menuWindow);
        if (!((MenuItem)file.Items[0]!).IsVisible) yield return "a menu does not open";
        ShootElement((FrameworkElement)((Popup)file.Template.FindName("PART_Popup", file)).Child, shots, $"kit-Menu-{theme}");
        file.IsSubmenuOpen = false;
        menuWindow.Close();
        foreach (var c in Said("menu")) yield return c;
    }

    // A page stands in the window without a border of its own.
    static Window OpenBare(FrameworkElement page, double width, double height)
    {
        var window = Open(page, width, height);
        window.SetResourceReference(Control.ForegroundProperty, "Vs.Brush.Ink");
        ((Border)window.Content).Padding = new Thickness(0);
        Settle(window);
        return window;
    }

    static IEnumerable<T> All<T>(DependencyObject inside)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(inside); i++)
        {
            var child = VisualTreeHelper.GetChild(inside, i);
            if (child is T found) yield return found;
            foreach (var deeper in All<T>(child)) yield return deeper;
        }
    }

    static string[] TextsOf(DependencyObject o) => [.. All<TextBlock>(o).Select(t => t.Text)];

    sealed class Process(string name, int memory) : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        public string Name => name;
        public int Memory { get => memory; set { memory = value; PropertyChanged?.Invoke(this, new(nameof(Memory))); } }
    }

    sealed class Message(string title, bool read)
    {
        public string Title => title;
        public bool Read { get; set; } = read;
    }

    // What WPF says about bindings, and an icon about a name that does not exist, goes here instead of to the debugger.
    sealed class Complaints : TraceListener
    {
        readonly List<string> _heard = [];

        public Complaints()
        {
            PresentationTraceSources.Refresh();
            PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Warning;
            PresentationTraceSources.DataBindingSource.Listeners.Add(this);
            Trace.Listeners.Add(this);
        }

        public string[] Take() { string[] all = [.. _heard.Distinct()]; _heard.Clear(); return all; }
        public override void Write(string? message) { }
        public override void WriteLine(string? message) => _heard.Add(message ?? "");
        protected override void Dispose(bool disposing) { Trace.Listeners.Remove(this); PresentationTraceSources.DataBindingSource.Listeners.Remove(this); base.Dispose(disposing); }
    }
}
