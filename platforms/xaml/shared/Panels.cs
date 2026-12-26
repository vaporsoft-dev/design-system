#nullable enable

namespace Vaporsoft;

// What lies over the page or takes its place, and how it comes and goes.

/// <summary>Where a dialog stands in the window.</summary>
enum DialogPlace { Middle, Top, Side }

/// <summary>What the layers of Avalonia, WPF and WinUI 3 share.</summary>
static class DialogMoves
{
    const double Aside = 48;

    public static void Put(Dialog dialog, DialogPlace place)
    {
        if (place == DialogPlace.Side) (dialog.HorizontalAlignment, dialog.VerticalAlignment, dialog.BorderThickness) = (HorizontalAlignment.Right, VerticalAlignment.Stretch, new(1, 0, 0, 0));
        // As wide as it may be, and in the middle when the window is wider.
        if (place == DialogPlace.Top) (dialog.HorizontalAlignment, dialog.VerticalAlignment, dialog.MaxWidth) = (HorizontalAlignment.Stretch, VerticalAlignment.Top, 560);
    }

    /// <param name="layer">The dimmed page.</param>
    /// <param name="dialog">The dialog on it.</param>
    /// <param name="alone">No other dialog dims the page already.</param>
    public static void Enter(Element layer, Dialog dialog, bool alone)
    {
        if (alone) Moves.Enter(layer, time: Moves.Quick);
        if (dialog.Place == DialogPlace.Side) Moves.Enter(dialog, x: Aside);
        else if (dialog.Place == DialogPlace.Top) Moves.Enter(dialog, y: -8);
        else Moves.Enter(dialog, scale: 0.96);
    }

    public static void Leave(Element layer, Dialog dialog, Action gone)
    {
        Moves.Leave(layer, () => { });
        if (dialog.Place == DialogPlace.Side) Moves.Leave(dialog, End, x: Aside);
        else Moves.Leave(dialog, End, scale: dialog.Place == DialogPlace.Top ? 1 : 0.98);
        void End() { Moves.Finish(layer); gone(); }
    }
}

public partial class Drawer
{
    partial void Made() => (Place, Width) = (DialogPlace.Side, 360);
}

public partial class HoverCard
{
    readonly Border _place = new();
    readonly Border _inside = new();
    Drop? _drop;
    Element? _card;
    Action? _wait;
    // The pointer, or the keys, are on the content or in the card.
    bool _over, _keys, _in;

    /// <summary>Whether the card shows.</summary>
    public bool IsOpen => _drop?.IsOpen == true;

    private protected override Element Build()
    {
        _card = Ui.Card(_inside);
        // Also where the content has no ground of its own.
        _place.Clear();
        _drop = new(this, _card);
        _drop.Closed += () => _in = false;
        Ui.OnHover(this, on => { _over = on; Soon(); });
        Ui.OnFocus(this, on => { _keys = on; Soon(); });
        Ui.OnHover(_inside, on => { _in = on; Soon(); });
        Ui.OnGone(this, () => { _wait?.Invoke(); (_over, _keys, _in) = (false, false, false); });
        Ui.OnKey(this, key => { if (key.Key != "Escape" || !IsOpen) return false; Hide(); return true; });
        return _place;
    }

    // It opens after a rest, and closes a little later than the pointer leaves, so that the way into the card is free.
    void Soon()
    {
        _wait?.Invoke();
        var wanted = _over || _keys || _in;
        if (wanted == IsOpen) return;
        if (wanted && Card is null or "") return;
        _wait = Ui.After(wanted ? Math.Max(1, Delay) : 200, () => { _wait = null; if (wanted) Show(); else Hide(); return false; });
    }

    void Show()
    {
        if (IsOpen || !IsBuilt) return;
        _drop!.Open();
        if (IsOpen) Moves.Enter(_card!, y: -8, time: Moves.Quick);
    }

    void Hide() => _drop!.Close();

    private protected override void Redraw()
    {
        _place.Child = Pieces.Of(Content, 13, "Ink");
        _inside.Child = Pieces.Of(Card, 13, "Soft");
        _inside.Padding = new(16);
        _inside.Width = CardWidth;
        _inside.Clear();
        if (Card is string words) Ui.Help(this, words);
    }
}

public partial class PageHost
{
    readonly Grid _pages = new();
    object? _shown;
    Element? _page;

    private protected override Element Build()
    {
        Ui.Clip(_pages);
        return _pages;
    }

    private protected override void Redraw()
    {
        if (ReferenceEquals(_shown, Content) && (_page != null || Content == null)) return;
        var first = _page == null;
        if (_page is { } old)
        {
            Moves.Finish(old);
            old.IsHitTestVisible = false;
            Moves.Leave(old, () => { _pages.Children.Remove(old); old.IsHitTestVisible = true; Chrome.Release(old); }, y: -4, time: Moves.Quick);
        }
        _shown = Content;
        _page = Content == null ? null : Chrome.Hold(Content);
        if (_page == null) return;
        // The page that is on its way out can be the one that comes back.
        Moves.Finish(_page);
        if (!_pages.Children.Contains(_page)) _pages.Children.Add(_page);
        if (!first) Moves.Enter(_page, y: 8);
    }
}

public partial class Toast
{
    /// <summary>Stands long enough to be read, and longer while the pointer or the keys are on it.</summary>
    internal void Stay(Action remove, string? action, Action? act)
    {
        Action? stop = null;
        var (left, over) = (false, false);
        Ui.OnHover(this, on => over = on);
        void Go()
        {
            if (left) return;
            left = true;
            stop?.Invoke();
            IsHitTestVisible = false;
            Moves.Leave(this, remove, y: 8);
        }
        // Four seconds, and more for more words. A way back needs time to be reached.
        var time = 4 + ((Title?.Length ?? 0) + (Message?.Length ?? 0)) / 20.0 + (action == null ? 0 : 4);
        if (action != null) Action = Pieces.Link(action, "Bg", () => { Go(); act?.Invoke(); });
        Moves.Enter(this, y: 8);
        stop = Ui.After(time * 1000, () => { if (over || Ui.HasFocus(this)) return true; Go(); return false; });
    }
}
