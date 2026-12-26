#nullable enable

namespace Vaporsoft;

// The messages that stand on a page: a note in a text, one across the page and one below a field.

public partial class Callout
{
    readonly Border _ground = new(), _frame = new(), _bar = new() { Width = 2, HorizontalAlignment = HorizontalAlignment.Left }, _plate = new() { VerticalAlignment = VerticalAlignment.Top };
    readonly Icon _icon = new() { HorizontalAlignment = HorizontalAlignment.Center };
    readonly TextBlock _title = Pieces.Tall(Ui.Text("", 11, "Info", "Mono", 600, 0.12, wrap: true), 16);
    readonly Flex _body = Flex.Column(0);
    Flex? _row;

    private protected override Element Build()
    {
        _plate.Child = _icon.Quiet();
        var words = Flex.Column(4, _title, _body);
        words.VerticalAlignment = VerticalAlignment.Top;
        _row = Flex.Row(12, _plate, words).Grow(words);
        Ui.Role(this, Role.Group);
        return Pieces.Over(_ground, _frame, _bar, _row);
    }

    private protected override void Redraw()
    {
        var (ink, onInk) = (Pieces.Ink(Kind), Look == CalloutLook.Ink);
        _title.Text = Pieces.Capitals(Title);
        Chrome.Show(_title, !string.IsNullOrEmpty(Title));
        _body.Hold(Pieces.Of(Content, 14, onInk ? "Bg" : "Ink"));
        _icon.Kind = Icon ?? Pieces.Icon(Kind);
        _ground.Fill(Look switch { CalloutLook.Tinted or CalloutLook.Plate => Pieces.Tint(Kind), CalloutLook.Ink => "Ink", _ => null });
        // The frame is the color of the meaning, faint enough to stay behind the text.
        _frame.Edge(ink, new(Look is CalloutLook.Quiet or CalloutLook.Ink ? 0 : 1));
        _frame.Opacity = Look == CalloutLook.Outline ? 0.55 : 0.26;
        _bar.Fill(ink);
        Chrome.Show(_bar, Look != CalloutLook.Outline);
        var plate = Look == CalloutLook.Plate;
        (_plate.Width, _plate.Height) = plate ? (28, 28) : (16, 20);
        _plate.Fill(plate ? ink : null);
        _icon.Ink(plate || onInk ? "Bg" : ink);
        _title.Ink(onInk ? "Bg" : ink);
        _row!.Margin = Look == CalloutLook.Quiet ? new(16, 4, 0, 4) : new(16, 12, 16, 12);
        Say(Title, Content as string);
    }
}

public partial class Banner
{
    readonly Border _ground = new(), _frame = new(), _bar = new() { Width = 2, HorizontalAlignment = HorizontalAlignment.Left };
    readonly Icon _icon = new();
    readonly TextBlock _text = Pieces.Tall(Ui.Text("", 13, "Ink", wrap: true), 20);
    readonly Flex _keys = Flex.Row(12);
    Grid? _all;
    bool _open;

    /// <summary>The action was pressed.</summary>
    public event EventHandler? ActionClick;

    private protected override Element Build()
    {
        var row = Flex.Row(12, _icon.Quiet(), _text, _keys).Grow(_text);
        row.Margin = new(16, 8, 12, 8);
        _all = Pieces.Over(_ground, _frame, _bar, row);
        _all.MinHeight = 40;
        _open = IsOpen;
        Chrome.Show(_all, _open);
        Ui.Role(this, Role.Group);
        Ui.Speaks(this);
        return _all;
    }

    private protected override void Redraw()
    {
        var ink = Pieces.Ink(Kind);
        var over = Look is BannerLook.Solid or BannerLook.Ink;
        _ground.Fill(Look switch { BannerLook.Tinted => Pieces.Tint(Kind), BannerLook.Solid => ink, BannerLook.Ink => "Ink", _ => null });
        _frame.Edge(Look == BannerLook.Quiet ? "Line" : ink, Look == BannerLook.Quiet ? new(0, 0, 0, 1) : new(1));
        _frame.Opacity = Look == BannerLook.Tinted ? 0.3 : 1;
        Chrome.Show(_frame, Look is BannerLook.Tinted or BannerLook.Quiet);
        _bar.Fill(ink);
        Chrome.Show(_bar, Look is BannerLook.Tinted or BannerLook.Ink);
        _icon.Kind = Pieces.Icon(Kind);
        _icon.Ink(over ? "Bg" : ink);
        _text.Text = Text ?? "";
        _text.Ink(over ? "Bg" : "Ink");
        _keys.Hold([.. Keys(over ? "Bg" : ink, over)]);
        if (_open != IsOpen)
        {
            _open = IsOpen;
            Moves.Finish(_all!);
            if (_open) { Chrome.Show(_all!, true); Moves.Enter(_all!, y: -8); }
            else Moves.Leave(_all!, () => Chrome.Show(_all!, _open), y: -8);
        }
        Say(Text);
    }

    IEnumerable<Element> Keys(string ink, bool over)
    {
        if (!string.IsNullOrEmpty(Action)) yield return Pieces.Link(Action, ink, () => ActionClick?.Invoke(this, EventArgs.Empty));
        if (!CanClose) yield break;
        var cross = Pieces.Key("close", "Close", 24, () => Chrome.Set(this, IsOpenProperty, false), ink: over ? "Bg" : "Soft");
        yield return cross;
    }
}

public partial class InlineMessage
{
    readonly Icon _icon = new() { Size = 14, VerticalAlignment = VerticalAlignment.Top, Margin = new(0, 1, 0, 0) };
    readonly TextBlock _text = Pieces.Tall(Ui.Text("", 12, "Danger", wrap: true), 16);
    Flex? _row;

    private protected override Element Build()
    {
        Ui.Role(this, Role.Text);
        _text.VerticalAlignment = VerticalAlignment.Top;
        return _row = Flex.Row(6, _icon.Quiet(), _text).Grow(_text);
    }

    private protected override void Redraw()
    {
        _icon.Kind = Pieces.Icon(Kind);
        _icon.Ink(Pieces.Ink(Kind));
        _text.Ink(Kind == StatusKind.Neutral ? "Soft" : Pieces.Ink(Kind));
        _text.Text = Text ?? "";
        Chrome.Show(_row!, !string.IsNullOrEmpty(Text));
        // What is wrong is said at once, the rest when there is time.
        Ui.Speaks(this, Kind == StatusKind.Danger);
        Say(Text);
    }
}
