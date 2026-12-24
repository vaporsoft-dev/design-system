using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.VisualTree;

namespace Vaporsoft;

/// <summary>Says which tile of a <see cref="Gallery"/> was activated.</summary>
/// <param name="item">The item of the tile.</param>
public sealed class GalleryItemEventArgs(object? item) : EventArgs
{
    /// <summary>The item of the tile.</summary>
    public object? Item => item;
}

public partial class Gallery
{
    /// <summary>A tile was double-clicked, or Enter was pressed on it.</summary>
    public event EventHandler<GalleryItemEventArgs>? Activated;

    /// <summary>Makes a gallery.</summary>
    public Gallery()
    {
        AddHandler(DoubleTappedEvent, (_, e) => Activate((e.Source as Visual)?.FindAncestorOfType<ListBoxItem>(true)));
        AddHandler(KeyDownEvent, (_, e) => { if (e.Key == Key.Enter && e.KeyModifiers == KeyModifiers.None) e.Handled = Activate((e.Source as Visual)?.FindAncestorOfType<ListBoxItem>(true)); }, RoutingStrategies.Tunnel);
    }

    bool Activate(ListBoxItem? tile)
    {
        if (tile == null || IndexFromContainer(tile) < 0) return false;
        Activated?.Invoke(this, new(ItemFromContainer(tile)));
        return true;
    }
}

/// <summary>The panel of a <see cref="Gallery"/>. Used by its template; only the tiles in view and one spare line exist.</summary>
public sealed class GalleryPanel : VirtualizingPanel
{
    /// <summary>Defines the <see cref="TileWidth"/> property.</summary>
    public static readonly StyledProperty<double> TileWidthProperty = Gallery.TileWidthProperty.AddOwner<GalleryPanel>();
    /// <summary>Defines the <see cref="TileHeight"/> property.</summary>
    public static readonly StyledProperty<double> TileHeightProperty = Gallery.TileHeightProperty.AddOwner<GalleryPanel>();
    /// <summary>Defines the <see cref="Spacing"/> property.</summary>
    public static readonly StyledProperty<double> SpacingProperty = Gallery.SpacingProperty.AddOwner<GalleryPanel>();
    /// <summary>Defines the <see cref="Stretch"/> property.</summary>
    public static readonly StyledProperty<bool> StretchProperty = Gallery.StretchProperty.AddOwner<GalleryPanel>();

    // The tiles that exist by the index of their item, and the ones that wait for another item.
    readonly SortedDictionary<int, Control> _tiles = [];
    readonly Dictionary<Control, object?> _keys = new(ReferenceEqualityComparer.Instance);
    readonly Dictionary<object, Stack<Control>> _spare = [];
    Tiles _fit = new(1, 1, 0);
    Rect _view;
    int _called = -1;

    static GalleryPanel() => AffectsMeasure<GalleryPanel>(TileWidthProperty, TileHeightProperty, SpacingProperty, StretchProperty);

    /// <summary>Makes the panel.</summary>
    public GalleryPanel() => EffectiveViewportChanged += (_, e) =>
    {
        var before = Seen;
        _view = e.EffectiveViewport;
        if (before != Seen) InvalidateMeasure();
    };

    /// <summary>The least width of a tile.</summary>
    public double TileWidth { get => GetValue(TileWidthProperty); set => SetValue(TileWidthProperty, value); }
    /// <summary>The height of a tile.</summary>
    public double TileHeight { get => GetValue(TileHeightProperty); set => SetValue(TileHeightProperty, value); }
    /// <summary>The space between two tiles.</summary>
    public double Spacing { get => GetValue(SpacingProperty); set => SetValue(SpacingProperty, value); }
    /// <summary>Whether the tiles get wider to fill the width.</summary>
    public bool Stretch { get => GetValue(StretchProperty); set => SetValue(StretchProperty, value); }

    // What the gallery shows of the panel, which starts below the padding.
    (int From, int To) Seen => _fit.Seen(_view.Top, _view.Bottom, TileHeight, Spacing, Items.Count);

    Rect Place(int index) => new(_fit.Left + index % _fit.Columns * (_fit.Width + Spacing), index / _fit.Columns * (TileHeight + Spacing), _fit.Width, TileHeight);

    // ---------- layout ----------

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        _fit = Tiles.Fit(availableSize.Width, TileWidth, Spacing, Stretch);
        var (from, to) = Seen;
        foreach (var (index, tile) in _tiles.Where(t => t.Key < from || t.Key >= to).ToArray())
            // The tile with the focus stays, so that the keys go on from it.
            if (index != _called && !tile.IsKeyboardFocusWithin) Drop(index);
        for (var i = from; i < to; i++) Get(i);
        foreach (var tile in _tiles.Values) tile.Measure(new(_fit.Width, TileHeight));
        var count = Items.Count;
        var lines = _fit.Lines(count);
        return new(double.IsInfinity(availableSize.Width) ? Math.Max(0, count * (_fit.Width + Spacing) - Spacing) : availableSize.Width, Math.Max(0, lines * (TileHeight + Spacing) - Spacing));
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (var (index, tile) in _tiles) tile.Arrange(Place(index));
        return finalSize;
    }

    Control Get(int index)
    {
        if (_tiles.TryGetValue(index, out var tile)) return tile;
        var (item, make) = (Items[index], ItemContainerGenerator!);
        if (!make.NeedsContainer(item, index, out var key)) (tile, key) = ((Control)item!, null);
        else if (key != null && _spare.TryGetValue(key, out var spare) && spare.TryPop(out tile)) tile.IsVisible = true;
        else tile = make.CreateContainer(item, index, key);
        make.PrepareItemContainer(tile, item, index);
        if (tile.Parent != this && tile.GetVisualParent() != this) AddInternalChild(tile);
        make.ItemContainerPrepared(tile, item, index);
        _keys[tile] = key;
        return _tiles[index] = tile;
    }

    void Drop(int index)
    {
        if (!_tiles.Remove(index, out var tile)) return;
        _keys.Remove(tile, out var key);
        ItemContainerGenerator!.ClearItemContainer(tile);
        if (key == null) { RemoveInternalChild(tile); return; }
        tile.IsVisible = false;
        if (!_spare.TryGetValue(key, out var spare)) _spare[key] = spare = [];
        spare.Push(tile);
    }

    // ---------- items ----------

    /// <inheritdoc/>
    protected override void OnItemsChanged(IReadOnlyList<object?> items, NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(items, e);
        _called = -1;
        InvalidateMeasure();
        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add: Shift(e.NewStartingIndex, 0, e.NewItems!.Count); break;
            case NotifyCollectionChangedAction.Remove: Shift(e.OldStartingIndex, e.OldItems!.Count, 0); break;
            case NotifyCollectionChangedAction.Replace: Shift(e.OldStartingIndex, e.OldItems!.Count, e.NewItems!.Count); break;
            case NotifyCollectionChangedAction.Move: Shift(e.OldStartingIndex, e.OldItems!.Count, 0); Shift(e.NewStartingIndex, 0, e.NewItems!.Count); break;
            default: foreach (var index in _tiles.Keys.ToArray()) Drop(index); break;
        }
    }

    // Some items went away at a place, and others came. The tiles after them keep their items and get another index.
    void Shift(int at, int gone, int come)
    {
        for (var i = at; i < at + gone; i++) Drop(i);
        if (gone == come) return;
        var after = _tiles.Where(t => t.Key >= at + gone).ToArray();
        foreach (var (index, _) in after) _tiles.Remove(index);
        foreach (var (index, tile) in after)
        {
            _tiles[index + come - gone] = tile;
            ItemContainerGenerator!.ItemContainerIndexChanged(tile, index, index + come - gone);
        }
    }

    /// <inheritdoc/>
    protected override void OnItemsControlChanged(ItemsControl? oldValue)
    {
        base.OnItemsControlChanged(oldValue);
        _tiles.Clear();
        _keys.Clear();
        _spare.Clear();
        Children.Clear();
    }

    /// <inheritdoc/>
    protected override Control? ContainerFromIndex(int index) => _tiles.GetValueOrDefault(index);

    /// <inheritdoc/>
    protected override int IndexFromContainer(Control container)
    {
        foreach (var (index, tile) in _tiles) if (tile == container) return index;
        return -1;
    }

    /// <inheritdoc/>
    protected override IEnumerable<Control> GetRealizedContainers() => _tiles.Values;

    // ---------- going to a tile ----------

    /// <inheritdoc/>
    protected override Control? ScrollIntoView(int index)
    {
        if (index < 0 || index >= Items.Count || !this.IsAttachedToVisualTree()) return null;
        // It gets its place at once, so that it can be scrolled to, and stays until the gallery is there.
        _called = index;
        var tile = Get(index);
        tile.Measure(new(_fit.Width, TileHeight));
        tile.Arrange(Place(index));
        tile.BringIntoView();
        UpdateLayout();
        _called = -1;
        return tile;
    }

    /// <inheritdoc/>
    protected override IInputElement? GetControl(NavigationDirection direction, IInputElement? from, bool wrap)
    {
        var (count, at) = (Items.Count, from is Control tile ? IndexFromContainer(tile) : -1);
        if (count == 0) return null;
        var page = Math.Max(1, (int)(_view.Height / (TileHeight + Spacing))) * _fit.Columns;
        int to = direction switch
        {
            NavigationDirection.First => 0,
            NavigationDirection.Last => count - 1,
            _ when at < 0 => 0,
            NavigationDirection.Left or NavigationDirection.Previous => at - 1,
            NavigationDirection.Right or NavigationDirection.Next => at + 1,
            NavigationDirection.Up => at - _fit.Columns,
            // From the line before the last one, also where the last one has no tile below this one.
            NavigationDirection.Down => at + _fit.Columns < count || at / _fit.Columns == (count - 1) / _fit.Columns ? at + _fit.Columns : count - 1,
            NavigationDirection.PageUp => at - page < 0 ? at % _fit.Columns : at - page,
            NavigationDirection.PageDown => Math.Min(count - 1, at + page),
            _ => at,
        };
        if (to < 0 || to >= count) return null;
        return to == at ? from : ScrollIntoView(to);
    }
}
