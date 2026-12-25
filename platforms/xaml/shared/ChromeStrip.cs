using System;
using System.Collections.Generic;
using System.Linq;
#if AVALONIA
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Element = Avalonia.Controls.Control;
using FontWeights = Avalonia.Media.FontWeight;
#elif WINUI
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;
using Element = Microsoft.UI.Xaml.FrameworkElement;
#else
using System.Windows;
using System.Windows.Controls;
using Element = System.Windows.FrameworkElement;
#endif

namespace Vaporsoft;

/// <summary>
/// A row or a column of parts in the frame of a window. When there is no room, its field gets narrower, its pages lose
/// their names, and then the parts leave in the order of <see cref="ChromeRole"/>: what they do moves under the More key.
/// </summary>
internal sealed partial class ChromeStrip : Panel
{
    // One thing in the row. The box round it hides it, and gives it a ground.
    sealed class Item(Slot slot, Element? element, Border box)
    {
        public readonly Slot Slot = slot;
        public readonly Element? Element = element; // nothing for room, and for what belongs to the app
        public readonly Border Box = box;
        public Element? Name;    // on the line of a pane
        public double Length;    // along the row, also while it is hidden
        public double Full;      // and with the names of its keys
        public double Whole;     // and before it gets narrower
        public bool Hidden;
        public Rect At;
        public ChromeRole Role => Slot.Role;
    }

    readonly List<Item> _items = [];
    readonly Border _ground = new();
    ChromeSkin _skin = Chrome.Plain;

    public RowPlan Plan { get; private set; } = new(Spot.Bar);
    /// <summary>Nothing of its own stands in it.</summary>
    public bool IsEmpty { get; private set; } = true;
    /// <summary>The parts without room. The bar puts what they do in its menu.</summary>
    public IReadOnlyList<Element> Lost { get; private set; } = [];
    /// <summary>All that stands in it, for when the whole row is folded away.</summary>
    public IEnumerable<Element> Parts => _items.Where(i => !IsKey(i) && HasEntries(i)).Select(i => i.Element!);
    /// <summary>How many boxes drawn with one line it has.</summary>
    public int Panes => _items.Count(i => i.Slot.Pane);
    /// <summary>How long all that shows is.</summary>
    public double Needed { get; private set; }
    /// <summary>What is lost changed.</summary>
    public Action? Losing { get; set; }
    /// <summary>The More key has something to show, also from the other rows.</summary>
    public bool HasMore { get; set { if (field == value) return; field = value; InvalidateMeasure(); } }

    /// <summary>The room that something of the app takes in this row, and where the row has put it.</summary>
    public Size Hole { get; set { if (field == value) return; field = value; InvalidateMeasure(); } }
    public Rect HoleAt { get; private set; }

    // ---------- what stands in it ----------

    public void Clear()
    {
        foreach (var item in _items) Chrome.Empty(item.Box);
        _items.Clear();
        Children.Clear();
        (IsEmpty, Lost) = (true, []);
    }

    /// <summary>Takes a plan, and the element of each of its slots. A slot without an element is left out.</summary>
    public void Fill(RowPlan plan, ChromeSkin skin, IEnumerable<(Slot Slot, Element? Element)> parts, bool tight)
    {
        Clear();
        (Plan, _skin, _tightened) = (plan, skin, false);
        Children.Add(_ground);
        (_ground.Background, _ground.BorderBrush, _ground.BorderThickness, _ground.CornerRadius) = (skin[plan.Ground], skin[plan.Line], new Thickness(plan.Sides.Left, plan.Sides.Top, plan.Sides.Right, plan.Sides.Bottom), new CornerRadius(plan.Corner, 0, 0, 0));
        var number = 1;
        foreach (var (slot, element) in parts)
        {
            var box = Chrome.Box();
            var item = new Item(slot, element, box);
            _items.Add(item);
            Children.Add(box);
            if (element != null)
            {
                box.Child = element;
                Chrome.Take(box, element is ChromeKey or ChromeGroup or HistoryKeys || element is not IChromePart && slot.Role is ChromeRole.Tool or ChromeRole.Menu or ChromeRole.Field);
            }
            else if (slot.Role is ChromeRole.Space or ChromeRole.Status or ChromeRole.Sidebar) Chrome.Take(box, false);
            if (plan.OnLine) (box.Background, box.Padding) = (skin[Hue.Page], new Thickness(4, 0, 4, 0));
            if (slot.Pane)
            {
                (box.BorderBrush, box.BorderThickness, box.Padding) = (skin[Hue.Line], new Thickness(1), slot.Role == ChromeRole.Loom ? new Thickness(12, 16, 12, 14) : new Thickness(8, 12, 8, 8));
                Children.Add(item.Name = OnTheLine(slot.Text ?? "", number++, skin));
            }
            if (element is not null || slot.Role is ChromeRole.Status or ChromeRole.Sidebar) IsEmpty = IsEmpty && slot.Role is ChromeRole.Label or ChromeRole.Split or ChromeRole.Tag;
        }
        Wear(tight);
        InvalidateMeasure();
    }

    /// <summary>Gives each part the form that it has here. Joined keys beside each other share a frame.</summary>
    void Wear(bool tight)
    {
        Join();
        for (var i = 0; i < _items.Count; i++)
        {
            var item = _items[i];
            if (item.Element is ChromeKey { Act: not null } window) { ((IChromePart)window).Wear(_skin, KeyForm.Key, tight); if (_skin.Look.Shape == CaptionShape.Dot) window.Pointed = Sign; continue; }
            (item.Element as IChromePart)?.Wear(_skin, item.Slot.Form, tight && !Shrinks(item));
        }
    }

    // Where the keys stand in the frame that they share. One that left the row leaves it to the others.
    void Join()
    {
        for (var i = 0; i < _items.Count; i++)
            if (_items[i] is { Element: ChromeKey key, Slot.Form: KeyForm.Joined }) key.Place = (Joined(i - 1) ? 0 : KeyPlace.First) | (Joined(i + 1) ? 0 : KeyPlace.Last);
        bool Joined(int by) => by >= 0 && by < _items.Count && _items[by] is { Element: ChromeKey next, Slot.Form: KeyForm.Joined, Hidden: false } && Chrome.Shows(next);
    }

    // The three small squares show their signs together.
    void Sign()
    {
        var keys = _items.Select(i => i.Element).OfType<ChromeKey>().Where(k => k.Act is VsWindowAction.Close or VsWindowAction.Minimise or VsWindowAction.Maximise).ToList();
        var on = keys.Any(k => k.IsPointedAt);
        foreach (var key in keys) key.Signs = on;
    }

    /// <summary>The number and the name of a pane, on the line round it.</summary>
    internal static Element OnTheLine(string text, int number, ChromeSkin skin, bool inUse = false)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Background = skin[Hue.Page] };
        foreach (var (part, hue) in new[] { (number.ToString(System.Globalization.CultureInfo.InvariantCulture), inUse ? Hue.On : Hue.Mute), (text.ToLower(System.Globalization.CultureInfo.CurrentCulture), inUse ? Hue.Strong : Hue.Ink) })
        {
            var block = Chrome.Text(part, "Mono", 12, 0, FontWeights.Medium);
            (block.Foreground, block.Margin) = (skin[hue], new Thickness(8, 0, row.Children.Count > 0 ? 8 : 0, 0));
            row.Children.Add(block);
        }
        return row;
    }

    /// <summary>What takes clicks itself; the rest of a bar moves the window.</summary>
    public IEnumerable<(ChromeRole Role, Element Element)> Pressable =>
        _items.Where(i => !i.Hidden && i.Element is ChromeKey or ChromeGroup or HistoryKeys || !i.Hidden && i.Element != null && i.Role is ChromeRole.Tool or ChromeRole.Menu or ChromeRole.Field).Select(i => (i.Role, (Element)i.Box));

    /// <summary>A dialog lies over the page: the window moves and closes, and nothing else works.</summary>
    public void Hold(bool on) { foreach (var item in _items.Where(i => i.Element is not (null or ChromeKey { Act: not null }))) Chrome.Enable(item.Box, !on); }

    // ---------- where it stands ----------

    bool IsRoom(Item item) => item.Role == ChromeRole.Space || item.Slot.Grow || item.Role == ChromeRole.Status && Plan.Spot == Spot.Foot;
    static bool IsKey(Item item) => item.Element is ChromeKey { Act: not null };
    // What gets shorter before something has to leave: a search field, and the heading of a bar.
    bool Narrows(Item item) => FieldOf(item) != null || item.Role == ChromeRole.Heading && !Plan.Upright;
    double Least(Item item) => Narrows(item) ? Math.Min(150, item.Length) : item.Length;
    static ChromeKey? FieldOf(Item item) => item is { Slot.Form: KeyForm.Field, Element: CommandField field } ? field : null;

    double GapBefore(Item item, Item? last)
    {
        var look = _skin.Look;
        if (last == null) return item.Slot.Before;
        if (item.Slot.Pane && Plan.Upright) return Plan.Gap + item.Slot.Before;
        if (IsKey(item) && IsKey(last)) return look.Shape == CaptionShape.Box && item.Role >= ChromeRole.Minimise ? 4 : 0;
        if (item.Slot.Form == KeyForm.Joined && last.Slot.Form == KeyForm.Joined && item.Element is ChromeKey && last.Element is ChromeKey) return 0;
        if (Plan.OnLine) return 0;
        return Plan.Gap + item.Slot.Before;
    }

    double Along(Size size) => Plan.Upright ? size.Height : size.Width;

    // How long it all is, with what gets narrow at its least.
    double Long(HashSet<Item> gone, bool least = true)
    {
        double sum = Plan.Before + Plan.After;
        Item? last = null;
        foreach (var item in _items)
        {
            if (gone.Contains(item) || !Counts(item, gone)) continue;
            sum += GapBefore(item, last) + (IsRoom(item) ? item.Slot.Pane ? 60 : 0 : least ? Least(item) : item.Length);
            last = item;
        }
        return sum;
    }

    // A line and a heading are there only for what comes before or after them.
    bool Counts(Item item, HashSet<Item> gone)
    {
        if (item.Role == ChromeRole.Split) return Real(_items.TakeWhile(i => i != item)) && Real(_items.SkipWhile(i => i != item).Skip(1).TakeWhile(i => i.Role != ChromeRole.Split));
        if (item.Role == ChromeRole.Label) return Real(_items.SkipWhile(i => i != item).Skip(1).Take(1));
        if (item.Role == ChromeRole.More) return HasMore || gone.Any(HasEntries);
        return item.Length > 0 || IsRoom(item);
        bool Real(IEnumerable<Item> some) => some.Any(i => i.Role is not (ChromeRole.Split or ChromeRole.Label or ChromeRole.Space) && i.Length > 0 && !gone.Contains(i));
    }

    static bool HasEntries(Item item) => item.Element is { } element && EntriesOf(element).Length > 0;
    public static ChromeEntry[] EntriesOf(Element element) => (element as IChromePart)?.Entries ?? Chrome.EntriesOf(element);

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        var upright = Plan.Upright;
        var (room, across) = upright ? (availableSize.Height, availableSize.Width) : (availableSize.Width, availableSize.Height);
        if (!double.IsNaN(Plan.Size)) across = Plan.Size;
        var (over, under) = upright ? (Plan.Sides.Left, Plan.Sides.Right) : (Plan.Sides.Top, Plan.Sides.Bottom);
        // Each part of a list covers the line at its edge: the place you are in opens into the page.
        var free = Math.Max(0, across - 2 * Plan.Across - (Covers ? 0 : over + under));
        void Size_(Item item)
        {
            if (item.Role is ChromeRole.Status or ChromeRole.Sidebar) { item.Length = Along(Hole) + (item.Slot.Pane ? 22 : 0); return; }
            if (item.Element == null) { item.Length = item.Role == ChromeRole.Split ? upright ? 13 : 9 : 0; return; }
            if (item.Hidden) return;
            item.Box.Measure(upright ? new(free, double.PositiveInfinity) : new(double.IsInfinity(room) || !Even(item) ? double.PositiveInfinity : Math.Max(0, room - Plan.Before - Plan.After), double.IsInfinity(across) ? double.PositiveInfinity : free));
            item.Whole = item.Length = Chrome.Shows(item.Element) ? Along(item.Box.DesiredSize) : 0;
        }
        foreach (var item in _items) { Widen(item, _skin.Look.FieldWide); Size_(item); }
        _ground.Measure(new(0, 0));

        // First everything that is hidden comes back, by what it was long. Then the pages lose their names, and then the
        // parts leave one by one until the rest fits.
        var gone = new HashSet<Item>();
        var pages = _items.FirstOrDefault(Shrinks);
        if (pages != null)
        {
            var tight = pages.Length;
            if (!_tightened) pages.Full = pages.Length; else pages.Length = pages.Full;
            var small = Long(gone) > room + 0.5;
            if (small != _tightened) { _tightened = small; ((IChromePart)pages.Element!).Wear(_skin, pages.Slot.Form, small); pages.Box.InvalidateMeasure(); Size_(pages); }
            else if (small) pages.Length = tight;
        }
        foreach (var item in _items.Where(i => i.Role <= ChromeRole.Name).OrderBy(i => i.Slot.Keep).ThenBy(i => i.Role))
        {
            if (Long(gone) <= room + 0.5) break;
            if (item.Length > 0) gone.Add(item);
        }
        foreach (var item in _items)
        {
            var hide = gone.Contains(item) || item.Length > 0 && !Counts(item, gone) || item.Role == ChromeRole.More && !Counts(item, gone);
            if (item.Hidden == hide) continue;
            item.Hidden = hide;
            Chrome.Show(item.Box, !hide);
            if (!hide) Size_(item);
        }
        Join();
        Needed = Long(gone, least: false);
        var lost = _items.Where(i => gone.Contains(i) && HasEntries(i)).Select(i => i.Element!).ToList();
        if (!lost.SequenceEqual(Lost))
        {
            var more = HasMore;
            Lost = lost;
            Losing?.Invoke();
            // The More key came or went by this, so the row is measured with it. It can't ask for that while it is measured.
            if (HasMore != more) return MeasureOverride(availableSize);
        }
        foreach (var item in _items) item.Name?.Measure(new(double.PositiveInfinity, double.PositiveInfinity));

        var length = double.IsInfinity(room) ? Long([], least: false) : room;
        if (double.IsInfinity(across) || double.IsNaN(across)) across = 2 * Plan.Across + over + under + _items.Where(i => !i.Hidden).Select(i => i.Element == null ? i.Role is ChromeRole.Status or ChromeRole.Sidebar ? upright ? Hole.Width : Hole.Height : 0 : upright ? i.Box.DesiredSize.Width : i.Box.DesiredSize.Height).DefaultIfEmpty(0).Max();
        if (double.IsInfinity(room)) _spread = -1; else Spread(room, across);
        return upright ? new(across, length) : new(length, across);
    }
    bool _tightened;

    /// <summary>Its pages can go without their names.</summary>
    static bool Shrinks(Item item) => item.Element is ViewSwitcher && item.Slot.Form is KeyForm.Segment or KeyForm.Plate or KeyForm.Plain;
    static bool Even(Item item) => item.Slot.Form is KeyForm.Wide or KeyForm.Under or KeyForm.Word || item.Role == ChromeRole.Files;
    bool Covers => Plan.Spot is Spot.Tabs || Plan.Spot == Spot.Side && _skin.Look == ChromeLook.Rack;

    // What stands in the row now.
    (HashSet<Item> Hidden, List<Item> Shown) Now()
    {
        var hidden = _items.Where(i => i.Hidden).ToHashSet();
        return (hidden, _items.Where(i => !i.Hidden && Counts(i, hidden)).ToList());
    }

    // The room that is left goes to the heading and the field first, and then to what grows. This is done while the row is
    // measured: a part that is measured again while it gets its place asks for the whole layout again, without an end.
    void Spread(double whole, double across)
    {
        _spread = whole;
        var (none, shown) = Now();
        foreach (var item in shown.Where(Narrows)) item.Length = item.Whole;
        var spare = whole - Long(none);
        foreach (var item in shown.Where(Narrows))
        {
            var least = Least(item);
            // With only the window keys and More left, the heading gets as short as it has to.
            var wide = Math.Min(item.Whole, Math.Max(FieldOf(item) == null ? Math.Min(40, least) : least, least + spare));
            spare -= wide - least;
            if (FieldOf(item) != null)
            {
                if (Widen(item, wide < item.Whole - 0.5 ? Math.Floor(wide) : _skin.Look.FieldWide)) item.Box.Measure(new(double.PositiveInfinity, across));
                wide = Math.Floor(wide);
            }
            else if (wide < item.Whole - 0.5 || item.Box.DesiredSize.Width < item.Whole - 0.5) item.Box.Measure(new(wide, across));
            item.Length = wide;
        }
    }
    double _spread;

    // The box is told too. Otherwise WPF measures the field after the row, and then the row again, without an end.
    static bool Widen(Item item, double width)
    {
        if (FieldOf(item) is not { } field || field.Width == width) return false;
        field.Width = width;
        item.Box.InvalidateMeasure();
        return true;
    }

    /// <summary>Works out where each part stands in a row of this size, and so where the row keeps room for the app.</summary>
    public void Stand(Size size)
    {
        var upright = Plan.Upright;
        var (whole, across) = upright ? (size.Height, size.Width) : (size.Width, size.Height);
        if (Math.Abs(whole - _spread) > 0.5) Spread(whole, across);
        var (none, shown) = Now();

        var rooms = shown.Count(IsRoom);
        var each = rooms > 0 ? Math.Max(0, whole - Long(none, least: false)) / rooms : 0;

        // Something in the middle of the whole row takes its room from the space before and after it.
        double first = each;
        var spaces = shown.Where(i => i.Role == ChromeRole.Space).ToList();
        if (Plan.Centred && spaces.Count == 2)
        {
            double before = Plan.Before, middle = 0;
            Item? last = null;
            foreach (var item in shown)
            {
                var length = GapBefore(item, last) + (IsRoom(item) ? 0 : item.Length);
                if (shown.IndexOf(item) <= shown.IndexOf(spaces[0])) before += length;
                else if (shown.IndexOf(item) < shown.IndexOf(spaces[1])) middle += length;
                last = item;
            }
            first = Math.Clamp((whole - middle) / 2 - before, 0, 2 * each);
        }

        double at = Plan.Before;
        Item? prior = null;
        var (low, high) = Covers ? (0, across) : upright ? (Plan.Sides.Left, across - Plan.Sides.Right) : (Plan.Sides.Top, across - Plan.Sides.Bottom);
        HoleAt = default;
        foreach (var item in shown)
        {
            var length = item.Role == ChromeRole.Space && spaces.Count == 2 && Plan.Centred ? item == spaces[0] ? first : 2 * each - first
                : IsRoom(item) ? each + (item.Slot.Pane ? 60 : 0) : item.Length;
            at += GapBefore(item, prior);
            var cell = upright ? new Rect(low + Plan.Across, at, Math.Max(0, high - low - 2 * Plan.Across), length) : new Rect(at, low, length, Math.Max(0, high - low));
            item.At = cell;
            if (item.Role is ChromeRole.Status or ChromeRole.Sidebar) HoleAt = item.Slot.Pane ? new(cell.X + 9, cell.Y + 13, Math.Max(0, cell.Width - 18), Math.Max(0, cell.Height - 22)) : cell;
            at += length;
            prior = item;
        }
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var upright = Plan.Upright;
        Stand(finalSize);
        _ground.Arrange(new(0, 0, finalSize.Width, finalSize.Height));
        var shown = Now().Shown;
        foreach (var item in shown)
        {
            item.Box.Arrange(item.Role == ChromeRole.Split ? Line(item.Box, item.At) : item.Slot.Pane || item.Element != null ? item.At : default);
            item.Name?.Arrange(new(item.At.X + 10, item.At.Y - 8, item.Name.DesiredSize.Width, 16));
        }
        foreach (var item in _items.Except(shown)) { item.Box.Arrange(default); item.Name?.Arrange(default); }
        Placed?.Invoke();
        return finalSize;

        Rect Line(Border mark, Rect cell)
        {
            mark.Background = _skin[upright ? Hue.Line : Hue.Hair];
            var wide = cell.Width > 100 ? cell.Width - 32 : Math.Min(24, cell.Width);
            return upright ? new(cell.X + (cell.Width - wide) / 2, cell.Y + 6, wide, 1) : new(cell.X + 4, cell.Y + Math.Round((cell.Height - 24) / 2), 1, 24);
        }
    }

    /// <summary>The parts have their places.</summary>
    internal event Action? Placed;
}
