using System;
using System.Collections.Generic;
using System.Linq;
#if AVALONIA
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Element = Avalonia.Controls.Control;
using FontWeights = Avalonia.Media.FontWeight;
#elif WINUI
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Element = Microsoft.UI.Xaml.FrameworkElement;
#else
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Element = System.Windows.FrameworkElement;
#endif

namespace Vaporsoft;

/// <summary>What a key of the title bar asks the window to do. The same names as the vs:window event of the web.</summary>
public enum VsWindowAction
{
    /// <summary>Put it away in the taskbar.</summary>
    Minimise,
    /// <summary>Fill the screen, taskbar aside.</summary>
    Maximise,
    /// <summary>Go back to the size from before.</summary>
    Restore,
    /// <summary>Close it.</summary>
    Close,
    /// <summary>Keep it on top, or stop doing so.</summary>
    Pin,
    /// <summary>Fill the whole screen, or stop doing so.</summary>
    FullScreen,
    /// <summary>Roll it up to its title bar, or open it again.</summary>
    Collapse,
    /// <summary>Take the place on the screen in <see cref="VsWindowRequest.Zone"/>.</summary>
    Snap,
}

/// <summary>A window key was pressed.</summary>
/// <param name="action">What the window should do.</param>
/// <param name="zone">For Snap: the place, in shares of the screen without the taskbar.</param>
public sealed class VsWindowRequest(VsWindowAction action, Rect? zone = null) : EventArgs
{
    /// <summary>What the window should do.</summary>
    public VsWindowAction Action { get; } = action;
    /// <summary>For <see cref="VsWindowAction.Snap"/>: the place, in shares of the screen without the taskbar.</summary>
    public Rect? Zone { get; } = zone;
}

/// <summary>What stands in a bar, in the order in which it gives way when the bar gets narrow. What comes after the pin always stays.</summary>
internal enum ChromeRole
{
    Subtitle, Account, Id, Loom, Alerts, Tool, Snap, FullScreen, Collapse, Windows, Panel, Tabs, Field, Path, Lock, Views, History, Pin,
    Menu, Brand, Title, Seal, Dots, More, Minimise, Maximise, Close,
}

/// <summary>
/// The title bar of a window. It puts each part in the place that its chrome has for it, and when the bar gets narrow
/// the parts leave in the order of <see cref="ChromeRole"/> and what they do moves under a More key. It draws and
/// reports, and never touches the window: VsChrome wires it to one.
/// </summary>
public partial class VsTitleBar
{
    /// <summary>A key of the window, or a place on the screen, was chosen.</summary>
    public event EventHandler<VsWindowRequest>? ActionRequested;

    // One thing in the bar. The box around it draws the hairlines between the cells of Plate.
    sealed class Item(ChromeRole role, Element element, Element box)
    {
        public readonly ChromeRole Role = role;
        public readonly Element Element = element, Box = box;
        public double Width;      // how wide it is, also while it is hidden
        public double Full;       // how wide the views are with their names
        public bool Hidden;
    }

    static readonly ChromeRole[] Extra = [ChromeRole.Snap, ChromeRole.Pin, ChromeRole.FullScreen, ChromeRole.Collapse];
    static readonly ChromeRole[] Trio = [ChromeRole.Minimise, ChromeRole.Maximise, ChromeRole.Close];

    // Where each chrome has its parts: from the start, in the middle of what is left, and at the end.
    sealed record Order(ChromeRole[] Start, ChromeRole[] Middle, ChromeRole[] End);
    static readonly Order
        Usual = new([ChromeRole.Dots, ChromeRole.Seal, ChromeRole.Title, ChromeRole.Brand, ChromeRole.History, ChromeRole.Subtitle, ChromeRole.Path, ChromeRole.Id, ChromeRole.Menu, ChromeRole.Tabs], [ChromeRole.Views, ChromeRole.Field],
            [ChromeRole.Tool, ChromeRole.Loom, ChromeRole.Lock, ChromeRole.Windows, ChromeRole.Alerts, ChromeRole.Account, ChromeRole.Panel, ChromeRole.More, .. Extra, .. Trio]),
        ShojiOrder = new([ChromeRole.History, ChromeRole.Brand, ChromeRole.Title, ChromeRole.Subtitle, ChromeRole.Path, ChromeRole.Id, ChromeRole.Menu, ChromeRole.Tabs], [ChromeRole.Views],
            [ChromeRole.Tool, ChromeRole.Loom, ChromeRole.Lock, ChromeRole.Field, ChromeRole.Windows, ChromeRole.Alerts, ChromeRole.Account, ChromeRole.More, .. Extra]),
        PerchOrder = new([ChromeRole.Seal, ChromeRole.History, ChromeRole.Brand, ChromeRole.Path, ChromeRole.Id, ChromeRole.Menu, ChromeRole.Tabs], [ChromeRole.Views, ChromeRole.Title],
            [ChromeRole.Field, .. Usual.End]),
        SelvedgeOrder = new([ChromeRole.History, ChromeRole.Subtitle, ChromeRole.Path, ChromeRole.Id, ChromeRole.Menu, ChromeRole.Tabs], [ChromeRole.Field],
            [ChromeRole.Tool, ChromeRole.Lock, ChromeRole.Windows, ChromeRole.More, .. Extra, .. Trio]);
    static readonly ChromeRole[] OnSpine = [ChromeRole.Brand, ChromeRole.Seal, ChromeRole.Title, ChromeRole.Views, ChromeRole.Loom, ChromeRole.Alerts, ChromeRole.Panel, ChromeRole.Account];

    internal ChromeSkin Skin { get; } = new();
    readonly List<Item> _items = [];
    readonly Dictionary<object, Element> _held = [];   // what an app put in the bar, in the element that shows it
    readonly Border _line = new(), _rule = new(), _lead = new() { BorderThickness = new Thickness(0, 0, 1, 0) };
    readonly ChromeKey _more = new() { Icon = "more" };
    readonly Dictionary<ChromeRole, ChromeKey> _keys = [];
    ChromeKey? _panel;
    VsSpine? _spine;
    WindowLook _look = WindowLook.System;
    bool _filling, _blocked;

    /// <summary>The dark column at the left of a Selvedge window. Without one its parts stay in the bar.</summary>
    internal VsSpine? Spine { get => _spine; set { if (_spine == value) return; _spine = value; if (value != null) value.Bar = this; Fill(); } }

    /// <summary>The chrome that shows: System is the one of the computer.</summary>
    internal WindowLook Shown => Look == WindowLook.System ? ChromeLook.Natural : Look;
    bool HasSpine => Shown == WindowLook.Selvedge && _spine != null;

    void Init()
    {
        Chrome.Name(_more, "More");
        _more.Click += (_, _) => Chrome.Open(Chrome.Make([.. _items.Where(i => i.Hidden).SelectMany(Entries), .. _spine?.Lost.SelectMany(p => p.Entries) ?? []]), _more);
        foreach (var (role, act) in new[] {
            (ChromeRole.Snap, VsWindowAction.Snap), (ChromeRole.Pin, VsWindowAction.Pin), (ChromeRole.FullScreen, VsWindowAction.FullScreen), (ChromeRole.Collapse, VsWindowAction.Collapse),
            (ChromeRole.Minimise, VsWindowAction.Minimise), (ChromeRole.Maximise, VsWindowAction.Maximise), (ChromeRole.Close, VsWindowAction.Close) }) _keys[role] = WindowKey(act, false);
        Tools.CollectionChanged += (_, _) => Fill();
        Loaded += (_, _) => { Dress(); Recount(); };
        Fill();
    }

    /// <summary>Asks the window for something, as a key does.</summary>
    public void Request(VsWindowAction action, Rect? zone = null)
    {
        if (action == VsWindowAction.Maximise && IsMaximised) action = VsWindowAction.Restore;
        ActionRequested?.Invoke(this, new(action, zone));
        Run(action, zone);
    }

    partial void Run(VsWindowAction action, Rect? zone);
    // Before the bar is measured for the first time, when the template around it stands. WPF finds its window there.
    partial void Join();

    ChromeKey WindowKey(VsWindowAction act, bool light)
    {
        var key = new ChromeKey { Act = act, Light = light };
        key.Click += (_, _) => { if (act == VsWindowAction.Snap) Chrome.Open(Chrome.Make(Places), key); else Request(act); };
        return key;
    }

    /// <summary>The places on the screen, as the web has them.</summary>
    IReadOnlyList<ChromeEntry> Places =>
    [
        Place("Left half", 0, 0, 0.5, 1), Place("Right half", 0.5, 0, 0.5, 1), Place("Left two thirds", 0, 0, 2 / 3.0, 1), Place("Right third", 2 / 3.0, 0, 1 / 3.0, 1),
        Place("Left third", 0, 0, 1 / 3.0, 1), Place("Middle third", 1 / 3.0, 0, 1 / 3.0, 1), Place("Top right", 0.5, 0, 0.5, 0.5), Place("Bottom right", 0.5, 0.5, 0.5, 0.5),
    ];
    ChromeEntry Place(string name, double x, double y, double w, double h) { var zone = new Rect(x, y, w, h); return new(null, name, () => Request(VsWindowAction.Snap, zone), zone); }

    static IEnumerable<ChromeEntry> Entries(Item item) => (item.Element as IChromePart)?.Entries ?? Chrome.EntriesOf(item.Element);

    // ---------- state ----------

    /// <summary>A property changed. What only changes colours or a glyph does not build the bar again.</summary>
    void Refresh(string property)
    {
        if (property is nameof(IsActive)) { Dress(); Recount(); return; }
        if (property is nameof(IsMaximised) or nameof(IsFullScreen) or nameof(IsPinned) or nameof(IsCollapsed)) Glyphs();
        if (property is nameof(IsMaximised) or nameof(IsPinned)) return;
        if (property is nameof(IsSidebarOpen) && _panel != null) Chrome.Set(_panel, ChromeKey.IsOnProperty, IsSidebarOpen);
        if (property is nameof(IsSidebarOpen) or nameof(SidebarWidth)) { InvalidateMeasure(); return; }
        Fill();
    }

    void Glyphs()
    {
        foreach (var key in _items.Select(i => i.Element).OfType<ChromeKey>())
        {
            (key.Glyph, var name) = key.Act switch
            {
                VsWindowAction.Minimise => (ChromeKey.Minimise, "Minimise"),
                VsWindowAction.Maximise => IsMaximised ? (ChromeKey.Restore, "Restore") : (ChromeKey.Maximise, "Maximise"),
                VsWindowAction.Close => (ChromeKey.Close, "Close"),
                VsWindowAction.Pin => (ChromeKey.Pin, IsPinned ? "Stop keeping on top" : "Keep on top"),
                VsWindowAction.FullScreen => IsFullScreen ? (ChromeKey.ExitFullScreen, "Exit full screen") : (ChromeKey.FullScreen, "Full screen"),
                VsWindowAction.Collapse => IsCollapsed ? (ChromeKey.Expand, "Expand") : (ChromeKey.Collapse, "Collapse"),
                VsWindowAction.Snap => (ChromeKey.Snap, "Snap layouts"),
                _ => (key.Glyph, ""),
            };
            if (name.Length == 0) continue;
            Chrome.Name(key, name);
            if (key.Act == VsWindowAction.Pin) Chrome.Set(key, ChromeKey.IsOnProperty, IsPinned);
        }
    }

    void Recount() { foreach (var list in Tools.OfType<WindowList>()) list.Recount(); }

    /// <summary>The colours of the chrome, in the theme around the bar.</summary>
    internal void Dress()
    {
        var look = ChromeLook.For(Shown);
        Skin.Dress(look, IsActive, token => Chrome.Token(this, token));
        Background = Skin[Hue.Bar];
        _line.Background = Skin[Hue.BarLine];
        _rule.Background = Skin[Hue.Rule];
        _lead.Background = IsActive ? Skin[Hue.Field] : null;
        _lead.BorderBrush = Skin[Hue.Hair];
        _spine?.Dress(IsActive);
        Dressed?.Invoke();
    }

    /// <summary>The colours changed, for the frame around the bar.</summary>
    internal event Action? Dressed;

    // ---------- what stands in the bar ----------

    static ChromeRole RoleOf(object part) => part switch
    {
        AppMenu => ChromeRole.Brand, HistoryKeys => ChromeRole.History, PathBar => ChromeRole.Path, PlateId => ChromeRole.Id, ChromeTabs => ChromeRole.Tabs, ViewSwitcher => ChromeRole.Views,
        CommandField => ChromeRole.Field, LoomProgress => ChromeRole.Loom, LockSwitch => ChromeRole.Lock, WindowList => ChromeRole.Windows, AlertKey => ChromeRole.Alerts, AccountKey => ChromeRole.Account,
        _ => ChromeRole.Tool,
    };

    /// <summary>Builds the bar: every part that is on, in the order of the chrome.</summary>
    internal void Fill()
    {
        if (_filling) return;
        _filling = true;
        try
        {
            if (_look != Shown) { _look = Shown; Dress(); }
            var look = ChromeLook.For(Shown);
            foreach (var item in _items) Chrome.Empty(item.Box);
            _items.Clear();
            Children.Clear();
            _spine?.Clear();
            foreach (var gone in _held.Keys.Where(k => k != Menu && k != Center && !Tools.Contains(k)).ToArray()) { Chrome.Release(_held[gone]); _held.Remove(gone); }

            var parts = new List<(ChromeRole Role, Element Element)>();
            foreach (var tool in Tools) if (tool != null) parts.Add((RoleOf(tool), Held(tool)));
            if (Menu != null) parts.Add((ChromeRole.Menu, Held(Menu)));
            if (Center != null) parts.Add((ChromeRole.Field, Held(Center)));
            bool Has(ChromeRole role) => parts.Any(p => p.Role == role);

            if (Shown == WindowLook.Tool) parts.Add((ChromeRole.Dots, Chrome.Dots(Skin[Hue.Mute])));
            foreach (var switcher in Tools.OfType<ViewSwitcher>()) switcher.Tight = false; // measured with their names first
            foreach (var menu in Tools.OfType<AppMenu>()) (menu.AppName, menu.AppMark) = (Title, Mark);
            var skin = HasSpine ? _spine!.Skin : Skin;
            var stacked = Shown is WindowLook.Shoji or WindowLook.Perch && !Has(ChromeRole.Brand);
            if (!Has(ChromeRole.Brand) && !string.IsNullOrEmpty(Mark) && Shown is not (WindowLook.Shoji or WindowLook.Tool)) parts.Add((ChromeRole.Seal, ChromeKey.Seal(Mark!, skin)));
            if (HasSpine) parts.Add((ChromeRole.Title, new SpineName(Title ?? "", skin)));
            else if (!Has(ChromeRole.Brand) && !(Shown == WindowLook.Perch && Has(ChromeRole.Views)) && !string.IsNullOrEmpty(Title)) parts.Add((ChromeRole.Title, stacked ? Stack(look) : First(look)));
            if (!stacked && !string.IsNullOrEmpty(Subtitle) && !Has(ChromeRole.Path) && Shown != WindowLook.Perch) parts.Add((ChromeRole.Subtitle, HasSpine ? Document() : Second()));
            if (ShowPanelKey && SidebarWidth > 0) parts.Add((ChromeRole.Panel, PanelKey()));
            parts.Add((ChromeRole.More, _more));
            if (ShowSnap) Key(ChromeRole.Snap);
            if (ShowPin) Key(ChromeRole.Pin);
            if (ShowFullScreen) Key(ChromeRole.FullScreen);
            if (ShowCollapse || Shown == WindowLook.Tool) Key(ChromeRole.Collapse);
            if (ShowMinimise && Shown != WindowLook.Tool) Key(ChromeRole.Minimise);
            if (ShowMaximise && Shown != WindowLook.Tool && !IsFullScreen) Key(ChromeRole.Maximise);
            if (ShowClose) Key(ChromeRole.Close);
            void Key(ChromeRole role) => parts.Add((role, _keys[role].Light == IsLight(role) ? _keys[role] : _keys[role] = WindowKey(_keys[role].Act!.Value, IsLight(role))));

            Children.Add(_lead);
            foreach (var (role, element) in parts)
            {
                if (HasSpine && OnSpine.Contains(role)) { _spine!.Take(role, element); continue; }
                var item = new Item(role, element, Boxed(role, element, look));
                _items.Add(item);
                Children.Add(item.Box);
                (element as IChromePart)?.Wear(Skin);
            }
            Children.Add(_line);
            Children.Add(_rule);
            Chrome.Show(_more, true);
            Glyphs();
            if (_blocked) Hold(true);
        }
        finally { _filling = false; }
        _spine?.InvalidateMeasure();
        InvalidateMeasure();
        Filled?.Invoke();
    }

    /// <summary>The parts changed place, for who marks where the pointer may press.</summary>
    internal event Action? Filled;

    bool IsLight(ChromeRole role) => Shown == WindowLook.Shoji && Trio.Contains(role);

    // An app's own control stays in one element, however often the bar is built again.
    Element Held(object part)
    {
        if (!_held.TryGetValue(part, out var held)) _held[part] = held = Chrome.Hold(part);
        if (part is not IChromePart) Chrome.Shade(held, ChromeLook.For(Shown).Dark);
        return held;
    }

    ChromeKey PanelKey()
    {
        if (_panel == null)
        {
            _panel = new ChromeKey { Icon = "panel-left" };
            Chrome.Name(_panel, "Side panel");
            _panel.Click += (_, _) => Chrome.Set(this, IsSidebarOpenProperty, !IsSidebarOpen);
        }
        _panel.Bare = Shown == WindowLook.Shoji;
        Chrome.Set(_panel, ChromeKey.IsOnProperty, IsSidebarOpen);
        return _panel;
    }

    TextBlock First(ChromeLook look)
    {
        var name = Chrome.Text(look.Capitals ? Title!.ToUpperInvariant() : Title!, look.TitleFont, look.TitleSize, look.TitleTrack, look.TitleFont switch { "Heading" => FontWeights.SemiBold, "Mono" => FontWeights.Medium, _ => FontWeights.Normal });
        name.Foreground = Skin[look == ChromeLook.Tool ? Hue.Ink : Hue.Strong];
        return name;
    }

    TextBlock Second()
    {
        var text = Chrome.Text(Subtitle!, "Mono", 11, 0, FontWeights.Normal);
        text.Foreground = Skin[Hue.Mute];
        return text;
    }

    // The title over the subtitle, in the tall bars.
    StackPanel Stack(ChromeLook look)
    {
        var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        stack.Children.Add(First(look));
        if (!string.IsNullOrEmpty(Subtitle)) { var second = Second(); second.Margin = new Thickness(0, 3, 0, 0); stack.Children.Add(second); }
        if (look == ChromeLook.Perch) foreach (var text in stack.Children.OfType<TextBlock>()) text.HorizontalAlignment = HorizontalAlignment.Center;
        return stack;
    }

    // The document, in a window whose name stands on the spine.
    StackPanel Document()
    {
        var line = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var label = Chrome.Text("DOC", "Mono", 9.5, 0.14, FontWeights.Medium);
        label.Foreground = Skin[Hue.Mute];
        var name = Chrome.Text(Subtitle!, "Mono", 12, 0, FontWeights.Medium);
        (name.Foreground, name.Margin) = (Skin[Hue.Strong], new Thickness(9, 0, 0, 0));
        line.Children.Add(label);
        line.Children.Add(name);
        return line;
    }

    // Plate and Selvedge give a part the height of the bar, and Plate a hairline beside it.
    Border Boxed(ChromeRole role, Element element, ChromeLook look)
    {
        var box = Chrome.Box();
        box.BorderBrush = Skin[Hue.Hair];
        if (look.Cells)
        {
            if (role is ChromeRole.Brand or ChromeRole.History or ChromeRole.Path or ChromeRole.Menu) box.BorderThickness = new Thickness(0, 0, 1, 0);
            if (role is ChromeRole.Loom or ChromeRole.Lock or ChromeRole.Windows or ChromeRole.Alerts or ChromeRole.Account or ChromeRole.Panel or ChromeRole.More) box.BorderThickness = new Thickness(1, 0, 0, 0);
            if (role == ChromeRole.Views) box.BorderThickness = new Thickness(1, 0, 1, 0);
        }
        var flat = look.Cells || look == ChromeLook.Selvedge;
        var side = !flat ? role switch { ChromeRole.Title when look == ChromeLook.Perch => 12, ChromeRole.Seal when look == ChromeLook.Perch => 4, _ => 0.0 }
            : role switch { ChromeRole.Title or ChromeRole.Id => 12, ChromeRole.Subtitle => !look.Cells ? 14 : Tools.OfType<AppMenu>().Any() ? 12 : 0, ChromeRole.Loom or ChromeRole.Path => 6, ChromeRole.Field => 10, _ => 0 };
        box.Padding = new Thickness(side, 0, role == ChromeRole.Subtitle && look.Cells ? 12 : side, 0);
        if (look == ChromeLook.Perch && role == ChromeRole.Title)
        {
            // The carmine line under the title, as under the page you are on.
            var both = new Grid();
            both.Children.Add(element);
            both.Children.Add(new Border { Height = 2, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(-12, 0, -12, 0), Background = Skin[Hue.Accent] });
            element = both;
        }
        box.Child = element;
        Chrome.Take(box, role is not (ChromeRole.Title or ChromeRole.Subtitle or ChromeRole.Seal or ChromeRole.Dots or ChromeRole.Id or ChromeRole.Loom));
        return box;
    }

    /// <summary>What takes clicks itself; the rest of the bar moves the window.</summary>
    internal IEnumerable<(ChromeRole Role, Element Element)> Pressable =>
        _items.Where(i => !i.Hidden && i.Role is not (ChromeRole.Title or ChromeRole.Subtitle or ChromeRole.Seal or ChromeRole.Dots or ChromeRole.Id or ChromeRole.Loom)).Select(i => (i.Role, i.Box));
    internal ChromeKey? KeyOf(ChromeRole role) => _items.FirstOrDefault(i => i.Role == role)?.Element as ChromeKey;

    /// <summary>A dialog lies over the page: the bar moves and closes the window, and nothing else.</summary>
    internal void Hold(bool on)
    {
        _blocked = on;
        foreach (var item in _items.Where(i => i.Role <= ChromeRole.Brand && i.Element is not ChromeKey { Act: not null })) Chrome.Enable(item.Box, !on);
        _spine?.Hold(on);
    }

    // ---------- where it stands ----------

    double Lead => Shown != WindowLook.Shoji ? 0 : SidebarWidth > 0 && IsSidebarOpen && !IsCollapsed ? SidebarWidth : 14 + Trio.Sum(r => WidthOf(r)) + (WidthOf(ChromeRole.Panel) is > 0 and var w ? 12 + w : 0) + 12;
    double WidthOf(ChromeRole role) => _items.FirstOrDefault(i => i.Role == role)?.Width ?? 0;

    static IEnumerable<Item> InOrder(IEnumerable<Item> items, ChromeRole[] order) => items.Where(i => order.Contains(i.Role)).OrderBy(i => Array.IndexOf(order, i.Role));
    Order OrderOf => Shown switch { WindowLook.Shoji => ShojiOrder, WindowLook.Perch => PerchOrder, WindowLook.Selvedge when HasSpine => SelvedgeOrder, _ => Usual };

    // The space before an item: none between cells, and little between the keys of the window.
    double GapBefore(Item item, Item? last, ChromeLook look)
    {
        if (last == null) return 0;
        var window = item.Role is ChromeRole.Snap or ChromeRole.Pin or ChromeRole.FullScreen or ChromeRole.Collapse or ChromeRole.Minimise or ChromeRole.Maximise or ChromeRole.Close;
        var before = last.Role is ChromeRole.Snap or ChromeRole.Pin or ChromeRole.FullScreen or ChromeRole.Collapse or ChromeRole.Minimise or ChromeRole.Maximise or ChromeRole.Close;
        return window && before ? look.CaptionGap : look == ChromeLook.Shoji && last.Role is ChromeRole.Windows or ChromeRole.Alerts && item.Role is ChromeRole.Alerts or ChromeRole.Account ? 0 : look.Gap;
    }

    double Long(IEnumerable<Item> items, ChromeLook look)
    {
        double sum = 0;
        Item? last = null;
        foreach (var item in items) { sum += GapBefore(item, last, look) + item.Width; last = item; }
        return sum;
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        Join();
        var look = ChromeLook.For(Shown);
        var room = availableSize.Width;
        var endless = new Size(double.PositiveInfinity, look.Height);
        void Size_(Item item)
        {
            if (!item.Hidden) { item.Box.Measure(endless); item.Width = Chrome.Shows(item.Element) ? item.Box.DesiredSize.Width : 0; }
        }
        foreach (var item in _items) Size_(item);
        _lead.Measure(new(0, look.Height));
        _line.Measure(new(0, 1));
        _rule.Measure(new(0, 2));

        // First everything that is hidden comes back, by what it was wide. Then the views lose their names, and then
        // the parts leave one by one until the rest fits.
        var pages = _items.FirstOrDefault(i => i.Role == ChromeRole.Views);
        var views = pages?.Element as ViewSwitcher;
        var tight = 0.0;
        if (views is { Tight: true }) (tight, pages!.Width) = (pages.Width, pages.Full);
        else if (views != null) pages!.Full = pages.Width;
        var hidden = new HashSet<Item>();
        var more = _items.FirstOrDefault(i => i.Role == ChromeRole.More);
        bool Needed() => hidden.Any(h => Entries(h).Any()) || (HasSpine && _spine!.Lost.Any(p => p.Entries.Any()));
        double Wide()
        {
            var bar = _items.Where(i => i.Width > 0 && !hidden.Contains(i) && !IsLead(i) && (i != more || Needed())).ToList();
            var order = OrderOf;
            var zones = new[] { order.Start, order.Middle, order.End }.Select(z => Long(InOrder(bar, z), look)).Where(w => w > 0).ToList();
            return look.Before + Lead + zones.Sum() + Math.Max(0, zones.Count - 1) * Math.Max(8, look.Gap) + look.After;
        }
        if (views != null)
        {
            var small = Wide() > room + 0.5;
            if (small == views.Tight) pages!.Width = small ? tight : pages.Full;
            else { views.Tight = small; pages!.Box.InvalidateMeasure(); Size_(pages); }
        }
        foreach (var item in _items.Where(i => i.Role <= ChromeRole.Pin).OrderBy(i => i.Role))
        {
            if (Wide() <= room + 0.5) break;
            if (item.Width > 0 && !IsLead(item)) hidden.Add(item);
        }
        foreach (var item in _items)
        {
            var hide = hidden.Contains(item) || item == more && !Needed();
            if (item.Hidden == hide) continue;
            item.Hidden = hide;
            Chrome.Show(item.Box, !hide);
            if (!hide) Size_(item);
        }
        return new(double.IsInfinity(room) ? Wide() : room, look.Height);
    }

    bool IsLead(Item item) => Shown == WindowLook.Shoji && (Trio.Contains(item.Role) || item.Role == ChromeRole.Panel);

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var look = ChromeLook.For(Shown);
        var (width, height) = (finalSize.Width, finalSize.Height);
        var shown = _items.Where(i => !i.Hidden && i.Width > 0).ToList();
        var lead = Lead;
        var open = lead > 0 && SidebarWidth > 0 && IsSidebarOpen && !IsCollapsed;
        _lead.Arrange(new(0, 0, open ? lead : 0, height));
        if (lead > 0)
        {
            double x = 14;
            foreach (var item in InOrder(shown, [ChromeRole.Close, ChromeRole.Minimise, ChromeRole.Maximise])) { item.Box.Arrange(new(x, 0, item.Width, height)); x += item.Width; }
            if (shown.FirstOrDefault(i => i.Role == ChromeRole.Panel) is { } panel) panel.Box.Arrange(new(open ? lead - 10 - panel.Width : x + 12, 0, panel.Width, height));
        }
        var bar = shown.Where(i => !IsLead(i)).ToList();
        var order = OrderOf;
        var inner = height - (look.Use.TryGetValue(Hue.BarLine, out var line) && line.Length == 0 ? 0 : 1);
        double Lay(IEnumerable<Item> items, double from)
        {
            Item? last = null;
            foreach (var item in items) { from += GapBefore(item, last, look); item.Box.Arrange(new(from, 0, item.Width, inner)); from += item.Width; last = item; }
            return from;
        }
        var left = Lay(InOrder(bar, order.Start), look.Before + lead + (lead > 0 ? look.Gap : 0));
        var end = InOrder(bar, order.End).ToList();
        var right = width - look.After - Long(end, look);
        Lay(end, right);
        var middle = InOrder(bar, order.Middle).ToList();
        if (middle.Count > 0) { var wide = Long(middle, look); Lay(middle, Math.Max(left, Math.Round(left + (right - left - wide) / 2))); }
        _line.Arrange(new(lead > 0 && open ? lead : 0, height - 1, Math.Max(0, width - (open ? lead : 0)), 1));
        _rule.Arrange(new(0, 0, width, look == ChromeLook.Tool ? 1 : 2));
        Placed?.Invoke();
        return finalSize;
    }

    /// <summary>The parts have their places.</summary>
    internal event Action? Placed;
}

/// <summary>The dark column at the left of a Selvedge window: the mark, the name, the pages and the work under way. The window styles place it, and its bar fills it.</summary>
public sealed partial class VsSpine : Panel
{
    readonly List<(ChromeRole Role, Element Element)> _parts = [];
    readonly Border _edge = new();
    internal ChromeSkin Skin { get; } = new();
    internal VsTitleBar? Bar { get; set; }

    /// <summary>Makes an empty one.</summary>
    public VsSpine()
    {
        Chrome.Show(this, false);
        Dress(true);
        Loaded += (_, _) => Dress(Bar?.IsActive ?? true);
    }

    internal void Dress(bool active)
    {
        Skin.Dress(ChromeLook.Spine, active, token => Chrome.Token(this, token));
        Background = Skin[Hue.Bar];
        _edge.Background = Skin[Hue.Accent];
    }

    internal void Clear() { Children.Clear(); _parts.Clear(); Children.Add(_edge); Chrome.Show(this, false); }

    internal void Take(ChromeRole role, Element element)
    {
        _parts.Add((role, element));
        Children.Insert(Children.Count - 1, element); // the carmine edge lies over them
        (element as IChromePart)?.Wear(Skin);
        Chrome.Take(element, element is IChromePart and not LoomProgress);
        Chrome.Show(this, true);
    }

    internal void Hold(bool on) { foreach (var (_, element) in _parts) if (element is ChromeKey or ChromeGroup) Chrome.Enable(element, !on); }

    /// <summary>What takes clicks itself.</summary>
    internal IEnumerable<Element> Pressable => _parts.Where(p => p.Element is ChromeKey or ChromeGroup).Select(p => p.Element);

    bool Low => Bar?.IsCollapsed == true;

    /// <summary>The parts for which the window is too low. What they do is under the More key of the bar.</summary>
    internal IReadOnlyList<IChromePart> Lost { get; private set; } = [];

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        var wide = ChromeLook.Spine.Wide;
        double high = 6;
        foreach (var (_, element) in _parts) { element.Measure(new(wide, double.PositiveInfinity)); high += element.DesiredSize.Height; }
        _edge.Measure(new(4, 0));
        return new(wide, Low ? 0 : double.IsInfinity(availableSize.Height) ? high : 0);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var (width, height) = (finalSize.Width, finalSize.Height);
        _edge.Arrange(new(0, 0, 4, height));
        double top = 0, bottom = height - 6;
        var lost = new List<IChromePart>();
        ChromeRole[] down = [ChromeRole.Seal, ChromeRole.Brand, ChromeRole.Title, ChromeRole.Views], up = [ChromeRole.Account, ChromeRole.Panel, ChromeRole.Alerts, ChromeRole.Loom];
        var need = _parts.Where(p => p.Role != ChromeRole.Title).Sum(p => p.Element.DesiredSize.Height) + 6;
        foreach (var role in down)
            foreach (var (_, element) in _parts.Where(p => p.Role == role))
            {
                var high = element.DesiredSize.Height;
                // The name hides as a whole when there is no room for it, and a rolled up window shows only the mark.
                var fits = role == ChromeRole.Title ? need + high <= height : !Low || role is ChromeRole.Seal or ChromeRole.Brand;
                element.Arrange(new(0, fits ? top : -10000, width, high));
                if (fits) top += high;
                else if (element is IChromePart part) lost.Add(part);
            }
        foreach (var role in up)
            foreach (var (_, element) in _parts.Where(p => p.Role == role))
            {
                var high = element.DesiredSize.Height;
                var fits = !Low && bottom - high >= top;
                if (fits) bottom -= high;
                else if (element is IChromePart part) lost.Add(part);
                element.Arrange(new(0, fits ? bottom : -10000, width, high));
            }
        if (!lost.SequenceEqual(Lost)) { Lost = lost; Bar?.InvalidateMeasure(); }
        return finalSize;
    }
}

/// <summary>The name of the app, down the spine.</summary>
internal sealed partial class SpineName : Panel
{
    readonly TextBlock _text;

    public SpineName(string name, ChromeSkin skin)
    {
        var look = ChromeLook.Spine;
        _text = Chrome.Text(name.ToUpperInvariant(), look.TitleFont, look.TitleSize, look.TitleTrack, FontWeights.Normal);
        _text.Foreground = skin[Hue.Strong];
        _text.RenderTransform = new RotateTransform { Angle = 90 };
        Chrome.TurnRoundCorner(_text);
        Children.Add(_text);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        _text.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        return new(ChromeLook.Spine.Wide, _text.DesiredSize.Width + 20);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        // A quarter turn round its top left corner brings it to the left of that corner.
        var size = _text.DesiredSize;
        _text.Arrange(new(Math.Round((finalSize.Width + 3 + size.Height) / 2), 6, size.Width, size.Height));
        return finalSize;
    }
}
