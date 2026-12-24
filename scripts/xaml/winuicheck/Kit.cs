// What the controls look like and do. A binding that finds nothing, a missing resource and an unknown icon are faults.
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Text.Json;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Markup;
using Vaporsoft;

namespace WinUiCheck;

public partial class App
{
    const string Names = "xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" xmlns:vs=\"using:Vaporsoft\"";

    void Expect(bool good, string otherwise) { if (!good) Fault(otherwise); }

    static void Press(ButtonBase button)
    {
        var peer = FrameworkElementAutomationPeer.CreatePeerForElement(button);
        if (peer.GetPattern(PatternInterface.Invoke) is IInvokeProvider invoke) invoke.Invoke();
        else ((IToggleProvider)peer.GetPattern(PatternInterface.Toggle)).Toggle();
    }

    // ---------- the controls of WinUI itself ----------
    async Task Gallery()
    {
        string[] looks = ["Primary", "Ghost", "Danger", "DangerQuiet", "Ink", "Outline"];
        var buttons = string.Join("", looks.Select(l => $"<vs:Beside Spacing='8'><Button Style='{{StaticResource Vs.Button.{l}}}' Content='{l}'/><Button Style='{{StaticResource Vs.Button.{l}.Small}}' vs:Icon.Lead='plus' Content='Small'/><Button Style='{{StaticResource Vs.Button.{l}.Large}}' Content='Large'/><Button Style='{{StaticResource Vs.Button.{l}}}' Content='Off' IsEnabled='False'/><Button Style='{{StaticResource Vs.Button.{l}}}' vs:Icon.Lead='trash' ToolTipService.ToolTip='Delete'/></vs:Beside>"));
        var gallery = (FrameworkElement)XamlReader.Load($"""
            <Grid {Names} ColumnSpacing='32'><Grid.ColumnDefinitions><ColumnDefinition Width='Auto'/><ColumnDefinition/></Grid.ColumnDefinitions>
              <vs:PageStack Spacing='12'>
                <vs:Beside Spacing='8'><Button Content='Plain'/><ToggleButton Content='Down' IsChecked='True'/><DropDownButton Content='More'/><HyperlinkButton Content='A link'/></vs:Beside>
                {buttons}
                <vs:Beside Spacing='16'><CheckBox Content='On' IsChecked='True'/><CheckBox Content='Off'/><CheckBox Content='Part' IsThreeState='True' IsChecked='{"{x:Null}"}'/><CheckBox Content='Disabled' IsChecked='True' IsEnabled='False'/></vs:Beside>
                <vs:Beside Spacing='16'><RadioButton Content='One' GroupName='a' IsChecked='True'/><RadioButton Content='Two' GroupName='a'/></vs:Beside>
                <vs:Beside Spacing='16'><ToggleSwitch IsOn='True'/><ToggleSwitch/><ToggleSwitch IsOn='True' IsEnabled='False'/></vs:Beside>
              </vs:PageStack>
              <vs:PageStack Grid.Column='1' Spacing='12'>
                <TextBox x:Name='Typed' vs:Icon.Lead='search' Text='Typed text'/>
                <TextBox x:Name='Empty' vs:Icon.Lead='search' PlaceholderText='Placeholder'/>
                <TextBox Header='Name' Text='Off' IsEnabled='False'/>
                <PasswordBox Password='secret' vs:Icon.Lead='key'/>
                <TextBox Style='{"{StaticResource Vs.TextArea}"}' PlaceholderText='Several lines'/>
                <ComboBox SelectedIndex='0'><x:String>First</x:String><x:String>Second</x:String></ComboBox>
                <NumberBox Value='12' SpinButtonPlacementMode='Inline'/>
                <Slider Value='40'/>
                <ProgressBar Value='40'/>
                <ListView SelectedIndex='0' Height='80'><x:String>First</x:String><x:String>Second</x:String></ListView>
                <Expander Header='More' IsExpanded='True' HorizontalAlignment='Stretch'><TextBlock Text='Text'/></Expander>
                <InfoBar IsOpen='True' Title='Saved' Message='Everything is stored.' Severity='Success'/>
              </vs:PageStack>
            </Grid>
            """);
        await Open(gallery, 900, 860);
        await Shoot((UIElement)gallery.Parent, "Gallery");

        // Text stands in the middle of its line, as in CSS, and not a pixel or two low. An H stands on the baseline.
        foreach (var name in new[] { "H1", "H2", "H3", "Row", "Note", "Key", "Value" })
        {
            var text = new TextBlock { Text = "H", Style = (Style)Resources["Vs.Text." + name], VerticalAlignment = VerticalAlignment.Top };
            var natural = new TextBlock { Text = "H", FontFamily = text.FontFamily, FontSize = text.FontSize, FontWeight = text.FontWeight };
            natural.Measure(new(1000, 1000));
            var paper = new Border { Width = 80, Height = 80, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Child = text, Background = Brush("Bg") };
            await Open(paper, 200, 200, 0);
            var (pixels, width, height) = await Drawn(paper);
            var ground = pixels[^4];
            var stands = Enumerable.Range(0, height).Last(y => Enumerable.Range(0, width).Any(x => Math.Abs(pixels[(y * width + x) * 4] - ground) > 90)) + 1;
            var should = (text.LineHeight - natural.DesiredSize.Height) / 2 + natural.BaselineOffset;
            Expect(Math.Abs(stands / XamlScale(paper)- should) <= 1.25, $"the text of {name} stands on {stands} instead of {should:0.#}");
        }
        await Open((UIElement)gallery, 900, 860);

        // What is typed stands where the placeholder stood.
        double Left(string field, Func<TextBox, FrameworkElement> part) { var box = (TextBox)gallery.FindName(field); var e = part(box); return e.TransformToVisual(box).TransformPoint(new()).X + (e is TextBlock t ? t.Padding.Left : ((ScrollViewer)e).Padding.Left); }
        var typed = Left("Typed", b => All<ScrollViewer>(b).First());
        var empty = Left("Empty", b => All<TextBlock>(b).First(t => t.Text == "Placeholder"));
        Expect(Math.Abs(typed - empty) < 1, $"typed text starts at {typed:0.#} and the placeholder at {empty:0.#}");

        var toggle = All<ToggleSwitch>(gallery).ElementAt(1);
        ((IToggleProvider)FrameworkElementAutomationPeer.CreatePeerForElement(toggle).GetPattern(PatternInterface.Toggle)).Toggle();
        await Settle();
        Expect(toggle.IsOn && All<Border>(toggle).Single(b => b.Name == "Block").HorizontalAlignment == HorizontalAlignment.Left, "a switch that is turned on does not show it");

        // A menu, with an icon and a key.
        var menu = (MenuFlyout)XamlReader.Load($"<MenuFlyout {Names}><MenuFlyoutItem Text='Copy' vs:Icon.Lead='copy' KeyboardAcceleratorTextOverride='Ctrl+C'/><MenuFlyoutSeparator/><ToggleMenuFlyoutItem Text='Dark' IsChecked='True'/><MenuFlyoutItem Style='{{StaticResource Vs.MenuItem.Danger}}' Text='Delete' vs:Icon.Lead='trash'/></MenuFlyout>");
        var row = menu.Items[0];
        // A menu closes when another window comes to the front, such as that of the check in the other theme.
        for (var i = 0; i < 3 && !row.IsLoaded; i++)
        {
            _last!.Activate();
            menu.ShowAt(toggle);
            await Settle();
            await Task.Delay(300);
        }
        Expect(row.IsLoaded, "a menu does not open");
        if (row.IsLoaded)
        {
            FrameworkElement at = row;
            while (at is not MenuFlyoutPresenter && Microsoft.UI.Xaml.Media.VisualTreeHelper.GetParent(at) is FrameworkElement up) at = up;
            await Shoot(at, "Menu");
            Expect(TextsOf(row).Contains("Ctrl+C"), "a menu line does not show its key");
        }
        menu.Hide();
    }

    async Task Kit()
    {
        // ---------- the recipes ----------
        foreach (var (name, page) in new (string, FrameworkElement)[] { ("Dashboard", new Sample.DashboardPage()), ("ListDetails", new Sample.ListDetailsPage()), ("States", new Sample.StatesPage()), ("SignIn", new Sample.SignInPage()), ("Editor", new Sample.EditorPage()), ("Settings", new Sample.SettingsPage()) })
        {
            await Open(page, 860, 680, 0);
            var picture = (UIElement)page.Parent;
            await Shoot(picture, name);
            if (page is Sample.StatesPage)
                for (var state = 1; state < 4; state++)
                {
                    All<Segments>(page).First().SelectedIndex = state;
                    await Settle();
                    if (state == 1) await Shoot(picture, "States-empty");
                    Expect(All<EmptyState>(page).Count(Seen) == 1, $"state {state} does not show");
                }
            if (page is Sample.SettingsPage)
            {
                All<SettingsRow>(page).Single(r => r.Title == "Warn me").IsExpanded = true;
                await Settle();
                Expect(All<Slider>(page).Count(Seen) == 2, "an open settings row does not show its details");
                await Shoot(picture, "Settings-open");
                var named = AutomationProperties.GetName(All<ToggleSwitch>(page).First());
                Expect(named == "Start with the computer", $"the switch of a settings row is named \"{named}\"");
                Expect(All<ToggleSwitch>(page).First().IsOn, "a switch does not follow its binding");
            }
            if (page is Sample.ListDetailsPage)
            {
                Expect(All<TableRow>(page).Count(r => r.IsSelected) == 1, "the selected row does not show");
                ((Sample.Devices)page.DataContext).Query = "zzz";
                await Settle();
                Expect(!All<TableRow>(page).Any(Seen) && All<Table>(page).Single().IsEmpty, "a table without rows does not say so");
                Expect(All<EmptyState>(page).Any(e => Seen(e) && e.Title == "No device selected"), "nothing selected does not show");
                Expect(!All<Detail>(page).Any(Seen), "the details stay when nothing is selected");
                await Shoot(picture, "ListDetails-empty");
            }
        }

        // A window with only a page.
        await Show(new Vaporsoft.AppWindow { Title = "Plain", Page = new TextBlock { Text = "Only a page" } }, 600, 400);
        Expect(TextsOf(_last!.Content).Count(t => t == "Only a page") == 1, "a window without a sidebar and status bar does not show its page once");

        foreach (var look in Enum.GetValues<WindowLook>())
        {
            var window = new Sample.MainWindow { Look = look, Tools = { (UIElement)XamlReader.Load($"<Button {Names} Style='{{StaticResource Vs.Button.Ghost.Small}}' Content='Help'/>") } };
            await Show(window, 1100, 720);
            var root = window.Content;
            Expect(All<Sidebar>(root).Any(Seen) && All<Vaporsoft.StatusBar>(root).Any(Seen), $"the {look} window has no sidebar or status bar");
            var sidebar = All<Sidebar>(root).First();
            Expect(All<SidebarItem>(sidebar).Count(i => i.StartsGroup) == 2, "the sidebar does not show two groups");
            Expect(All<Sample.DashboardPage>(root).Any(), "the window does not open on its first page");
            sidebar.SelectedIndex = 5;
            await Settle();
            Expect(All<Sample.SettingsPage>(root).Any(), "the sidebar does not change the page");
            if (look == WindowLook.System)
            {
                Toast.Show(sidebar, "Exported", "readings.csv is in Documents.", StatusKind.Ok);
                await Settle();
                var toast = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetOpenPopupsForXamlRoot(root.XamlRoot).SelectMany(p => All<Toast>(p.Child)).FirstOrDefault();
                Expect(toast != null && TextsOf(toast).Contains("Exported"), "a toast does not show");
                if (toast != null) await Shoot((UIElement)toast.Parent, "Toast");
            }
            // The Studio bar is ink in both themes, so what stands in it is light in both.
            if (look == WindowLook.Studio)
                Expect(All<TextBlock>(root).FirstOrDefault(t => string.Equals(t.Text, "Help", StringComparison.OrdinalIgnoreCase))?.Foreground is Microsoft.UI.Xaml.Media.SolidColorBrush { Color.R: > 128 }, "a button in the Studio bar is dark on dark");
            Expect(All<VsSpine>(root).Any(Seen) == (look == WindowLook.Selvedge), $"the {look} window: the spine shows in the wrong chrome");
            await Shoot(root, $"Window-{look}");
            window.IsSidebarOpen = false;
            await Settle();
            Expect(!All<Sidebar>(root).Any(Seen), $"the sidebar of the {look} window does not fold away");
        }

        // ---------- the examples ----------
        using (var index = JsonDocument.Parse(File.ReadAllText(Path.Combine(Repo, "agent", "index.json"))))
            foreach (var example in index.RootElement.GetProperty("winui").GetProperty("examples").EnumerateObject())
            {
                try
                {
                    // A window is no element here, so its example is only built by the recipe.
                    if (example.Name == "vs:AppWindow") continue;
                    // Some say their names themselves, as the root of a file does.
                    var xaml = System.Text.RegularExpressions.Regex.Replace(example.Value.GetString()!, " xmlns(:\\w+)?=\"[^\"]*\"", "");
                    xaml = xaml.Insert(xaml.IndexOfAny([' ', '>', '/', '\n'], 1), " " + Names);
                    if (XamlReader.Load(xaml) is UIElement element) { await Open(element, 700, 420); await Shoot((UIElement)((FrameworkElement)element).Parent, "example-" + example.Name[3..]); }
                }
                catch (Exception e) { Fault($"the example of {example.Name}: {e.Message}"); }
                VaporsoftTheme.OfApp!.Choice = Enum.Parse<ThemeChoice>(Theme);
            }

        // ---------- table ----------
        var rows = new ObservableCollection<Process>(Enumerable.Range(1, 1000).Select(i => new Process($"process {i}", i * 7 % 1000)));
        var table = new Table { ItemsSource = rows };
        table.Columns.Add(new Column { Title = "Name", Binding = new Binding { Path = new("Name") } });
        table.Columns.Add(new Column { Title = "Memory", Binding = new Binding { Path = new("Memory") }, Format = "{0:N0} MB", IsNumber = true, Width = new GridLength(120) });
        await Open(table, 520, 400);
        var count = All<TableRow>(table).Count();
        Expect(count is > 0 and <= 60, $"a table of 1000 rows makes {count}");
        var headers = All<TableHeader>(table).ToArray();
        Press(headers[1]);
        await Settle();
        Expect(((Process)table.Items.First()!).Memory == 999, "a number does not sort from high to low first");
        Expect(AutomationProperties.GetName(headers[1]) == "Memory, sorted from high to low", $"a sorted header is named \"{AutomationProperties.GetName(headers[1])}\"");
        Expect(TextsOf(All<TableRow>(table).First()).Contains($"{999:N0} MB"), "a cell does not use its format");
        var last = rows.Single(p => p.Memory == 3);
        last.Memory = 5000;
        await Settle();
        Expect(table.Items.First() == last, "a changed value does not move its row");
        table.SelectedItem = rows.Single(p => p.Memory == 500);
        await Settle();
        await Task.Delay(300);
        Expect(All<TableRow>(table).Any(r => r.IsSelected && TextsOf(r).Contains("500 MB")), "the selected row is not brought into view");
        await Shoot((UIElement)table.Parent, "Table");
        rows.Remove(last);
        await Settle();
        Expect(table.SelectedItem != null && table.Items.Count() == 999, "removing a row loses the selection");
        rows.Clear();
        await Settle();
        Expect(table.SelectedItem == null, "a cleared table keeps its selection");

        // ---------- the rest ----------
        var messages = new[] { new Message("Update ready", false), new Message("Disk almost full", false), new Message("Backup made", true) };
        Binding To(string path, BindingMode mode = BindingMode.OneWay) => new() { Path = new(path), Mode = mode };
        var notifications = new NotificationList { ItemsSource = messages, TitleBinding = To("Title"), IsReadBinding = To("Read", BindingMode.TwoWay) };
        var segments = new Segments { Items = { new Segment { Title = "List", Icon = "list" }, new Segment { Title = "Grid", Icon = "grid" } } };
        var stat = new Stat { Title = "Load", Value = 41.6, Format = "{0:0}", Unit = "%" };
        var meter = new Meter { Value = 85, WarnAt = 80, DangerAt = 95 };
        var loom = new Meter { Look = MeterLook.Loom, Value = 54, HorizontalAlignment = HorizontalAlignment.Left };
        var details = new DetailList { ItemsSource = messages, TitleBinding = To("Title"), ValueBinding = To("Read") };
        var choice = new ThemeSwitch();
        var stack = new PageStack { Spacing = 16, Children = { notifications, segments, stat, meter, loom, details, choice } };
        await Open(stack, 480, 800);
        Expect(notifications.Unread == 2, $"{notifications.Unread} unread instead of 2");
        await Shoot((UIElement)stack.Parent, "Rest");
        notifications.MarkAllRead();
        Expect(notifications.Unread == 0 && messages.All(m => m.Read), "marking all as read does not reach the items");
        Expect(segments.SelectedIndex == 0, "no segment is chosen at first");
        segments.SelectedIndex = -1;
        await Settle();
        Expect(segments.SelectedIndex == 0, "a segment can be left without a choice");
        Expect(stat.ValueText == "42", $"a number is written as {stat.ValueText}");
        Expect(meter is { IsWarning: true, IsDanger: false }, "a meter does not warn");
        Expect(FrameworkElementAutomationPeer.CreatePeerForElement(meter).GetPattern(PatternInterface.RangeValue) is IRangeValueProvider { Value: 85 }, "a meter does not say its value");
        Expect(All<Detail>(details).Count() == 3, "a detail list does not list its items");
        var before = VaporsoftTheme.OfApp!.Choice;
        Expect(choice.Choice == before, "the theme switch does not start at the theme of the app");
        choice.Choice = before == ThemeChoice.Dark ? ThemeChoice.Light : ThemeChoice.Dark;
        Expect(VaporsoftTheme.OfApp.Choice != before, "the theme switch does not change the theme");
        choice.Choice = before;
        await Settle();
    }

    public sealed partial class Process(string name, int memory) : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        public string Name => name;
        public int Memory { get => memory; set { memory = value; PropertyChanged?.Invoke(this, new(nameof(Memory))); } }
    }

    public sealed partial class Message(string title, bool read)
    {
        public string Title => title;
        public bool Read { get; set; } = read;
    }
}
