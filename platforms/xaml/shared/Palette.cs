#nullable enable
using System.Collections;
using System.Collections.Specialized;

namespace Vaporsoft;

// Every command of an app, searched by typing.

public partial class CommandItem
{
    /// <summary>It was chosen.</summary>
    public event EventHandler? Run;

    /// <summary>Whether it can be run now.</summary>
    internal bool Works => IsEnabled && Command?.CanExecute(CommandParameter) != false;

    internal void Go()
    {
        if (!Works) return;
        Run?.Invoke(this, EventArgs.Empty);
        Command?.Execute(CommandParameter);
    }
}

/// <summary>Says which command of a <see cref="CommandPalette"/> was run.</summary>
/// <param name="item">The command.</param>
public sealed partial class CommandEventArgs(CommandItem item) : EventArgs
{
    /// <summary>The command.</summary>
    public CommandItem Item => item;
}

public partial class CommandPalette
{
    TextBox? _field;
    Choices? _list;
    TextBlock? _count;
    Dialog? _host;
    INotifyCollectionChanged? _follows;
    bool _live;

    /// <summary>A command was run.</summary>
    public event EventHandler<CommandEventArgs>? Ran;

    /// <summary>Whether it lies over a window.</summary>
    public bool IsOpen => _host?.IsOpen == true;

    partial void Made()
    {
        Ui.OnLoad(this, () => { _live = true; Follow(); Refresh(); });
        Ui.OnGone(this, () => { _live = false; Follow(); });
        Items.CollectionChanged += (_, _) => { foreach (var item in Items) if (item is Element element) Ui.HandContext(this, element); Refresh(); };
    }

    partial void Set(Prop property) { if (property == ItemsSourceProperty) Follow(); }

    void Follow()
    {
        if (_follows != null) _follows.CollectionChanged -= Changed;
        _follows = _live ? ItemsSource as INotifyCollectionChanged : null;
        if (_follows != null) _follows.CollectionChanged += Changed;
    }

    void Changed(object? sender, NotifyCollectionChangedEventArgs e) => Refresh();

    /// <summary>Opens it over the window. Esc, a click beside it and a command close it.</summary>
    /// <param name="near">The window, or any control in it.</param>
    public async void Open(Element near)
    {
        ArgumentNullException.ThrowIfNull(near);
        if (IsOpen) return;
        Chrome.Set(this, QueryProperty, null);
        Ui.HandContext(near, this);
        if (_host == null) { _host = new() { Content = this, ClosesOutside = true, Place = DialogPlace.Top }; Ui.Unframe(_host); }
        Chrome.Name(_host, "Commands", tip: false);
        await Dialog.ShowAsync<bool>(near, _host);
    }

    /// <summary>Closes it.</summary>
    public void Close() => _host?.Close();

    private protected override Element Build()
    {
        _field = Ui.Field(Called("Search commands"));
        Ui.Bare(_field);
        _field.FontSize = 16;
        _field.TextChanged += (_, _) => { if ((_field.Text ?? "") != (Query ?? "")) Chrome.Set(this, QueryProperty, _field.Text); };
        Ui.OnKey(_field, Pressed);
        var top = new Icon { Kind = "search", Size = 16, VerticalAlignment = VerticalAlignment.Center }.Ink("Soft");
        _field.VerticalAlignment = VerticalAlignment.Center;
        var line = Flex.Row(12, top, _field).Grow(_field);
        (line.Height, line.Margin) = (48, new(16, 0, 16, 0));
        _list = new("Commands", 40, 372, choice => Take((CommandItem)choice.Of!));
        _count = Ui.Text("", 11, "Mute", "Mono");
        _count.VerticalAlignment = VerticalAlignment.Center;
        var gap = new Border();
        var keys = Flex.Row(6, Key("↑"), Key("↓"), Word("Move"), Key("↵"), Word("Run"), Key("Esc"), Word("Close"), gap, _count).Grow(gap);
        keys.Margin = new(12, 0, 12, 0);
        var foot = new Border { Height = 32, Child = keys }.Fill("Alt");
        var all = Flex.Column(0, line, Pieces.Rule("Line"), _list.View, Pieces.Rule("Line"), foot);
        // The keys belong to the field, wherever a click went.
        Ui.OnKey(all, key => !Ui.HasFocus(_field) && Pressed(key));
        return all;
    }

    static Element Key(string text)
    {
        var words = Ui.Text(text, 10, "Soft", "Mono");
        words.HorizontalAlignment = HorizontalAlignment.Center;
        words.VerticalAlignment = VerticalAlignment.Center;
        return new Border { Child = words.Quiet(), MinWidth = 18, Height = 18, Padding = new(4, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center }.Fill("Panel").Edge("Line", new(1));
    }

    static Element Word(string text)
    {
        var words = Ui.Text(text, 11, "Mute");
        (words.VerticalAlignment, words.Margin) = (VerticalAlignment.Center, new(0, 0, 8, 0));
        return words.Quiet();
    }

    bool Pressed(Stroke key)
    {
        if (_list!.Keys(key)) return true;
        if (key.Key == "Enter") { if (_list.Current is { Works: true, Of: CommandItem item }) Take(item); return true; }
        // In a page Esc empties the field, over a window it closes.
        if (key.Key == "Escape" && !IsOpen && !string.IsNullOrEmpty(Query)) { Chrome.Set(this, QueryProperty, null); return true; }
        return false;
    }

    void Take(CommandItem item)
    {
        // First the focus goes back to where it was, then the command runs: it can open something of its own.
        Close();
        Ran?.Invoke(this, new(item));
        item.Go();
    }

    IEnumerable<CommandItem> All => Items.OfType<CommandItem>().Concat(ItemsSource?.OfType<CommandItem>() ?? []);

    private protected override void Redraw()
    {
        this.Fill("Panel").Edge("LineStrong", new(1));
        Ui.Hint(_field!, Hint);
        if ((_field!.Text ?? "") != (Query ?? "")) { _field.Text = Query ?? ""; Ui.ToEnd(_field); }
        var found = new List<(CommandItem Item, int Fit, List<(int, int)> Marks, int At)>();
        var query = Query ?? "";
        foreach (var item in All)
        {
            var marks = new List<(int, int)>();
            var fit = Find.In(item.Title, query, marks) ?? (Find.In($"{item.Title} {item.Words} {item.Detail} {item.Group}", query) is { } far ? 3 + far : null as int?);
            if (fit is { } good) found.Add((item, good, marks, found.Count));
        }
        // The best group comes first, and in it the best command. Without a search everything stays in its order.
        var rows = found.GroupBy(f => f.Item.Group).OrderBy(g => g.Min(f => f.Fit)).SelectMany(g => g.OrderBy(f => f.Fit)).Select(f => Show(f.Item, f.Marks)).ToList();
        _list!.Fill(rows, none: EmptyText, more: "Type more to see the rest");
        _count!.Text = rows.Count == 1 ? "1 result" : $"{rows.Count} results";
        Say("Commands");
    }

    static Hit Show(CommandItem item, List<(int, int)> marks)
    {
        var icon = new Icon { Kind = item.Icon ?? "", Size = 16, VerticalAlignment = VerticalAlignment.Center }.Ink("Soft");
        if (string.IsNullOrEmpty(item.Icon)) icon.Opacity = 0;
        var title = Ui.Text(null, 14);
        Ui.Runs(title, Find.Marked(item.Title ?? "", marks));
        Chrome.Trim(title);
        var detail = string.IsNullOrEmpty(item.Detail) ? null : Ui.Text(item.Detail, 12, "Mute");
        var gap = new Border();
        var run = Ui.Text("RUN ↵", 10, "Carmine", "Mono", 500, 0.06);
        var keys = string.IsNullOrEmpty(item.Shortcut) ? null : Ui.Text(item.Shortcut, 11, "Mute", "Mono");
        foreach (var part in new[] { title, detail, run, keys }) if (part != null) part.VerticalAlignment = VerticalAlignment.Center;
        var row = Flex.Row(12, icon.Quiet(), title.Quiet(), detail?.Quiet(), gap, keys?.Quiet(), run.Quiet()).Grow(gap);
        return new(item, string.Join(", ", new[] { item.Title, item.Detail, item.Shortcut }.Where(t => !string.IsNullOrEmpty(t))), row, item.Group, run, item.Works);
    }
}
