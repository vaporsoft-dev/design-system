#nullable enable
using System.Globalization;

namespace Vaporsoft;

/// <summary>Finds what a person types in a text. Every word has to be in it, in any order; case and accents do not matter.</summary>
static class Find
{
    /// <summary>How well a text fits: 0 is best, and null is not at all. Marks gets the places that fit.</summary>
    public static int? In(string? text, string query, List<(int At, int Length)>? marks = null)
    {
        marks?.Clear();
        if (string.IsNullOrWhiteSpace(query)) return 0;
        if (string.IsNullOrEmpty(text)) return null;
        var worst = 0;
        foreach (var word in query.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (Place(text, word) is not { } found) { marks?.Clear(); return null; }
            worst = Math.Max(worst, found.At == 0 ? 0 : !char.IsLetterOrDigit(text[found.At - 1]) ? 1 : 2);
            marks?.Add((found.At, found.Length));
        }
        return worst;
    }

    // The start of a word is a better place than the middle of an earlier one.
    static (int At, int Length)? Place(string text, string word)
    {
        (int, int)? first = null;
        for (var from = 0; from < text.Length;)
        {
            var at = CultureInfo.CurrentCulture.CompareInfo.IndexOf(text.AsSpan(from), word, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace, out var length);
            if (at < 0 || length == 0) break;
            at += from;
            if (at == 0 || !char.IsLetterOrDigit(text[at - 1])) return (at, length);
            first ??= (at, length);
            from = at + length;
        }
        return first;
    }

    /// <summary>The text in pieces, with what was found in carmine.</summary>
    public static IEnumerable<(string Text, string? Ink, bool Bold)> Marked(string text, List<(int At, int Length)> marks)
    {
        var at = 0;
        foreach (var (from, length) in marks.OrderBy(m => m.At))
        {
            if (from < at) continue;
            if (from > at) yield return (text[at..from], null, false);
            yield return (text.Substring(from, length), "Carmine", true);
            at = from + length;
        }
        if (at < text.Length) yield return (text[at..], null, false);
    }
}

/// <summary>A row in a list of <see cref="Choices"/>.</summary>
/// <param name="Of">What it stands for.</param>
/// <param name="Name">What a screen reader says.</param>
/// <param name="Content">What it shows.</param>
/// <param name="Group">The heading it stands under.</param>
/// <param name="Mark">What shows only on the row that Enter takes.</param>
/// <param name="Works">Whether it can be taken.</param>
sealed record Hit(object? Of, string Name, Element Content, string? Group = null, Element? Mark = null, bool Works = true);

/// <summary>A list below a text field. The focus stays in the field, and its arrow keys go through the list.</summary>
sealed class Choices
{
    /// <summary>More rows than this are not read by anyone. The person types on.</summary>
    public const int Most = 100;

    readonly double _height;
    readonly TextBlock _none = Pieces.Tall(Ui.Text("", 13, "Mute", wrap: true), 20);
    // Speaks the row that the arrow keys are on. Nobody sees it.
    readonly TextBlock _said = Ui.Text("", 1);
    readonly List<(RowItem Row, Hit Of)> _rows = [];
    bool _fills;

    public Choices(string name, double height, double most, Action<Hit> take)
    {
        _height = height;
        List = Ui.List(name);
        List.MaxHeight = most;
        Ui.OnRow(List, row => { if (_rows.Find(r => r.Row == row).Of is { Works: true } choice) take(choice); });
        List.SelectionChanged += (_, _) => { if (!_fills) Mark(); };
        _none.Margin = new(16);
        _none.HorizontalAlignment = HorizontalAlignment.Center;
        (_said.Opacity, _said.Height, _said.IsHitTestVisible) = (0, 1, false);
        _said.VerticalAlignment = VerticalAlignment.Bottom;
        Ui.Speaks(_said);
        View = Pieces.Over(_said, List, _none);
    }

    public RowList List { get; }
    public Element View { get; }
    public int Count => _rows.Count;
    public Hit? Current => _rows.Find(r => ReferenceEquals(r.Row, List.SelectedItem)).Of;

    /// <summary>Shows other rows.</summary>
    /// <param name="choices">The rows, those of a group after each other.</param>
    /// <param name="at">The row that Enter takes.</param>
    /// <param name="none">What it says when there are none.</param>
    /// <param name="more">What it says below when there are more.</param>
    public void Fill(IReadOnlyCollection<Hit> choices, Func<Hit, bool>? at = null, string? none = null, string? more = null)
    {
        _fills = true;
        List.Items.Clear();
        _rows.Clear();
        string? group = null;
        foreach (var choice in choices.Take(Most))
        {
            if (choice.Group is { Length: > 0 } heading && heading != group) List.Items.Add(Still(Ui.Text(Pieces.Capitals(heading), 10, "Mute", "Mono", 500, 0.08), 28, heading));
            group = choice.Group;
            var row = Ui.Row(choice.Content, _height, choice.Name);
            if (!choice.Works) row.Opacity = 0.45;
            _rows.Add((row, choice));
            List.Items.Add(row);
        }
        if (choices.Count > Most && more != null) List.Items.Add(Still(Ui.Text(more, 12, "Mute"), 32, more));
        _none.Text = none ?? "";
        Chrome.Show(_none, _rows.Count == 0);
        Chrome.Show(List, _rows.Count > 0);
        List.SelectedItem = (_rows.Find(r => at?.Invoke(r.Of) == true).Row ?? _rows.Find(r => r.Of.Works).Row);
        _fills = false;
        Mark();
    }

    static RowItem Still(Element content, double height, string name)
    {
        var row = Ui.Row(content, height, name);
        (row.IsEnabled, row.IsHitTestVisible, row.Opacity) = (false, false, 1);
        return row;
    }

    void Mark()
    {
        foreach (var (row, choice) in _rows) if (choice.Mark != null) Chrome.Show(choice.Mark, ReferenceEquals(row, List.SelectedItem));
        var index = _rows.FindIndex(r => ReferenceEquals(r.Row, List.SelectedItem));
        _said.Text = index < 0 ? _none.Text : $"{_rows[index].Of.Name}, {index + 1} of {_rows.Count}";
        if (index < 0) return;
        // The heading above the first row comes with it.
        List.ScrollIntoView(index == 0 ? List.Items[0]! : _rows[index].Row);
    }

    /// <summary>Goes through the rows with the keys of the field.</summary>
    public bool Keys(Stroke key, bool ends = false)
    {
        if (_rows.Count == 0 || key.Alt || key.Command) return false;
        var by = key.Key switch { "Down" => 1, "Up" => -1, "N" when key.Ctrl => 1, "P" when key.Ctrl => -1, "PageDown" => 8, "PageUp" => -8, "Home" when ends || key.Ctrl => -Most, "End" when ends || key.Ctrl => Most, _ => 0 };
        if (by == 0) return false;
        var now = _rows.FindIndex(r => ReferenceEquals(r.Row, List.SelectedItem));
        var to = now + by;
        // One step goes round, a page stops at the end.
        to = Math.Abs(by) == 1 ? (to + _rows.Count) % _rows.Count : Math.Clamp(to, 0, _rows.Count - 1);
        for (var step = Math.Sign(by); !_rows[to].Of.Works;)
        {
            to = (to + step + _rows.Count) % _rows.Count;
            if (to == now) return true;
        }
        List.SelectedItem = _rows[to].Row;
        return true;
    }
}
