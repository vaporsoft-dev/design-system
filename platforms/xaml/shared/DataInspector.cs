#nullable enable
using System.Globalization;
using System.Text.Json;

namespace Vaporsoft;

// Data as a tree that folds.

public partial class DataInspector
{
    sealed class Node(string? name, string path, JsonElement value, int deep)
    {
        public string? Name => name;
        public string Path => path;
        public JsonElement Value => value;
        public int Deep => deep;
        public bool Open;
        public bool Holds => Count > 0;
        public int Count { get; } = value.ValueKind == JsonValueKind.Array ? value.GetArrayLength() : value.ValueKind == JsonValueKind.Object ? value.EnumerateObject().Count() : 0;

        public IEnumerable<Node> Inside() => value.ValueKind == JsonValueKind.Array
            ? value.EnumerateArray().Select((v, i) => new Node(i.ToString(CultureInfo.InvariantCulture), $"{path}[{i}]", v, deep + 1))
            : value.ValueKind == JsonValueKind.Object ? value.EnumerateObject().Select(p => new Node(p.Name, path + Step(p.Name), p.Value, deep + 1)) : [];

        // A name with a space or a dot needs quotes.
        static string Step(string name) => name.Length > 0 && !char.IsDigit(name[0]) && name.All(c => char.IsLetterOrDigit(c) || c is '_' or '$') ? $".{name}" : $"[{JsonSerializer.Serialize(name, Names.Default.String)}]";
    }

    readonly TextBlock _title = CodeRows.Title();
    readonly TextBlock _path = Ui.Text("", 11, "Mute", "Mono"), _said = Ui.Text("", 1);
    readonly List<Node> _nodes = [];
    Lines? _rows;
    Tap? _copy;
    JsonDocument? _document;
    string? _wrong;
    int _at = -1;
    double _wide;

    /// <summary>The way to the value that the person is at, such as $.items[3].name.</summary>
    public string? SelectedPath => _at >= 0 && _at < _nodes.Count ? _nodes[_at].Path : null;

    private protected override Element Build()
    {
        _rows = new(CodeRows.Height, Row);
        _copy = CodeRows.Copy(() => SelectedPath ?? "$");
        ((TextBlock)((Flex)_copy.Content!).Children[1]!).Text = "Copy path";
        Chrome.Name(_copy, "Copy path", tip: false);
        Chrome.Trim(_path);
        _path.VerticalAlignment = VerticalAlignment.Center;
        (_said.Opacity, _said.Height, _said.IsHitTestVisible, _said.VerticalAlignment) = (0, 1, false, VerticalAlignment.Bottom);
        Ui.Speaks(_said);
        Ui.Stand(this);
        Ui.OnKeyLeft(this, Pressed);
        Ui.OnFocus(this, on => { if (on && _at < 0 && _nodes.Count > 0) Choose(0); });
        var place = Pieces.Over(_said, new Border { Child = _rows.View, Padding = new(0, 8, 0, 8) });
        Read();
        return Flex.Column(0, CodeRows.Bar(_title, _path, _copy), place).Grow(place);
    }

    partial void Set(Prop property) { if (IsBuilt && (property == JsonProperty || property == DepthProperty)) Read(); }

    void Read()
    {
        _nodes.Clear();
        _document?.Dispose();
        (_document, _wrong, _at) = (null, null, -1);
        if (!string.IsNullOrWhiteSpace(Json))
        {
            try { _document = JsonDocument.Parse(Json, new() { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip, MaxDepth = 256 }); }
            catch (JsonException e) { _wrong = $"This is not JSON. Line {e.LineNumber + 1} can't be read."; }
            if (_document != null) Add(0, new(null, "$", _document.RootElement, 0));
        }
        Fill();
    }

    int Add(int at, Node node)
    {
        _nodes.Insert(at, node);
        node.Open = node.Holds && node.Deep < Depth;
        return node.Open ? 1 + Unfold(at) : 1;
    }

    int Unfold(int at)
    {
        var added = new List<Node>();
        void Take(Node node)
        {
            foreach (var child in node.Inside())
            {
                child.Open = child.Holds && child.Deep < Depth;
                added.Add(child);
                if (child.Open) Take(child);
            }
        }
        Take(_nodes[at]);
        _nodes.InsertRange(at + 1, added);
        return added.Count;
    }

    void Fill()
    {
        _wide = 0;
        foreach (var node in _nodes) _wide = Math.Max(_wide, node.Deep * 16 + CodeRows.WidthOf(node.Name ?? "") + (node.Holds ? 160 : Math.Min(Longest, node.Value.GetRawText().Length) * CodeRows.Letter));
        _rows!.Fill(_wrong != null ? 1 : _nodes.Count, _wide + 80);
    }

    void Fold(int at, bool? open = null)
    {
        if (at < 0 || at >= _nodes.Count || _nodes[at] is not { Holds: true } node || node.Open == (open ?? !node.Open)) return;
        node.Open = !node.Open;
        if (node.Open) Unfold(at);
        else
        {
            var to = at + 1;
            while (to < _nodes.Count && _nodes[to].Deep > node.Deep) to++;
            _nodes.RemoveRange(at + 1, to - at - 1);
        }
        Fill();
        Speak();
    }

    /// <summary>Opens every part.</summary>
    public void ExpandAll() { for (var i = 0; i < _nodes.Count && _nodes.Count < 200_000; i++) if (_nodes[i] is { Holds: true, Open: false } node) { node.Open = true; Unfold(i); } if (IsBuilt) Fill(); }
    /// <summary>Folds every part but the first.</summary>
    public void CollapseAll() { if (_nodes.Count == 0) return; var root = _nodes[0]; _nodes.Clear(); _nodes.Add(root); root.Open = true; Unfold(0); for (var i = _nodes.Count - 1; i > 0; i--) if (_nodes[i].Deep > 1) _nodes.RemoveAt(i); else _nodes[i].Open = false; _at = -1; if (IsBuilt) { Fill(); Refresh(); } }

    bool Pressed(Stroke key)
    {
        if (key is { Key: "C", Mod: true }) { if (SelectedPath is { } path) _ = Ui.CopyText(this, path); return SelectedPath != null; }
        if (!key.Plain || _nodes.Count == 0) return false;
        var page = Math.Max(1, (int)(Ui.View(_rows!.Scroll).Height / CodeRows.Height) - 1);
        switch (key.Key)
        {
            case "Up": Choose(_at - 1); return true;
            case "Down": Choose(_at + 1); return true;
            case "PageUp": Choose(_at - page); return true;
            case "PageDown": Choose(_at + page); return true;
            case "Home": Choose(0); return true;
            case "End": Choose(_nodes.Count - 1); return true;
            case "Enter": case "Space": Fold(_at); return true;
            case "Right": if (_at >= 0 && _nodes[_at] is { Holds: true, Open: false }) Fold(_at, true); else Choose(_at + 1); return true;
            case "Left":
                if (_at < 0) return true;
                if (_nodes[_at].Open) Fold(_at, false);
                else if (_nodes.FindLastIndex(_at, n => n.Deep < _nodes[_at].Deep) is var up and >= 0) Choose(up);
                return true;
            default: return false;
        }
    }

    void Choose(int at)
    {
        var before = _at;
        _at = Math.Clamp(at, 0, _nodes.Count - 1);
        if (before == _at) return;
        if (before >= 0) _rows!.Renew(before);
        _rows!.Renew(_at);
        _rows.Reveal(_at);
        Speak();
        Refresh();
    }

    void Speak()
    {
        if (_at < 0) return;
        var node = _nodes[_at];
        _said.Text = $"{node.Name ?? "root"}, {(node.Holds ? $"{Counted(node)}, {(node.Open ? "open" : "folded")}" : node.Value.GetRawText())}";
    }

    const int Longest = 400;
    static string Counted(Node node) => node.Value.ValueKind == JsonValueKind.Array ? node.Count == 1 ? "1 item" : $"{node.Count} items" : node.Count == 1 ? "1 value" : $"{node.Count} values";

    Element Row(int index)
    {
        if (_wrong != null) { var wrong = CodeRows.Text(_wrong, "Danger"); wrong.Margin = new(16, 0, 16, 0); return CodeRows.Row(wrong); }
        var node = _nodes[index];
        var arrow = new Icon { Kind = node.Open ? "chevron-down" : "chevron-right", Size = 12, VerticalAlignment = VerticalAlignment.Center }.Ink("Mute");
        if (!node.Holds) arrow.Opacity = 0;
        var text = CodeRows.Text(null);
        var pieces = new List<(string, string?, bool)>();
        if (node.Name != null) { pieces.Add((node.Name, "CodeType", false)); pieces.Add((": ", "CodeComment", false)); }
        if (node.Holds)
        {
            var (from, to) = node.Value.ValueKind == JsonValueKind.Array ? ("[", "]") : ("{", "}");
            pieces.Add((node.Open ? from : $"{from}…{to}", null, false));
            pieces.Add(($"  {Counted(node)}", "CodeComment", false));
        }
        else
        {
            var raw = node.Value.GetRawText();
            pieces.Add((raw.Length > Longest ? raw[..Longest] + "…" : raw, node.Value.ValueKind switch { JsonValueKind.String => "CodeString", JsonValueKind.Number => "CodeNumber", JsonValueKind.Object or JsonValueKind.Array => null, _ => "CodeKeyword" }, false));
        }
        Ui.Runs(text, pieces);
        var line = Flex.Row(8, arrow.Quiet(), text);
        line.Margin = new(12 + node.Deep * 16, 0, 16, 0);
        line.HorizontalAlignment = HorizontalAlignment.Left;
        var here = index == _at;
        var tap = new Tap(() => { var again = _nodes.IndexOf(node); if (again < 0) return; Ui.Focus(this); Choose(again); if (node.Holds) Fold(again); })
        {
            Content = here ? Pieces.Over(line, new Border { Width = 2, HorizontalAlignment = HorizontalAlignment.Left }.Fill("Carmine")) : line, HorizontalContentAlignment = HorizontalAlignment.Stretch, Shade = key => key.Fill(here ? "CarmineTint" : key.Over ? "Alt" : null),
        };
        // The keys belong to the tree, not to each of its rows.
        Ui.Stop(tap, false);
        Chrome.Name(tap, node.Name ?? "root", tip: false);
        return tap;
    }

    private protected override void Redraw()
    {
        this.Fill("CodeBg").Edge("LineStrong", new(1));
        _title.Text = Title ?? "Data";
        _path.Text = SelectedPath ?? "";
        _copy!.IsEnabled = SelectedPath != null;
        _copy.Opacity = SelectedPath != null ? 1 : 0.45;
        Say(Title ?? "Data", _wrong ?? (_nodes.Count > 0 && _nodes[0].Holds ? Counted(_nodes[0]) : null));
    }

    // Written without reflection, so that an app can be trimmed.
    [System.Text.Json.Serialization.JsonSerializable(typeof(string))]
    sealed partial class Names : System.Text.Json.Serialization.JsonSerializerContext;
}
