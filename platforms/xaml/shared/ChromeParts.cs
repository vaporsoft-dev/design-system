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

// The keys with a job of their own. Each only says what it shows; ChromeKey draws it.

public partial class AppMenu
{
    internal string? AppName { get; set { if (field == value) return; field = value; Redraw(); } }
    internal string? AppMark { get; set { if (field == value) return; field = value; Redraw(); } }

    private protected override string? Kanji => Mark ?? AppMark ?? "";
    private protected override string? Lead => null;
    private protected override string? Words => Text ?? AppName;
    private protected override string? Says => $"{Words} menu";
}

public partial class CommandField
{
    private protected override string? Lead => Icon ?? "search";
    private protected override string? Words => Text ?? "Search";
    private protected override bool Field => true;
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
    private protected override string? Says => Count > 0 ? $"Alerts, {Count} new" : "Alerts";
}

public partial class AccountKey
{
    private protected override string? Letters => Initials ?? "";
    private protected override string? Says => "Account";
}

public partial class WindowList
{
    int _others;

    private protected override string? Lead => Icon ?? "window-stack";
    private protected override string? Words => _others > 0 ? " " : null;
    private protected override string? Says => _others == 1 ? "1 other window" : $"{_others} other windows";

    /// <summary>Counts again. The bar asks for it when its window gets or loses the focus.</summary>
    internal void Recount()
    {
        _others = Chrome.Others(this).Count;
        if (Count != _others) Chrome.Set(this, CountProperty, _others);
        Chrome.Show(this, _others > 0);
    }

    private protected override void Pressed() { if (Menu == null) Chrome.Open(Chrome.Make([.. Chrome.Others(this).Select(w => new ChromeEntry("window", w.Title, w.Show))]), this); }
}

public partial class LoomProgress : IChromePart
{
    readonly Border[] _off = new Border[9], _on = new Border[9];
    readonly TextBlock _text = Chrome.Text("", "Mono", 11, 0, FontWeights.Medium);
    ChromeSkin _skin = Chrome.Plain;

    IEnumerable<ChromeEntry> IChromePart.Entries => [];

    void Init()
    {
        for (var i = 0; i < 9; i++) { Children.Add(_off[i] = new()); Children.Add(_on[i] = new()); }
        Children.Add(_text);
        ((IChromePart)this).Wear(null);
    }

    void IChromePart.Wear(ChromeSkin? skin)
    {
        _skin.Changed -= InvalidateMeasure;
        _skin = skin ?? Chrome.Plain;
        _skin.Changed += InvalidateMeasure;
        for (var i = 0; i < 9; i++) (_off[i].Background, _on[i].Background) = (_skin[Hue.LoomOff], _skin[Hue.LoomOn]);
        _text.Foreground = _skin[Hue.Ink];
        Redraw();
    }

    void Redraw()
    {
        var done = Math.Clamp(Value / 100, 0, 1);
        for (var i = 0; i < 9; i++) _on[i].Opacity = Math.Clamp(done * 9 - i, 0, 1);
        _text.Text = Text ?? $"{Math.Round(done * 100).ToString(CultureInfo.CurrentCulture)}\u2009%";
        Chrome.Name(this, $"{_text.Text} done", tip: false);
        InvalidateMeasure();
    }

    bool Upright => _skin.Look.Upright;
    (double Square, double Step, double Side) Loom => Upright ? (6, 8, 22) : (4, 5, 14);

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        _text.FontSize = Upright ? 9 : 11;
        foreach (var child in Children) ((Element)child!).Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        var text = _text.DesiredSize;
        return Upright ? new(_skin.Look.Wide, 8 + Loom.Side + 7 + text.Height + 8) : new(6 + Loom.Side + 8 + text.Width + 6, Math.Max(Loom.Side, text.Height));
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var (square, step, side) = Loom;
        (double left, double top) = Upright ? (Math.Round((finalSize.Width + 3 - side) / 2), 8.0) : (6.0, Math.Round((finalSize.Height - side) / 2));
        for (var i = 0; i < 9; i++)
        {
            var at = new Rect(left + i % 3 * step, top + i / 3 * step, square, square);
            _off[i].Arrange(at);
            _on[i].Arrange(at);
        }
        var text = _text.DesiredSize;
        _text.Arrange(Upright ? new(Math.Max(3, (finalSize.Width + 3 - text.Width) / 2), top + side + 7, text.Width, text.Height) : new(left + side + 8, (finalSize.Height - text.Height) / 2, text.Width, text.Height));
        return finalSize;
    }
}

public partial class PlateId : IChromePart
{
    readonly TextBlock _text = Chrome.Text("", "Mono", 10, 0.12, FontWeights.Medium);
    readonly Border _start = new() { BorderThickness = new Thickness(1, 1, 0, 0), Opacity = 0.65 }, _end = new() { BorderThickness = new Thickness(0, 0, 1, 1), Opacity = 0.65 };

    IEnumerable<ChromeEntry> IChromePart.Entries => [];

    void Init()
    {
        Children.Add(_text);
        Children.Add(_start);
        Children.Add(_end);
        ((IChromePart)this).Wear(null);
    }

    void IChromePart.Wear(ChromeSkin? skin) => _text.Foreground = _start.BorderBrush = _end.BorderBrush = (skin ?? Chrome.Plain)[Hue.Mute];

    void Redraw() => _text.Text = Text ?? "";

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        foreach (var child in Children) ((Element)child!).Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        return new(_text.DesiredSize.Width + 14, 20);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var top = Math.Round((finalSize.Height - 20) / 2);
        _start.Arrange(new(0, top, 5, 5));
        _end.Arrange(new(finalSize.Width - 5, top + 15, 5, 5));
        _text.Arrange(new(7, top + (20 - _text.DesiredSize.Height) / 2, _text.DesiredSize.Width, _text.DesiredSize.Height));
        return finalSize;
    }
}

/// <summary>What the parts made of several keys share: the keys beside each other, or below each other on a spine.</summary>
internal static class KeyRow
{
    // The one key with a glyph, for a new document, stands after the documents.
    public static IEnumerable<ChromeKey> Of(Panel panel) => panel.Children.OfType<ChromeKey>().Where(Chrome.Shows).OrderBy(k => k.Glyph != null);

    public static void Wear(Panel panel, ChromeSkin? skin)
    {
        foreach (var part in panel.Children.OfType<IChromePart>()) part.Wear(skin);
        panel.InvalidateMeasure();
    }

    public static Size Measure(Panel panel, bool upright, double gap)
    {
        double along = 0, across = 0;
        foreach (var key in Of(panel))
        {
            key.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
            var (length, breadth) = upright ? (key.DesiredSize.Height, key.DesiredSize.Width) : (key.DesiredSize.Width, key.DesiredSize.Height);
            along += (along > 0 ? gap : 0) + length;
            across = Math.Max(across, breadth);
        }
        return upright ? new(across, along) : new(along, across);
    }

    public static Size Arrange(Panel panel, Size room, bool upright, double gap)
    {
        double at = 0;
        foreach (var key in Of(panel))
        {
            var size = key.DesiredSize;
            key.Arrange(upright ? new(0, at, room.Width, size.Height) : new(at, 0, size.Width, room.Height));
            at += (upright ? size.Height : size.Width) + gap;
        }
        return room;
    }
}

public partial class HistoryKeys : IChromePart
{
    readonly ChromeKey _back = new() { Icon = "chevron-left" }, _forward = new() { Icon = "chevron-right", Place = KeyPlace.Next };
    ChromeSkin _skin = Chrome.Plain;

    /// <summary>Back was pressed.</summary>
    public event EventHandler? Back;
    /// <summary>Forward was pressed.</summary>
    public event EventHandler? Forward;

    IEnumerable<ChromeEntry> IChromePart.Entries => [.. ((IChromePart)_back).Entries, .. ((IChromePart)_forward).Entries];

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

    void IChromePart.Wear(ChromeSkin? skin) { _skin = skin ?? Chrome.Plain; KeyRow.Wear(this, skin); }

    double Gap => _skin.Look.Joined ? 0 : 2;

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize) => KeyRow.Measure(this, _skin.Look.Upright, Gap);
    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize) => KeyRow.Arrange(this, finalSize, _skin.Look.Upright, Gap);
}

public partial class ChromeGroup : IChromePart
{
    readonly HashSet<ChromeKey> _known = [];
    INotifyCollectionChanged? _watched;
    ChromeSkin? _skin;

    /// <summary>A key was chosen. <see cref="SelectedIndex"/> has its number.</summary>
    public event EventHandler? Selected;

    private protected virtual KeyRole Kind => KeyRole.View;
    private protected virtual ChromeKey? Last => null;

    /// <summary>Hides the texts of keys with an icon.</summary>
    internal bool Tight { get; set { if (field == value) return; field = value; Set(); } }

    IEnumerable<ChromeEntry> IChromePart.Entries => KeyRow.Of(this).Where(k => k != Last || Kind == KeyRole.Tab).SelectMany(k => ((IChromePart)k).Entries);

    void Init()
    {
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

    // Tells each key where it stands and whether it is the selected one.
    void Set()
    {
        var keys = Children.OfType<ChromeKey>().Where(k => k != Last).ToList();
        for (var i = 0; i < keys.Count; i++)
        {
            var key = keys[i];
            if (_known.Add(key)) { key.Click += OnKey; ((IChromePart)key).Wear(_skin); }
            (key.Role, key.Place, key.Tight) = (Kind, i == 0 ? KeyPlace.First : KeyPlace.Next, Tight);
            key.Selected = i == (Kind == KeyRole.Step ? keys.Count - 1 : SelectedIndex);
        }
        InvalidateMeasure();
    }

    void OnKey(object? sender, RoutedEventArgs e)
    {
        Chrome.Set(this, SelectedIndexProperty, Children.OfType<ChromeKey>().Where(k => k != Last).ToList().IndexOf((ChromeKey)sender!));
        Set();
        Selected?.Invoke(this, EventArgs.Empty);
    }

    void IChromePart.Wear(ChromeSkin? skin) { _skin = skin; KeyRow.Wear(this, skin); }

    bool Upright => _skin?.Look.Upright == true;

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        // Keys written in XAML, and those added later.
        if (Children.OfType<ChromeKey>().Any(k => k != Last && !_known.Contains(k)) || _known.Any(k => !Children.Contains(k))) Sort();
        return KeyRow.Measure(this, Upright, 0);
    }

    void Sort()
    {
        foreach (var gone in _known.Where(k => !Children.Contains(k)).ToArray()) { gone.Click -= OnKey; _known.Remove(gone); }
        Set();
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize) => KeyRow.Arrange(this, finalSize, Upright, 0);
}

public partial class PathBar
{
    private protected override KeyRole Kind => KeyRole.Step;
}

public partial class ChromeTabs
{
    ChromeKey? _add;

    /// <summary>The key for a new document was pressed.</summary>
    public event EventHandler? Added;

    private protected override KeyRole Kind => KeyRole.Tab;
    private protected override ChromeKey Last => _add ??= Make();

    ChromeKey Make()
    {
        var add = new ChromeKey { Glyph = ChromeKey.Plus, Role = KeyRole.Tab };
        Chrome.Name(add, "New");
        Chrome.Show(add, false);
        add.Click += (_, _) => Added?.Invoke(this, EventArgs.Empty);
        return add;
    }

    void Redraw() { Chrome.Show(Last, ShowAdd); InvalidateMeasure(); }
}
