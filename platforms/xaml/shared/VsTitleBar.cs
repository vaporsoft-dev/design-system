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
using FontWeight = Windows.UI.Text.FontWeight;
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

/// <summary>
/// The title bar of a window, and the one place that knows its parts and its state. It gives each part to the row or the
/// column that the window has for it: its own, and those of the <see cref="VsWindowStage"/> around it. What does not fit
/// moves under a More key. It draws and reports, and never touches the window: VsChrome wires it to one.
/// </summary>
public partial class VsTitleBar
{
    /// <summary>A key of the window, or a place on the screen, was chosen.</summary>
    public event EventHandler<VsWindowRequest>? ActionRequested;

    static readonly ChromeRole[] Extra = [ChromeRole.Snap, ChromeRole.Pin, ChromeRole.FullScreen, ChromeRole.Collapse];

    internal ChromeSkin Skin { get; } = new();
    readonly ChromeStrip _strip = new();
    readonly Dictionary<object, Element> _held = [];   // what an app put in the bar, in the element that shows it
    readonly ChromeKey _more = new() { Icon = "more" };
    readonly Dictionary<ChromeRole, ChromeKey> _keys = [];
    ChromeKey? _panel;
    Element? _heading;       // in the bar: Section shows it when the big one is folded away
    TextBlock? _number, _page; // over the big heading
    VsWindowStage? _stage;
    WindowLook _look = WindowLook.System;
    bool _filling, _blocked;

    /// <summary>What stands round the bar. Without it every part stands in the bar.</summary>
    internal VsWindowStage? Stage { get => _stage; set { if (_stage == value) return; _stage = value; Fill(); } }

    /// <summary>The window that shows: System is the one of the computer.</summary>
    internal WindowLook Shown => Look == WindowLook.System ? ChromeLook.Natural : Look;
    internal ChromeStrip Row => _strip;
    IEnumerable<ChromeStrip> Strips => _stage == null ? [_strip] : [_strip, .. _stage.Strips];

    void Init()
    {
        Chrome.Name(_more, "More");
        _more.Click += (_, _) => Chrome.Open(Chrome.Make([.. Away.SelectMany(ChromeStrip.EntriesOf)]), _more);
        foreach (var act in new[] { VsWindowAction.Snap, VsWindowAction.Pin, VsWindowAction.FullScreen, VsWindowAction.Collapse, VsWindowAction.Minimise, VsWindowAction.Maximise, VsWindowAction.Close })
            _keys[Enum.Parse<ChromeRole>(act.ToString())] = WindowKey(act);
        Children.Add(_strip);
        _strip.Losing = Lose;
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

    ChromeKey WindowKey(VsWindowAction act)
    {
        var key = new ChromeKey { Act = act };
        key.Click += (_, _) => { if (act == VsWindowAction.Snap) Chrome.Open(Chrome.Make(Places), key); else Request(act); };
        return key;
    }

    /// <summary>The places on the screen, as the web has them.</summary>
    ChromeEntry[] Places =>
    [
        Place("Left half", 0, 0, 0.5, 1), Place("Right half", 0.5, 0, 0.5, 1), Place("Left two thirds", 0, 0, 2 / 3.0, 1), Place("Right third", 2 / 3.0, 0, 1 / 3.0, 1),
        Place("Left third", 0, 0, 1 / 3.0, 1), Place("Middle third", 1 / 3.0, 0, 1 / 3.0, 1), Place("Top right", 0.5, 0, 0.5, 0.5), Place("Bottom right", 0.5, 0.5, 0.5, 0.5),
    ];
    ChromeEntry Place(string name, double x, double y, double w, double h) { var zone = new Rect(x, y, w, h); return new(null, name, () => Request(VsWindowAction.Snap, zone), zone); }

    // ---------- state ----------

    /// <summary>A property changed. What only changes colours or a glyph does not build the bar again.</summary>
    void Refresh(string property)
    {
        if (property is nameof(IsActive)) { Dress(); Recount(); return; }
        if (property is nameof(IsMaximised) or nameof(IsFullScreen) or nameof(IsPinned) or nameof(IsCollapsed)) Glyphs();
        if (property is nameof(IsMaximised) or nameof(IsPinned)) return;
        if (property is nameof(IsSidebarOpen) or nameof(SidebarWidth) or nameof(IsCollapsed)) _stage?.InvalidateMeasure();
        if (property is nameof(SidebarWidth)) return;
        Fill();
    }

    void Glyphs()
    {
        foreach (var key in _keys.Values)
        {
            (key.Glyph, var name) = key.Act switch
            {
                VsWindowAction.Minimise => (ChromeKey.Minimise, "Minimise"),
                VsWindowAction.Maximise => IsMaximised ? (ChromeKey.Restore, "Restore") : (ChromeKey.Maximise, "Maximise"),
                VsWindowAction.Pin => (ChromeKey.Pin, IsPinned ? "Stop keeping on top" : "Keep on top"),
                VsWindowAction.FullScreen => IsFullScreen ? (ChromeKey.ExitFullScreen, "Exit full screen") : (ChromeKey.FullScreen, "Full screen"),
                VsWindowAction.Collapse => IsCollapsed ? (ChromeKey.Expand, "Expand") : (ChromeKey.Collapse, "Collapse"),
                VsWindowAction.Snap => (ChromeKey.Snap, "Snap layouts"),
                _ => (ChromeKey.Close, "Close"),
            };
            Chrome.Name(key, name);
            if (key.Act == VsWindowAction.Pin) Chrome.Set(key, ChromeKey.IsOnProperty, IsPinned);
        }
    }

    void Recount() { foreach (var list in Tools.OfType<WindowList>()) list.Recount(); }

    /// <summary>The colours of the window, in the theme around the bar.</summary>
    internal void Dress()
    {
        Skin.Dress(ChromeLook.For(Shown), IsActive, token => Chrome.Token(this, token));
        Background = Skin[_strip.Plan.Ground == Hue.None ? Skin.Look.Ground : _strip.Plan.Ground];
        Dressed?.Invoke();
    }

    /// <summary>The colours changed, for the frame around the bar.</summary>
    internal event Action? Dressed;

    // ---------- what stands where ----------

    static ChromeRole RoleOf(object part) => part switch
    {
        AppMenu => ChromeRole.App, HistoryKeys => ChromeRole.History, PathBar => ChromeRole.Path, DocumentId => ChromeRole.Id, ChromeTabs => ChromeRole.Files, ViewSwitcher => ChromeRole.Pages,
        CommandField => ChromeRole.Field, LoomProgress => ChromeRole.Loom, LockSwitch => ChromeRole.Lock, WindowList => ChromeRole.Windows, AlertKey => ChromeRole.Alerts, AccountKey => ChromeRole.Account,
        _ => ChromeRole.Tool,
    };

    /// <summary>Gives every part that is on to its row or column, in the order that the window has for them.</summary>
    internal void Fill()
    {
        if (_filling) return;
        _filling = true;
        try
        {
            if (_look != Shown) { _look = Shown; Dress(); }
            var look = Skin.Look;
            foreach (var strip in Strips) strip.Clear();
            foreach (var gone in _held.Keys.Where(k => k != Menu && k != Center && !Tools.Contains(k)).ToArray()) { Chrome.Release(_held[gone]); _held.Remove(gone); }

            var parts = new List<(ChromeRole Role, Element Element)>();
            foreach (var tool in Tools) if (tool != null) parts.Add((RoleOf(tool), Held(tool)));
            if (Menu != null) parts.Add((ChromeRole.Menu, Held(Menu)));
            if (Center != null) parts.Add((ChromeRole.Field, Held(Center)));
            bool Has(ChromeRole role) => parts.Any(p => p.Role == role);
            foreach (var menu in Tools.OfType<AppMenu>()) menu.AppName = Title;
            foreach (var pages in Tools.OfType<ViewSwitcher>()) pages.Moved = Turn;

            var plans = _stage?.Plans(look) ?? [Alone(look)];
            var placed = plans.SelectMany(p => p.Slots).Select(s => s.Role).ToHashSet();
            if (string.IsNullOrEmpty(Title) || Has(ChromeRole.App) || Has(ChromeRole.Path) && look.Window is WindowLook.Bench or WindowLook.Lines) placed.Remove(ChromeRole.Name);
            if (string.IsNullOrEmpty(Subtitle) || Has(ChromeRole.Path)) placed.Remove(ChromeRole.Note);

            IEnumerable<(Slot, Element?)> Of(RowPlan plan, Slot slot)
            {
                switch (slot.Role)
                {
                    case ChromeRole.Space or ChromeRole.Split or ChromeRole.Label: return [(slot, slot.Role == ChromeRole.Label ? Label(slot.Text!) : null)];
                    case ChromeRole.Rest: return parts.Where(p => !placed.Contains(p.Role)).Select(p => (new Slot(p.Role, p.Role == ChromeRole.Field ? KeyForm.Field : KeyForm.Plain), (Element?)p.Element));
                    case ChromeRole.More: return [(slot, _more)];
                    case ChromeRole.Extra: return Extra.Where(IsOn).Select(r => (new Slot(r), (Element?)_keys[r]));
                    case ChromeRole.Minimise or ChromeRole.Maximise or ChromeRole.Close: return IsOn(slot.Role) ? [(slot, _keys[slot.Role])] : [];
                    case ChromeRole.Name: return placed.Contains(slot.Role) ? [(slot, ChromeKey.Wordmark(Title!, Skin))] : [];
                    case ChromeRole.Note: return placed.Contains(slot.Role) ? [(slot, Small(Subtitle!))] : [];
                    case ChromeRole.Order: return [(slot, Write((1 + (_stage?.Panes ?? 0)).ToString(System.Globalization.CultureInfo.InvariantCulture), "Mono", 12, 0, FontWeights.Medium, Hue.On))];
                    case ChromeRole.Tag: return [(slot, NameTag())];
                    case ChromeRole.Panel: return ShowPanelKey && (_stage?.HasSide ?? SidebarWidth > 0) ? [(slot, PanelKey())] : [];
                    case ChromeRole.Heading: return Subtitle is { Length: > 0 } || Title is { Length: > 0 } ? [(slot, plan.Spot == Spot.Head ? Heading() : _heading = HeadingInBar(look))] : [];
                    case ChromeRole.Status or ChromeRole.Sidebar: return _stage?.Holds(slot.Role) == true ? [(slot, null)] : [];
                    default: return parts.Where(p => p.Role == slot.Role).Select(p => (slot, (Element?)p.Element));
                }
            }

            Glyphs();
            (_heading, _number, _page) = (null, null, null);
            foreach (var plan in plans)
            {
                var strip = plan.Spot == Spot.Bar ? _strip : _stage!.At(plan.Spot);
                var slots = plan.Slots.SelectMany(s => Of(plan, s)).ToList();
                // A sidebar of the app takes all the room of a column.
                if (plan.Upright && slots.Any(s => s.Item1.Role == ChromeRole.Sidebar)) slots.RemoveAll(s => s.Item1.Role == ChromeRole.Space);
                strip.Losing = Lose;
                strip.Fill(plan, Skin, slots, _stage?.IsTight(plan) ?? false);
            }
            Dress();
            Turn();
            FoldHeading();
            Lose();
            if (_blocked) Hold(true);
        }
        finally { _filling = false; }
        _stage?.InvalidateMeasure();
        InvalidateMeasure();
    }

    // A bar by itself: the keys of the window stand in it, also where the window has them in its side panel.
    static RowPlan Alone(ChromeLook look)
    {
        var plans = look.Strips(false);
        var bar = plans.First(p => p.Spot == Spot.Bar);
        return plans.FirstOrDefault(p => p.Spot == Spot.Lead) is { } lead
            ? new RowPlan(Spot.Bar, [.. lead.Slots.Where(s => s.Role != ChromeRole.Space), .. bar.Slots]) { Size = bar.Size, Before = bar.Before, After = bar.After, Gap = bar.Gap } : bar;
    }

    bool IsOn(ChromeRole role)
    {
        var trio = Keys == WindowKeys.All || Keys == WindowKeys.Auto && !Skin.Look.CloseOnly;
        return role switch
        {
            ChromeRole.Snap => ShowSnap, ChromeRole.Pin => ShowPin, ChromeRole.FullScreen => ShowFullScreen, ChromeRole.Collapse => ShowCollapse,
            ChromeRole.Minimise => ShowMinimise && trio, ChromeRole.Maximise => ShowMaximise && trio && !IsFullScreen, _ => ShowClose && Keys != WindowKeys.None,
        };
    }

    // ---------- what is under the More key ----------

    /// <summary>The parts that show nowhere: those without room, and those in a row that is folded away.</summary>
    IEnumerable<Element> Away => Strips.SelectMany(s => s.Lost).Concat(_stage?.Folded ?? []);

    void Lose() => _strip.HasMore = Away.Any(e => ChromeStrip.EntriesOf(e).Length > 0);
    internal void Refold() => Lose();

    // An app's own control stays in one element, however often the bar is built again.
    Element Held(object part)
    {
        if (!_held.TryGetValue(part, out var held)) _held[part] = held = Chrome.Hold(part);
        return held;
    }

    ChromeKey PanelKey()
    {
        if (_panel == null)
        {
            _panel = new ChromeKey { Icon = "sidebar" };
            Chrome.Name(_panel, "Side panel");
            _panel.Click += (_, _) => Chrome.Set(this, IsSidebarOpenProperty, !IsSidebarOpen);
        }
        return _panel;
    }

    // ---------- words ----------

    TextBlock Write(string text, string font, double size, double track, FontWeight weight, Hue hue)
    {
        var block = Chrome.Text(text, font, size, track, weight);
        block.Foreground = Skin[hue];
        return block;
    }

    TextBlock Small(string text) => Write(text, "Mono", 11, 0, FontWeights.Normal, Hue.Mute);

    TextBlock Label(string text)
    {
        var plain = Skin.Look == ChromeLook.Chamber;
        var label = plain ? Write(text, "Body", 12, 0, FontWeights.Medium, Hue.Mute) : Write(text.ToUpperInvariant(), "Mono", 10, 0.12, FontWeights.Medium, Hue.Mute);
        label.Margin = plain ? new Thickness(8, 14, 0, 6) : new Thickness(0, 0, 0, 8);
        return label;
    }

    Border NameTag() => new() { Background = Skin[Hue.Accent], Padding = new Thickness(14, 0, 14, 0), Child = Write((Title ?? "").ToLowerInvariant(), "Mono", 11, 0, FontWeights.SemiBold, Hue.OnAccent) };

    string PageTitle => Subtitle is { Length: > 0 } own ? own : Title ?? "";

    // The title over its note, or in Section the title alone.
    Element HeadingInBar(ChromeLook look)
    {
        var section = look == ChromeLook.Section;
        var title = Write(PageTitle, "Heading", section ? 14 : 15, 0, section ? FontWeights.SemiBold : FontWeights.Medium, Hue.Strong);
        Chrome.Trim(title);
        if (section || Note is not { Length: > 0 } note) return title;
        var both = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        both.Children.Add(title);
        var under = Write(note, "Body", 12, 0, FontWeights.Normal, Hue.Mute);
        Chrome.Trim(under);
        both.Children.Add(under);
        return both;
    }

    // As a section of vaporsoft.dev opens: the kanji, the number and name of the page, a big title, and a sentence.
    Element Heading()
    {
        var small = _stage!.IsSmall;
        var (all, words) = (new Grid { ColumnDefinitions = { new() { Width = GridLength.Auto }, new() { Width = new GridLength(1, GridUnitType.Star) } } }, new StackPanel { VerticalAlignment = VerticalAlignment.Center });
        if (Mark is { Length: > 0 })
        {
            var kanji = Write(Mark, "Kanji", small ? 56 : 72, 0, FontWeights.Bold, Hue.On);
            // Its line is as high as the font needs, and takes no more room than the sign.
            kanji.Margin = new Thickness(0, small ? -12 : -16, 20, small ? -12 : -16);
            all.Children.Add(kanji);
        }
        var over = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 2) };
        over.Children.Add(_number = Write("", "Mono", 10, 0.12, FontWeights.SemiBold, Hue.On));
        over.Children.Add(_page = Write("", "Mono", 10, 0.12, FontWeights.Medium, Hue.Mute));
        _page.Margin = new Thickness(6, 0, 0, 0);
        words.Children.Add(over);
        var title = Write(PageTitle, "Heading", small ? 30 : 38, -0.02, FontWeights.SemiBold, Hue.Strong);
        Chrome.LineHeight(title, small ? 36 : 44);
        Chrome.Heading(title);
        Chrome.Trim(title);
        words.Children.Add(title);
        if (Note is { Length: > 0 } note)
        {
            var line = Write(note, "Body", 14, 0, FontWeights.Normal, Hue.Ink);
            Chrome.Trim(line);
            words.Children.Add(line);
        }
        Grid.SetColumn(words, 1);
        all.Children.Add(words);
        return all;
    }

    // Another page was chosen: its number and name stand over the big title.
    void Turn()
    {
        if (_number == null || _page == null) return;
        var pages = Tools.OfType<ViewSwitcher>().FirstOrDefault();
        (_number.Text, _page.Text) = (pages?.Current == null ? "" : (pages.SelectedIndex + 1).ToString("00", System.Globalization.CultureInfo.InvariantCulture), (pages?.Current ?? "").ToUpper(System.Globalization.CultureInfo.CurrentCulture));
    }

    /// <summary>In Section the title stands in the bar while the big one is folded away.</summary>
    internal void FoldHeading()
    {
        if (_heading == null || Skin.Look != ChromeLook.Section) return;
        Chrome.Show(_heading, _stage?.IsFolded == true || IsCollapsed);
        _strip.InvalidateMeasure();
    }

    // ---------- what the window asks ----------

    /// <summary>What takes clicks itself; the rest of the bar moves the window.</summary>
    internal IEnumerable<(ChromeRole Role, Element Element)> Pressable => Strips.Where(Chrome.Shows).SelectMany(s => s.Pressable);
    /// <summary>What moves the window: the bar, and the top of a side panel that holds the window keys.</summary>
    internal IEnumerable<Element> Handles => Strips.Where(s => s.Plan.Spot is Spot.Bar or Spot.Lead && Chrome.Shows(s));
    internal ChromeKey? KeyOf(ChromeRole role) => _keys.GetValueOrDefault(role);

    /// <summary>A dialog lies over the page: the bar moves and closes the window, and nothing else.</summary>
    internal void Hold(bool on)
    {
        _blocked = on;
        foreach (var strip in Strips) strip.Hold(on);
    }

    // ---------- where it stands ----------

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        Join();
        _strip.Measure(availableSize);
        return _strip.DesiredSize;
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        _strip.Arrange(new(0, 0, finalSize.Width, finalSize.Height));
        return finalSize;
    }
}
