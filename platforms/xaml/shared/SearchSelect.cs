#nullable enable
using System.Collections.ObjectModel;

namespace Vaporsoft;

// A choice out of many, narrowed down by typing.

public partial class SearchSelect
{
    TextBox? _field;
    Tap? _key;
    Drop? _drop;
    Choices? _list;
    Element? _foot;
    TextBlock? _count;
    // The text that the control wrote itself: anything else in the field is typed.
    string _wrote = "";
    bool _sets;
    readonly Table.Probe _probe = new();

    /// <summary>Another choice was made.</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>The choices, while <see cref="Multiple"/> is on.</summary>
    public ObservableCollection<object> SelectedItems { get; } = [];

    partial void Made() => SelectedItems.CollectionChanged += (_, _) => { if (_sets) return; Refresh(); SelectionChanged?.Invoke(this, EventArgs.Empty); };

    partial void Set(Prop property)
    {
        if (property == IsOpenProperty) Turn();
        if (property == SelectedItemProperty && !Multiple) SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    private protected override Element Build()
    {
        _field = Ui.Field(Called("Choose"));
        (_field.Padding, _field.MinWidth) = (new(12, 0, 34, 0), 160);
        _field.TextChanged += (_, _) => { if ((_field.Text ?? "") == _wrote) return; _wrote = "\0"; if (IsOpen) List(); else Chrome.Set(this, IsOpenProperty, true); };
        Ui.OnPress(_field, () => Chrome.Set(this, IsOpenProperty, true));
        Ui.OnKey(_field, Pressed);
        Ui.OnFocus(_field, on => { if (!on && !(_drop is { IsOpen: true } && Ui.HasFocus(_list!.View))) Chrome.Set(this, IsOpenProperty, false); });
        Ui.Help(_field, "Type to narrow the list down, and go through it with the arrow keys.");
        _key = new Tap(() => { var open = !IsOpen; Ui.Focus(_field); Chrome.Set(this, IsOpenProperty, open); })
        {
            Width = 30, Height = 30, HorizontalAlignment = HorizontalAlignment.Right, Margin = new(1), Content = new Icon { Kind = "chevron-down", Size = 14 }, Shade = tap => ((Icon)tap.Content!).Ink(tap.Over ? "Ink" : "Soft"),
        };
        Ui.TabStop(_key, false);
        Chrome.Name(_key, "Open the list", tip: false);
        var place = Pieces.Over(_field, _key);
        _list = new("Choices", 32, 288, Take);
        _count = Ui.Text("", 11, "Mute", "Mono");
        _count.VerticalAlignment = VerticalAlignment.Center;
        var gap = new Border();
        var clear = Pieces.Link("Clear", "Soft", () => { Change(() => SelectedItems.Clear()); List(); Ui.Focus(_field); });
        Ui.TabStop(clear, false);
        var line = Flex.Row(12, _count, gap, clear).Grow(gap);
        line.Margin = new(12, 0, 12, 0);
        _foot = Flex.Column(0, Pieces.Rule("Line"), new Border { Height = 32, Child = line }.Fill("Alt"));
        _drop = new(this, Ui.Card(Flex.Column(0, _list.View, _foot)), wide: true, host: place);
        _drop.Closed += () => { if (IsOpen) Chrome.Set(this, IsOpenProperty, false); };
        Ui.Role(this, Role.Group);
        if (IsOpen) Ui.Later(this, Turn);
        return place;
    }

    void Turn()
    {
        if (_drop == null || _drop.IsOpen == IsOpen) return;
        if (!IsOpen) { _drop.Close(); Write(Written); return; }
        List();
        _drop.Open();
        if (_wrote != "\0") _field!.SelectAll();
    }

    bool Pressed(Stroke key)
    {
        if (key.Key is "Down" or "Up" or "F4" && !IsOpen) { Chrome.Set(this, IsOpenProperty, true); return true; }
        if (!IsOpen)
        {
            if (key is { Key: "Delete" or "Backspace", Plain: true } && !Multiple && SelectedItem != null && Ui.Selected(_field!) == (_field!.Text?.Length ?? 0)) { Chrome.Set(this, SelectedItemProperty, null); return true; }
            return false;
        }
        if (_list!.Keys(key)) return true;
        switch (key.Key)
        {
            case "Enter": if (_list.Current is { } choice) Take(choice); return true;
            case "Escape": case "F4": Chrome.Set(this, IsOpenProperty, false); _field!.SelectAll(); return true;
            // An empty field takes back the last of several choices.
            case "Backspace" when Multiple && string.IsNullOrEmpty(_field!.Text) && SelectedItems.Count > 0: Change(() => SelectedItems.RemoveAt(SelectedItems.Count - 1)); List(); return true;
            default: return false;
        }
    }

    void Take(Hit choice)
    {
        if (!Multiple)
        {
            Chrome.Set(this, SelectedItemProperty, choice.Of);
            Chrome.Set(this, IsOpenProperty, false);
            Ui.Focus(_field!);
            _field!.SelectAll();
            return;
        }
        Change(() => { if (!SelectedItems.Remove(choice.Of!)) SelectedItems.Add(choice.Of!); });
        List(choice.Of);
        Ui.Focus(_field!);
        // What was typed has done its work: the next letters start a new search.
        _field!.SelectAll();
    }

    void Change(Action act)
    {
        _sets = true;
        act();
        _sets = false;
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    // ---------- the list ----------

    string[] Read(BindingBase? binding, object?[] items) => binding == null ? [] : [.. _probe.Read(binding, items).Select(v => v?.ToString() ?? "")];
    string[] Titles(object?[] items) => TitleBinding == null ? [.. items.Select(i => i?.ToString() ?? "")] : Read(TitleBinding, items);

    void List(object? at = null)
    {
        var items = ItemsSource?.Cast<object?>().ToArray() ?? [];
        var (titles, details, groups) = (Titles(items), Read(DetailBinding, items), Read(GroupBinding, items));
        var query = _wrote == "\0" ? _field!.Text ?? "" : "";
        var found = new List<(int At, int Fit, List<(int, int)> Marks)>();
        for (var i = 0; i < items.Length; i++)
        {
            var marks = new List<(int, int)>();
            var fit = Find.In(titles[i], query, marks) ?? (Find.In($"{titles[i]} {details.ElementAtOrDefault(i)} {groups.ElementAtOrDefault(i)}", query) is { } far ? 3 + far : null as int?);
            if (fit is { } good) found.Add((i, good, marks));
        }
        var ordered = found.GroupBy(f => groups.ElementAtOrDefault(f.At)).OrderBy(g => g.Min(f => f.Fit)).SelectMany(g => g.OrderBy(f => f.Fit)).ToList();
        // Rows that nobody will see are not drawn.
        var rows = ordered.Select((f, k) => k <= Choices.Most ? Show(items[f.At], titles[f.At], details.ElementAtOrDefault(f.At), groups.ElementAtOrDefault(f.At), f.Marks) : new Hit(null, "", new Border())).ToList();
        _list!.Fill(rows, c => at != null ? Equals(c.Of, at) : query.Length == 0 && Has(c.Of), EmptyText, $"{found.Count - Choices.Most} more. Type to narrow them down");
        Foot();
    }

    bool Has(object? item) => Multiple ? SelectedItems.Contains(item!) : item != null && Equals(SelectedItem, item);

    Hit Show(object? item, string title, string? detail, string? group, List<(int, int)> marks)
    {
        var on = Has(item);
        var text = Ui.Text(null, 13);
        Ui.Runs(text, Find.Marked(title, marks));
        Chrome.Trim(text);
        text.VerticalAlignment = VerticalAlignment.Center;
        var small = string.IsNullOrEmpty(detail) ? null : Ui.Text(detail, 12, "Mute");
        if (small != null) small.VerticalAlignment = VerticalAlignment.Center;
        Element? box = null, tick = null;
        if (Multiple)
        {
            box = new Border { Width = 16, Height = 16, VerticalAlignment = VerticalAlignment.Center, Child = on ? new Icon { Kind = "check", Size = 12 }.Ink("OnCarmine") : null }.Fill(on ? "CarmineFill" : "Panel").Edge(on ? "CarmineFill" : "LineStrong", new(1));
        }
        else if (on) tick = new Icon { Kind = "check", Size = 14, VerticalAlignment = VerticalAlignment.Center }.Ink("Carmine");
        var gap = new Border();
        return new(item, title + (string.IsNullOrEmpty(detail) ? "" : $", {detail}") + (on ? ", chosen" : ""), Flex.Row(10, box?.Quiet(), text.Quiet(), gap, small?.Quiet(), tick?.Quiet()).Grow(gap), group);
    }

    void Foot()
    {
        Chrome.Show(_foot!, Multiple && SelectedItems.Count > 0);
        _count!.Text = $"{SelectedItems.Count} chosen";
    }

    // ---------- the field ----------

    string Written
    {
        get
        {
            object?[] chosen = Multiple ? [.. SelectedItems] : SelectedItem is { } one ? [one] : [];
            return string.Join(", ", Titles(chosen));
        }
    }

    void Write(string text)
    {
        _wrote = text;
        if ((_field!.Text ?? "") != text) _field.Text = text;
    }

    private protected override void Redraw()
    {
        Ui.Hint(_field!, Hint);
        if (!IsOpen) Write(Written);
        Chrome.Name(_field!, Called(Hint ?? "Choose"), tip: false);
        ((Icon)_key!.Content!).Kind = IsOpen ? "chevron-up" : "chevron-down";
        if (IsOpen) Foot();
    }
}
