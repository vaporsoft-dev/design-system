using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
#if AVALONIA
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Threading;
#elif WINUI
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;
#else
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
#endif

namespace Vaporsoft;

/// <summary>
/// The inside of a window: it gives the title bar, the side panel, the page and the status line their places, as the look
/// of the window has them. Below 560 px a window takes its small form. The window styles use it, with four things in it
/// in this order: the title bar, the sidebar of the app, the page, and the status line. An app has no use for it.
/// </summary>
public sealed partial class VsWindowStage : Panel
{
    const double SmallBelow = 560;

    readonly Dictionary<Spot, ChromeStrip> _strips = [];
    // What it draws itself: the page, a panel, a line, and the crop marks round the page of Slide.
    readonly Border _paper = new(), _panel = new(), _line = new();
    readonly Border[] _crop = new Border[8];
    readonly List<(Element Element, Rect At)> _places = [];
    readonly DispatcherTimer _rest = new();
    VsTitleBar? _bar;
    ContentPresenter? _side, _page, _foot;
    (bool Small, bool Side, bool Foot) _has;
    Size _laid;
    Rect _float;
    bool _idle, _onFloat;

    /// <summary>Makes an empty one.</summary>
    public VsWindowStage()
    {
        foreach (var piece in new[] { _paper, _panel }) Children.Add(piece);
        for (var i = 0; i < 8; i++) Children.Add(_crop[i] = new());
        foreach (var spot in Enum.GetValues<Spot>().Where(s => s != Spot.Bar)) _strips[spot] = new();
        _rest.Tick += (_, _) => { _rest.Stop(); if (!_onFloat && Look == ChromeLook.Slide && !Chrome.HasKeys(_strips[Spot.Float])) { _idle = true; InvalidateMeasure(); } };
        Watch();
    }

    /// <summary>After how long without a move the instrument of Slide steps back.</summary>
    internal static TimeSpan StepsBack { get; set; } = TimeSpan.FromSeconds(4);

    // Listens to the pointer and to the page that scrolls.
    partial void Watch();
    partial void OverrideTrayCorners(ref CornerRadius radius);
    partial void UpdateTrayClips();

    internal VsTitleBar? Bar => _bar;
    ChromeLook Look => _bar?.Skin.Look ?? ChromeLook.Tray;

    // The template puts its four things in after this was made. The rows of the frame lie over the page.
    void Join()
    {
        if (_bar != null || Children.OfType<VsTitleBar>().FirstOrDefault() is not { } bar) return;
        var given = Children.OfType<ContentPresenter>().ToList();
        if (given.Count < 3) return;
        (_side, _page, _foot) = (given[0], given[1], given[2]);
        foreach (var strip in _strips.Values) Children.Add(strip);
        Children.Add(_line);
        // What belongs to the app lies on the row that keeps its room.
        Chrome.Above(_side);
        Chrome.Above(_foot);
        _bar = bar;
        bar.Dressed += Dress;
        bar.Stage = this;
        Dress();
    }

    void Dress()
    {
        if (_bar is not { } bar) return;
        var skin = bar.Skin;
        Background = skin[Look.Ground];
        _paper.Background = skin[Hue.Page];
        (_panel.Background, _panel.BorderBrush) = (skin[Hue.Frame], skin[Hue.Line]);
        foreach (var mark in _crop) mark.Background = skin[Hue.Line];
        InvalidateMeasure();
    }

    // ---------- what the bar asks ----------

    internal IEnumerable<ChromeStrip> Strips => _strips.Values;
    internal ChromeStrip At(Spot spot) => _strips[spot];
    internal bool IsSmall => _has.Small;
    /// <summary>How many panes stand before the page in Lines.</summary>
    internal int Panes => _has is { Small: true, Side: false } || _bar?.IsSidebarOpen == false ? 0 : _strips[Spot.Side].Panes;
    /// <summary>The app put something there.</summary>
    internal bool Holds(ChromeRole role) => (role == ChromeRole.Status ? _foot : _side)?.Content != null;
    /// <summary>There is a side panel that can be folded away.</summary>
    internal bool HasSide => Holds(ChromeRole.Sidebar) || !_strips[Spot.Side].IsEmpty || Look == ChromeLook.Chamber && (!_strips[Spot.Work].IsEmpty || !_strips[Spot.Row].IsEmpty);
    /// <summary>The big heading of Section is folded into the bar.</summary>
    internal bool IsFolded { get; private set; }
    /// <summary>Where the bar ends: down to there the window is moved.</summary>
    internal double BarBottom { get; private set; }
    /// <summary>How high the window is when it is rolled up.</summary>
    internal double RolledHeight => Look == ChromeLook.Lines ? 34 : Look == ChromeLook.Chamber ? 68 : _bar?.Row.Plan.Size ?? 48;
    /// <summary>Where the bar ends changed.</summary>
    internal event Action? Placed;

    /// <summary>The rows that this window has now. A sidebar of the app keeps its room in a small window too.</summary>
    internal RowPlan[] Plans(ChromeLook look)
    {
        var plans = look.Strips(_has.Small);
        if (_has is { Small: true, Side: true }) plans = [.. plans.Where(p => p.Spot != Spot.Side), .. look.Strips(false).Where(p => p.Spot == Spot.Side)];
        // The note in the corner of Bench is for the status line; without one its parts stand in the bar.
        return look == ChromeLook.Bench && !_has.Foot ? [.. plans.Where(p => p.Spot != Spot.Float)] : plans;
    }

    /// <summary>A column too narrow for names, and an instrument in a small window.</summary>
    internal bool IsTight(RowPlan plan) => plan.Spot switch
    {
        Spot.Side => Look == ChromeLook.Rack ? SideWide < 100 : Look == ChromeLook.Tray && _has is { Small: true, Side: false },
        Spot.Float or Spot.Bar => _has.Small,
        _ => false,
    };

    /// <summary>What stands in a row that does not show now.</summary>
    internal IEnumerable<Element> Folded => _bar is not { IsCollapsed: false } bar || !bar.IsSidebarOpen && bar.ShowPanelKey && !_has.Small ? [] : _strips.Values.Where(s => !Chrome.Shows(s) && !(IsFolded && s.Plan.Spot is Spot.Head or Spot.Facts)).SelectMany(s => s.Parts);

    double SideWide => _has.Side && _bar!.SidebarWidth > 0 ? _bar.SidebarWidth : Look == ChromeLook.Rack && (_has.Side || _bar?.IsLauncherWide == true) ? 200 : _has.Small && Look == ChromeLook.Tray ? 48 : Look.Side;

    // ---------- where all of it stands ----------

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        Join();
        if (_bar == null) return default;
        var has = (availableSize.Width < SmallBelow, Holds(ChromeRole.Sidebar), Holds(ChromeRole.Status));
        if (has != _has) { _has = has; _bar.Fill(); }
        var room = new Size(double.IsInfinity(availableSize.Width) ? 960 : availableSize.Width, availableSize.Height);
        return _laid = Lay(room.Width, room.Height);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (_bar == null) return finalSize;
        if (Math.Abs(finalSize.Width - _laid.Width) > 0.5 || Math.Abs(finalSize.Height - _laid.Height) > 0.5) _laid = Lay(finalSize.Width, finalSize.Height);
        foreach (var (element, at) in _places) element.Arrange(at);
        UpdateTrayClips();
        return finalSize;
    }

    // Measures everything and notes where it stands. A height without end is that of the page.
    Size Lay(double wide, double high)
    {
        var (bar, look, small) = (_bar!, Look, _has.Small);
        var (rolled, open) = (bar.IsCollapsed, bar.IsSidebarOpen);
        var strips = _strips;
        _places.Clear();
        var shown = new HashSet<Element>();
        var foot = Holds(ChromeRole.Status) && !rolled;
        // Lines and Chamber have no room for a panel in a small window.
        var side = !rolled && open && HasSide && !(small && !_has.Side && look.Window is WindowLook.Lines or WindowLook.Chamber);
        var sideWide = side ? SideWide : 0;
        Fit(strips);

        double top = 0, left = 0, right = wide, end = 0; // the page: its top, its sides, and what lies below it
        double under = 0; // what lies over the end of the page

        void Put(Element element, double x, double y, double w, double h) { shown.Add(element); element.Measure(new(Math.Max(0, w), Math.Max(0, h))); _places.Add((element, new(x, y, Math.Max(0, w), Math.Max(0, h)))); }
        double Tall(Element element, double w) { Chrome.Show(element, true); element.Measure(new(Math.Max(0, w), double.PositiveInfinity)); return element.DesiredSize.Height; }
        // How long a row is that may be as long as this.
        double Need(ChromeStrip strip, double most) { Chrome.Show(strip, true); strip.Measure(new(most, double.PositiveInfinity)); return Math.Min(most, Math.Ceiling(strip.Needed)); }
        double Long(Element element) { Chrome.Show(element, true); element.Measure(new(double.PositiveInfinity, double.PositiveInfinity)); return element.DesiredSize.Width; }
        bool Is(Spot spot) => !rolled && !strips[spot].IsEmpty;
        // The page, as high as it can be. Once it stands, the whole height is known.
        void Page()
        {
            var inset = Leave(under);
            if (double.IsInfinity(high)) high = top + Tall(_page!, right - left) + inset + end;
            Put(_page!, left, top, right - left, high - top - inset - end);
        }
        // The status line across the foot of the page.
        double Status(double w) { if (!foot) return 0; DrawFoot(StatusBarLook.Bar); return Tall(_foot!, w); }
        void Bar(double x, double y, double w, double h) { Put(bar, x, y, w, h); BarAt(y + h); }
        double Size_(Spot spot) => strips[spot].Plan.Size;

        if (rolled && look != ChromeLook.Chamber)
        {
            var (at, tall) = look == ChromeLook.Lines ? (5, 24.0) : (0, bar.Row.Plan.Size);
            Bar(at == 0 ? 0 : 20, at, wide - (at == 0 ? 0 : 40), tall);
            if (at > 0) { _paper.BorderBrush = bar.Skin[Hue.Strong]; _paper.BorderThickness = new Thickness(0, 1, 0, 0); _paper.CornerRadius = default; Put(_paper, 12, 17, wide - 24, 1); }
            high = RolledHeight;
        }
        else if (look == ChromeLook.Lines)
        {
            var pad = small ? 10 : 12;
            var from = pad + (side ? sideWide + 12 : 0);
            var tail = Is(Spot.Foot) ? 28 : 0;
            (left, right, top, end) = (from + 1, wide - pad - 1, 30, tail + 13 + 1);
            if (tail > 0 && foot) DrawFoot(StatusBarLook.Plain);
            Page();
            (_paper.BorderBrush, _paper.BorderThickness, _paper.CornerRadius) = (bar.Skin[Hue.Strong], new Thickness(1), default);
            Put(_paper, from, 17, wide - pad - from, high - 17 - tail - 13);
            Bar(from + 8, 5, wide - pad - from - 16, 24);
            if (side) Put(strips[Spot.Side], pad, 9, sideWide, high - 9 - tail - 13);
            if (tail > 0) Put(strips[Spot.Foot], 0, high - tail, wide, tail);
        }
        else if (look == ChromeLook.Bench)
        {
            Bar(0, 0, wide, Bar_());
            top = Bar_();
            var pages = Is(Spot.Pages) ? Size_(Spot.Pages) : 0;
            if (Is(Spot.Tabs)) { Put(strips[Spot.Tabs], 0, top, wide, 36); top += 36; }
            else Rule(0, top++, wide, Hue.Line);
            var float_ = Is(Spot.Float);
            if (foot) { DrawFoot(StatusBarLook.Plain); strips[Spot.Float].Hole = new(Long(_foot!) + (strips[Spot.Float].Parts.Any() ? 0 : 8), 38); }
            (left, end, under) = (sideWide, pages, float_ ? 56 : 0);
            Page();
            _paper.BorderThickness = default;
            _paper.CornerRadius = default;
            Put(_paper, 0, top, wide, high - top - pages);
            if (side) Put(strips[Spot.Side], 0, top, sideWide, high - top - pages);
            if (pages > 0) Put(strips[Spot.Pages], 0, high - pages, wide, pages);
            if (float_)
            {
                var span = small ? wide - 24 : Need(strips[Spot.Float], wide - 32);
                Put(strips[Spot.Float], small ? 12 : wide - 16 - span, high - pages - (small ? 12 : 16) - 40, span, 40);
            }
        }
        else if (look == ChromeLook.Tray)
        {
            Bar(0, 0, wide, Bar_());
            var from = Bar_();
            (left, top) = (sideWide + (side ? 1 : 0), from + 1);
            var body = wide - left;
            if (Is(Spot.Tabs)) { Put(strips[Spot.Tabs], left, top, body, 40); top += 40; }
            if (Is(Spot.Row)) { Put(strips[Spot.Row], left, top, body, 48); top += 48; }
            end = Status(body);
            Page();
            var corners = new CornerRadius(side ? 8 : 0, 0, 0, 0);
            OverrideTrayCorners(ref corners);
            (_paper.BorderBrush, _paper.BorderThickness, _paper.CornerRadius) = (bar.Skin[Hue.Line], new Thickness(side ? 1 : 0, 1, 0, 0), corners);
            Put(_paper, sideWide, from, wide - sideWide, high - from);
            if (side) Put(strips[Spot.Side], 0, from, sideWide, high - from);
            if (foot) Put(_foot!, left, high - end, body, end);
        }
        else if (look == ChromeLook.Chamber)
        {
            var lead = strips[Spot.Lead];
            left = 8 + (side ? sideWide + 4 : Long(lead));
            Bar(left, 8, wide - 8 - left, 52);
            if (rolled) { Put(lead, 8, 8, left - 8, 52); high = RolledHeight; }
            else
            {
                (top, right) = (60, wide - 8);
                var before = left;
                if (!side) left = 8;
                end = 8 + Status(right - left);
                Page();
                if (foot) Put(_foot!, left, high - end, right - left, end - 8);
                if (!side) Put(lead, 8, 8, before - 8, 52);
                else
                {
                    var bottom = high - 9;
                    (_panel.BorderThickness, _panel.CornerRadius) = (new Thickness(1), new CornerRadius(6));
                    Put(_panel, 8, 8, sideWide, high - 16);
                    Put(lead, 9, 9, sideWide - 2, 50);
                    if (Is(Spot.Row) || Is(Spot.Work))
                    {
                        bottom -= 12;
                        if (Is(Spot.Row)) { bottom -= 36; Put(strips[Spot.Row], 17, bottom, sideWide - 18, 36); }
                        if (Is(Spot.Work)) { var tall = Tall(strips[Spot.Work], sideWide - 26); bottom -= tall + (Is(Spot.Row) ? 8 : 0); Put(strips[Spot.Work], 21, bottom, sideWide - 26, tall); }
                        Rule(9, bottom -= 13, sideWide - 2, Hue.Hair);
                    }
                    Put(strips[Spot.Side], 9, 59, sideWide - 2, bottom - 59);
                }
            }
        }
        else if (look == ChromeLook.Rack)
        {
            Bar(0, 0, wide, 36);
            (left, top) = (sideWide, 36);
            var body = wide - left;
            if (Is(Spot.Row)) { Put(strips[Spot.Row], left, top, body, 52); top += 52; }
            end = Status(body);
            Page();
            if (side) Put(strips[Spot.Side], 0, 36, sideWide, high - 36);
            if (foot) Put(_foot!, left, high - end, body, end);
        }
        else if (look == ChromeLook.Section)
        {
            var pad = small ? 16 : 32;
            Bar(0, 0, wide, Bar_());
            top = Bar_();
            var row = side && !strips[Spot.Side].Plan.Upright;
            var facts = Is(Spot.Facts) && !small;
            if (IsFolded) Rule(0, top++, wide, Hue.Strong);
            else if (Is(Spot.Head))
            {
                top += small ? 8 : 12;
                if (facts && foot) { DrawFoot(StatusBarLook.List); _foot!.Measure(new(172, double.PositiveInfinity)); strips[Spot.Facts].Hole = new(172, _foot.DesiredSize.Height); }
                var span = wide - 2 * pad - (facts ? 172 + 40 : 0);
                var (tall, beside) = (Tall(strips[Spot.Head], span), facts ? Tall(strips[Spot.Facts], 172) : 0);
                var both = Math.Max(tall, beside);
                Put(strips[Spot.Head], pad, top + both - tall, span, tall);
                if (facts) Put(strips[Spot.Facts], wide - pad - 172, top + both - beside, 172, beside);
                top += both + (small ? 16 : 24);
                Rule(pad, top++, wide - 2 * pad, Hue.Strong);
            }
            var below = foot && (small || IsFolded && !facts || !Is(Spot.Head));
            end = below ? Status(wide) : 0;
            if (row) { Put(strips[Spot.Side], pad, top, wide - 2 * pad, 37); top += 37; }
            else if (side) right = wide - sideWide - (_has.Side ? pad : 0);
            Page();
            if (side && !row) Put(strips[Spot.Side], right, top, wide - pad - right, high - top - end);
            if (below) Put(_foot!, 0, high - end, wide, end);
        }
        else
        {
            var pad = small ? 10 : 20;
            Bar(0, 0, wide, 48);
            var tail = Status(wide);
            (left, right, top, end, under) = (pad + sideWide, wide - pad, 48, pad + tail, Is(Spot.Float) ? 72 : 0);
            Page();
            _paper.BorderThickness = default;
            _paper.CornerRadius = default;
            Put(_paper, pad, 48, wide - 2 * pad, high - 48 - end);
            if (side) Put(strips[Spot.Side], pad, 48, sideWide, high - 48 - end);
            Crop(pad, 48, wide - 2 * pad, high - 48 - end);
            if (foot) Put(_foot!, 0, high - tail, wide, tail);
            if (Is(Spot.Float))
            {
                // While it is a line it keeps its length: to measure it, it would have to show.
                var most = wide - 2 * pad - 24;
                var span = _idle && _float.Width > 0 ? Math.Min(_float.Width, most) : Need(strips[Spot.Float], most);
                _float = new(Math.Round((wide - span) / 2), high - end - (small ? 12 : 20) - 48, span, 48);
                if (_idle) Rule(_float.X, _float.Bottom - 3, _float.Width, Hue.Strong, 3);
                else Put(strips[Spot.Float], _float.X, _float.Y, _float.Width, 48);
            }
        }

        if (side && _has.Side && !shown.Contains(_side!)) { shown.Add(_side!); Quiet(); }
        if (foot && strips.Values.Any(s => shown.Contains(s) && s.Plan.Slots.Any(x => x.Role == ChromeRole.Status))) shown.Add(_foot!);
        var were = strips.Values.Where(Chrome.Shows).ToHashSet();
        foreach (var element in (Element[])[.. strips.Values, _paper, _panel, _line, _side!, _page!, _foot!, .. _crop])
            if (Chrome.Shows(element) != shown.Contains(element)) Chrome.Show(element, shown.Contains(element));
        // What belongs to the app stands in the room that a row keeps for it.
        foreach (var (strip, at) in _places.Where(p => p.Element is ChromeStrip).Select(p => ((ChromeStrip)p.Element, p.At)).ToList())
            foreach (var (role, given) in new[] { (ChromeRole.Status, _foot!), (ChromeRole.Sidebar, _side!) })
            {
                if (!Chrome.Shows(given) || strip.Plan.Slots.All(s => s.Role != role)) continue;
                strip.Stand(new(at.Width, at.Height));
                var hole = strip.HoleAt;
                if (hole.Width <= 0) continue;
                given.Measure(new(hole.Width, hole.Height));
                // On the note of Bench it is as wide as its words.
                _places.Add((given, new(at.X + hole.X, at.Y + hole.Y, strip.Plan.Spot == Spot.Float ? Math.Min(hole.Width, given.DesiredSize.Width) : hole.Width, hole.Height)));
            }
        if (!were.SetEquals(strips.Values.Where(Chrome.Shows))) bar.Refold();
        return new(wide, high);

        double Bar_() => bar.Row.Plan.Size;
        void Rule(double x, double y, double w, Hue hue, double h = 1) { _line.Background = bar.Skin[hue]; Put(_line, x, y, w, h); }
        void Crop(double x, double y, double w, double h)
        {
            for (var i = 0; i < 8; i++)
            {
                var (across, down, flat) = (i % 2 == 1, i / 2 % 2 == 1, i < 4);
                Put(_crop[i], across ? x + w - (flat ? 12 : 1) : x, down ? y + h - (flat ? 1 : 12) : y, flat ? 12 : 1, flat ? 1 : 12);
            }
        }
    }

    // The room that the sidebar and the status line take in a row comes from the app.
    void Fit(Dictionary<Spot, ChromeStrip> strips) { if (_has.Side) strips[Spot.Side].Hole = new(0, 0); }

    void BarAt(double bottom) { if (Math.Abs(bottom - BarBottom) < 0.5) return; BarBottom = bottom; Placed?.Invoke(); }

    // The sidebar of the app stands on the ground that the window has for it.
    void Quiet() { if (_side!.Content is Sidebar { Background: not null } pages) Chrome.Set(pages, Sidebar.BackgroundProperty, _bar!.Skin[Hue.None]); }

    void DrawFoot(StatusBarLook look) { if (_foot!.Content is StatusBar status && status.Look != look) Chrome.Set(status, StatusBar.LookProperty, look); }

    // ---------- what lies over the end of the page ----------

    static readonly ConditionalWeakTable<AppPage, object> Given = [];

    // An AppPage scrolls under the instrument and leaves room at its end. Any other page ends above it.
    double Leave(double under)
    {
        if (Chrome.Below<AppPage>(_page!) is not { } page) return under > 0 ? under + 16 : 0;
        var has = Given.TryGetValue(page, out var given) ? (double)given : 0;
        if (has != under)
        {
            Given.AddOrUpdate(page, under);
            var pad = page.Padding;
            Chrome.Set(page, AppPage.PaddingProperty, new Thickness(pad.Left, pad.Top, pad.Right, pad.Bottom + under - has));
        }
        return 0;
    }

    // ---------- what moves ----------

    /// <summary>The page scrolled. The heading of Section folds into the bar, when there is more than its own height to scroll.</summary>
    internal void Scrolled(double offset, double room, double width)
    {
        if (Look != ChromeLook.Section || width < 0.6 * _page!.DesiredSize.Width) return;
        var fold = IsFolded ? offset > 0 : offset > 8 && room > _strips[Spot.Head].DesiredSize.Height + 52;
        if (fold == IsFolded) return;
        IsFolded = fold;
        _bar!.FoldHeading();
        InvalidateMeasure();
    }

    /// <summary>Something moved: the instrument of Slide comes back, and steps back to a line after a while.</summary>
    internal void Wake(Point? at)
    {
        if (Look != ChromeLook.Slide) return;
        if (at is { } point) _onFloat = point.X >= _float.X && point.X <= _float.Right && point.Y >= _float.Y && point.Y <= _float.Bottom;
        _rest.Stop();
        _rest.Interval = StepsBack;
        _rest.Start();
        if (!_idle) return;
        _idle = false;
        InvalidateMeasure();
    }

    /// <summary>The pointer left the window.</summary>
    internal void Leave() { _rest.Stop(); if (_idle) { _idle = false; InvalidateMeasure(); } }
}
