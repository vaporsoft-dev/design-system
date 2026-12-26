#nullable enable
using System.Windows.Input;

namespace Vaporsoft;

// Two buttons for what is hard to undo: one to hold down, and one that asks in its own place.

public partial class HoldButton
{
    readonly Border _box = new() { Height = 32 }, _fill = new() { HorizontalAlignment = HorizontalAlignment.Left };
    readonly List<(Icon Icon, TextBlock Text)> _labels = [];
    Element? _over;
    Tap? _tap;
    Action? _unarm;
    bool _holds, _held, _armed;

    /// <summary>It was held long enough.</summary>
    public event EventHandler? Confirmed;

    private protected override Element Build()
    {
        _labels.Clear();
        _over = Label("OnCarmine");
        _over.HorizontalAlignment = HorizontalAlignment.Left;
        // The filled part has the same words in white, and shows as much of them as it is wide.
        _fill.Child = _over;
        _fill.Fill("Danger").Width = 0;
        Ui.Clip(_fill);
        _box.Child = Pieces.Over(Label("Danger"), _fill);
        _tap = new(Clicked) { Content = _box, HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch, Shade = Shade };
        Ui.OnKey(_tap, key => { if (key.Key != "Enter") return false; Clicked(); return true; });
        Ui.OnFocus(_tap, on => { if (!on) Arm(false); });
        Ui.Role(this, Role.Group);
        return _tap;
    }

    Element Label(string ink)
    {
        var (icon, text) = (new Icon().Ink(ink), Ui.Text("", 13, ink, "Heading", 600, 0.04));
        _labels.Add((icon, text));
        var row = Flex.Row(8, icon, text);
        (row.Margin, row.HorizontalAlignment) = (new(16, 0, 16, 0), HorizontalAlignment.Center);
        return new Border { Child = row };
    }

    void Shade(Tap tap)
    {
        _box.Fill(tap.Over ? "DangerTint" : "Panel").Edge("Danger", new(1));
        if (tap.Down == _holds) return;
        _holds = tap.Down;
        if (_holds) Hold();
    }

    void Hold()
    {
        _held = true;
        Arm(false);
        _over!.Width = Ui.SizeOf(_box).Width;
        Ui.Frames(this, at =>
        {
            var part = _holds ? Math.Min(1, at / Time) : 0;
            _fill.Width = _over.Width * part;
            if (part < 1) return _holds;
            _holds = false;
            _fill.Width = 0;
            Run();
            return false;
        });
    }

    // A click that ends a press is not enough. One without a press comes from a screen reader or from Enter: it asks for a second one.
    void Clicked()
    {
        if (_held) { _held = false; return; }
        if (_armed) { Arm(false); Run(); }
        else Arm(true);
    }

    void Arm(bool on)
    {
        if (_armed == on) return;
        _armed = on;
        _unarm?.Invoke();
        _unarm = on ? Ui.After(5000, () => { Arm(false); return false; }) : null;
        Refresh();
    }

    void Run()
    {
        Confirmed?.Invoke(this, EventArgs.Empty);
        if (Command?.CanExecute(null) == true) Command.Execute(null);
    }

    private protected override void Redraw()
    {
        var words = _armed ? "Press again to confirm" : Text ?? "";
        foreach (var (icon, text) in _labels)
        {
            text.Text = Pieces.Capitals(words);
            icon.Kind = Icon;
            Chrome.Show(icon, !string.IsNullOrEmpty(Icon));
        }
        Chrome.Name(_tap!, _armed ? $"{Text}. Press again to confirm" : Text ?? "", tip: false);
        Ui.Help(_tap!, "Hold it down, or press it twice");
        Ui.Speaks(_tap!, true);
    }
}

public partial class ConfirmButton
{
    readonly Border _place = new();
    Button? _button;
    bool _asks;

    /// <summary>The person said yes.</summary>
    public event EventHandler? Confirmed;

    private protected override Element Build()
    {
        Ui.OnKeyLeft(_place, key => { if (!_asks || key.Key != "Escape") return false; Leave(); return true; });
        Ui.OnFocus(_place, on => { if (!on && _asks) { _asks = false; Refresh(); } });
        Ui.Role(this, Role.Group);
        return _place;
    }

    void Leave()
    {
        _asks = false;
        Refresh();
        if (_button != null) Ui.Later(this, () => Ui.Focus(_button));
    }

    private protected override void Redraw()
    {
        if (!_asks)
        {
            _place.Child = _button = Ui.Button(Text ?? "", () => { _asks = true; Refresh(); }, icon: Icon, name: Text);
            return;
        }
        var no = Ui.Button(Cancel ?? "Cancel", Leave, "ghost", small: true);
        var yes = Ui.Button(Confirm ?? Text ?? "", () =>
        {
            Leave();
            Confirmed?.Invoke(this, EventArgs.Empty);
            if (Command?.CanExecute(null) == true) Command.Execute(null);
        }, "danger", small: true);
        var question = Flex.Row(8, new Icon { Kind = "warning", Size = 14 }.Ink("Danger"), Ui.Text(Question ?? $"{Text}?", 12, weight: 500));
        question.Margin = new(12, 0, 8, 0);
        var row = Flex.Row(8, question, no, yes);
        row.Margin = new(0, 0, 3, 0);
        (no.VerticalAlignment, yes.VerticalAlignment) = (VerticalAlignment.Center, VerticalAlignment.Center);
        var box = new Border { Height = 32, Child = row }.Fill("DangerTint").Edge("Danger", new(1));
        Ui.Speaks(box, true);
        Chrome.Name(box, Question ?? $"{Text}?", tip: false);
        _place.Child = box;
        Moves.Enter(box, x: 8, time: Moves.Quick);
        // The focus starts on the safe answer.
        Ui.Later(this, () => { if (_asks) Ui.Focus(no); });
    }
}
