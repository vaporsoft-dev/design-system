#nullable enable
using System.Collections.Concurrent;
using System.Globalization;
using System.Threading;

namespace Vaporsoft;

// Code to read, and what a program writes.

public partial class CodeWindow
{
    readonly TextBlock _title = CodeRows.Title();
    Lines? _rows;
    Tap? _copy;
    string[] _lines = [];
    List<(string Text, string? Ink)>[] _colors = [];
    HashSet<int> _marked = [];

    private protected override Element Build()
    {
        _rows = new(CodeRows.Height, Row);
        _copy = CodeRows.Copy(() => Text ?? "");
        var place = new Border { Child = _rows.View, Padding = new(0, 8, 0, 8) };
        Ui.Stand(this);
        Ui.OnKeyLeft(this, key => key is { Key: "C", Mod: true } ? Copy() : _rows.Keys(key));
        return Flex.Column(0, CodeRows.Bar(_title, _copy), place).Grow(place);
    }

    bool Copy() { _ = Ui.CopyText(this, Text ?? ""); return true; }

    partial void Set(Prop property)
    {
        if (!IsBuilt || property == TitleProperty) return;
        Read();
    }

    void Read()
    {
        _lines = CodeRows.Split(Text);
        _colors = Coloring.Of(_lines, Syntax);
        _marked = [];
        foreach (var part in (Highlight ?? "").Split([',', ' '], StringSplitOptions.RemoveEmptyEntries))
        {
            var ends = part.Split('-');
            if (!int.TryParse(ends[0], NumberStyles.None, CultureInfo.InvariantCulture, out var from) || !int.TryParse(ends[^1], NumberStyles.None, CultureInfo.InvariantCulture, out var to)) continue;
            for (var i = from; i <= Math.Min(to, FirstLine + _lines.Length); i++) _marked.Add(i);
        }
        _rows!.Fill(_lines.Length, Before + 32 + (_lines.Length == 0 ? 0 : _lines.Max(CodeRows.WidthOf)));
    }

    double Before => ShowNumbers ? Math.Max(3, (FirstLine + _lines.Length).ToString(CultureInfo.InvariantCulture).Length) * CodeRows.Letter + 24 : 0;

    Element Row(int index)
    {
        var text = CodeRows.Text(null);
        Ui.Runs(text, _colors[index].Select(p => (p.Text, p.Ink, false)));
        text.Margin = new(ShowNumbers ? 16 : 18, 0, 16, 0);
        var marked = _marked.Contains(FirstLine + index);
        return CodeRows.Row(Flex.Row(0, ShowNumbers ? CodeRows.Number(FirstLine + index, Before) : null, text), marked ? "CarmineTint" : null, marked ? "Carmine" : null);
    }

    private protected override void Redraw()
    {
        if (_lines.Length == 0 && !string.IsNullOrEmpty(Text)) Read();
        this.Fill("CodeBg").Edge("LineStrong", new(1));
        _title.Text = Title ?? Syntax ?? "";
        Chrome.Show(_copy!, ShowCopy);
        Say(string.IsNullOrEmpty(Title) ? "Code" : Title, _lines.Length == 1 ? "1 line" : $"{_lines.Length} lines");
    }
}

public partial class Terminal
{
    sealed record Entry(DateTime At, string Text, TerminalLevel Level, bool More);

    readonly TextBlock _title = CodeRows.Title();
    readonly List<Entry> _lines = [];
    readonly ConcurrentQueue<Entry> _waiting = [];
    // Another thread can write: the lines come in when the screen has time for them.
    int _asked;
    Lines? _rows;
    Tap? _pause, _clear;
    int _missed;

    /// <summary>Writes one line, or several. Any thread can do that.</summary>
    /// <param name="text">What happened.</param>
    /// <param name="level">How much it matters.</param>
    public void Write(string text, TerminalLevel level = TerminalLevel.Plain)
    {
        ArgumentNullException.ThrowIfNull(text);
        var now = DateTime.Now;
        var first = true;
        foreach (var line in text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n')) { _waiting.Enqueue(new(now, CodeRows.Flat(line), level, !first)); first = false; }
        if (Interlocked.Exchange(ref _asked, 1) == 0) Ui.Later(this, Take);
    }

    /// <summary>Takes all lines away.</summary>
    public void Clear()
    {
        _waiting.Clear();
        _lines.Clear();
        _missed = 0;
        _rows?.Fill(0, 0);
        Refresh();
    }

    /// <summary>The lines as text, for a file or a message.</summary>
    public string ReadAll() => string.Join(Environment.NewLine, _lines.Select(l => $"{l.At.ToString("HH:mm:ss", CultureInfo.InvariantCulture)} {(Word(l.Level) is { Length: > 0 } word ? word + " " : "")}{l.Text}"));

    void Take()
    {
        Volatile.Write(ref _asked, 0);
        // While it is paused the lines wait, but never more than there is room for.
        if (IsPaused) { while (_waiting.Count > MaximumLines) _waiting.TryDequeue(out _); _missed = _waiting.Count; Refresh(); return; }
        var end = _rows?.IsAtEnd != false;
        while (_waiting.TryDequeue(out var line)) _lines.Add(line);
        var gone = Math.Max(0, _lines.Count - Math.Max(1, MaximumLines));
        _lines.RemoveRange(0, gone);
        _missed = 0;
        if (_rows == null) return;
        _rows.Grow(_lines.Count, gone, Wide());
        if (end) _rows.ToEnd();
        Refresh();
    }

    double Wide() => _lines.Count == 0 ? 0 : (_lines.Max(l => CodeRows.WidthOf(l.Text)) + 16 * CodeRows.Letter + 48);

    partial void Set(Prop property)
    {
        if (property == IsPausedProperty && !IsPaused) Take();
        if (property == ShowTimeProperty && _rows != null) _rows.Fill(_lines.Count, Wide());
    }

    private protected override Element Build()
    {
        _rows = new(CodeRows.Height, Row, 16);
        _pause = CodeRows.Key("Pause", null, "Pause", () => Chrome.Set(this, IsPausedProperty, !IsPaused));
        _clear = CodeRows.Key("Clear", null, "Clear", Clear);
        var place = new Border { Child = _rows.View, Padding = new(0, 8, 0, 8) };
        Ui.Stand(this);
        Ui.OnKeyLeft(this, key =>
        {
            if (key is { Key: "C", Mod: true }) { _ = Ui.CopyText(this, ReadAll()); return true; }
            return _rows.Keys(key);
        });
        _rows.Fill(_lines.Count, Wide());
        _rows.ToEnd();
        return Flex.Column(0, CodeRows.Bar(_title, _pause, _clear), place).Grow(place);
    }

    static string Word(TerminalLevel level) => level switch { TerminalLevel.Info => "INFO ", TerminalLevel.Warn => "WARN ", TerminalLevel.Error => "ERROR", TerminalLevel.Ok => "OK   ", _ => "" };
    static string Ink(TerminalLevel level) => level switch { TerminalLevel.Info => "Info", TerminalLevel.Warn => "Warn", TerminalLevel.Error => "Danger", TerminalLevel.Ok => "Ok", TerminalLevel.Command => "Carmine", _ => "CodeInk" };

    Element Row(int index)
    {
        var line = _lines[index];
        var time = ShowTime ? CodeRows.Text(line.More ? new string(' ', 8) : line.At.ToString("HH:mm:ss", CultureInfo.InvariantCulture), "CodeComment") : null;
        var word = line.Level == TerminalLevel.Command ? "›" : Word(line.Level);
        var level = word.Length == 0 ? null : CodeRows.Text(line.More ? new string(' ', word.Length) : word, Ink(line.Level));
        var row = Flex.Row(12, time, level, CodeRows.Text(line.Text, line.Level == TerminalLevel.Error ? "Danger" : "CodeInk"));
        row.Margin = new(16, 0, 16, 0);
        return CodeRows.Row(row);
    }

    private protected override void Redraw()
    {
        this.Fill("CodeBg").Edge("LineStrong", new(1));
        _title.Text = Title ?? "Output";
        var pause = IsPaused ? _missed > 0 ? $"Go on, {_missed} new" : "Go on" : "Pause";
        ((TextBlock)((Flex)_pause!.Content!).Children[0]!).Text = pause;
        Chrome.Name(_pause, pause, tip: false);
        _clear!.IsEnabled = _lines.Count > 0;
        _clear.Opacity = _lines.Count > 0 ? 1 : 0.45;
        Say(Title ?? "Output", _lines.Count == 1 ? "1 line" : $"{_lines.Count} lines", IsPaused ? "paused" : null);
    }
}
