// The parts for whole apps (dialog, toolbar, title bars, pixel canvas, gallery, value fields, cards, table extras): each one opens
// and does what it says. WPF and WinUI 3 share these checks; their rules without a window are in platforms/xaml/tests.
using System.Collections.ObjectModel;
using System.ComponentModel;
#if WINUI
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Foundation;
using Windows.UI;
using Splitter = Vaporsoft.GridSplitter;
using Tile = Microsoft.UI.Xaml.Controls.Primitives.SelectorItem;
using ColorPicker = Vaporsoft.ColorPicker;
#else
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Splitter = System.Windows.Controls.GridSplitter;
using Tile = System.Windows.Controls.ListBoxItem;
#endif
using Vaporsoft;

/// <summary>What the check of a platform does for these.</summary>
abstract class Stage
{
    /// <summary>Shows a part in a window of its own, in place of the last one.</summary>
    public abstract Task Open(FrameworkElement part, double width, double height);
    /// <summary>Waits until bindings, layout and drawing are done.</summary>
    public abstract Task Settle();
    /// <summary>Waits a moment.</summary>
    public abstract Task Pause();
    /// <summary>The pixels of an element, as blue, green, red and alpha.</summary>
    public abstract Task<(byte[] Pixels, int Width, int Height)> Draw(FrameworkElement element);
    public abstract Task Shoot(string name);
    /// <summary>Presses a key on a control, by the name that WPF has for it.</summary>
    public abstract Task Key(FrameworkElement on, string key);
    public abstract bool Seen(FrameworkElement element);
    /// <summary>The element with the keys, or null when the window does not have them.</summary>
    public abstract object? Focused(FrameworkElement near);
    /// <summary>The dialogs that lie over the window of an element.</summary>
    public abstract DependencyObject Top(FrameworkElement near);
    public abstract Brush Brush(string token);
    public abstract Style Style(string name);
    public abstract void Fault(string what);
}

sealed partial class Parts(Stage stage)
{
    void Expect(bool good, string otherwise) { if (!good) stage.Fault(otherwise); }

    void Same<T>(T want, T got, string what) => Expect(EqualityComparer<T>.Default.Equals(want, got), $"{what}: {got} instead of {want}");

    public async Task Run(string? only = null)
    {
        foreach (var (name, check) in new (string, Func<Task>)[] { ("Dialog", Dialogs), ("Toolbar", Tools), ("PixelCanvas", Canvas), ("RangeSlider", Range), ("SizeField", Sizes), ("ColorPicker", Colours), ("Gallery", Pictures), ("ViewFrame", Views), ("ChoiceCards", Choices), ("CardPanelEdges", CardEdges), ("PackageCard", Packages), ("ItemNavigator", NavigateItems), ("ItemNavigationIntent", NavigationIntent), ("CompareView", Compare), ("TipPanel", Tips), ("LockedContent", Locked), ("KeyCaps and SearchField", Keys), ("TreeView and GridSplitter", Trees), ("Table", Tables), ("Icons", OwnIcons), ("VsTitleBar", Bars) }.Concat(Drawings))
            if (only == null || string.Equals(only, name, StringComparison.Ordinal))
            {
                try { await check(); }
                catch (Exception e) { stage.Fault($"{name}: {e}"); }
            }
    }

    // ---------- helpers ----------

    static IEnumerable<T> All<T>(DependencyObject inside)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(inside); i++)
        {
            var child = VisualTreeHelper.GetChild(inside, i);
            if (child is T found) yield return found;
            foreach (var deeper in All<T>(child)) yield return deeper;
        }
    }

    static T Part<T>(DependencyObject inside, string name) where T : FrameworkElement => All<T>(inside).FirstOrDefault(e => e.Name == name) ?? throw new InvalidOperationException($"There is no {typeof(T).Name} named {name}.");

#if WINUI
    static AutomationPeer Peer(UIElement of) => FrameworkElementAutomationPeer.CreatePeerForElement(of);
    static DependencyObject? ContainerOf(ItemsControl list, int index) => list.ContainerFromIndex(index);
    static WriteableBitmap Bitmap(int width, int height, Func<int, int, Color> of)
    {
        var picture = new WriteableBitmap(width, height);
        Bytes(width, height, of).CopyTo(picture.PixelBuffer);
        return picture;
    }
    static Binding To(string? path = null) => path == null ? new() : new() { Path = new(path) };
#else
    static AutomationPeer Peer(UIElement of) => UIElementAutomationPeer.CreatePeerForElement(of);
    static DependencyObject? ContainerOf(ItemsControl list, int index) => list.ItemContainerGenerator.ContainerFromIndex(index);
    static BitmapSource Bitmap(int width, int height, Func<int, int, Color> of) => BitmapSource.Create(width, height, 96, 96, PixelFormats.Pbgra32, null, Bytes(width, height, of), width * 4);
    static Binding To(string? path = null) => path == null ? new() : new(path);
#endif

    static byte[] Bytes(int width, int height, Func<int, int, Color> of) => [.. Enumerable.Range(0, width * height).Select(i => of(i % width, i / width)).SelectMany(c => new[] { c.B, c.G, c.R, c.A })];

    async Task Press(ButtonBase button)
    {
        var peer = Peer(button);
        if (peer.GetPattern(PatternInterface.Invoke) is IInvokeProvider invoke) invoke.Invoke();
        else if (peer.GetPattern(PatternInterface.Toggle) is IToggleProvider toggle) toggle.Toggle();
        await stage.Settle();
    }

    static Rect At(FrameworkElement e, UIElement inside) => e.TransformToVisual(inside).TransformBounds(new(0, 0, e.ActualWidth, e.ActualHeight));

    static bool Holds(Rect outer, Rect inner) => inner.Left >= outer.Left - .6 && inner.Top >= outer.Top - .6 && inner.Right <= outer.Right + .6 && inner.Bottom <= outer.Bottom + .6;

    static bool Near(Color a, Color b, int by = 12) => Math.Abs(a.R - b.R) <= by && Math.Abs(a.G - b.G) <= by && Math.Abs(a.B - b.B) <= by;

    Color Token(string name) => ((SolidColorBrush)stage.Brush(name)).Color;

    // The colour at a place in an element, both from 0 to 1.
    static Color In((byte[] Pixels, int Width, int Height) picture, double x, double y)
    {
        var at = (Math.Min(picture.Height - 1, (int)(y * picture.Height)) * picture.Width + Math.Min(picture.Width - 1, (int)(x * picture.Width))) * 4;
        return Color.FromArgb(255, picture.Pixels[at + 2], picture.Pixels[at + 1], picture.Pixels[at]);
    }

    string[] TextsOf(DependencyObject o) => [.. All<TextBlock>(o).Where(stage.Seen).Select(t => t.Text)];

    async Task<bool> Until(Func<bool> done)
    {
        for (var i = 0; i < 100 && !done(); i++) await stage.Pause();
        return done();
    }

    // ---------- the parts ----------

    async Task Dialogs()
    {
        static Button Cancel()
        {
            var button = new Button { Content = "Cancel" };
#if WINUI
            Dialog.SetIsCancel(button, true);
#else
            button.IsCancel = true;
#endif
            return button;
        }
        Dialog Named(string title) => new() { Title = title, Content = new TextBlock { Text = "Text" }, Actions = { Cancel(), new Button { Content = "Save", Style = stage.Style("Vs.Button.Primary") } } };
        var button = new Button { Content = "Open" };
        var page = new Grid { Width = 800, Height = 480, Children = { button } };
        await stage.Open(page, 800, 480);

        var (first, second) = (Named("First"), Named("Second"));
        var one = Dialog.ShowAsync<string>(button, first);
        await stage.Settle();
        var two = Dialog.ShowAsync<string>(first, second);
        await stage.Settle();
        Expect(first.IsOpen && second.IsOpen, "a dialog does not open on another one");
        Expect(TextsOf(second).Contains("Second") && first.HasFoot, "a dialog does not show its title and foot");
        if (stage.Focused(button) is DependencyObject focus) Expect(All<DependencyObject>(second).Contains(focus), $"the focus is on {focus} and not in the dialog");
        await stage.Shoot("Dialog");
        await Press((Button)second.Actions[0]);
        await Until(() => two.IsCompleted);
        Expect(two.IsCompleted && !second.IsOpen && first.IsOpen, "Cancel does not close the top dialog alone");
        first.Close("yes");
        await Until(() => one.IsCompleted);
        Expect(one.IsCompleted && one.Result == "yes", "a dialog does not answer with what it closes with");

        // It can be shown again, and the app can keep it open.
        var busy = true;
        first.Dismissing += (_, e) => e.Cancel = busy;
        _ = Dialog.ShowAsync<string>(button, first);
        await stage.Settle();
        first.Close();
        var again = Dialog.ShowAsync<string>(button, first);
        await stage.Pause();
        Expect(first.IsOpen, "a dialog that is shown again right away closes");
        await Press(Part<ButtonBase>(first, "PART_Close"));
        await stage.Settle();
        Expect(first.IsOpen, "a dialog that is busy closes");
        busy = false;
        await Press(Part<ButtonBase>(first, "PART_Close"));
        Expect(await Until(() => again.IsCompleted) && again.Result == null, "the close button does not close");

        // Every size fits, with its buttons in view, also when there is far too much in it.
        foreach (var size in Enum.GetValues<DialogSize>())
        {
            var rows = new StackPanel();
            for (var i = 0; i < 60; i++) rows.Children.Add(new TextBlock { Text = $"Row {i}" });
            var dialog = new Dialog { Title = "Item metadata", Size = size, Content = rows, Actions = { Cancel(), new Button { Content = "Save" } } };
            var asked = Dialog.ShowAsync<object>(button, dialog);
            await stage.Settle();
            var layer = (FrameworkElement)VisualTreeHelper.GetParent(dialog);
            var room = new Rect(24, 24, layer.ActualWidth - 48, layer.ActualHeight - 48);
            Expect(dialog.ActualHeight > 200 && Holds(room, At(dialog, layer)), $"the {size} dialog stands at {At(dialog, layer)} in a room of {room}");
            foreach (var action in dialog.Actions.OfType<FrameworkElement>()) Expect(Holds(new(0, 0, dialog.ActualWidth, dialog.ActualHeight), At(action, dialog)), $"a button of the {size} dialog is cut off");
            dialog.Close();
            Expect(await Until(() => asked.IsCompleted), $"the {size} dialog does not close");
        }

        var sure = Dialog.ConfirmAsync(button, "Delete 3 exports?", "They can't be brought back.", "Delete 3 files", danger: true);
        await stage.Settle();
        await stage.Shoot("Dialog-confirm");
        await Press(All<Button>(stage.Top(button)).Single(b => b.Content as string == "Delete 3 files"));
        Expect(await Until(() => sure.IsCompleted) && sure.Result, "a question is not answered with yes");
    }

    // The bars of the seven windows, each by itself and with every part: all of it fits, and what does not moves under the More key.
    async Task Bars()
    {
        static FrameworkElement[] Every() =>
        [
            new AppMenu(), new HistoryKeys { CanGoBack = true }, new PathBar { ItemsSource = new[] { "Studio", "Exports" } }, new DocumentId { Text = "VS-AK-01" }, new ViewSwitcher { ItemsSource = new[] { "Sensors", "Fans" } },
            new CommandField { Hint = "Ctrl K" }, new LoomProgress { Value = 62 }, new LockSwitch(), new AlertKey { Count = 3 }, new AccountKey { Initials = "CA" }, new Button { Content = "Help" },
        ];
        static VsTitleBar Bar(WindowLook look, double width, FrameworkElement[] parts, bool active = true)
        {
            var bar = new VsTitleBar { Look = look, Title = "Akira", Subtitle = "cpu.package", Mark = "彰", Width = width, HorizontalAlignment = HorizontalAlignment.Left, Margin = new(0, 0, 0, 12), ShowPin = true, ShowFullScreen = true, ShowSnap = true, IsActive = active };
            foreach (var part in parts) bar.Tools.Add(part);
            return bar;
        }
        string[] Names(FrameworkElement bar) => [.. All<ChromeKey>(bar).Where(stage.Seen).Select(AutomationProperties.GetName)];
        void Fits(VsTitleBar bar, string where)
        {
            var last = 0.0;
            foreach (var part in All<ChromeKey>(bar).Where(stage.Seen).Select(k => (Name: AutomationProperties.GetName(k), At: At(k, bar))).OrderBy(p => p.At.X))
            {
                Expect(part.At.X >= last - .6 && part.At.Right <= bar.ActualWidth + .6, $"{where}: {part.Name} lies at {part.At.X:0} to {part.At.Right:0}, over what ends at {last:0} in {bar.ActualWidth:0}");
                last = part.At.Right;
            }
        }

        foreach (var look in Enum.GetValues<WindowLook>().Where(l => l != WindowLook.System))
        {
            var held = Every();
            VsTitleBar plain = Bar(look, 600, []), wide = Bar(look, 1500, Every()), narrow = Bar(look, 420, held), away = Bar(look, 700, Every(), false);
            var tabs = new ChromeTabs { ShowAdd = true, Children = { new ChromeKey { Text = "Chest" }, new ChromeKey { Text = "Strongbox" } }, SelectedIndex = 1 };
            var named = Bar(look, 900, [new AppMenu(), tabs, new LockSwitch { IsEditing = true }]);
            var sheet = new StackPanel { Width = 1500, RenderTransform = new ScaleTransform { ScaleX = .62, ScaleY = .62 }, Children = { plain, wide, narrow, away, named } };
            await stage.Open(new Canvas { Children = { sheet } }, 960, 360);
            await stage.Settle();
            foreach (var (bar, where) in new[] { (plain, "alone"), (wide, "wide"), (narrow, "narrow"), (away, "not in use"), (named, "with tabs") }) Fits(bar, $"the {look} bar {where}");
            foreach (var name in new[] { "Akira menu", "Back", "Forward", "Sensors", "Fans", "Read-only", "Alerts, 3 new", "Account", "Snap layouts", "Keep on top", "Full screen", "Close" })
                Expect(Names(wide).Contains(name), $"the {look} bar has no {name}: {string.Join(", ", Names(wide))}");
            Expect(!Names(wide).Contains("More") && Names(narrow).Contains("More") && Names(narrow).Contains("Close"), $"the {look} bar: More stands in the wrong bar, or the narrow one can't be closed: {string.Join(", ", Names(narrow))}");
            var help = All<Button>(wide).FirstOrDefault(b => b.Content is "Help");
            Expect(help is { ActualWidth: > 20 } && stage.Seen(help), $"the {look} bar does not show a button of the app: {(help == null ? "it is not there" : At(help, wide).ToString())}");
            Expect(Names(named) is var order && Array.IndexOf(order, "New") >= 0, $"the {look} bar has no key for a new tab");

            // The keys do what they say.
            await stage.Shoot($"TitleBar-{look}");
            var lockKey = All<LockSwitch>(wide).Single();
            await Press(lockKey);
            Expect(lockKey.IsEditing && Names(wide).Contains("Editing"), $"the {look} bar: the read-only switch does not switch");
            VsWindowRequest? asked = null;
            wide.ActionRequested += (_, request) => asked = request;
            await Press(All<ChromeKey>(wide).Single(k => AutomationProperties.GetName(k) == "Keep on top"));
            Expect(asked?.Action == VsWindowAction.Pin, $"the {look} bar asks for {asked?.Action} instead of the pin");
            await Press(All<ChromeKey>(tabs).Single(k => AutomationProperties.GetName(k) == "Chest"));
            Same(0, tabs.SelectedIndex, $"the {look} bar: the chosen tab");
            // Wide again: everything comes back.
            narrow.Width = 1500;
            await stage.Settle();
            Expect(!Names(narrow).Contains("More") && Names(narrow).Contains("Account"), $"the {look} bar does not take its parts back: {string.Join(", ", Names(narrow))}");
            // And the chrome can change while it shows.
            narrow.Look = look == WindowLook.Tray ? WindowLook.Bench : WindowLook.Tray;
            await stage.Settle();
            Expect(Names(narrow).Contains("Account"), $"the {look} bar loses its parts in another chrome");
            Fits(narrow, $"the {look} bar in another chrome");

            // A whole window with every part, with a sidebar and without, gets wide and small and wide again.
            foreach (var sided in new[] { false, true })
            {
                var top = Bar(look, double.NaN, Every());
                (top.HorizontalAlignment, top.Margin, top.Note) = (HorizontalAlignment.Stretch, default, "A long note under the heading of the page, longer than a small window is");
                var page = new Border { Child = new TextBlock { Text = "The page" } };
                var pages = new Sidebar { Items = { new SidebarItem { Title = "Overview", Icon = "house" }, new SidebarItem { Title = "Processes", Icon = "cpu" } } };
                var frame = new VsWindowStage { Width = 1100, Height = 560, Children = { top, new ContentPresenter { Content = sided ? pages : null }, new ContentPresenter { Content = page }, new ContentPresenter { Content = new Vaporsoft.StatusBar { Items = { "Ready", "26 sensors" }, End = "1.4.1" } } } };
                await stage.Open(new Canvas { Children = { frame } }, 1140, 600);
                foreach (var width in sided ? new[] { 1100, 700, 440, 1100 } : [1100, 700, 440, 300, 1100])
                {
                    frame.Width = width;
                    await stage.Settle();
                    var where = $"the {look} window of {width}{(sided ? " with a sidebar" : "")}";
                    Fits(top, where);
                    Expect(Names(frame).Contains("Close"), $"{where} can't be closed");
                    Expect(stage.Seen(page) && page.ActualWidth > 100 && page.ActualHeight > 100, $"{where} leaves {page.ActualWidth:0} x {page.ActualHeight:0} for the page");
                    Expect(Holds(new Rect(0, 0, width, 560), At(page, frame)), $"{where}: the page lies at {At(page, frame)}");
                    if (width is 440) await stage.Shoot($"Window-{look}-small{(sided ? "-sidebar" : "")}");
                }
                await stage.Shoot($"Window-{look}-parts{(sided ? "-sidebar" : "")}");
                if (look != WindowLook.Slide || sided) continue;
                // Its instrument steps back to a line, four seconds after the last move or key.
                typeof(VsWindowStage).GetMethod("Wake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(frame, [null]);
                for (var end = DateTime.Now.AddSeconds(6); Names(frame).Contains("Account") && DateTime.Now < end;) await stage.Pause();
                Expect(!Names(frame).Contains("Account"), "the instrument of Slide does not step back");
                frame.Width = 900;
                await stage.Settle();
                Expect(stage.Seen(page), "the page of Slide does not show while the instrument is a line");
            }
        }
    }

    async Task Tools()
    {
        ToolGroup Group(params string[] icons)
        {
            var group = new ToolGroup();
            foreach (var icon in icons) { var tool = new Button { Style = stage.Style("Vs.Button.Ghost") }; Icon.SetLead(tool, icon); ToolTipService.SetToolTip(tool, icon); group.Items.Add(tool); }
            return group;
        }
        var bar = new Toolbar { Items = { Group("brush", "eraser", "line", "rectangle"), Group("undo", "redo"), new ToolGroup { Stretch = true, MaxWidth = 300, Items = { new TextBlock { Text = "Size" }, new Slider { MinWidth = 120, Maximum = 10 } } }, Group("zoom-in", "zoom-out"), new ToolGroup { AtEnd = true, Items = { new Button { Content = "Save" } } } } };
        var room = new Grid { Children = { bar } };
        await stage.Open(room, 1000, 400);
        foreach (var width in new[] { 900, 640, 520, 400, 300 })
        {
            (bar.Width, bar.VerticalAlignment, bar.HorizontalAlignment) = (width, VerticalAlignment.Top, HorizontalAlignment.Left);
            await stage.Settle();
            var inside = new Rect(0, 0, bar.ActualWidth, bar.ActualHeight);
            var groups = All<ToolGroup>(bar).ToArray();
            Same(5, groups.Length, "the groups of a toolbar");
            var places = groups.Select(g => At(g, bar)).ToArray();
            for (var i = 0; i < places.Length; i++)
            {
                Expect(Holds(inside, places[i]), $"group {i} of a toolbar of {width} is cut off");
                Expect(places.Take(i).All(p => p.Right <= places[i].Left + .6 || p.Bottom <= places[i].Top + .6), $"group {i} of a toolbar of {width} lies over another");
                foreach (var tool in groups[i].Items.OfType<FrameworkElement>()) Expect(Holds(places[i], At(tool, bar)), $"a tool in group {i} of a toolbar of {width} is cut off");
            }
            if (width is 900 or 520) await stage.Shoot($"Toolbar-{width}");
        }
    }

    async Task Canvas()
    {
        // Each pixel has a colour of its own: red says the column, green the row.
        var canvas = new PixelCanvas { Source = Bitmap(16, 8, (x, y) => Color.FromArgb(255, (byte)(x * 15), (byte)(y * 30), 0)), Width = 400, Height = 300, BorderThickness = new(0) };
        await stage.Open(canvas, 460, 360);
        async Task Look(string when)
        {
            await stage.Settle();
            if (canvas.Frame is not { } f) { stage.Fault("a canvas with a picture has no frame"); return; }
            var picture = await stage.Draw(canvas);
            foreach (var (x, y) in new[] { (6, 3), (8, 4), (9, 2) })
            {
                var (left, top) = f.PointOf(x, y);
                var (px, py) = (left + f.Scale / 2, top + f.Scale / 2);
                if (px < 1 || py < 1 || px > 399 || py > 299) continue;
                var seen = In(picture, px / 400, py / 300);
                Expect(Near(seen, Color.FromArgb(255, (byte)(x * 15), (byte)(y * 30), 0)), $"{when} the canvas draws {seen} at pixel {x}, {y}");
            }
        }
        await Look("At first");
        canvas.ZoomIn();
        Same(1.25, Math.Round(canvas.Zoom, 6), "a step of the zoom");
        await Look("Zoomed in");
        canvas.Zoom = 99;
        Same(16.0, canvas.Zoom, "the largest zoom");
        canvas.Fit();
        Same(1.0, canvas.Zoom, "the zoom after Fit");
        canvas.ShowGrid = true;
        await stage.Settle();
        await stage.Shoot("PixelCanvas");
        canvas.Source = Bitmap(4, 4, (_, _) => Color.FromArgb(0, 0, 0, 0));
        canvas.ShowGrid = false;
        canvas.Backdrop = CanvasBackdrop.Dark;
        await stage.Settle();
        Expect(Near(In(await stage.Draw(canvas), .5, .5), Color.FromArgb(255, 5, 6, 8)), "the dark backdrop does not show");
        canvas.Source = null;
        await stage.Settle();
        Expect(canvas.Frame == null, "a canvas without a picture has a frame");
    }

    async Task Range()
    {
        var red = new SolidColorBrush(Color.FromArgb(255, 255, 0, 0));
        var (range, ramp, slider) = (new RangeSlider { Start = 20, End = 60, Step = 5, Width = 200 }, new RangeSlider { Start = 40, End = 60, Track = red, Width = 200 }, new Slider { Maximum = 100, Value = 50, Width = 200 });
        SliderTrack.SetBrush(slider, red);
        var page = new StackPanel { Children = { range, ramp, slider } };
        await stage.Open(page, 300, 200);
        var knobs = All<RangeKnob>(range).Select(k => (IRangeValueProvider)Peer(k).GetPattern(PatternInterface.RangeValue)).ToArray();
        Same(2, knobs.Length, "the ends of a range");
        knobs[0].SetValue(42);
        Same((40.0, 60.0), (range.Start, range.End), "a range after its start moved to 42 in steps of 5");
        knobs[0].SetValue(90);
        Same((60.0, 60.0), (range.Start, range.End), "a range whose start moved past its end");
        knobs[1].SetValue(9999);
        Same(100.0, range.End, "the end of a range that went too far");
        range.Step = 30;
        knobs[1].SetValue(90);
        knobs[1].SetValue(100);
        Same((100.0, 100.0), (range.End, knobs[1].Value), "the partial last step reaches the accessible maximum");
        Same("From To", string.Join(" ", All<RangeKnob>(range).Select(k => Peer(k).GetName())), "the names of the ends");
        await stage.Settle();
        var places = All<RangeKnob>(range).Select(k => At(k, range)).ToArray();
        Expect(Math.Abs(places[1].Left - places[0].Left - .4 * range.ActualWidth) < 10, "the ends of a range do not stand at their values");
        await stage.Shoot("RangeSlider");
        var (a, b) = (await stage.Draw(ramp), await stage.Draw(slider));
        Expect(Near(In(a, .5, .4), red.Color, 40), $"the ramp of a range shows {In(a, .5, .4)}");
        Expect(Near(In(b, .2, .5), red.Color, 40) && Near(In(b, .8, .5), red.Color, 40), $"the ramp of a slider shows {In(b, .2, .5)} and {In(b, .8, .5)}");
    }

    async Task Sizes()
    {
        var size = new SizeField { PixelWidth = 640, PixelHeight = 360 };
        await stage.Open(size, 400, 160);
        var (width, height) = (Part<TextBox>(size, "PART_Width"), Part<TextBox>(size, "PART_Height"));
        Same(("640", "360"), (width.Text, height.Text), "the fields of a size");
        foreach (var typed in new[] { "1", "19", "192", "1920" }) { width.Text = typed; await stage.Settle(); }
        Same((1920, 1080, "1080"), (size.PixelWidth, size.PixelHeight, height.Text), "a size after typing 1920");
        size.IsLinked = false;
        height.Text = "1920";
        await stage.Settle();
        Same((1920, 1920), (size.PixelWidth, size.PixelHeight), "a size without the link");
        await stage.Shoot("SizeField");
    }

    async Task Colours()
    {
        var saved = new ObservableCollection<object> { Color.FromArgb(255, 255, 0, 0) };
        var picker = new ColorPicker { Color = Color.FromArgb(255, 0, 0, 255), Swatches = saved, CanKeep = true };
        await stage.Open(picker, 360, 420);
        await stage.Shoot("ColorPicker");
        var hex = Part<TextBox>(picker, "PART_Hex");
        Same("#0000FF", hex.Text, "the code of a colour");
        hex.Text = "00ff00";
        await stage.Settle();
        Same(Color.FromArgb(255, 0, 255, 0), picker.Color, "the colour after typing its code");
        Part<RangeBase>(picker, "PART_Hue").Value = 0;
        await stage.Settle();
        Same(Color.FromArgb(255, 255, 0, 0), picker.Color, "the colour after moving the hue");
        Expect(picker.IsKept, "a colour among the swatches does not say so");
        picker.Color = Color.FromArgb(255, 10, 20, 30);
        await stage.Settle();
        await Press(Part<ButtonBase>(picker, "PART_Keep"));
        Expect(saved.Count == 2 && picker.IsKept, "a colour is not kept");
        var square = await stage.Draw(All<ColorSquare>(picker).Single());
        Expect(Near(In(square, .02, .02), Color.FromArgb(255, 255, 255, 255), 30) && Near(In(square, .5, .99), Color.FromArgb(255, 0, 0, 0), 30), "the square of a colour picker does not go from white to black");
    }

    async Task Pictures()
    {
        var items = new ObservableCollection<string>(Enumerable.Range(0, 10_000).Select(i => $"{i}"));
        var gallery = new Gallery { ItemsSource = items, TileWidth = 100, TileHeight = 90, Spacing = 10, Width = 460, Height = 300 };
        await stage.Open(gallery, 520, 360);
        int Made() => All<Tile>(gallery).Count();
        Expect(Made() is > 8 and < 200, $"a gallery of 10,000 makes {Made()} tiles");
        await stage.Shoot("Gallery");
        var tiles = Enumerable.Range(0, 5).Select(i => At((FrameworkElement)ContainerOf(gallery, i)!, gallery)).ToArray();
        Expect(tiles[..4].All(t => Math.Abs(t.Top - tiles[0].Top) < .6) && tiles[4].Top > tiles[0].Bottom, $"a gallery of 460 does not show 4 tiles on a line: {string.Join("; ", tiles)}");
        Expect(Math.Abs(tiles[0].Width - 100) < 1.5 && Math.Abs(tiles[0].Height - 90) < 1.5 && Math.Abs(tiles[1].Left - tiles[0].Right - 10) < 1.5, $"a tile stands at {tiles[0]}, the next at {tiles[1]}");
        gallery.SelectedIndex = 5;
        items.Insert(0, "new");
        await stage.Settle();
        Same("5", gallery.SelectedItem as string, "the selected tile after another came before it");
        gallery.ScrollIntoView(items[^1]);
        await stage.Settle();
        Expect(await Until(() => ContainerOf(gallery, 10_000) is FrameworkElement last && Holds(new(0, 0, 460, 300), At(last, gallery))), "the last tile does not come into view");
        Expect(Made() < 250, $"after scrolling a gallery has {Made()} tiles");
        items.Clear();
        await stage.Settle();
        Expect(gallery.SelectedItem == null, "an empty gallery keeps its selection");
    }

    async Task Views()
    {
        var frame = new ViewFrame { Yaw = 30, Pitch = 20, Width = 360, Height = 260, Content = new TextBlock { Text = "Model" } };
        await stage.Open(frame, 420, 320);
        var changes = 0;
        frame.ViewChanged += (_, _) => changes++;
        await stage.Shoot("ViewFrame");
        foreach (var (name, yaw, pitch) in new[] { ("Back", 180.0, 0.0), ("Side", 90, 0), ("Top", 0, 89), ("Front", 0, 0), ("Reset", 30, 20) })
        {
            await Press(Part<ButtonBase>(frame, "PART_" + name));
            Same((yaw, pitch), (frame.Yaw, frame.Pitch), $"the view after {name}");
        }
        Same(5, changes, "the changes of the view");
        frame.Yaw = -10;
        frame.Zoom = 1000;
        Expect(frame.Yaw == 350 && frame.Zoom == frame.MaxZoom, $"a view from the app stays at {frame.Yaw} and {frame.Zoom}");
        Expect(((IValueProvider)Peer(frame).GetPattern(PatternInterface.Value)).Value.StartsWith("350°", StringComparison.Ordinal), "the view is not read out");
        var tall = Part<FrameworkElement>(frame, "PART_View").ActualHeight;
        frame.ShowTools = false;
        await stage.Settle();
        Expect(Part<FrameworkElement>(frame, "PART_View").ActualHeight > tall, "the view does not take the room of its tools");
    }

    async Task Choices()
    {
        var cards = new ChoiceCards { Width = 540, Items = { new ChoiceCard { Title = "Blank", Text = "Start with nothing.", Icon = "file" }, new ChoiceCard { Title = "Picture", Text = "Take its size.", Icon = "image" }, new ChoiceCard { Title = "Copy", Text = "Start from another one that you made before, with all of its layers." } } };
        var page = new Grid { Children = { cards } };
        await stage.Open(page, 640, 480);
        await stage.Shoot("ChoiceCards");
        Same(0, cards.SelectedIndex, "the first choice");
        cards.SelectedIndex = -1;
        await stage.Settle();
        Same(0, cards.SelectedIndex, "a choice that was taken away");
        var all = All<ChoiceCard>(cards).ToArray();
        Expect(all.All(c => c.ActualWidth == all[0].ActualWidth && c.ActualHeight == all[0].ActualHeight) && At(all[2], cards).Top == At(all[0], cards).Top, "three choices are not equally large on one line");
        Same("Picture, Take its size.", AutomationProperties.GetName(all[1]), "the name of a choice");
        cards.Width = 200;
        await stage.Settle();
        Expect(At(all[1], cards).Top >= At(all[0], cards).Bottom + 11, "choices do not stand below each other with less room");
    }

    sealed class NavigatorSelection : INotifyPropertyChanged
    {
        int _index = 8;
        public event PropertyChangedEventHandler? PropertyChanged;
        public int Index
        {
            get => _index;
            set { if (value == _index) return; _index = value; PropertyChanged?.Invoke(this, new(nameof(Index))); }
        }
    }

    async Task NavigateItems()
    {
        foreach (var look in new[] { ItemNavigatorLook.Inline, ItemNavigatorLook.Framed })
        {
            var model = new NavigatorSelection();
            var nav = new ItemNavigator { Look = look, ItemCount = 12, Width = 180, DataContext = model };
            var selection = To(nameof(NavigatorSelection.Index));
            selection.Mode = BindingMode.TwoWay;
            nav.SetBinding(ItemNavigator.SelectedIndexProperty, selection);
            await stage.Open(nav, 250, 100);
            var before = Part<Button>(nav, "PART_Previous");
            var after = Part<Button>(nav, "PART_Next");
            var pos = Part<StackPanel>(nav, "PART_Position");
            var cue = Part<Border>(nav, "PART_PreviousArrival");
            var nextCue = Part<Border>(nav, "PART_NextArrival");
            Same(0.0, cue.Opacity, "no arrival on template creation");
            Expect(!cue.IsHitTestVisible, "boundary cue must not intercept input");
            Same("9 of 12", AutomationProperties.GetName(pos), "navigator position");
            Expect(Math.Abs(nav.ActualHeight - 32) < 1, "navigator must remain 32px tall in a stretching host");
            Expect(Math.Abs(Part<Border>(nav, "PART_Rail").ActualHeight - 32) < 1, "navigator rail must not stretch vertically");
            var left = At(before, nav);
            var right = At(after, nav);
            await Press(after);
            Same(9, nav.SelectedIndex, "next index");
            Same(9, model.Index, "two-way navigation updates the source");
            model.Index = 8;
            await stage.Settle();
            Same(8, nav.SelectedIndex, "source updates the selected position");
            await Press(after);
            Same("10 of 12", AutomationProperties.GetName(pos), "two-digit position");
            var current = Part<TextBlock>(nav, "PART_Current");
            var total = Part<TextBlock>(nav, "PART_Total");
            var gapAnchor = At(total, nav).Left;
            var currentRight = At(current, nav).Right;
            foreach (var number in new[] { 1, 9, 10, 12 })
            {
                model.Index = number - 1;
                await stage.Settle();
                Expect(Math.Abs(At(total, nav).Left - gapAnchor) < 1 && Math.Abs(At(current, nav).Right - currentRight) < 1, "numeral changes move the total anchor");
                Expect(Math.Abs(At(total, nav).Left - At(current, nav).Right - 8) < 1, "numeral gap must stay 8px");
            }
            Expect(Math.Abs(At(before, nav).Left - left.Left) < 1 && Math.Abs(At(after, nav).Right - right.Right) < 1, "navigator keys move as the count gains a digit");
            await stage.Key(nav, "End");
            await stage.Settle();
            Same(11, nav.SelectedIndex, "End selects the final item");
            Expect(!after.IsEnabled && before.IsEnabled, "end must disable only the next arrow");
            await stage.Shoot("ItemNavigator-" + look);
            var savedMotion = Motion.IsReduced;
            try
            {
                Motion.IsReduced = false;
                await stage.Key(nav, "Home");
#if WINUI
                await System.Threading.Tasks.Task.Delay(100);
#else
                System.Threading.Thread.Sleep(100);
#endif
                await stage.Settle();
                var patch = At(cue, nav);
                Expect(cue.Opacity > 0 && cue.Opacity <= .36 && nextCue.Opacity == 0, "tint only the reached arrow");
                Expect(Holds(left, patch) && Math.Abs(patch.Width - 22) < .1 && Math.Abs(patch.Height - 22) < .1 && cue.BorderThickness.Left == 0, "tint stays inside its arrow without a stroke");
#if WINUI
                await System.Threading.Tasks.Task.Delay(575);
#else
                // The WPF stage runs synchronously and pumps dispatched jobs on Settle().
                System.Threading.Thread.Sleep(575);
#endif
                await stage.Settle();
                Same(0.0, cue.Opacity, "arrival cue has settled");
                await stage.Key(nav, "Home");
                Same(0.0, cue.Opacity, "blocked repeat does not replay arrival");
                Motion.IsReduced = true;
                await stage.Key(nav, "End");
                Same(0.0, nextCue.Opacity, "reduced motion has no cue");
            }
            finally { Motion.IsReduced = savedMotion; }
            nav.ItemCount = 1;
            await stage.Settle();
            Same(0, nav.SelectedIndex, "shrink picks the only item");
            Same("1 of 1", AutomationProperties.GetName(pos), "single item count");
            Expect(!before.IsEnabled && !after.IsEnabled, "single item has no navigation");
            nav.ItemCount = 0;
            await stage.Settle();
            Same(-1, nav.SelectedIndex, "empty has no selection");
            Same("0 of 0", AutomationProperties.GetName(pos), "empty count");
        }
    }

    async Task NavigationIntent()
    {
        var nav = new ItemNavigator { ItemCount = 3, SelectedIndex = 1 };
        var accepted = new List<int>();
        nav.SelectionInvoked += (sender, e) =>
        {
            Expect(ReferenceEquals(sender, nav), "navigator event sender");
            Same(nav.SelectedIndex, e.SelectedIndex, "accepted user index");
            accepted.Add(e.SelectedIndex);
        };
        await stage.Open(nav, 300, 100);
        var before = Part<Button>(nav, "PART_Previous");
        var next = Part<Button>(nav, "PART_Next");
        Same(0, accepted.Count, "initialization is not input");
        await Press(before);
        Same("0", string.Join(",", accepted), "pointer button requests one change");
        await stage.Key(nav, "Home");
        Same("0", string.Join(",", accepted), "blocked endpoint is not input");
        await stage.Key(nav, "End");
        Same("0,2", string.Join(",", accepted), "keyboard request is delivered once");
        nav.SelectedIndex = 1;
        nav.ItemCount = 1;
        await stage.Settle();
        Same(0, nav.SelectedIndex, "collection change clamps");
        Same("0,2", string.Join(",", accepted), "programmatic update and clamp do not raise intent");
        nav.ItemCount = 3;
        await stage.Settle();
        await Press(next);
        Same("0,2,1", string.Join(",", accepted), "a new user move is still delivered");
    }

    async Task CardEdges()
    {
        var cards = new CardPanel { MinCardWidth = 144, Spacing = 12, LineSpacing = 12,
            UseLayoutRounding = true, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        for (var i = 0; i < 8; i++)
            cards.Children.Add(new Border { Height = 40, BorderThickness = new Thickness(1), BorderBrush = stage.Brush("LineStrong"), Background = stage.Brush("Panel") });
        await stage.Open(cards, 1000, 400);
        foreach (var width in new[] { 307, 387, 461, 463, 619, 777, 812 })
        {
            cards.Width = width;
            await stage.Settle();
            var rows = cards.Children.Cast<FrameworkElement>().Select(c => At(c, cards)).GroupBy(rect => rect.Top).ToArray();
            var columns = rows[0].Count();
            foreach (var row in rows)
            {
                var cells = row.OrderBy(r => r.Left).ToArray();
                Expect(cells[^1].Right <= cards.ActualWidth + .001, $"card clips at the trailing edge: width {width}, actual {cards.ActualWidth}, card {cells[^1].Right}");
                if (cells.Length == columns) Expect(cards.ActualWidth - cells[^1].Right < 1.01, "a full row leaves more than a rounding pixel");
                for (var i = 1; i < cells.Length; i++)
                    Expect(cells[i].Left > cells[i - 1].Right, "card columns overlap");
            }
        }
        await stage.Shoot("CardPanelEdges");
    }

    async Task Packages()
    {
        var parts = new ObservableCollection<string>(Enumerable.Range(1, 11).Select(i => $"part{i}.png"));
        var card = new PackageCard { Title = "cards.zip", Size = "4.2 MB", ItemsSource = parts };
        var page = new Grid { Children = { card } };
        await stage.Open(page, 800, 420);
        foreach (var width in new[] { 260, 420, 700 })
        {
            card.Width = width;
            await stage.Settle();
            await stage.Settle();
            var seen = new List<string?>();
            for (var i = 0; i < card.Pages; i++)
            {
                card.Page = i;
                await stage.Settle();
                seen.AddRange(All<PackagePart>(card).Where(p => LayoutInformation.GetLayoutSlot(p).Width > 0).Select(p => p.Title));
            }
            Same(string.Join(" ", parts), string.Join(" ", seen), $"the parts on all {card.Pages} pages of a package of {width}");
            Same($"{card.Pages} / {card.Pages}", Part<TextBlock>(card, "PART_Page").Text, "the number of the last page");
        }
        card.Page = 0;
        await stage.Settle();
        await stage.Shoot("PackageCard");
        while (parts.Count > 1) parts.RemoveAt(0);
        await stage.Settle();
        await stage.Settle();
        Expect(card is { Pages: 1, HasPages: false }, $"a package with one part has {card.Pages} pages");
    }

    async Task Compare()
    {
        var after = new ObservableCollection<KeyValuePair<string, string>> { new("CPU", "9"), new("RAM", "16"), new("Fan", "yes") };
        var view = new CompareView { Before = new Dictionary<string, string> { ["CPU"] = "8", ["RAM"] = "16", ["GPU"] = "1" }, After = after, BeforeTitle = "Monday", AfterTitle = "Today" };
        await stage.Open(view, 620, 360);
        string Names() => string.Join(" ", All<ComparedRow>(view).Where(stage.Seen).Select(r => r.Row?.Name));
        Same("CPU RAM GPU Fan", Names(), "the rows of a comparison");
        Same("1 changed, 1 added, 1 removed", Part<TextBlock>(view, "PART_Count").Text, "the count of a comparison");
        await stage.Shoot("CompareView");
        view.OnlyChanges = true;
        await stage.Settle();
        Same("CPU GPU Fan", Names(), "the changes of a comparison");
        after.RemoveAt(2);
        after[0] = new("CPU", "8");
        after.Add(new("GPU", "1"));
        await stage.Settle();
        Expect(view.IsSame && Names() == "", "two equal lists do not say so");
    }

    async Task Tips()
    {
        var tip = new TipPanel { Amount = 4, Note = "Paid with Stripe" };
        var sent = new List<decimal>();
        tip.Sent += (_, e) => sent.Add(e.Amount);
        await stage.Open(tip, 420, 420);
        await stage.Shoot("TipPanel");
        var (send, own, amounts) = (Part<ButtonBase>(tip, "PART_Send"), Part<TextBox>(tip, "PART_Own"), Part<Selector>(tip, "PART_Amounts"));
        Same(("Tip $4", 1), (send.Content as string, amounts.SelectedIndex), "a tip at first");
        await Press(send);
        foreach (var wrong in new[] { "0", "600", "x" })
        {
            own.Text = wrong;
            await stage.Settle();
            Expect(!tip.CanSend && !send.IsEnabled && tip.IsWrong && amounts.SelectedIndex < 0, $"a tip of {wrong} can go out");
        }
        await stage.Shoot("TipPanel-wrong");
        own.Text = "12";
        await stage.Settle();
        Same("Tip $12", send.Content as string, "the button of a tip of one's own");
        await Press(send);
        amounts.SelectedIndex = 2;
        await stage.Settle();
        Same(("Tip $8", ""), (send.Content as string, own.Text), "a tip after a set amount took the place of the own one");
        tip.IsSending = true;
        await stage.Settle();
        Expect(!send.IsEnabled, "a tip can go out twice");
        Same("4 12", string.Join(" ", sent), "the tips that went out");
    }

    async Task Locked()
    {
        var secret = new Button { Content = "Secret" };
        var locked = new LockedContent { Title = "For supporters", Reason = "Source files come with the Patron tier.", Action = "See the tiers", Content = secret, Width = 360, Height = 240 };
        var asks = 0;
        locked.ActionClick += (_, _) => asks++;
        await stage.Open(locked, 420, 320);
        await stage.Shoot("LockedContent");
        IEnumerable<AutomationPeer> Below(AutomationPeer p) => (p.GetChildren() ?? []).SelectMany(Below).Prepend(p);
        bool Heard() => Below(Peer(All<LockedBody>(locked).Single())).Any(p => p.GetName() == "Secret");
        Expect(!Heard() && !secret.IsEnabled, "what is locked can be reached");
        await Press(Part<ButtonBase>(locked, "PART_Action"));
        Same(1, asks, "the presses of the button of a lock");
        locked.IsLocked = false;
        await stage.Settle();
        Expect(await Until(Heard) && secret.IsEnabled && !TextsOf(locked).Contains("For supporters"), "what is unlocked can't be reached");
    }

    async Task Keys()
    {
        var page = new StackPanel();
        foreach (var look in Enum.GetValues<KeyLook>())
            foreach (var text in new[] { "K", "Ctrl Shift ↑↓", "Middle drag" }) page.Children.Add(new KeyCaps { Text = text, Look = look, HorizontalAlignment = HorizontalAlignment.Left, Margin = new(0, 0, 0, 4) });
        var search = new SearchField { Shortcut = "Ctrl K" };
        page.Children.Add(search);
        await stage.Open(page, 420, 560);
        await stage.Shoot("KeyCaps");
        foreach (var look in page.Children.OfType<KeyCaps>().GroupBy(k => k.Look)) Same(1, look.Select(k => Math.Round(k.ActualHeight, 1)).Distinct().Count(), $"the heights of shortcuts that look like {look.Key}");
        Same("Ctrl Shift Up Down", AutomationProperties.GetName(page.Children.OfType<KeyCaps>().ElementAt(1)), "the name of a shortcut");
        var (hint, clear) = (Part<KeyCaps>(search, "PART_Hint"), Part<ButtonBase>(search, "PART_Clear"));
        Expect(stage.Seen(hint) && !stage.Seen(clear), "an empty search field does not show its shortcut");
        search.Text = "akira";
        await stage.Settle();
        Expect(!stage.Seen(hint) && stage.Seen(clear), "a search field with text shows no button that clears it");
        await Press(clear);
        await stage.Settle();
        Expect(search.Text == "" && stage.Seen(hint), "a search field does not clear");
    }

    async Task Trees()
    {
#if WINUI
        var tree = new TreeView { SelectionMode = TreeViewSelectionMode.Single, RootNodes = { new() { Content = "Layers", IsExpanded = true, Children = { new() { Content = "Ink" }, new() { Content = "Paper" } } } } };
#else
        var tree = new TreeView { Items = { new TreeViewItem { Header = "Layers", IsExpanded = true, Items = { new TreeViewItem { Header = "Ink", IsSelected = true }, new TreeViewItem { Header = "Paper" } } } } };
#endif
        var splitter = new Splitter();
        var page = new Grid { ColumnDefinitions = { new() { Width = new(1, GridUnitType.Star), MinWidth = 80 }, new() { Width = GridLength.Auto }, new() { Width = new(1, GridUnitType.Star), MinWidth = 80 } }, Children = { tree, splitter } };
        Grid.SetColumn(splitter, 1);
        await stage.Open(page, 480, 320);
        await stage.Shoot("TreeView");
        Expect(new[] { "Layers", "Ink", "Paper" }.All(TextsOf(tree).Contains), $"a tree shows {string.Join(", ", TextsOf(tree))}");
        var rows = All<FrameworkElement>(tree).Where(e => e is TextBlock { Text: "Layers" or "Ink" }).Select(e => At(e, tree)).ToArray();
        Expect(rows.Length == 2 && rows[1].Left > rows[0].Left + 8, "what is in a folder is not set in");
        if (Peer(splitter).GetPattern(PatternInterface.Transform) is not ITransformProvider move) { stage.Fault("a splitter can't be moved without a mouse"); return; }
        var before = page.ColumnDefinitions[0].ActualWidth;
        move.Move(40, 0);
        await stage.Settle();
        Expect(Math.Abs(page.ColumnDefinitions[0].ActualWidth - before - 40) < 1.5, $"a splitter that moves by 40 makes {before:0} into {page.ColumnDefinitions[0].ActualWidth:0}");
        move.Move(5000, 0);
        await stage.Settle();
        Expect(page.ColumnDefinitions[2].ActualWidth >= 79, "a splitter makes a column smaller than it may be");
    }

    async Task Tables()
    {
        var rows = Enumerable.Range(1, 40).Select(i => new Load($"process {i}", i, i / 40.0)).ToArray();
        var hidden = new Column { Title = "Share", Binding = To("Share"), IsVisible = false };
#if WINUI
        var menu = new MenuFlyout { Items = { new MenuFlyoutItem { Text = "Stop" } } };
#else
        var menu = new ContextMenu { Items = { new MenuItem { Header = "Stop" } } };
#endif
        var table = new Table { ItemsSource = rows, RowShare = To("Share"), RowMenu = menu, Columns = { new Column { Title = "Name", Binding = To("Name"), FirstSort = SortOrder.Descending }, new Column { Title = "Memory", Binding = To("Memory"), IsNumber = true, Width = new(120), FirstSort = SortOrder.Ascending }, hidden } };
        await stage.Open(table, 560, 360);
        string Headers() => string.Join(" ", All<TableHeader>(table).Where(stage.Seen).Select(h => h.Column.Title));
        Same("Name Memory", Headers(), "the columns that show");
        var bars = All<TableShare>(table).Where(stage.Seen).ToArray();
        Expect(bars.Length > 3 && bars.Any(b => Math.Abs(b.Share - 1 / 40.0) < 1e-9), $"{bars.Length} rows show their share");
        await Press(All<TableHeader>(table).First());
        Same("process 40", ((Load)table.Items.First()!).Name, "the first row of a column that sorts from Z to A first");
        await Press(All<TableHeader>(table).ElementAt(1));
        Same(1, ((Load)table.Items.First()!).Memory, "the first row of a number that sorts from low to high first");
        hidden.IsVisible = true;
        await stage.Settle();
        Same("Name Memory Share", Headers(), "the columns after one more shows");
        await stage.Shoot("Table-share");
    }

    async Task OwnIcons()
    {
        Icons.Add("check-own", "M4 4h16v16h-16Z", "M8 8h8v8h-8Z");
        try { Icons.Add("check-own", "M4 4h16"); stage.Fault("an icon can take the name of another"); } catch (ArgumentException) { }
        try { Icons.Add("check-wrong", "M4 4 nonsense"); stage.Fault("an icon with a wrong drawing is taken"); } catch (Exception e) when (e is not InvalidOperationException) { }
        var icon = new Icon { Kind = "check-own", Size = 48, Foreground = stage.Brush("Ink"), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        await stage.Open(icon, 120, 120);
        var seen = In(await stage.Draw(icon), .5, .5);
        Expect(Near(seen, Token("Ink")), $"an icon of the app shows {seen}");
    }

    public sealed record Load(string Name, int Memory, double Share);
}
