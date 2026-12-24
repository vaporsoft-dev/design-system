using System;
#if WINUI
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation;
using Windows.System;
#else
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
#endif

namespace Vaporsoft;

/// <summary>Says which tile of a <see cref="Gallery"/> was activated.</summary>
/// <param name="item">The item of the tile.</param>
public sealed partial class GalleryItemEventArgs(object? item) : EventArgs
{
    /// <summary>The item of the tile.</summary>
    public object? Item => item;
}

public partial class Gallery
{
    /// <summary>A tile was double-clicked, or Enter was pressed on it.</summary>
    public event EventHandler<GalleryItemEventArgs>? Activated;

#if WINUI
    // The GridView of WinUI 3 makes only the tiles in view by itself. It gets the size and the place of the tiles from here.
    partial void Made()
    {
        Loaded += (_, _) => InvalidateMeasure();
        DoubleTapped += (_, e) => Activate(e.OriginalSource);
        PreviewKeyDown += (_, e) => { if (e.Key == VirtualKey.Enter && Held.Nothing) e.Handled = Activate(e.OriginalSource); };
    }

    partial void Changed(DependencyPropertyChangedEventArgs e)
    {
        for (var i = 0; i < Items.Count; i++) if (ContainerFromIndex(i) is FrameworkElement tile) tile.Margin = Between;
        InvalidateMeasure();
    }

    bool Activate(object source)
    {
        if (Tree.Above<SelectorItem>(source) is not { } tile || IndexFromContainer(tile) < 0) return false;
        Activated?.Invoke(this, new(ItemFromContainer(tile)));
        return true;
    }

    Thickness Between => new(Spacing / 2);

    /// <inheritdoc/>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        ((FrameworkElement)element).Margin = Between;
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        Fit(availableSize.Width);
        var size = base.MeasureOverride(availableSize);
        // The first time, the panel is there only now.
        return Fit(availableSize.Width) ? base.MeasureOverride(availableSize) : size;
    }

    // Gives the panel the size of the tiles, and says whether that is a new one.
    bool Fit(double width)
    {
        if (ItemsPanelRoot is not ItemsWrapGrid panel || double.IsInfinity(width)) return false;
        var fit = Tiles.Fit(Math.Max(0, width - Padding.Left - Padding.Right - BorderThickness.Left - BorderThickness.Right), TileWidth, Spacing, Stretch);
        var (wide, high, margin) = (Math.Floor(fit.Width + Spacing), TileHeight + Spacing, new Thickness(fit.Left - Spacing / 2, -Spacing / 2, -Spacing / 2, -Spacing / 2));
        if (panel.ItemWidth == wide && panel.ItemHeight == high && panel.MaximumRowsOrColumns == fit.Columns && panel.Margin == margin) return false;
        (panel.ItemWidth, panel.ItemHeight, panel.MaximumRowsOrColumns, panel.Margin) = (wide, high, fit.Columns, margin);
        return true;
    }
#else
    partial void Made()
    {
        MouseDoubleClick += (_, e) => { if (e.ChangedButton == MouseButton.Left) Activate(e.OriginalSource); };
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Enter && Held.Nothing) e.Handled = Activate(e.OriginalSource); };
    }

    internal GalleryPanel? Panel { get; set; }

    partial void Changed(DependencyPropertyChangedEventArgs e) => Panel?.InvalidateMeasure();

    bool Activate(object source)
    {
        if (Tree.Above<ListBoxItem>(source) is not { } tile || ItemContainerGenerator.IndexFromContainer(tile) < 0) return false;
        Activated?.Invoke(this, new(ItemContainerGenerator.ItemFromContainer(tile)));
        return true;
    }

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (!e.Handled && Panel is { } panel && Items.Count > 0 && Tree.Above<ListBoxItem>(e.OriginalSource) is { } tile && ItemContainerGenerator.IndexFromContainer(tile) is var at && at >= 0)
        {
            var side = FlowDirection == FlowDirection.RightToLeft ? -1 : 1;
            int? to = e.Key switch
            {
                Key.Left => panel.Fit.Go(at, -side, 0, Items.Count),
                Key.Right => panel.Fit.Go(at, side, 0, Items.Count),
                Key.Up => panel.Fit.Go(at, 0, -1, Items.Count),
                Key.Down => panel.Fit.Go(at, 0, 1, Items.Count),
                Key.PageUp => at - panel.Page < 0 ? at % panel.Fit.Columns : at - panel.Page,
                Key.PageDown => Math.Min(Items.Count - 1, at + panel.Page),
                Key.Home => 0,
                Key.End => Items.Count - 1,
                _ => null,
            };
            if (to is { } index)
            {
                Go(index);
                e.Handled = true;
            }
        }
        base.OnKeyDown(e);
    }

    int _from = -1;

    // With Shift everything from the last tile that was chosen alone is chosen, and with Ctrl only the focus moves.
    void Go(int index)
    {
        ScrollIntoView(Items[index]);
        UpdateLayout();
        (ItemContainerGenerator.ContainerFromIndex(index) as UIElement)?.Focus();
        if (SelectionMode != SelectionMode.Single && Held.Control) return;
        if (SelectionMode == SelectionMode.Extended && Held.Shift)
        {
            if (_from < 0 || _from >= Items.Count) _from = Math.Max(0, SelectedIndex);
            SelectedItems.Clear();
            for (var i = Math.Min(_from, index); i <= Math.Max(_from, index); i++) SelectedItems.Add(Items[i]);
            return;
        }
        if (SelectionMode == SelectionMode.Multiple) return;
        SelectedIndex = _from = index;
    }
#endif
}

#if !WINUI
/// <summary>The panel of a <see cref="Gallery"/>. Used by its template; only the tiles in view and one spare line on each side exist.</summary>
public sealed class GalleryPanel : VirtualizingPanel, IScrollInfo
{
    Size _view;
    double _top, _height;

    internal Tiles Fit { get; private set; } = new(1, 1, 0);

    /// <summary>How many tiles a page has.</summary>
    internal int Page => Math.Max(1, (int)(_view.Height / Line)) * Fit.Columns;

    Gallery? Owner => ItemsControl.GetItemsOwner(this) as Gallery;
    double Line => Owner is { } owner ? owner.TileHeight + owner.Spacing : 1;

    Rect Place(int index, Gallery owner) => new(Fit.Left + index % Fit.Columns * (Fit.Width + owner.Spacing), index / Fit.Columns * Line - _top, Fit.Width, owner.TileHeight);

    // ---------- layout ----------

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        // Asking for the children makes the generator.
        var children = InternalChildren;
        if (Owner is not { } owner) return default;
        owner.Panel = this;
        var count = owner.Items.Count;
        Fit = Tiles.Fit(availableSize.Width, owner.TileWidth, owner.Spacing, owner.Stretch);
        var height = Math.Max(0, Fit.Lines(count) * Line - owner.Spacing);
        var size = new Size(double.IsInfinity(availableSize.Width) ? Math.Max(0, count * (Fit.Width + owner.Spacing) - owner.Spacing) : availableSize.Width, Math.Min(availableSize.Height, height));
        Scrolled(size, height);

        var (from, to) = Fit.Seen(_top - Line, _top + size.Height, owner.TileHeight, owner.Spacing, count);
        var make = ItemContainerGenerator;
        for (var i = children.Count - 1; i >= 0; i--)
        {
            var at = new GeneratorPosition(i, 0);
            var index = make.IndexFromGeneratorPosition(at);
            // The tile with the focus stays, so that the keys go on from it.
            if ((index >= from && index < to) || children[i].IsKeyboardFocusWithin) continue;
            ((IRecyclingItemContainerGenerator)make).Recycle(at, 1);
            RemoveInternalChildRange(i, 1);
        }
        if (to > from)
        {
            var start = make.GeneratorPositionFromIndex(from);
            var next = start.Offset == 0 ? start.Index : start.Index + 1;
            using (make.StartAt(start, GeneratorDirection.Forward, true))
                for (var i = from; i < to; i++, next++)
                {
                    var tile = (UIElement)make.GenerateNext(out _);
                    if (next < children.Count && children[next] == tile) continue;
                    // New, or one that showed another item before and is used again.
                    if (next >= children.Count) AddInternalChild(tile);
                    else InsertInternalChild(next, tile);
                    make.PrepareItemContainer(tile);
                }
        }
        foreach (UIElement tile in children) tile.Measure(new(Fit.Width, owner.TileHeight));
        return size;
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Owner is not { } owner) return finalSize;
        Scrolled(finalSize, _height);
        for (var i = 0; i < InternalChildren.Count; i++)
            if (ItemContainerGenerator.IndexFromGeneratorPosition(new(i, 0)) is var index && index >= 0) InternalChildren[i].Arrange(Place(index, owner));
        return finalSize;
    }

    /// <inheritdoc/>
    protected override void OnItemsChanged(object sender, ItemsChangedEventArgs args)
    {
        ArgumentNullException.ThrowIfNull(args);
        base.OnItemsChanged(sender, args);
        if (args.Action is System.Collections.Specialized.NotifyCollectionChangedAction.Remove or System.Collections.Specialized.NotifyCollectionChangedAction.Replace && args.ItemUICount > 0) RemoveInternalChildRange(args.Position.Index, args.ItemUICount);
        else if (args.Action == System.Collections.Specialized.NotifyCollectionChangedAction.Move && args.ItemUICount > 0) RemoveInternalChildRange(args.OldPosition.Index, args.ItemUICount);
        InvalidateMeasure();
    }

    /// <inheritdoc/>
    protected override void BringIndexIntoView(int index)
    {
        if (Owner is not { } owner || index < 0 || index >= owner.Items.Count) return;
        Show(Place(index, owner));
        UpdateLayout();
    }

    void Show(Rect tile)
    {
        if (tile.Top < 0) SetVerticalOffset(_top + tile.Top);
        else if (tile.Bottom > _view.Height) SetVerticalOffset(_top + Math.Min(tile.Top, tile.Bottom - _view.Height));
    }

    // ---------- scrolling ----------

    void Scrolled(Size view, double height)
    {
        var top = Math.Clamp(_top, 0, Math.Max(0, height - view.Height));
        if (view == _view && height == _height && top == _top) return;
        (_view, _height, _top) = (view, height, top);
        ScrollOwner?.InvalidateScrollInfo();
    }

    /// <inheritdoc/>
    public ScrollViewer? ScrollOwner { get; set; }
    /// <inheritdoc/>
    public bool CanVerticallyScroll { get; set; }
    /// <inheritdoc/>
    public bool CanHorizontallyScroll { get; set; }
    /// <inheritdoc/>
    public double ExtentWidth => _view.Width;
    /// <inheritdoc/>
    public double ExtentHeight => _height;
    /// <inheritdoc/>
    public double ViewportWidth => _view.Width;
    /// <inheritdoc/>
    public double ViewportHeight => _view.Height;
    /// <inheritdoc/>
    public double HorizontalOffset => 0;
    /// <inheritdoc/>
    public double VerticalOffset => _top;

    /// <inheritdoc/>
    public void SetVerticalOffset(double offset)
    {
        offset = Math.Clamp(double.IsNaN(offset) ? 0 : offset, 0, Math.Max(0, _height - _view.Height));
        if (offset == _top) return;
        _top = offset;
        ScrollOwner?.InvalidateScrollInfo();
        InvalidateMeasure();
    }

    /// <inheritdoc/>
    public Rect MakeVisible(Visual visual, Rect rectangle)
    {
        if (Owner is not { } owner || Tree.Above<ListBoxItem>(visual) is not { } tile || owner.ItemContainerGenerator.IndexFromContainer(tile) is not (>= 0 and var index)) return Rect.Empty;
        Show(Place(index, owner));
        return Place(index, owner);
    }

    /// <inheritdoc/>
    public void SetHorizontalOffset(double offset) { }
    /// <inheritdoc/>
    public void LineUp() => SetVerticalOffset(_top - 16);
    /// <inheritdoc/>
    public void LineDown() => SetVerticalOffset(_top + 16);
    /// <inheritdoc/>
    public void MouseWheelUp() => SetVerticalOffset(_top - 16 * SystemParameters.WheelScrollLines);
    /// <inheritdoc/>
    public void MouseWheelDown() => SetVerticalOffset(_top + 16 * SystemParameters.WheelScrollLines);
    /// <inheritdoc/>
    public void PageUp() => SetVerticalOffset(_top - _view.Height);
    /// <inheritdoc/>
    public void PageDown() => SetVerticalOffset(_top + _view.Height);
    /// <inheritdoc/>
    public void LineLeft() { }
    /// <inheritdoc/>
    public void LineRight() { }
    /// <inheritdoc/>
    public void PageLeft() { }
    /// <inheritdoc/>
    public void PageRight() { }
    /// <inheritdoc/>
    public void MouseWheelLeft() { }
    /// <inheritdoc/>
    public void MouseWheelRight() { }
}
#endif
