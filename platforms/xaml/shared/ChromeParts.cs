using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.Linq;
#if AVALONIA
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using FontWeights = Avalonia.Media.FontWeight;
#elif WINUI
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;
#else
using System.Windows;
using System.Windows.Controls;
#endif

namespace Vaporsoft;

// The keys with a job of their own. Each only says what it shows; ChromeKey draws it.

public partial class AppMenu
{
    internal string? AppName { get; set { if (field == value) return; field = value; Redraw(); } }

    private protected override string? AppTitle => Text ?? AppName ?? "";
    private protected override string? Lead => "menu";
    private protected override string? Words => AppTitle;
    private protected override string? Says => $"{AppTitle} menu";
}

public partial class CommandField
{
    private protected override string? Lead => Icon ?? "search";
    private protected override string? Words => Text ?? "Search";
    private protected override void Pressed() => Palette?.Open(this);

    // The shortcut works from anywhere in the window, but not from below a dialog.
    private protected override void Listen() => Ui.OnWindowKey(this, key =>
    {
        if (Palette == null || !key.Is(Hint) || Dialog.Covers(this)) return false;
        Press();
        return true;
    });
}

public partial class LockSwitch
{
    private protected override string? Lead => IsEditing ? "unlock" : "lock";
    private protected override string? Words => IsEditing ? "Editing" : "Read-only";
    private protected override bool Turned => IsEditing;
    private protected override void Pressed() => Chrome.Set(this, IsEditingProperty, !IsEditing);
}

public partial class AlertKey
{
    private protected override string? Lead => Icon ?? "bell";
    private protected override string? Words => Text ?? "Alerts";
    private protected override string? Says => Count > 0 ? $"{Words}, {Count} new" : Words;
}

public partial class AccountKey
{
    private protected override string? Letters => Initials ?? "";
    private protected override string? Lead => null;
    private protected override string? Words => Text ?? "Account";
    private protected override string? Says => Words;
}

public partial class WindowList
{
    int _others;

    private protected override string? Lead => Icon ?? "window-stack";
    private protected override string? Says => _others == 1 ? "1 other window" : $"{_others} other windows";

    /// <summary>Counts again. The bar asks for it when its window gets or loses the focus.</summary>
    internal void Recount()
    {
        _others = Chrome.Others(this).Length;
        if (Count != _others) Chrome.Set(this, CountProperty, _others);
        Chrome.Show(this, _others > 0);
    }

    private protected override void Pressed() { if (Menu == null) Chrome.Open(Chrome.Make([.. Chrome.Others(this).Select(w => new ChromeEntry("window", w.Title, w.Show))]), this); }
}

public partial class LoomProgress : IChromePart
{
    readonly Border[] _off = new Border[9], _on = new Border[9];
    readonly Border _track = new(), _done = new();
    readonly List<Border> _cells = [];
    readonly TextBlock _name = Chrome.Text("", "Mono", 11, 0, FontWeights.Medium), _text = Chrome.Text("", "Mono", 11, 0, FontWeights.Medium);
    ChromeSkin _skin = Chrome.Plain;
    KeyForm _form = KeyForm.Loom;

    ChromeEntry[] IChromePart.Entries => [];

    void Init()
    {
        for (var i = 0; i < 9; i++) { Children.Add(_off[i] = new()); Children.Add(_on[i] = new()); }
        Children.Add(_track);
        Children.Add(_done);
        for (var i = 0; i < 20; i++) { _cells.Add(new()); Children.Add(_cells[i]); }
        Children.Add(_name);
        Children.Add(_text);
        ((IChromePart)this).Wear(null, KeyForm.Loom);
    }

    void IChromePart.Wear(ChromeSkin? skin, KeyForm form, bool tight)
    {
        (_skin, _form) = (skin ?? Chrome.Plain, form is KeyForm.Bar or KeyForm.Cells or KeyForm.Fact ? form : KeyForm.Loom);
        for (var i = 0; i < 9; i++) (_off[i].Background, _on[i].Background) = (_skin[Hue.Hair], _skin[Hue.Accent]);
        (_track.Background, _done.Background) = (_skin[_form == KeyForm.Fact ? Hue.Line : Hue.Hair], _skin[Hue.Accent]);
        (_name.Foreground, _text.Foreground) = (_skin[_form == KeyForm.Bar ? Hue.Ink : Hue.Mute], _skin[_form == KeyForm.Fact ? Hue.Strong : _form == KeyForm.Cells ? Hue.Mute : Hue.Ink]);
        Redraw();
    }

    double Share => Math.Clamp(Value / 100, 0, 1);

    void Redraw()
    {
        var parts = _form == KeyForm.Loom;
        for (var i = 0; i < 9; i++) { _on[i].Opacity = Math.Clamp(Share * 9 - i, 0, 1); Chrome.Show(_off[i], parts); Chrome.Show(_on[i], parts); }
        for (var i = 0; i < 20; i++) { Chrome.Show(_cells[i], _form == KeyForm.Cells); _cells[i].Background = _skin[i < Math.Floor(Share * 20) ? Hue.Accent : Hue.Hair]; }
        Chrome.Show(_track, _form is KeyForm.Bar or KeyForm.Fact);
        Chrome.Show(_done, _form == KeyForm.Bar);
        Chrome.Show(_name, !parts);
        var title = Title ?? "Under way";
        _name.Text = _form == KeyForm.Cells ? title.ToLower(CultureInfo.CurrentCulture) : title;
        _text.Text = Text ?? $"{Math.Round(Share * 100).ToString(CultureInfo.CurrentCulture)}%";
        _name.FontSize = _text.FontSize = _form == KeyForm.Bar ? 12 : 11;
        foreach (var text in new[] { _name, _text }) Chrome.Font(text, _form == KeyForm.Bar ? "Body" : "Mono");
        Chrome.Name(this, $"{title}, {_text.Text} done", tip: parts);
        InvalidateMeasure();
    }

    // How high the bar is, and the room between it and the words.
    double Thick => _form switch { KeyForm.Bar => 4, KeyForm.Cells => 8, _ => 0 };

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        foreach (var child in Children) ((Element)child!).Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        var (name, text) = (_name.DesiredSize, _text.DesiredSize);
        if (_form == KeyForm.Loom) return new(17 + 8 + text.Width, Math.Max(17, text.Height));
        var wide = name.Width + 24 + text.Width;
        return new(double.IsInfinity(availableSize.Width) ? wide : availableSize.Width, Math.Max(name.Height, text.Height) + (Thick > 0 ? 8 + Thick : 0));
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var (name, text) = (_name.DesiredSize, _text.DesiredSize);
        if (_form == KeyForm.Loom)
        {
            var top = Math.Round((finalSize.Height - 17) / 2);
            for (var i = 0; i < 9; i++)
            {
                var at = new Rect(i % 3 * 6, top + i / 3 * 6, 5, 5);
                _off[i].Arrange(at);
                _on[i].Arrange(at);
            }
            _text.Arrange(new(25, Math.Round((finalSize.Height - text.Height) / 2), text.Width, text.Height));
            return finalSize;
        }
        var (wide, high) = (finalSize.Width, Math.Max(name.Height, text.Height));
        _name.Arrange(new(0, 0, name.Width, high));
        _text.Arrange(new(Math.Max(0, wide - text.Width), 0, text.Width, high));
        if (_form == KeyForm.Fact) _track.Arrange(new(name.Width + 8, high - 4, Math.Max(0, wide - name.Width - text.Width - 16), 1));
        else _track.Arrange(new(0, high + 8, wide, Thick));
        _done.Arrange(new(0, high + 8, Math.Round(wide * Share), Thick));
        for (var i = 0; i < 20; i++) { var (from, to) = (Math.Round(wide * i / 20), Math.Round(wide * (i + 1) / 20)); _cells[i].Arrange(new(from, high + 8, Math.Max(0, to - from - 2), Thick)); }
        return finalSize;
    }
}

public partial class DocumentId : IChromePart
{
    readonly TextBlock _first = Chrome.Text("", "Mono", 10, 0.14, FontWeights.Medium), _text = Chrome.Text("", "Mono", 10, 0.14, FontWeights.Medium);

    ChromeEntry[] IChromePart.Entries => [];

    void Init()
    {
        Children.Add(_first);
        Children.Add(_text);
        ((IChromePart)this).Wear(null, KeyForm.Plain);
    }

    void IChromePart.Wear(ChromeSkin? skin, KeyForm form, bool tight) { skin ??= Chrome.Plain; (_first.Foreground, _text.Foreground) = (skin[Hue.On], skin[Hue.Mute]); }

    // The letters at the start are the house, and in carmine.
    void Redraw()
    {
        var all = Text ?? "";
        var at = all.TakeWhile(char.IsLetter).Count();
        (_first.Text, _text.Text) = (all[..at], all[at..]);
        Chrome.Name(this, all, tip: false);
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        foreach (var child in Children) ((Element)child!).Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        return new(_first.DesiredSize.Width + _text.DesiredSize.Width, Math.Max(_first.DesiredSize.Height, _text.DesiredSize.Height));
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        double at = 0;
        foreach (var text in new[] { _first, _text }) { var size = text.DesiredSize; text.Arrange(new(at, (finalSize.Height - size.Height) / 2, size.Width, size.Height)); at += size.Width; }
        return finalSize;
    }
}

/// <summary>What the parts made of several keys share: the keys beside each other or below each other, each as long as it is, or all alike over the whole width.</summary>
internal static class KeyRow
{
    // The key for a new document stands after the documents.
    public static IEnumerable<ChromeKey> Of(Panel panel) => panel.Children.OfType<ChromeKey>().Where(Chrome.Shows).OrderBy(k => k.IsAdd);

    public static bool IsColumn(KeyForm form) => form is KeyForm.Line or KeyForm.Edge or KeyForm.Number;
    static bool IsEven(KeyForm form) => form is KeyForm.Wide or KeyForm.Under or KeyForm.Word;
    static double Gap(KeyForm form, ChromeSkin skin) => form switch
    {
        KeyForm.Key => 2, KeyForm.Tab => 2, KeyForm.Wide or KeyForm.Under => 4, KeyForm.Word => 8, KeyForm.Number => 2, KeyForm.Plate or KeyForm.Segment => 0, KeyForm.Step => 8, KeyForm.Mono => skin.Look.Mono ? 4 : 8,
        KeyForm.Line => skin.Look == ChromeLook.Tray ? 4 : skin.Look.Mono ? 0 : 1, _ => 0,
    };

    public static Size Measure(Panel panel, KeyForm form, ChromeSkin skin, Size room)
    {
        var (upright, gap) = (IsColumn(form), Gap(form, skin));
        double along = 0, across = 0;
        var keys = Of(panel).ToList();
        // Those that share the width know how much they get, so that a long name ends in dots.
        var share = double.PositiveInfinity;
        if (IsEven(form) && !double.IsInfinity(room.Width))
        {
            share = room.Width - gap * Math.Max(0, keys.Count - 1);
            foreach (var add in keys.Where(k => k.IsAdd)) { add.Measure(new(double.PositiveInfinity, double.PositiveInfinity)); share -= add.DesiredSize.Width; }
            share = Math.Max(0, share / Math.Max(1, keys.Count(k => !k.IsAdd)));
        }
        foreach (var key in keys)
        {
            if (form == KeyForm.Wide) key.IsNarrow = share < 200;
            key.Measure(upright ? new(room.Width, double.PositiveInfinity) : new(key.IsAdd ? double.PositiveInfinity : share, double.PositiveInfinity));
            var (length, breadth) = upright ? (key.DesiredSize.Height, key.DesiredSize.Width) : (key.DesiredSize.Width, key.DesiredSize.Height);
            along += (along > 0 ? gap : 0) + length;
            across = Math.Max(across, breadth);
        }
        if (upright) return new(double.IsInfinity(room.Width) ? across : room.Width, along);
        return new(IsEven(form) && !double.IsInfinity(room.Width) ? room.Width : along, across);
    }

    public static Size Arrange(Panel panel, Size room, KeyForm form, ChromeSkin skin)
    {
        var (upright, gap, keys) = (IsColumn(form), Gap(form, skin), Of(panel).ToList());
        // Those that share the width; the key for a new document keeps its own.
        var shared = IsEven(form) ? keys.Count(k => !k.IsAdd) : 0;
        var rest = room.Width - keys.Where(k => k.IsAdd).Sum(k => k.DesiredSize.Width) - gap * Math.Max(0, keys.Count - 1);
        double at = 0;
        foreach (var key in keys)
        {
            var size = key.DesiredSize;
            var wide = shared > 0 && !key.IsAdd ? Math.Max(0, rest / shared) : size.Width;
            key.Arrange(upright ? new(0, at, room.Width, size.Height) : new(at, 0, wide, room.Height));
            at += (upright ? size.Height : wide) + gap;
        }
        return room;
    }
}

public partial class HistoryKeys : IChromePart
{
    readonly ChromeKey _back = new() { Icon = "chevron-left", Place = KeyPlace.First }, _forward = new() { Icon = "chevron-right", Place = KeyPlace.Last };
    ChromeSkin _skin = Chrome.Plain;
    KeyForm _form = KeyForm.Key;

    /// <summary>Back was pressed.</summary>
    public event EventHandler? Back;
    /// <summary>Forward was pressed.</summary>
    public event EventHandler? Forward;

    ChromeEntry[] IChromePart.Entries => [.. ((IChromePart)_back).Entries, .. ((IChromePart)_forward).Entries];

    void Init()
    {
        Chrome.Name(_back, "Back");
        Chrome.Name(_forward, "Forward");
        _back.Click += (_, _) => Back?.Invoke(this, EventArgs.Empty);
        _forward.Click += (_, _) => Forward?.Invoke(this, EventArgs.Empty);
        Children.Add(_back);
        Children.Add(_forward);
        Redraw();
    }

    void Redraw() => (_back.IsEnabled, _forward.IsEnabled) = (CanGoBack, CanGoForward);

    void IChromePart.Wear(ChromeSkin? skin, KeyForm form, bool tight)
    {
        (_skin, _form) = (skin ?? Chrome.Plain, form == KeyForm.Joined ? form : KeyForm.Key);
        foreach (var key in new[] { _back, _forward }) ((IChromePart)key).Wear(skin, _form);
        InvalidateMeasure();
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize) => KeyRow.Measure(this, _form, _skin, availableSize);
    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize) => KeyRow.Arrange(this, finalSize, _form, _skin);
}

public partial class ChromeGroup : IChromePart
{
    readonly HashSet<ChromeKey> _known = [];
    INotifyCollectionChanged? _watched;
    ChromeSkin? _skin;
    KeyForm _form;
    bool _tight;

    /// <summary>A key was chosen. <see cref="SelectedIndex"/> has its number.</summary>
    public event EventHandler? Selected;

    /// <summary>How its keys show in a bar that has no form for them.</summary>
    private protected virtual KeyForm Usual => KeyForm.Segment;
    private protected virtual ChromeKey? Last => null;
    /// <summary>What the cross in a key does.</summary>
    private protected virtual Action<int>? Cross => null;
    KeyForm Form => _form == KeyForm.Plain ? Usual : _form;

    ChromeEntry[] IChromePart.Entries => [.. KeyRow.Of(this).SelectMany(k => ((IChromePart)k).Entries)];

    void Init()
    {
        _form = KeyForm.Plain;
        if (Last is { } last) Children.Add(last);
        Set();
    }

    void Redraw()
    {
        if (_watched != ItemsSource as INotifyCollectionChanged)
        {
            if (_watched != null) _watched.CollectionChanged -= OnItems;
            _watched = ItemsSource as INotifyCollectionChanged;
            if (_watched != null) _watched.CollectionChanged += OnItems;
        }
        Set();
    }

    void OnItems(object? sender, NotifyCollectionChangedEventArgs e) => Fill();

    /// <summary>Makes a key for each item.</summary>
    void Fill()
    {
        if (ItemsSource is not { } items) return;
        foreach (var old in Children.OfType<ChromeKey>().Where(k => k != Last).ToArray()) { old.Click -= OnKey; _known.Remove(old); Children.Remove(old); }
        var at = 0;
        foreach (var item in items) Children.Insert(at++, item as ChromeKey ?? new ChromeKey { Text = item?.ToString() });
        Set();
    }

    // Tells each key where it stands, whether it is the selected one, and what its cross does.
    private protected void Set()
    {
        var (keys, steps) = (Children.OfType<ChromeKey>().Where(k => k != Last).ToList(), Form is KeyForm.Step or KeyForm.Mono);
        for (var i = 0; i < keys.Count; i++)
        {
            var (key, at) = (keys[i], i);
            if (_known.Add(key)) key.Click += OnKey;
            (key.Number, key.IsOpen) = (i + 1, Cross != null || Usual == KeyForm.Tab);
            key.Place = (i == 0 ? KeyPlace.First : 0) | (i == keys.Count - 1 ? KeyPlace.Last : 0);
            // In a list of open documents the current one is only written in full ink: the place you are in is a page.
            var (here, listed) = (i == (steps ? keys.Count - 1 : SelectedIndex), Usual == KeyForm.Tab && KeyRow.IsColumn(Form));
            (key.Selected, key.IsCurrent) = (here && !listed, here && listed);
            key.Crossed = Cross is { } cross ? () => cross(at) : null;
            ((IChromePart)key).Wear(_skin, Form, _tight);
        }
        if (Last is IChromePart last) last.Wear(_skin, KeyRow.IsColumn(Form) ? Form : KeyForm.Key, _tight);
        Moved?.Invoke();
        InvalidateMeasure();
    }

    void OnKey(object? sender, RoutedEventArgs e)
    {
        Chrome.Set(this, SelectedIndexProperty, Children.OfType<ChromeKey>().Where(k => k != Last).ToList().IndexOf((ChromeKey)sender!));
        Set();
        Selected?.Invoke(this, EventArgs.Empty);
    }

    void IChromePart.Wear(ChromeSkin? skin, KeyForm form, bool tight) { (_skin, _form, _tight) = (skin, form, tight); Set(); }

    /// <summary>Another key is the selected one.</summary>
    internal Action? Moved { get; set; }
    /// <summary>The name of the selected key, for a heading.</summary>
    internal string? Current => Children.OfType<ChromeKey>().Where(k => k != Last).ElementAtOrDefault(SelectedIndex)?.Text;

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        // Keys written in XAML, and those added later.
        if (Children.OfType<ChromeKey>().Any(k => k != Last && !_known.Contains(k)) || _known.Any(k => !Children.Contains(k))) Sort();
        return KeyRow.Measure(this, Form, _skin ?? Chrome.Plain, availableSize);
    }

    void Sort()
    {
        foreach (var gone in _known.Where(k => !Children.Contains(k)).ToArray()) { gone.Click -= OnKey; _known.Remove(gone); }
        Set();
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize) => KeyRow.Arrange(this, finalSize, Form, _skin ?? Chrome.Plain);
}

public partial class PathBar
{
    private protected override KeyForm Usual => KeyForm.Step;
}

public partial class ChromeTabs
{
    ChromeKey? _add;

    /// <summary>The key for a new document was pressed.</summary>
    public event EventHandler? Added;
    /// <summary>The cross of a document was pressed. The number says which one, from 0.</summary>
    public event EventHandler<int>? Closed;

    private protected override KeyForm Usual => KeyForm.Tab;
    private protected override ChromeKey Last => _add ??= Make();
    private protected override Action<int>? Cross => ShowClose ? at => Closed?.Invoke(this, at) : null;

    ChromeKey Make()
    {
        var add = new ChromeKey { Icon = "plus", Text = "New", IsAdd = true };
        Chrome.Show(add, false);
        add.Click += (_, _) => Added?.Invoke(this, EventArgs.Empty);
        return add;
    }

    void Redraw() { Chrome.Show(Last, ShowAdd); Set(); }
}
