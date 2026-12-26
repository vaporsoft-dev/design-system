#nullable enable
using System.Collections.ObjectModel;
using System.Collections.Specialized;

namespace Vaporsoft;

// What the table does in the same way everywhere: several rows at once, and the widths of its columns.

/// <summary>A list that can change as a whole.</summary>
sealed partial class Picks : ObservableCollection<object>
{
    public void Take(List<object> items)
    {
        if (Items.SequenceEqual(items, ReferenceEqualityComparer.Instance)) return;
        Items.Clear();
        foreach (var item in items) Items.Add(item);
        OnPropertyChanged(new(nameof(Count)));
        OnPropertyChanged(new("Item[]"));
        OnCollectionChanged(new(NotifyCollectionChangedAction.Reset));
    }
}

public partial class Table
{
    const double Least = 32, Most = 480, WidthStep = 16;

    readonly Picks _picks = [];

    /// <summary>The selected rows. An app can add and remove items while <see cref="Multiple"/> is on.</summary>
    public ObservableCollection<object> SelectedItems => _picks;

    /// <summary>Other rows were selected.</summary>
    public event EventHandler? SelectionChanged;

    void Follow() => _picks.CollectionChanged += (_, _) =>
    {
        if (!_updating)
        {
            // The app has changed them.
            _updating = true;
            Chrome.Set(this, SelectedItemProperty, _picks.FirstOrDefault());
            _updating = false;
            ShowPicks();
        }
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    };

    // The person has selected rows in the list.
    void TakePicks(List<Slot> selected)
    {
        var chosen = selected.ToHashSet();
        _picks.Take([.. _slots.Where(chosen.Contains).Select(s => s.Item!)]);
    }

    // What is gone from the list is not selected any more.
    void Keep(object?[] items)
    {
        var there = new HashSet<object>(items.OfType<object>());
        _updating = true;
        _picks.Take([.. _picks.Where(there.Contains)]);
        if (SelectedItem is not { } now || !_picks.Contains(now)) Chrome.Set(this, SelectedItemProperty, _picks.FirstOrDefault());
        _updating = false;
    }

    /// <summary>Runs of slots that hold a selected item.</summary>
    List<(int First, int Count)> Runs()
    {
        var chosen = new HashSet<object>(_picks);
        var runs = new List<(int First, int Count)>();
        for (var i = 0; i < _slots.Count && chosen.Count > 0; i++)
        {
            if (_slots[i].Item is not { } item || !chosen.Contains(item)) continue;
            if (runs.Count > 0 && runs[^1] is var last && last.First + last.Count == i) runs[^1] = (last.First, last.Count + 1);
            else runs.Add((i, 1));
        }
        return runs;
    }

    // ---------- widths ----------

    /// <summary>Gives a column a width in pixels. Those before it stay as they are, and those after it share what is left.</summary>
    internal void Resize(Column column, double width)
    {
        var at = Array.IndexOf(Shown, column);
        if (at < 0) return;
        var edges = _edges;
        for (var i = 0; i < at && i + 1 < edges.Length; i++) if (!Shown[i].Width.IsAbsolute) Chrome.Set(Shown[i], Column.WidthProperty, new GridLength(edges[i + 1] - edges[i]));
        Chrome.Set(column, Column.WidthProperty, new GridLength(Math.Max(Math.Max(Least, column.MinWidth), Math.Round(width))));
    }

    internal double WidthOf(Column column) => Array.IndexOf(Shown, column) is var at && at >= 0 && at + 1 < _edges.Length ? _edges[at + 1] - _edges[at] : 0;

    /// <summary>Makes a column as wide as the widest text that can be seen in it.</summary>
    internal void Fit(Column column)
    {
        var at = Array.IndexOf(Shown, column);
        if (at < 0 || _header == null) return;
        double widest = 0;
        void Ask(Element element) { element.InvalidateMeasure(); element.Measure(new(double.PositiveInfinity, double.PositiveInfinity)); widest = Math.Max(widest, element.DesiredSize.Width); element.InvalidateMeasure(); }
        if (_header.Children.OfType<TableHeader>().ElementAtOrDefault(at) is { } header) Ask(header);
        foreach (var slot in _slots) if (slot.Row is { } row && at < row.Cells.Children.Count) Ask((Element)row.Cells.Children[at]!);
        Resize(column, Math.Min(Most, Math.Ceiling(widest) + 1));
        WidthsChanged();
    }

    void AddGrips()
    {
        foreach (var header in _header!.Children.OfType<TableHeader>().ToArray())
        {
            if (!header.Column.CanResize) continue;
            _header.Children.Add(new TableGrip(this, header.Column));
            Ui.OnKey(header, key =>
            {
                if (key is not { Shift: true, Plain: true, Key: "Left" or "Right" }) return false;
                Resize(header.Column, WidthOf(header.Column) + (key.Key == "Left" ? -WidthStep : WidthStep));
                return true;
            });
            Ui.Help(header, "Shift and the left or right arrow change its width.");
        }
    }
}

/// <summary>The edge between two headers of a <see cref="Table"/>. People drag it to give the column before it another width, and a double click fits it to its texts.</summary>
sealed partial class TableGrip : Grip
{
    public const double Across = 9;

    readonly Border _line = new() { Width = 1, HorizontalAlignment = HorizontalAlignment.Center, Opacity = 0 };
    bool _over, _drags;
    double _from;

    public TableGrip(Table table, Column column)
    {
        Column = column;
        Children.Add(_line);
        this.Clear().Quiet();
        Ui.OnHover(this, on => { _over = on; Light(); });
        Ui.OnDrag(this, () => { _from = table.WidthOf(column); _drags = true; Light(); }, by => table.Resize(column, _from + by), () => { _drags = false; Light(); }, () => table.Fit(column));
        Light();
    }

    /// <summary>The column that it changes.</summary>
    public Column Column { get; }

    void Light()
    {
        _line.Fill(_drags ? "Carmine" : "LineStrong");
        _line.Opacity = _over || _drags ? 1 : 0;
        _line.Width = _drags ? 2 : 1;
    }
}
