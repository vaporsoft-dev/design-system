using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Threading;
#if WINUI
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using DispatcherQueuePriority = Microsoft.UI.Dispatching.DispatcherQueuePriority;
using VirtualKey = Windows.System.VirtualKey;
using ListBase = Microsoft.UI.Xaml.Controls.ListView;
using Many = Microsoft.UI.Xaml.Controls.ListViewSelectionMode;
using RowBase = Microsoft.UI.Xaml.Controls.ListViewItem;
#else
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using ListBase = System.Windows.Controls.ListBox;
using Many = System.Windows.Controls.SelectionMode;
using RowBase = System.Windows.Controls.ListBoxItem;
#endif

namespace Vaporsoft;

/// <summary>Says which row of a <see cref="Table"/> was activated.</summary>
/// <param name="item">The item of the row.</param>
public sealed partial class TableRowEventArgs(object? item) : EventArgs
{
    /// <summary>The item of the row.</summary>
    public object? Item => item;
}

[TemplatePart(Name = "PART_Body", Type = typeof(FrameworkElement))]
[TemplatePart(Name = "PART_Header", Type = typeof(TableCells))]
[TemplatePart(Name = "PART_Rows", Type = typeof(TableRows))]
#if WINUI
[ContentProperty(Name = nameof(Columns))]
#else
[ContentProperty(nameof(Columns))]
#endif
public partial class Table
{
    // The list shows slots, one for each place in it. Sorting puts another item
    // in a slot, so the rows on screen stay and only their texts change.
    internal sealed partial class Slot
    {
        public object? Item;
        public TableRow? Row;
    }

    // Many slots at once cost one message, not one each.
    sealed partial class Slots : ObservableCollection<Slot>
    {
        const int Few = 32;

        public void Fit(object?[] items)
        {
            if (Math.Abs(items.Length - Count) <= Few)
            {
                while (Count > items.Length) RemoveAt(Count - 1);
                while (Count < items.Length) Add(new Slot { Item = items[Count] });
                return;
            }
            while (Items.Count > items.Length) Items.RemoveAt(Items.Count - 1);
            while (Items.Count < items.Length) Items.Add(new Slot { Item = items[Items.Count] });
            OnPropertyChanged(new(nameof(Count)));
            OnPropertyChanged(new("Item[]"));
            OnCollectionChanged(new(NotifyCollectionChangedAction.Reset));
        }
    }

    const double HeaderHeight = 32;
    const int RowsInStack = 12;

    readonly Slots _slots = [];
    readonly HashSet<INotifyPropertyChanged> _watched = new(ReferenceEqualityComparer.Instance);
    readonly Probe _probe = new();
    TableRows? _rows;
    TableCells? _header;
    FrameworkElement? _body;
    int _waiting;
    bool _live, _updating;
    double _rowWidth = double.NaN, _laidOut = double.NaN;
    double[] _edges = [0];

    // The columns that show.
    internal Column[] Shown { get; private set; } = [];

    /// <summary>The columns, from left to right.</summary>
    public ObservableCollection<Column> Columns { get; } = [];

    /// <summary>A row was double-clicked, or Enter was pressed on it.</summary>
    public event EventHandler<TableRowEventArgs>? Activated;

    /// <summary>Defines the <see cref="IsEmpty"/> property.</summary>
    public static readonly DependencyProperty IsEmptyProperty = Kit.State<Table>(nameof(IsEmpty), true);
    /// <summary>Whether there are no rows.</summary>
    public bool IsEmpty => (bool)GetValue(IsEmptyProperty);

    /// <summary>Defines the <see cref="IsInner"/> property.</summary>
    public static readonly DependencyProperty IsInnerProperty = Kit.State<Table>(nameof(IsInner));
    /// <summary>Whether it stands in a section, which has the box.</summary>
    public bool IsInner => (bool)GetValue(IsInnerProperty);

    /// <summary>The items in the order in which they are shown.</summary>
    public IEnumerable<object?> Items => _slots.Select(s => s.Item);

    partial void Made()
    {
        Follow();
        Columns.CollectionChanged += (_, e) =>
        {
#if !WINUI
            foreach (var gone in e.OldItems?.OfType<Column>() ?? []) RemoveLogicalChild(gone);
            foreach (var column in e.NewItems?.OfType<Column>() ?? []) AddLogicalChild(column);
#endif
            ColumnsChanged();
        };
        Loaded += (_, _) => Live(true);
        Unloaded += (_, _) => Live(false);
    }

#if !WINUI
    /// <inheritdoc/>
    protected override IEnumerator LogicalChildren => Kit.Children(this, base.LogicalChildren, [.. Columns]);
#endif

    partial void Changed(DependencyPropertyChangedEventArgs e)
    {
        if (e.Property == ItemsSourceProperty)
        {
            if (e.OldValue is INotifyCollectionChanged before) before.CollectionChanged -= SourceChanged;
            if (_live && e.NewValue is INotifyCollectionChanged now) now.CollectionChanged += SourceChanged;
            Refresh();
        }
        else if (e.Property == SortColumnProperty || e.Property == SortDescendingProperty) Sorted();
        else if (e.Property == SelectedItemProperty) Select(scroll: true);
        else if (e.Property == RowHeightProperty) InvalidateMeasure();
        else if (e.Property == MultipleProperty) Mode();
    }

    // ---------- rows ----------

    // Listens to the items only while the table is on screen, so it does not keep them alive.
    void Live(bool live)
    {
        if (live == _live) return;
        _live = live;
        if (ItemsSource is INotifyCollectionChanged source)
        {
            if (live) source.CollectionChanged += SourceChanged;
            else source.CollectionChanged -= SourceChanged;
        }
        if (live)
        {
            SetValue(IsInnerProperty, Kit.IsInner(this));
            Refresh();
        }
        else Watch([]);
    }

    void SourceChanged(object? sender, NotifyCollectionChangedEventArgs e) => RefreshSoon();

    void ItemChanged(object? sender, PropertyChangedEventArgs e) => RefreshSoon();

    // Many changes in a row cost one refresh. Items may change on any thread.
    void RefreshSoon()
    {
        if (Interlocked.Exchange(ref _waiting, 1) != 0) return;
#if WINUI
        DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, Refresh);
#else
        Dispatcher.BeginInvoke(Refresh, DispatcherPriority.Background);
#endif
    }

    void Refresh()
    {
        Volatile.Write(ref _waiting, 0);
        var items = Sort(ItemsSource?.Cast<object?>().ToArray() ?? []);
        _updating = true;
        for (var i = 0; i < Math.Min(_slots.Count, items.Length); i++)
        {
            if (ReferenceEquals(_slots[i].Item, items[i])) continue;
            _slots[i].Item = items[i];
            _slots[i].Row?.Show(items[i]);
        }
        _slots.Fit(items);
        SetValue(IsEmptyProperty, items.Length == 0);
        // The order can change with a value, but only in a sorted table.
        Watch(_live && SortColumn != null ? items : []);
        _updating = false;
        if (Multiple) { Keep(items); ShowPicks(); }
        else if (SelectedItem != null && Array.IndexOf(items, SelectedItem) < 0) Kit.Write(this, SelectedItemProperty, null);
        else Select(scroll: false);
        InvalidateMeasure();
    }

    void Watch(object?[] items)
    {
        var now = new HashSet<INotifyPropertyChanged>(items.OfType<INotifyPropertyChanged>(), ReferenceEqualityComparer.Instance);
        foreach (var gone in _watched.Where(w => !now.Contains(w)).ToArray()) { gone.PropertyChanged -= ItemChanged; _watched.Remove(gone); }
        foreach (var item in now) if (_watched.Add(item)) item.PropertyChanged += ItemChanged;
    }

    // ---------- sorting ----------

    object?[] Sort(object?[] items) =>
        SortColumn is { } column && (column.SortBinding ?? column.Binding) is { } binding ? Numbers.Sort(items, _probe.Read(binding, items), SortDescending) : items;

    // Reads a binding for one item after the other.
    internal sealed partial class Probe : FrameworkElement
    {
        static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(object), typeof(Probe), new PropertyMetadata(null));

        public object?[] Read(BindingBase binding, object?[] items)
        {
            var values = new object?[items.Length];
            if (items.Length == 0) return values;
            DataContext = items[0];
            SetBinding(ValueProperty, binding);
            for (var i = 0; i < items.Length; i++)
            {
                DataContext = items[i];
                values[i] = GetValue(ValueProperty);
            }
            ClearValue(ValueProperty);
            DataContext = null;
            return values;
        }
    }

    internal void SortBy(Column column)
    {
        if (!column.CanSort) return;
        if (SortColumn == column) Kit.Write(this, SortDescendingProperty, !SortDescending);
        else
        {
            Kit.Write(this, SortDescendingProperty, column.FirstSort == SortOrder.None ? column.IsNumber : column.FirstSort == SortOrder.Descending);
            Kit.Write(this, SortColumnProperty, column);
        }
    }

    void Sorted()
    {
        if (_header != null) foreach (var h in _header.Children.OfType<TableHeader>()) h.ShowSort(SortColumn == h.Column, SortDescending);
        Refresh();
    }

    // ---------- selection and keys ----------

    void Mode()
    {
        if (_rows != null) _rows.SelectionMode = Multiple ? Many.Extended : Many.Single;
        if (!Multiple) Select(scroll: false);
    }

    // The app has selected one row, or the rows stand in another order.
    void Select(bool scroll)
    {
        if (_updating) return;
        var index = -1;
        for (var i = 0; SelectedItem != null && index < 0 && i < _slots.Count; i++) if (Equals(_slots[i].Item, SelectedItem)) index = i;
        _updating = true;
        _picks.Take(index < 0 ? [] : [_slots[index].Item!]);
        if (_rows != null)
        {
            if (Multiple) _rows.Pick(_slots, index < 0 ? [] : [(index, 1)]);
            else _rows.SelectedIndex = index;
            if (scroll && index >= 0) _rows.ScrollIntoView(_slots[index]);
        }
        _updating = false;
    }

    void ShowPicks()
    {
        if (_rows == null) return;
        _updating = true;
        if (Multiple) _rows.Pick(_slots, Runs());
        else _rows.SelectedIndex = Runs() is [var first, ..] ? first.First : -1;
        _updating = false;
    }

    void RowSelected(object sender, SelectionChangedEventArgs e)
    {
        if (_updating) return;
        _updating = true;
        TakePicks(Multiple ? [.. _rows!.SelectedItems.OfType<Slot>()] : _rows!.SelectedItem is Slot one ? [one] : []);
        if (SelectedItem is not { } now || !_picks.Contains(now)) Kit.Write(this, SelectedItemProperty, _picks.FirstOrDefault());
        _updating = false;
    }

#if WINUI
    void KeyPressed(object sender, KeyRoutedEventArgs e)
    {
        var enter = e.Key == VirtualKey.Enter;
#else
    void KeyPressed(object sender, KeyEventArgs e)
    {
        var enter = e.Key == Key.Enter;
#endif
        if (!enter || _rows!.SelectedIndex < 0) return;
        Activate(_slots[_rows.SelectedIndex].Item);
        e.Handled = true;
    }

#if WINUI
    // By right click it opens at the pointer, by its key below the row.
    void Menu(UIElement sender, ContextRequestedEventArgs e)
    {
        if (RowMenu is not { } menu || (Tree.Above<TableRow>(e.OriginalSource) ?? _rows!.ContainerFromIndex(_rows.SelectedIndex) as TableRow) is not { } row) return;
        if (!_picks.Contains(row.Item!)) Kit.Write(this, SelectedItemProperty, row.Item);
        // The cells hold the item, so the menu can bind to it.
        if (e.TryGetPosition(row.Cells, out var at)) menu.ShowAt(row.Cells, new() { Position = at });
        else menu.ShowAt(row.Cells);
        e.Handled = true;
    }
#endif

    internal void Activate(object? item) => Activated?.Invoke(this, new(item));

    // ---------- layout ----------

    /// <inheritdoc/>
#if WINUI
    protected
#else
    public
#endif
    override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _header = (TableCells)GetTemplateChild("PART_Header");
        _header.Table = this;
        _header.IsHeader = true;
        _body = (FrameworkElement)GetTemplateChild("PART_Body");
        _rows = (TableRows)GetTemplateChild("PART_Rows");
        _rows.Table = this;
        _rows.ItemsSource = _slots;
        _rows.SelectionChanged += RowSelected;
        _rows.PreviewKeyDown += KeyPressed;
#if WINUI
        _rows.ContextRequested += Menu;
#endif
        ColumnsChanged();
        Mode();
        if (Multiple) ShowPicks(); else Select(scroll: true);
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        // In a stack a table has no height to fill: it is as high as its rows, up to a dozen, and scrolls the rest.
        var frame = BorderThickness;
        if (double.IsInfinity(availableSize.Height))
            availableSize = new Size(availableSize.Width, HeaderHeight + frame.Top + frame.Bottom + (_slots.Count == 0 ? 260 : Math.Min(RowsInStack, _slots.Count) * RowHeight));
        if (_body != null && !double.IsInfinity(availableSize.Width))
            _body.Width = Math.Max(0, Math.Max(availableSize.Width - frame.Left - frame.Right, Shown.Sum(c => c.Width.IsAbsolute ? c.Width.Value : c.MinWidth)));
        return base.MeasureOverride(availableSize);
    }

    internal void ColumnsChanged()
    {
        _laidOut = double.NaN;
        Shown = Columns.Where(c => c.IsVisible).ToArray();
        foreach (var c in Columns) c.Table = this;
        if (SortColumn == null && Columns.FirstOrDefault(c => c.Sort != SortOrder.None) is { } first)
        {
            Kit.Write(this, SortDescendingProperty, first.Sort == SortOrder.Descending);
            Kit.Write(this, SortColumnProperty, first);
        }
        if (_header == null) return;
        _header.Children.Clear();
        foreach (var c in Shown)
        {
            var h = new TableHeader(c);
            h.Click += (_, _) => SortBy(c);
            h.ShowSort(SortColumn == c, SortDescending);
            _header.Children.Add(h);
        }
        AddGrips();
        foreach (var slot in _slots) slot.Row?.Rebuild();
        InvalidateMeasure();
    }

    internal void WidthsChanged()
    {
        _laidOut = double.NaN;
        InvalidateMeasure();
        _header?.InvalidateMeasure();
        foreach (var slot in _slots) slot.Row?.Cells.InvalidateMeasure();
    }

    /// <summary>The left edges of the columns, and the right edge of the last one. The rows decide the width: a scrollbar can stand beside them.</summary>
    internal double[] Edges(double width, bool header)
    {
        if (header && !double.IsNaN(_rowWidth) && _slots.Count > 0) width = _rowWidth;
        else if (!header && width != _rowWidth) { _rowWidth = width; _header?.InvalidateMeasure(); }
        if (width == _laidOut) return _edges;
        _laidOut = width;
        return _edges = Numbers.Edges(width, Shown.Select(c => (c.Width.IsAbsolute ? c.Width.Value : double.NaN, c.Width.IsStar ? Math.Max(0.01, c.Width.Value) : 1, c.MinWidth)).ToArray());
    }
}

public partial class Column
{
    internal Table? Table { get; set; }

    partial void Changed(DependencyPropertyChangedEventArgs e)
    {
        if (e.Property == WidthProperty || e.Property == MinWidthProperty) Table?.WidthsChanged();
        else if (e.Property == IsVisibleProperty) Table?.ColumnsChanged();
    }

    internal FrameworkElement MakeCell()
    {
        if (CellTemplate != null)
        {
            var cell = new ContentControl { ContentTemplate = CellTemplate, Margin = new Thickness(12, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center, IsTabStop = false };
            cell.SetBinding(ContentControl.ContentProperty, new Binding());
            return cell;
        }
        var text = new TextBlock();
        TableText.SetFormat(text, Format);
        VaporsoftTheme.Dress(text, IsNumber ? "Vs.Table.Number" : "Vs.Table.Text");
        if (Binding != null) text.SetBinding(TableText.ValueProperty, Binding);
        return text;
    }
}

/// <summary>Writes the value of a cell of a <see cref="Table"/> in a TextBlock.</summary>
static class TableText
{
    public static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached("Value", typeof(object), typeof(TableText), new PropertyMetadata(null, (d, e) =>
    {
        var text = (TextBlock)d;
        text.Text = Kit.Write(e.NewValue, (string?)text.GetValue(FormatProperty)) ?? "";
    }));

    static readonly DependencyProperty FormatProperty = DependencyProperty.RegisterAttached("Format", typeof(string), typeof(TableText), new PropertyMetadata(null));
    public static void SetFormat(TextBlock text, string? format) => text.SetValue(FormatProperty, format);
}

/// <summary>The cells of a row or the headers of a <see cref="Table"/>, beside each other. Used by its template.</summary>
public sealed partial class TableCells : Panel
{
    internal Table? Table { get; set; }
    internal bool IsHeader { get; set; }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        if (Table == null || double.IsInfinity(availableSize.Width)) return default;
        var edges = Table.Edges(availableSize.Width, IsHeader);
        double height = 0;
        for (var i = 0; i < Children.Count; i++)
        {
            if (Children[i] is TableGrip grip) { grip.Measure(new Size(TableGrip.Across, availableSize.Height)); continue; }
            Children[i].Measure(new Size(edges[i + 1] - edges[i], availableSize.Height));
            height = Math.Max(height, Children[i].DesiredSize.Height);
        }
        return new Size(Math.Min(edges[^1], availableSize.Width), height);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Table == null) return finalSize;
        var edges = Table.Edges(finalSize.Width, IsHeader);
        for (var i = 0; i < Children.Count; i++)
            if (Children[i] is TableGrip grip) grip.Arrange(new Rect(Math.Min(edges[Array.IndexOf(Table.Shown, grip.Column) + 1] - TableGrip.Across / 2, Math.Max(0, finalSize.Width - TableGrip.Across)), 0, TableGrip.Across, finalSize.Height));
            else Children[i].Arrange(new Rect(edges[i], 0, edges[i + 1] - edges[i], finalSize.Height));
        return finalSize;
    }
}

/// <summary>The share of a row of a <see cref="Table"/>, as a bar behind its cells. Used by its template.</summary>
public sealed partial class TableShare : Panel
{
    /// <summary>Defines the <see cref="Share"/> property.</summary>
    public static readonly DependencyProperty ShareProperty = DependencyProperty.Register(nameof(Share), typeof(double), typeof(TableShare), new PropertyMetadata(0.0, (d, _) => ((TableShare)d).InvalidateArrange()));
    /// <summary>Defines the <see cref="Fill"/> property.</summary>
    public static readonly DependencyProperty FillProperty = DependencyProperty.Register(nameof(Fill), typeof(Brush), typeof(TableShare), new PropertyMetadata(null, (d, e) => ((Border)((TableShare)d).Children[0]).Background = (Brush?)e.NewValue));

    /// <summary>Makes the bar.</summary>
    public TableShare()
    {
        IsHitTestVisible = false;
        Children.Add(new Border());
    }

    /// <summary>How long it is, from 0 to 1.</summary>
    public double Share { get => (double)GetValue(ShareProperty); set => SetValue(ShareProperty, value); }
    /// <summary>Its colour.</summary>
    public Brush? Fill { get => (Brush?)GetValue(FillProperty); set => SetValue(FillProperty, value); }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        Children[0].Measure(new(0, 0));
        return new(0, 0);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        Children[0].Arrange(new(0, 0, finalSize.Width * (double.IsFinite(Share) ? Math.Clamp(Share, 0, 1) : 0), finalSize.Height));
        return finalSize;
    }
}

/// <summary>The header of a column of a <see cref="Table"/>. A click sorts.</summary>
public sealed partial class TableHeader : Button
{
    /// <summary>Defines the <see cref="IsSorted"/> property.</summary>
    public static readonly DependencyProperty IsSortedProperty = Kit.State<TableHeader>(nameof(IsSorted));
    /// <summary>Whether the table is sorted by this column.</summary>
    public bool IsSorted => (bool)GetValue(IsSortedProperty);

    /// <summary>Defines the <see cref="Arrow"/> property.</summary>
    public static readonly DependencyProperty ArrowProperty = DependencyProperty.Register(nameof(Arrow), typeof(string), typeof(TableHeader), new PropertyMetadata("chevron-up"));
    /// <summary>The icon that shows the direction.</summary>
    public string Arrow => (string)GetValue(ArrowProperty);

    internal TableHeader(Column column)
    {
        DefaultStyleKey = typeof(TableHeader);
        Column = column;
        IsTabStop = column.CanSort;
        IsHitTestVisible = column.CanSort;
        HorizontalContentAlignment = column.IsNumber ? HorizontalAlignment.Right : HorizontalAlignment.Left;
        SetBinding(ContentProperty, new Binding { Source = column, Path = new PropertyPath(nameof(Column.Title)) });
    }

    /// <summary>The column.</summary>
    public Column Column { get; }

    internal void ShowSort(bool sorted, bool descending)
    {
        SetValue(IsSortedProperty, sorted);
        SetValue(ArrowProperty, descending ? "chevron-down" : "chevron-up");
        AutomationProperties.SetName(this, sorted ? $"{Column.Title}, sorted from {(descending ? "high to low" : "low to high")}" : Column.Title ?? "");
    }
}

/// <summary>The rows of a <see cref="Table"/>. Used by its template; only the rows in view exist.</summary>
public sealed partial class TableRows : ListBase
{
    internal Table? Table { get; set; }

    /// <summary>Makes the list.</summary>
    public TableRows() => DefaultStyleKey = typeof(TableRows);

    // Many rows at once cost one message.
#if WINUI
    internal void Pick(IList<Table.Slot> all, List<(int First, int Count)> runs)
    {
        if (all.Count > 0) DeselectRange(new(0, (uint)all.Count));
        foreach (var (first, count) in runs) SelectRange(new(first, (uint)count));
    }
#else
    internal void Pick(IList<Table.Slot> all, List<(int First, int Count)> runs) => SetSelectedItems(runs.SelectMany(r => all.Skip(r.First).Take(r.Count)).ToList());
#endif

    /// <inheritdoc/>
    protected override bool IsItemItsOwnContainerOverride(object item) => false;

    /// <inheritdoc/>
    protected override DependencyObject GetContainerForItemOverride() => new TableRow(Table!);

    /// <inheritdoc/>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        ((TableRow)element).Take((Table.Slot)item);
    }

    /// <inheritdoc/>
    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        ((TableRow)element).Take(null);
        base.ClearContainerForItemOverride(element, item);
    }
}

/// <summary>A row of a <see cref="Table"/>.</summary>
public sealed partial class TableRow : RowBase
{
    readonly Table _table;
    Table.Slot? _slot;
    TableShare? _share;

    internal object? Item => _slot?.Item;

    internal TableRow(Table table)
    {
        DefaultStyleKey = typeof(TableRow);
        _table = table;
        // Without a context of their own the cells would look for their values in the slot.
        Cells = new TableCells { Table = table, DataContext = null };
#if !WINUI
        Content = Cells;
        SetBinding(ContextMenuProperty, new Binding { Source = table, Path = new PropertyPath(nameof(Table.RowMenu)) });
        ContextMenuOpening += (_, _) =>
        {
            if (ContextMenu == null) return;
            if (!_table.SelectedItems.Contains(Item!)) Kit.Write(_table, Table.SelectedItemProperty, Item);
            ContextMenu.DataContext = Item;
        };
#endif
        SetBinding(HeightProperty, new Binding { Source = table, Path = new PropertyPath(nameof(Table.RowHeight)) });
        Rebuild();
    }

    internal TableCells Cells { get; }

    internal void Take(Table.Slot? slot)
    {
        if (_slot?.Row == this) _slot.Row = null;
        _slot = slot;
        if (slot == null) return;
        slot.Row = this;
        Show(slot.Item);
    }

    internal void Show(object? item)
    {
        Cells.DataContext = item;
        if (_share != null) _share.DataContext = item;
    }

    // The bar behind the cells.
    void Share()
    {
        if (_table.RowShare is not { } share || GetTemplateChild("PART_Share") is not TableShare bar) return;
        bar.DataContext = Item;
        bar.SetBinding(TableShare.ShareProperty, share);
        _share = bar;
    }

    internal void Rebuild()
    {
        Cells.Children.Clear();
        foreach (var c in _table.Shown) Cells.Children.Add(c.MakeCell());
    }

    /// <inheritdoc/>
#if WINUI
    // The list of WinUI keeps putting the slot in Content, so the template has a place for the cells.
    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        ((Border)GetTemplateChild("PART_Cells")).Child = Cells;
        Share();
    }

    /// <inheritdoc/>
    protected override void OnDoubleTapped(DoubleTappedRoutedEventArgs e)
    {
        base.OnDoubleTapped(e);
        _table.Activate(_slot?.Item);
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    // A screen reader says the texts of the cells.
    sealed partial class Peer(TableRow row) : ListViewItemAutomationPeer(row)
    {
        protected override string GetNameCore() => row.Words;
    }
#else
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        Share();
    }

    /// <inheritdoc/>
    protected override void OnMouseDoubleClick(MouseButtonEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnMouseDoubleClick(e);
        if (e.ChangedButton == MouseButton.Left) _table.Activate(_slot?.Item);
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    // A screen reader says the texts of the cells.
    sealed class Peer(TableRow row) : ListBoxItemWrapperAutomationPeer(row)
    {
        protected override string GetNameCore() => row.Words;
    }
#endif

    internal string Words => string.Join(", ", Cells.Children.OfType<TextBlock>().Select(t => t.Text).Where(t => !string.IsNullOrEmpty(t)));
}
