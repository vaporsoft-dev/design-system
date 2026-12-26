#nullable enable
using System.Globalization;

namespace Vaporsoft;

// Two versions of a text, in one column or side by side.

public partial class DiffView
{
    // A row on the screen: a line, two lines beside each other, or lines without a change that are folded.
    readonly record struct Shown(int At, int With, int Folded);

    readonly TextBlock _title = CodeRows.Title();
    readonly TextBlock _more = Ui.Text("", 12, "Ok", "Mono", 500), _less = Ui.Text("", 12, "Danger", "Mono", 500), _where = Ui.Text("", 11, "Mute", "Mono");
    Lines? _rows;
    Tap? _up, _down, _way;
    List<DiffLine> _lines = [];
    readonly List<Shown> _shown = [];
    readonly HashSet<int> _open = [];
    // The first row of each change, and the one that the person is at.
    readonly List<int> _changes = [];
    int _at = -1;
    double _wide;

    /// <summary>How many lines are new.</summary>
    public int Added { get; private set; }
    /// <summary>How many lines are gone.</summary>
    public int Removed { get; private set; }

    private protected override Element Build()
    {
        _rows = new(CodeRows.Height, Row);
        _up = CodeRows.Key(null, "chevron-up", "Previous change (Shift F7)", PreviousChange);
        _down = CodeRows.Key(null, "chevron-down", "Next change (F7)", NextChange);
        _way = CodeRows.Key("Side by side", null, "Side by side", () => Chrome.Set(this, IsSplitProperty, !IsSplit));
        foreach (var text in new[] { _more, _less, _where }) text.VerticalAlignment = VerticalAlignment.Center;
        Ui.Speaks(_where);
        var keys = Flex.Row(0, _up, _down);
        keys.VerticalAlignment = VerticalAlignment.Center;
        Ui.Stand(this);
        Ui.OnKey(this, key =>
        {
            if (key.Key != "F7") return false;
            if (key.Shift) PreviousChange(); else NextChange();
            return true;
        });
        Ui.OnKeyLeft(this, _rows.Keys);
        Read();
        return Flex.Column(0, CodeRows.Bar(_title, _where, _more, _less, keys, _way), _rows.View).Grow(_rows.View);
    }

    partial void Set(Prop property)
    {
        if (!IsBuilt || property == TitleProperty) return;
        if (property == IsSplitProperty || property == FoldsProperty || property == ContextProperty) Lay();
        else Read();
    }

    void Read()
    {
        _lines = Difference.Of(CodeRows.Split(Before), CodeRows.Split(After));
        (Added, Removed) = (_lines.Count(l => l.Added), _lines.Count(l => l.Removed));
        _wide = _lines.Count == 0 ? 0 : _lines.Max(l => CodeRows.WidthOf(l.Text));
        _open.Clear();
        Lay();
    }

    void Lay()
    {
        _shown.Clear();
        _changes.Clear();
        _at = -1;
        for (var i = 0; i < _lines.Count;)
        {
            var to = i;
            if (_lines[i].Same)
            {
                while (to < _lines.Count && _lines[to].Same) to++;
                // Some lines stay before and after a change. A fold that hides one line only is no use.
                var (from, until) = (i == 0 ? i : i + Context, to == _lines.Count ? to : to - Context);
                var folds = Folds && until - from > 1 && !_open.Contains(from) && Added + Removed > 0;
                for (var k = i; k < to; k++)
                {
                    if (folds && k == from) { _shown.Add(new(from, from, until - from)); k = until - 1; }
                    else _shown.Add(new(k, k, 0));
                }
            }
            else
            {
                _changes.Add(_shown.Count);
                var gone = i;
                while (to < _lines.Count && _lines[to].Removed) to++;
                var added = to;
                while (to < _lines.Count && _lines[to].Added) to++;
                if (!IsSplit) for (var k = i; k < to; k++) _shown.Add(new(k, k, 0));
                else for (var k = 0; k < Math.Max(added - gone, to - added); k++) _shown.Add(new(gone + k < added ? gone + k : -1, added + k < to ? added + k : -1, 0));
            }
            i = to;
        }
        var numbers = 96 + 32;
        _rows!.Fill(_shown.Count, IsSplit ? 0 : _wide + numbers);
    }

    /// <summary>Goes to the next change, and from the last one to the first.</summary>
    public void NextChange() => Go(1);
    /// <summary>Goes to the change before.</summary>
    public void PreviousChange() => Go(-1);

    void Go(int by)
    {
        if (_changes.Count == 0 || !IsBuilt) return;
        var before = _at;
        _at = _at < 0 ? by > 0 ? 0 : _changes.Count - 1 : (_at + by + _changes.Count) % _changes.Count;
        _rows!.Reveal(_changes[_at], 3);
        foreach (var at in new[] { before, _at }) if (at >= 0) for (var i = _changes[at]; i < _shown.Count && Changes(_shown[i]); i++) _rows.Renew(i);
        Refresh();
    }

    bool Changes(Shown row) => row.Folded == 0 && (row.At < 0 || !_lines[row.At].Same);

    Element Row(int index)
    {
        var row = _shown[index];
        if (row.Folded > 0) return Fold(row);
        // The change that the person is at stands out by its full color.
        var here = _at >= 0 && _changes[_at] is var first && index >= first && _shown.Skip(first).Take(index - first + 1).All(Changes);
        return IsSplit ? Pieces.Columns((1, Half(row.At, before: true, here)), (1, Half(row.With, before: false, here))) : Line(_lines[row.At], here);
    }

    Element Fold(Shown row)
    {
        var words = $"{row.Folded} lines without a change";
        var text = Ui.Text($"⋯  {words}", 12, "Mute", "Mono");
        text.VerticalAlignment = VerticalAlignment.Center;
        var tap = new Tap(() => { _open.Add(row.At); var at = _at; Lay(); _at = at; Refresh(); }) { Content = text.Quiet(), HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new(16, 0, 16, 0), Shade = key => { key.Fill("Alt"); text.Ink(key.Over ? "Ink" : "Mute"); } };
        Chrome.Name(tap, $"{words}, show them", tip: false);
        return tap;
    }

    static TextBlock Number(int? index) { var number = CodeRows.Number(index + 1, 32); Ui.Size(number, 12); return number; }
    static TextBlock Sign(DiffLine line)
    {
        var sign = CodeRows.Text(line.Added ? "+" : line.Removed ? "−" : "", line.Added ? "Ok" : "Danger");
        (sign.Width, sign.TextAlignment) = (20, TextAlignment.Center);
        return sign;
    }

    static Element Line(DiffLine line, bool here)
    {
        var text = CodeRows.Text(line.Text);
        text.Margin = new(4, 0, 16, 0);
        return Colored(line, Flex.Row(8, Number(line.Before), Number(line.After), Sign(line), text), here);
    }

    Element Half(int at, bool before, bool here)
    {
        var line = at < 0 ? (DiffLine?)null : _lines[at];
        Element row;
        if (line is not { } known) row = new Border().Fill("Alt");
        else
        {
            var text = CodeRows.Text(known.Text);
            text.Margin = new(4, 0, 8, 0);
            Chrome.Trim(text);
            row = Colored(known, Flex.Row(8, Number(before ? known.Before : known.After), Sign(known), text).Grow(text), here);
        }
        var box = new Border { Child = row };
        Ui.Clip(box);
        return before ? box.Edge("Line", new(0, 0, 1, 0)) : box;
    }

    static Element Colored(DiffLine line, Element content, bool here) =>
        line.Same ? CodeRows.Row(content) : CodeRows.Row(content, line.Added ? "DiffAdd" : "DiffDel", here ? "Carmine" : line.Added ? "Ok" : "Danger");

    private protected override void Redraw()
    {
        this.Fill("CodeBg").Edge("LineStrong", new(1));
        _title.Text = Title ?? "Changes";
        (_more.Text, _less.Text) = ($"+{Added}", $"−{Removed}");
        _where.Text = _changes.Count == 0 ? "No changes" : _at < 0 ? _changes.Count == 1 ? "1 change" : $"{_changes.Count} changes" : $"{_at + 1} of {_changes.Count}";
        foreach (var part in new Element[] { _more, _less, _up!, _down! }) Chrome.Show(part, _changes.Count > 0);
        var way = IsSplit ? "One column" : "Side by side";
        ((TextBlock)((Flex)_way!.Content!).Children[0]!).Text = way;
        Chrome.Name(_way, way, tip: false);
        Say(Title ?? "Changes", $"{Added} lines added", $"{Removed} lines removed");
    }
}
