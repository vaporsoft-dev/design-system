#nullable enable
using System.Globalization;

namespace Vaporsoft;

// The fields for a shortcut, a path and a number with its unit.

public partial class ShortcutRecorder
{
    readonly Border _box = new() { Height = 32 }, _dot = Pieces.Box(6, 6, "Carmine");
    readonly KeyCaps _keys = new() { VerticalAlignment = VerticalAlignment.Center };
    readonly TextBlock _hint = Ui.Text("", 13, "Mute");
    Flex? _rec;
    Tap? _tap;
    bool _records;

    /// <summary>Starts to record, as a click does.</summary>
    public void Record()
    {
        if (_records || _tap == null) return;
        Ui.Focus(_tap);
        _records = true;
        Refresh();
        Ui.After(500, () => { _dot.Opacity = _records && !Motion.IsReduced ? 1 - _dot.Opacity : 1; return _records; });
    }

    void Rest() { if (_records) { _records = false; Refresh(); } }

    private protected override Element Build()
    {
        _rec = Flex.Row(8, _dot, Ui.Text("REC", 10, "Carmine", "Mono", 600, 0.12));
        _dot.VerticalAlignment = VerticalAlignment.Center;
        var words = Pieces.Over(_keys, _hint);
        var row = Flex.Row(8, words, _rec).Grow(words);
        row.Margin = new(8, 0, 12, 0);
        _box.Child = row;
        MinWidth = 200;
        _tap = new(Record) { Content = _box, HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch, Shade = _ => Refresh() };
        Ui.OnKey(_tap, Pressed);
        Ui.OnFocus(_tap, on => { if (!on) Rest(); });
        Ui.Role(this, Role.Group);
        return _tap;
    }

    bool Pressed(Stroke key)
    {
        if (!_records)
        {
            if (!key.Plain || key.Shift || key.Key is not ("Backspace" or "Delete")) return false;
            Chrome.Set(this, ShortcutProperty, null);
            return true;
        }
        // Tab alone goes on to the next field.
        if (key is { Key: "Tab", Plain: true }) { Rest(); return false; }
        if (key is { Key: "Escape", Plain: true, Shift: false }) { Rest(); return true; }
        if (key is { Key: "Backspace" or "Delete", Plain: true, Shift: false }) { Chrome.Set(this, ShortcutProperty, null); Rest(); return true; }
        if (Shortcuts.Write(key) is { } written) { Chrome.Set(this, ShortcutProperty, written); Rest(); }
        return true;
    }

    private protected override void Redraw()
    {
        var name = Called("Shortcut");
        _box.Fill("Well").Edge(_records ? "Carmine" : _tap?.Over == true ? "Ink" : "LineStrong", new(_records ? 2 : 1));
        _keys.Text = Shortcut;
        _hint.Text = _records ? "Press the new keys" : Hint ?? "";
        Chrome.Show(_keys, !_records && !string.IsNullOrEmpty(Shortcut));
        Chrome.Show(_hint, _records || string.IsNullOrEmpty(Shortcut));
        Chrome.Show(_rec!, _records);
        Chrome.Name(_tap!, _records ? $"{name}, press the new keys" : string.IsNullOrEmpty(Shortcut) ? $"{name}, none" : $"{name}, {KeyParts.Spoken(Shortcut)}", tip: false);
    }
}

/// <summary>Writes the keys that were pressed as a shortcut.</summary>
static class Shortcuts
{
    static readonly Dictionary<string, string> Signs = new()
    {
        ["OemPeriod"] = ".", ["OemComma"] = ",", ["OemMinus"] = "-", ["OemPlus"] = "=", ["OemQuestion"] = "/", ["Oem2"] = "/", ["OemTilde"] = "`", ["Oem3"] = "`", ["OemSemicolon"] = ";", ["Oem1"] = ";", ["OemQuotes"] = "'", ["Oem7"] = "'",
        ["OemOpenBrackets"] = "[", ["Oem4"] = "[", ["OemCloseBrackets"] = "]", ["Oem6"] = "]", ["OemPipe"] = "\\", ["Oem5"] = "\\",
        // WinUI has only the numbers of these keys.
        ["190"] = ".", ["188"] = ",", ["189"] = "-", ["187"] = "=", ["191"] = "/", ["192"] = "`", ["186"] = ";", ["222"] = "'", ["219"] = "[", ["221"] = "]", ["220"] = "\\",
    };

    /// <summary>null while only keys such as Ctrl are down, and for a plain letter, which a field needs itself.</summary>
    public static string? Write(Stroke key)
    {
        if (key.Key is "LeftCtrl" or "RightCtrl" or "LeftShift" or "RightShift" or "LeftAlt" or "RightAlt" or "LWin" or "RWin" or "Control" or "Shift" or "Menu" or "LeftControl" or "RightControl" or "LeftMenu" or "RightMenu"
            or "LeftWindows" or "RightWindows" or "System" or "None" or "ImeProcessed" or "DeadCharProcessed" or "CapsLock" or "Capital" or "CapitalLock") return null;
        var name = Signs.TryGetValue(key.Key, out var sign) ? sign : key.Key is ['D', >= '0' and <= '9'] ? key.Key[1..] : key.Key;
        if (key.Plain && !(name.Length > 1 && name[0] == 'F' && char.IsDigit(name[1])) && name is not ("Insert" or "Home" or "End" or "PageUp" or "PageDown" or "PrintScreen" or "Pause")) return null;
        return string.Join(' ', new[] { key.Ctrl ? "Ctrl" : null, key.Alt ? "Alt" : null, key.Shift ? "Shift" : null, key.Command ? OperatingSystem.IsMacOS() ? "⌘" : "Win" : null, name }.Where(k => k != null));
    }
}

public partial class PathField
{
    TextBox? _field;
    Button? _browse;
    bool _sets;

    private protected override Element Build()
    {
        _field = Ui.Field(Called("Path"), Hint);
        Chrome.Lead(_field, "folder");
        Chrome.Mono(_field, 12);
        (_field.Height, _field.MinWidth) = (32, 0);
        _field.TextChanged += (_, _) => { if (!_sets && _field.Text != (Path ?? "")) Chrome.Set(this, PathProperty, _field.Text); };
        _browse = Ui.Button("Browse", Browse);
        // The two share the line between them.
        _browse.Margin = new(-1, 0, 0, 0);
        Ui.Role(this, Role.Group);
        MinWidth = 240;
        return Flex.Row(0, _field, _browse).Grow(_field);
    }

    private protected override void Redraw()
    {
        _sets = true;
        if (_field!.Text != (Path ?? "")) _field.Text = Path ?? "";
        _sets = false;
        Ui.Hint(_field, Hint);
        Chrome.Lead(_field, Mode == FilePickerMode.Folder ? "folder" : "file");
        Chrome.Name(_browse!, $"Browse for {Called("the path").ToLower(CultureInfo.CurrentCulture)}");
    }

    async void Browse()
    {
        // It starts where the path leads, or in the folder above it.
        var from = Path is { Length: > 0 } path ? System.IO.Directory.Exists(path) ? path : System.IO.Path.GetDirectoryName(path) : null;
        var chosen = await FilePicker.ShowAsync(this, new FilePicker { Mode = Mode, Accept = Accept, Path = from, FileName = Mode == FilePickerMode.Save && Path != null ? System.IO.Path.GetFileName(Path) : null });
        if (chosen.Count > 0) Chrome.Set(this, PathProperty, chosen[0]);
    }
}

public partial class UnitField
{
    TextBox? _field;
    Tap? _more, _less;
    readonly TextBlock _unit = Ui.Text("", 10, "Mute", "Mono", 500, 0.12);
    readonly Border _box = new() { Height = 32 };

    private protected override Element Build()
    {
        _field = Ui.Field(Called("Number"));
        Ui.Bare(_field);
        Chrome.Mono(_field, 13);
        (_field.MinWidth, _field.Margin, _field.VerticalAlignment) = (40, new(12, 0, 4, 0), VerticalAlignment.Center);
        Ui.OnFocus(_field, on => { if (!on) Take(); Frame(on); });
        Ui.OnKey(_field, Pressed);
        (_more, _less) = (Turn("chevron-up", "More", 1), Turn("chevron-down", "Less", -1));
        var keys = new Border { Width = 21, Child = new Grid { Children = { Half(_more, true), Half(_less, false) } } }.Edge("Line", new(1, 0, 0, 0));
        _unit.Margin = new(4, 0, 8, 0);
        _box.Child = Flex.Row(0, _field, _unit.Quiet(), keys).Grow(_field);
        _box.Fill("Well");
        Frame(false);
        Ui.Role(this, Role.Group);
        MinWidth = 96;
        return _box;
    }

    void Frame(bool on) => _box.Edge(on ? "Ink" : "LineStrong", new(1));

    static Element Half(Tap key, bool top)
    {
        key.Height = 15;
        key.VerticalAlignment = top ? VerticalAlignment.Top : VerticalAlignment.Bottom;
        return key;
    }

    Tap Turn(string icon, string name, int way)
    {
        Action? stop = null;
        // It ran while it was held, so the click at the end is no step more.
        var ran = false;
        void Shade(Tap tap)
        {
            tap.Fill(tap.Over ? "Alt" : "Panel");
            if (tap.Down == (stop != null)) return;
            stop?.Invoke();
            stop = null;
            if (!tap.Down) return;
            ran = false;
            stop = Ui.After(400, () => { stop = Ui.After(60, () => { ran = true; Take(); Change(way); return tap.Down; }); return false; });
        }
        var key = new Tap(() => { if (ran) ran = false; else { Take(); Change(way); } }) { Content = new Icon { Kind = icon, Size = 10 }.Ink("Soft"), Shade = Shade };
        Chrome.Name(key, name);
        Ui.TabStop(key, false);
        return key;
    }

    bool Pressed(Stroke key)
    {
        if (!key.Plain) return false;
        switch (key.Key)
        {
            case "Up": Take(); Change(1); return true;
            case "Down": Take(); Change(-1); return true;
            case "PageUp": Take(); Change(10); return true;
            case "PageDown": Take(); Change(-10); return true;
            // The dialog or form around it also wants to know about Enter.
            case "Enter": Take(); return false;
            case "Escape" when _field!.Text != Written: Redraw(); return true;
            default: return false;
        }
    }

    string Written => Value.ToString(Format ?? "0.##", CultureInfo.CurrentCulture);

    // As a decimal, or steps of 0.1 would give 0.30000000000000004.
    void Change(double steps) => Put((double)((decimal)Value + (decimal)Step * (decimal)steps));

    void Put(double value)
    {
        if (!double.IsNaN(Minimum)) value = Math.Max(Minimum, value);
        if (!double.IsNaN(Maximum)) value = Math.Min(Maximum, value);
        if (value != Value) Chrome.Set(this, ValueProperty, value);
        Redraw();
    }

    // What was typed counts when it is a number, also with its unit after it.
    void Take()
    {
        var text = _field!.Text?.Trim() ?? "";
        if (text == Written) return;
        if (Unit is { Length: > 0 } unit && text.EndsWith(unit, StringComparison.CurrentCultureIgnoreCase)) text = text[..^unit.Length].TrimEnd();
        if (double.TryParse(text, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out var value) && double.IsFinite(value) && Math.Abs(value) < 1e15) Put(value);
        else Redraw();
    }

    private protected override void Redraw()
    {
        if (_field!.Text != Written) _field.Text = Written;
        _unit.Text = Unit ?? "";
        Chrome.Show(_unit, !string.IsNullOrEmpty(Unit));
        Chrome.Name(_field, string.IsNullOrEmpty(Unit) ? Called("Number") : $"{Called("Number")}, in {Unit}", tip: false);
        Chrome.Enable(_more!, double.IsNaN(Maximum) || Value < Maximum);
        Chrome.Enable(_less!, double.IsNaN(Minimum) || Value > Minimum);
        ((Element)_more!.Content!).Opacity = double.IsNaN(Maximum) || Value < Maximum ? 1 : 0.4;
        ((Element)_less!.Content!).Opacity = double.IsNaN(Minimum) || Value > Minimum ? 1 : 0.4;
    }
}
