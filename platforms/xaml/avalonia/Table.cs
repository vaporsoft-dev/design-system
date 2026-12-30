using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Threading;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;
using Avalonia.Metadata;
using Avalonia.Threading;

namespace Vaporsoft;

/// <summary>Says which row of a <see cref="Table"/> was activated.</summary>
/// <param name="item">The item of the row.</param>
public sealed class TableRowEventArgs(object? item) : EventArgs
{
    /// <summary>The item of the row.</summary>
    public object? Item => item;
}

[TemplatePart("PART_Scroll", typeof(ScrollViewer))]
[TemplatePart("PART_Body", typeof(Control))]
[TemplatePart("PART_Header", typeof(TableCells))]
[TemplatePart("PART_Rows", typeof(TableRows))]
[PseudoClasses(":empty", ":inner")]
public partial class Table
{
    // The list box shows slots, one for each place in the list. Sorting puts
    // another item in a slot, so the rows on screen stay and only their texts change.
    internal sealed class Slot
    {
        public object? Item;
        public TableRow? Row;
    }

    const double HeaderHeight = 32;
    const int RowsInStack = 12;

    readonly AvaloniaList<Slot> _slots = [];
    readonly HashSet<INotifyPropertyChanged> _watched = new(ReferenceEqualityComparer.Instance);
    readonly Probe _probe = new();
    TableRows? _rows;
    TableCells? _header;
    Control? _body;
    ScrollViewer? _scroll;
    int _waiting;
    bool _updating;
    double _rowWidth = double.NaN, _laidOut = double.NaN;
    double[] _edges = [];

    // The columns that show.
    internal Column[] Shown { get; private set; } = [];

    /// <summary>The columns, from left to right.</summary>
    [Content]
    public AvaloniaList<Column> Columns { get; } = [];

    /// <summary>A row was double-clicked, or Enter was pressed on it.</summary>
    public event EventHandler<TableRowEventArgs>? Activated;

    static Table()
    {
        FocusableProperty.OverrideDefaultValue<Table>(false);
        ItemsSourceProperty.Changed.AddClassHandler<Table>((t, e) => t.Follow(e.OldValue as INotifyCollectionChanged, e.NewValue as INotifyCollectionChanged));
        SortColumnProperty.Changed.AddClassHandler<Table>((t, _) => t.Sorted());
        SortDescendingProperty.Changed.AddClassHandler<Table>((t, _) => t.Sorted());
        SelectedItemProperty.Changed.AddClassHandler<Table>((t, _) => t.Select(scroll: true));
        MultipleProperty.Changed.AddClassHandler<Table>((t, _) => t.Mode());
        RowHeightProperty.Changed.AddClassHandler<Table>((t, _) => t.InvalidateMeasure());
    }

    /// <summary>Makes a table.</summary>
    public Table()
    {
        Follow();
        Columns.CollectionChanged += (_, _) => ColumnsChanged();
        PseudoClasses.Set(":empty", true);
    }

    /// <summary>The items in the order in which they are shown.</summary>
    public IEnumerable<object?> Items => _slots.Select(s => s.Item);

    // ---------- rows ----------

    void Follow(INotifyCollectionChanged? before, INotifyCollectionChanged? now)
    {
        if (before != null) before.CollectionChanged -= SourceChanged;
        if (now != null && ((ILogical)this).IsAttachedToLogicalTree) now.CollectionChanged += SourceChanged;
        Refresh();
    }

    void SourceChanged(object? sender, NotifyCollectionChangedEventArgs e) => RefreshSoon();

    void ItemChanged(object? sender, PropertyChangedEventArgs e) { if (SortColumn != null) RefreshSoon(); }

    // Many changes in a row cost one refresh. Items may change on any thread.
    void RefreshSoon()
    {
        if (Interlocked.Exchange(ref _waiting, 1) == 0) Dispatcher.UIThread.Post(Refresh, DispatcherPriority.Background);
    }

    void Refresh()
    {
        Volatile.Write(ref _waiting, 0);
        var items = Sort(ItemsSource?.Cast<object?>().ToArray() ?? []);
        _updating = true;
        if (_slots.Count > items.Length) _slots.RemoveRange(items.Length, _slots.Count - items.Length);
        for (var i = 0; i < Math.Min(_slots.Count, items.Length); i++)
        {
            if (ReferenceEquals(_slots[i].Item, items[i])) continue;
            _slots[i].Item = items[i];
            _slots[i].Row?.Show(items[i]);
        }
        if (_slots.Count < items.Length) _slots.AddRange(items.Skip(_slots.Count).Select(item => new Slot { Item = item }).ToArray());
        PseudoClasses.Set(":empty", items.Length == 0);
        Watch(items);
        _updating = false;
        if (Multiple) { Keep(items); ShowPicks(); }
        else if (SelectedItem != null && Array.IndexOf(items, SelectedItem) < 0) SetCurrentValue(SelectedItemProperty, null);
        else Select(scroll: false);
        InvalidateMeasure();
    }

    void Watch(object?[] items)
    {
        var now = new HashSet<INotifyPropertyChanged>(items.OfType<INotifyPropertyChanged>(), ReferenceEqualityComparer.Instance);
        if (!((ILogical)this).IsAttachedToLogicalTree) now.Clear();
        foreach (var gone in _watched.Where(w => !now.Contains(w)).ToArray()) { gone.PropertyChanged -= ItemChanged; _watched.Remove(gone); }
        foreach (var item in now) if (_watched.Add(item)) item.PropertyChanged += ItemChanged;
    }

    /// <inheritdoc/>
    protected override void OnAttachedToLogicalTree(LogicalTreeAttachmentEventArgs e)
    {
        base.OnAttachedToLogicalTree(e);
        Kit.MarkInner(this, PseudoClasses);
        if (ItemsSource is INotifyCollectionChanged source) { source.CollectionChanged -= SourceChanged; source.CollectionChanged += SourceChanged; }
        Refresh();
    }

    /// <inheritdoc/>
    protected override void OnDetachedFromLogicalTree(LogicalTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromLogicalTree(e);
        if (ItemsSource is INotifyCollectionChanged source) source.CollectionChanged -= SourceChanged;
        foreach (var item in _watched) item.PropertyChanged -= ItemChanged;
        _watched.Clear();
    }

    // ---------- sorting ----------

    object?[] Sort(object?[] items)
    {
        if (SortColumn is not { } column || (column.SortBinding ?? column.Binding) is not { } binding) return items;
        var keys = _probe.Read(binding, items);
        var order = Enumerable.Range(0, items.Length);
        // Rows without a value stay last in both directions, and equal rows keep their order.
        var known = order.Where(i => keys[i] != null);
        known = SortDescending ? known.OrderByDescending(i => keys[i], Values.Order) : known.OrderBy(i => keys[i], Values.Order);
        return [.. known.Concat(order.Where(i => keys[i] == null)).Select(i => items[i])];
    }

    sealed class Values : IComparer<object?>
    {
        public static readonly Values Order = new();
        // "Item 2" comes before "Item 10".
        static readonly StringComparer Text = StringComparer.Create(CultureInfo.CurrentCulture, CompareOptions.IgnoreCase | CompareOptions.NumericOrdering);

        public int Compare(object? a, object? b) => a is not string && a is IComparable c && a.GetType() == b?.GetType() ? c.CompareTo(b) : Text.Compare(a?.ToString(), b?.ToString());
    }

    // Reads a binding for one item after the other.
    internal sealed class Probe : StyledElement
    {
        static readonly StyledProperty<object?> ValueProperty = AvaloniaProperty.Register<Probe, object?>("Value");

        public object?[] Read(BindingBase binding, object?[] items)
        {
            var values = new object?[items.Length];
            if (items.Length == 0) return values;
            DataContext = items[0];
            using var _ = this.Bind(ValueProperty, binding);
            for (var i = 0; i < items.Length; i++)
            {
                DataContext = items[i];
                values[i] = GetValue(ValueProperty);
            }
            return values;
        }
    }

    internal void SortBy(Column column)
    {
        if (!column.CanSort) return;
        if (SortColumn == column) SetCurrentValue(SortDescendingProperty, !SortDescending);
        else
        {
            SetCurrentValue(SortDescendingProperty, column.FirstSort == SortOrder.None ? column.IsNumber : column.FirstSort == SortOrder.Descending);
            SetCurrentValue(SortColumnProperty, column);
        }
    }

    void Sorted()
    {
        if (_header != null) foreach (var h in _header.Children.OfType<TableHeader>()) h.ShowSort(SortColumn == h.Column, SortDescending);
        Refresh();
    }

    // ---------- selection and keys ----------

    // Where a range of rows starts, and where the keys are.
    int _anchor, _at = -1;

    void Mode()
    {
        if (_rows != null) _rows.SelectionMode = Multiple ? SelectionMode.Multiple : SelectionMode.Single;
        if (!Multiple) Select(scroll: false);
    }

    // The app has selected one row, or the rows stand in another order.
    void Select(bool scroll)
    {
        if (_updating) return;
        var index = SelectedItem == null ? -1 : _slots.FindIndexOf(SelectedItem);
        _updating = true;
        _picks.Take(index < 0 ? [] : [_slots[index].Item!]);
        _anchor = _at = index;
        if (_rows != null)
        {
            var focused = _rows.IsKeyboardFocusWithin;
            _rows.SelectedIndex = index;
            if (scroll && index >= 0) _rows.ScrollIntoView(index);
            if (focused && index >= 0 && _rows.ContainerFromIndex(index) is { IsKeyboardFocusWithin: false } row) row.Focus();
        }
        _updating = false;
    }

    void ShowPicks() { if (_rows == null) return; _updating = true; Pick(Runs()); _updating = false; }

    void Pick(IReadOnlyList<(int First, int Count)> runs)
    {
        _rows!.Selection.BeginBatchUpdate();
        _rows.Selection.Clear();
        foreach (var (first, count) in runs) _rows.Selection.SelectRange(first, first + count - 1);
        _rows.Selection.EndBatchUpdate();
    }

    void RowSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (_updating) return;
        _updating = true;
        TakePicks([.. _rows!.SelectedItems!.OfType<Slot>()]);
        if (SelectedItem is not { } now || !_picks.Contains(now)) SetCurrentValue(SelectedItemProperty, _picks.FirstOrDefault());
        _updating = false;
    }

    void KeyPressed(object? sender, KeyEventArgs e)
    {
        var (shift, ctrl) = (Multiple && e.KeyModifiers.HasFlag(KeyModifiers.Shift), Multiple && (e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0);
        if (_slots.Count == 0 || !Multiple && e.KeyModifiers != KeyModifiers.None || e.KeyModifiers.HasFlag(KeyModifiers.Alt)) return;
        // A click has moved the keys to another row.
        if (_slots.FindIndex(s => s.Row is { IsFocused: true }) is var focused and >= 0 && focused != _at) { _at = focused; if (!shift) _anchor = focused; }
        if (_at < 0) _at = _anchor = _rows!.SelectedIndex;
        var at = _at;
        var page = Math.Max(1, (int)(_rows!.Bounds.Height / RowHeight) - 1);
        var to = e.Key switch
        {
            Key.Up => at - 1, Key.Down => at + 1,
            Key.PageUp => at - page, Key.PageDown => at + page,
            Key.Home => 0, Key.End => _slots.Count - 1,
            _ => -2,
        };
        if (e.Key == Key.Enter && at >= 0) Activate(_slots[at].Item);
        else if (e.Key == Key.A && ctrl) Pick([(0, _slots.Count)]);
        else if (e.Key == Key.Space && ctrl && at >= 0)
        {
            if (_rows.Selection.IsSelected(at)) _rows.Selection.Deselect(at); else _rows.Selection.Select(at);
            _anchor = at;
        }
        else if (to == -2) return;
        else
        {
            _at = to = Math.Clamp(to, 0, _slots.Count - 1);
            // Shift takes every row up to here, Ctrl only moves the keys.
            if (shift) Pick([(Math.Min(_anchor, to), Math.Abs(to - _anchor) + 1)]);
            else if (!ctrl) { _anchor = to; if (Multiple) Pick([(to, 1)]); else _rows.SelectedIndex = to; }
            _rows.ScrollIntoView(to);
            _rows.ContainerFromIndex(to)?.Focus(NavigationMethod.Directional);
        }
        e.Handled = true;
    }

    // By right click it opens at the pointer, by its key below the row.
    void Menu(object? sender, ContextRequestedEventArgs e)
    {
        if (RowMenu is not { } menu || ((e.Source as ILogical)?.FindLogicalAncestorOfType<TableRow>(true) ?? _rows!.ContainerFromIndex(_rows.SelectedIndex)) is not TableRow { Slot: { } slot } row) return;
        if (!_picks.Contains(slot.Item!)) SetCurrentValue(SelectedItemProperty, slot.Item);
        if (menu is PopupFlyoutBase popup) popup.ShowAt(row, e.TryGetPosition(row, out _)); else menu.ShowAt(row);
        e.Handled = true;
    }

    void Activate(object? item) => Activated?.Invoke(this, new(item));

    // ---------- layout ----------

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _header = e.NameScope.Get<TableCells>("PART_Header");
        _header.Table = this;
        _header.IsHeader = true;
        _body = e.NameScope.Get<Control>("PART_Body");
        _scroll = e.NameScope.Get<ScrollViewer>("PART_Scroll");
        _rows = e.NameScope.Get<TableRows>("PART_Rows");
        _rows.Table = this;
        _rows.ItemsSource = _slots;
        _rows.SelectionChanged += RowSelected;
        _rows.AddHandler(KeyDownEvent, KeyPressed, RoutingStrategies.Tunnel);
        _rows.ContextRequested += Menu;
        _rows.DoubleTapped += (_, a) => { if ((a.Source as ILogical)?.FindLogicalAncestorOfType<TableRow>(true) is { Slot: { } slot }) Activate(slot.Item); };
        ColumnsChanged();
        Mode();
        if (Multiple) ShowPicks(); else Select(scroll: true);
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        // In a stack a table has no height to fill: it is as high as its rows, up to a dozen, and scrolls the rest.
        var room = BorderThickness.Top + BorderThickness.Bottom;
        if (double.IsInfinity(availableSize.Height))
            availableSize = availableSize.WithHeight(HeaderHeight + room + (_slots.Count == 0 ? 260 : Math.Min(RowsInStack, _slots.Count) * RowHeight));
        if (_body != null && !double.IsInfinity(availableSize.Width))
            _body.Width = Math.Max(availableSize.Width - BorderThickness.Left - BorderThickness.Right, Shown.Sum(c => c.Width.IsAbsolute ? c.Width.Value : c.MinWidth));
        return base.MeasureOverride(availableSize);
    }

    internal void ColumnsChanged()
    {
        _laidOut = double.NaN;
        Shown = [.. Columns.Where(c => c.IsVisible)];
        foreach (var c in Columns) c.Table = this;
        if (SortColumn == null && Columns.FirstOrDefault(c => c.Sort != SortOrder.None) is { } first)
        {
            SetCurrentValue(SortDescendingProperty, first.Sort == SortOrder.Descending);
            SetCurrentValue(SortColumnProperty, first);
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
        var widths = Shown.Select(c => c.Width.IsAbsolute ? c.Width.Value : double.NaN).ToArray();
        // Share what is left. A column that would become too narrow keeps its least width, and the others share again.
        for (var again = true; again;)
        {
            again = false;
            var left = Math.Max(0, width - widths.Where(w => !double.IsNaN(w)).Sum());
            var open = Enumerable.Range(0, widths.Length).Where(i => double.IsNaN(widths[i])).ToArray();
            var shares = open.Sum(i => Share(Shown[i]));
            foreach (var i in open.Where(i => left * Share(Shown[i]) / shares < Shown[i].MinWidth)) { widths[i] = Shown[i].MinWidth; again = true; }
            if (!again) foreach (var i in open) widths[i] = left * Share(Shown[i]) / shares;
        }
        var edges = new double[widths.Length + 1];
        double at = 0;
        for (var i = 0; i < widths.Length; i++) edges[i + 1] = Math.Round(at += widths[i]);
        return _edges = edges;
    }

    static double Share(Column c) => c.Width.IsStar ? Math.Max(0.01, c.Width.Value) : 1;
}

internal static class SlotSearch
{
    public static int FindIndexOf(this AvaloniaList<Table.Slot> slots, object item)
    {
        for (var i = 0; i < slots.Count; i++) if (Equals(slots[i].Item, item)) return i;
        return -1;
    }

    public static int FindIndex(this AvaloniaList<Table.Slot> slots, Func<Table.Slot, bool> fits)
    {
        for (var i = 0; i < slots.Count; i++) if (fits(slots[i])) return i;
        return -1;
    }
}

public partial class Column
{
    internal Table? Table { get; set; }

    static Column()
    {
        WidthProperty.Changed.AddClassHandler<Column>((c, _) => c.Table?.WidthsChanged());
        MinWidthProperty.Changed.AddClassHandler<Column>((c, _) => c.Table?.WidthsChanged());
        IsVisibleProperty.Changed.AddClassHandler<Column>((c, _) => c.Table?.ColumnsChanged());
    }

    internal Control MakeCell()
    {
        if (CellTemplate != null)
            return new ContentControl { [!ContentControl.ContentProperty] = new CompiledBinding(), ContentTemplate = CellTemplate, Focusable = false, Classes = { "cell" }, VerticalContentAlignment = Avalonia.Layout.VerticalAlignment.Center };
        var cell = new TableCell { Format = Format };
        if (IsNumber) cell.Classes.Add("number");
        if (Binding != null) cell.Bind(TableCell.ValueProperty, Binding);
        return cell;
    }
}

/// <summary>The cells of a row or the headers of a <see cref="Table"/>, beside each other. Used by its template.</summary>
public sealed class TableCells : Panel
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
            if (Children[i] is TableGrip grip) { grip.Measure(new(TableGrip.Across, availableSize.Height)); continue; }
            Children[i].Measure(new(edges[i + 1] - edges[i], availableSize.Height));
            height = Math.Max(height, Children[i].DesiredSize.Height);
        }
        return new(Math.Min(edges[^1], availableSize.Width), height);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Table == null) return finalSize;
        var edges = Table.Edges(finalSize.Width, IsHeader);
        for (var i = 0; i < Children.Count; i++)
            if (Children[i] is TableGrip grip) grip.Arrange(new(Math.Min(edges[Array.IndexOf(Table.Shown, grip.Column) + 1] - TableGrip.Across / 2, Math.Max(0, finalSize.Width - TableGrip.Across)), 0, TableGrip.Across, finalSize.Height));
            else Children[i].Arrange(new(edges[i], 0, edges[i + 1] - edges[i], finalSize.Height));
        return finalSize;
    }
}

/// <summary>A text cell of a <see cref="Table"/>.</summary>
public sealed class TableCell : TextBlock
{
    internal static readonly StyledProperty<object?> ValueProperty = AvaloniaProperty.Register<TableCell, object?>("Value");

    static TableCell() => ValueProperty.Changed.AddClassHandler<TableCell>((c, e) => c.Write(e.NewValue));

    internal string? Format { get; init; }

    void Write(object? value) => Text = value == null ? "" : Format == null ? Convert.ToString(value, CultureInfo.CurrentCulture) : string.Format(CultureInfo.CurrentCulture, Format, value);
}

// The share of a row, behind its cells.
sealed class TableShare : Control
{
    internal static readonly StyledProperty<double> ValueProperty = AvaloniaProperty.Register<TableShare, double>("Value");
    internal static readonly StyledProperty<IBrush?> ForegroundProperty = AvaloniaProperty.Register<TableShare, IBrush?>("Foreground");

    static TableShare() => AffectsRender<TableShare>(ValueProperty, ForegroundProperty);

    public TableShare() => IsHitTestVisible = false;

    public override void Render(DrawingContext context)
    {
        if (GetValue(ValueProperty) is > 0 and var share && GetValue(ForegroundProperty) is { } brush) context.FillRectangle(brush, new(0, 0, Bounds.Width * Math.Min(1, share), Bounds.Height));
    }
}

/// <summary>The header of a column of a <see cref="Table"/>. A click sorts.</summary>
[PseudoClasses(":sorted", ":descending", ":number")]
public sealed class TableHeader : Button
{
    internal TableHeader(Column column)
    {
        Column = column;
        IsEnabled = true;
        Focusable = column.CanSort;
        IsHitTestVisible = column.CanSort;
        PseudoClasses.Set(":number", column.IsNumber);
        this[!ContentProperty] = column[!Column.TitleProperty];
    }

    /// <summary>The column.</summary>
    public Column Column { get; }

    internal void ShowSort(bool sorted, bool descending)
    {
        PseudoClasses.Set(":sorted", sorted);
        PseudoClasses.Set(":descending", sorted && descending);
        AutomationProperties.SetName(this, sorted ? $"{Column.Title}, sorted from {(descending ? "high to low" : "low to high")}" : Column.Title);
    }
}

/// <summary>The rows of a <see cref="Table"/>. Used by its template; only the rows in view exist.</summary>
public sealed class TableRows : ListBox
{
    internal Table? Table { get; set; }

    /// <summary>Makes the list.</summary>
    public TableRows() => AutoScrollToSelectedItem = false;

    /// <inheritdoc/>
    protected override bool NeedsContainerOverride(object? item, int index, out object? recycleKey)
    {
        recycleKey = DefaultRecycleKey;
        return true;
    }

    /// <inheritdoc/>
    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey) => new TableRow(Table!);

    /// <inheritdoc/>
    protected override void PrepareContainerForItemOverride(Control container, object? item, int index)
    {
        base.PrepareContainerForItemOverride(container, item, index);
        ((TableRow)container).Slot = (Table.Slot)item!;
    }

    /// <inheritdoc/>
    protected override void ClearContainerForItemOverride(Control container)
    {
        ((TableRow)container).Slot = null;
        base.ClearContainerForItemOverride(container);
    }
}

/// <summary>A row of a <see cref="Table"/>.</summary>
public sealed class TableRow : ListBoxItem
{
    readonly Table _table;

    readonly Control _rowContent;

    internal TableRow(Table table)
    {
        _table = table;
        // Without a context of their own the cells would look for their values in the slot.
        Cells = new TableCells { Table = table, DataContext = null };
        Content = Cells;
        if (table.RowShare is { } share)
        {
            var bar = new TableShare { DataContext = null, [!TableShare.ForegroundProperty] = new DynamicResourceExtension("Vs.Brush.CarmineTint") };
            bar[!DataContextProperty] = Cells[!DataContextProperty];
            bar.Bind(TableShare.ValueProperty, share);
            Content = new Panel { Children = { bar, Cells } };
        }
        _rowContent = (Control)Content;
        this[!HeightProperty] = table[!Table.RowHeightProperty];
        Rebuild();
    }

    internal TableCells Cells { get; }

    internal Table.Slot? Slot
    {
        get;
        set
        {
            if (field?.Row == this) field.Row = null;
            field = value;
            if (value == null) return;
            // ListBox may have put the slot in Content while preparing a recycled container.
            if (!ReferenceEquals(Content, _rowContent)) Content = _rowContent;
            value.Row = this;
            Show(value.Item);
        }
    }

    internal void Show(object? item) => DataContext = Cells.DataContext = item;

    internal void Rebuild()
    {
        Cells.Children.Clear();
        Cells.Children.AddRange(_table.Shown.Select(c => c.MakeCell()));
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    // A screen reader says the texts of the cells.
    sealed class Peer(TableRow row) : ListItemAutomationPeer(row)
    {
        protected override string? GetNameCore() => string.Join(", ", row.Cells.Children.OfType<TextBlock>().Select(t => t.Text).Where(t => !string.IsNullOrEmpty(t)));
    }
}
