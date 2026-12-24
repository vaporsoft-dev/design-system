using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace Vaporsoft.Tests;

public class GalleryTests
{
    static string Fit(double width, bool stretch = false) { var f = Tiles.Fit(width, 100, 10, stretch); return $"{f.Columns} {f.Width} {f.Left}"; }

    [Fact]
    public void As_many_tiles_as_fit_stand_in_the_middle()
    {
        Assert.Equal(["1 60 0", "1 100 0", "1 100 54", "2 100 0", "3 100 15"], new double[] { 60, 100, 209, 210, 350 }.Select(w => Fit(w)));
        Assert.Equal(["1 209 0", "2 100 0", "3 110 0"], new double[] { 209, 210, 350 }.Select(w => Fit(w, stretch: true)));
    }

    [Fact]
    public void The_tiles_in_view_and_a_spare_line_are_needed()
    {
        Tiles four = new(4, 100, 0);
        Assert.Equal((0, 0), four.Seen(0, 200, 90, 10, 0));
        // Two lines are in view, and one is spare.
        Assert.Equal((0, 12), four.Seen(0, 200, 90, 10, 1000));
        Assert.Equal((20, 32), four.Seen(500, 700, 90, 10, 1000));
        Assert.Equal((996, 999), four.Seen(1e9, 1e9, 90, 10, 999));
    }

    static readonly FuncDataTemplate<object> Text = new((_, _) => new TextBlock { [!TextBlock.TextProperty] = new Avalonia.Data.Binding() });

    static (Gallery, ObservableCollection<object>) Many(int count, double width = 440)
    {
        var items = new ObservableCollection<object>(Enumerable.Range(0, count).Select(i => (object)$"{i}"));
        return (new Gallery { ItemsSource = items, TileWidth = 100, TileHeight = 90, Spacing = 10, Width = width, Height = 300, ItemTemplate = Text }, items);
    }

    static string Shown(Gallery g, ListBoxItem tile) => tile.FindDescendantOfType<TextBlock>()!.Text!;
    static ListBoxItem[] Tiles_(Gallery g) => [.. g.GetVisualDescendants().OfType<ListBoxItem>().Where(t => t.IsVisible)];

    [AvaloniaFact]
    public void Of_ten_thousand_only_those_in_view_exist()
    {
        var (g, items) = Many(10_000);
        using var stage = new Stage(g, width: 600, height: 400);
        var all = () => g.GetVisualDescendants().OfType<ListBoxItem>().Count();
        Assert.Equal(4 * 4, all());
        for (var i = 0; i < 40; i++) { g.Scroll!.Offset = new(0, i * 1777); Stage.Run(); Assert.InRange(all(), 16, 20); }
        // Each shows its own item at its own place.
        foreach (var tile in Tiles_(g)) Assert.Equal((g.IndexFromContainer(tile).ToString(), g.IndexFromContainer(tile) % 4 * 110.0), (Shown(g, tile), tile.Bounds.X));
        g.ScrollIntoView(9_999);
        Stage.Run();
        var last = (ListBoxItem)g.ContainerFromIndex(9_999)!;
        Assert.Equal("9999", Shown(g, last));
        Assert.Equal(stage.Bounds(g).Bottom, stage.Bounds(last).Bottom, 0.6);
    }

    [AvaloniaFact]
    public void The_selection_stays_when_the_width_or_the_list_changes()
    {
        var (g, items) = Many(200);
        using var stage = new Stage(g, width: 900, height: 400);
        stage.Click(g.ContainerFromIndex(5)!);
        Assert.Equal(("5", 5), (g.SelectedItem, g.SelectedIndex));
        g.Width = 220;
        Stage.Run();
        Assert.Equal(110, g.ContainerFromIndex(5)!.Bounds.X);
        items.Insert(0, "new");
        items.RemoveAt(3);
        items.Move(0, 20);
        items[1] = "other";
        Stage.Run();
        Assert.Equal(("5", 4), (g.SelectedItem, g.SelectedIndex));
        foreach (var tile in Tiles_(g)) Assert.Equal(items[g.IndexFromContainer(tile)], Shown(g, tile));
        Assert.Equal(["5"], Tiles_(g).Where(t => t.IsSelected).Select(t => Shown(g, t)));
        // Scrolled away and back it is still the one.
        g.Scroll!.Offset = new(0, 5000);
        Stage.Run();
        Assert.Empty(Tiles_(g).Where(t => t.IsSelected && Shown(g, t) != "5"));
        g.Scroll!.Offset = default;
        Stage.Run();
        Assert.Equal(["5"], Tiles_(g).Where(t => t.IsSelected).Select(t => Shown(g, t)));
        items.Clear();
        Stage.Run();
        Assert.Null(g.SelectedItem);
        Assert.Empty(Tiles_(g));
    }

    [AvaloniaFact]
    public void The_keys_go_through_the_lines_and_open_a_tile()
    {
        var (g, _) = Many(203);
        var opened = new List<object?>();
        g.Activated += (_, e) => opened.Add(e.Item);
        using var stage = new Stage(g, width: 600, height: 400);
        stage.Click(g.ContainerFromIndex(1)!);
        string Go(params Key[] keys) { foreach (var key in keys) stage.Press(key); return $"{g.SelectedItem} {(stage.Window.FocusManager!.GetFocusedElement() is ListBoxItem f ? Shown(g, f) : "-")}"; }
        Assert.Equal("6 6", Go(Key.Down, Key.Right));
        Assert.Equal("1 1", Go(Key.Left, Key.Up));
        Assert.Equal("1 1", Go(Key.Up));
        Assert.Equal("202 202", Go(Key.End));
        // The last line has three tiles: from the fourth place above, down goes to its last one.
        Assert.Equal("199 199", Go(Key.Up, Key.Right));
        Assert.Equal("202 202", Go(Key.Down));
        Assert.Equal("0 0", Go(Key.Home));
        for (var i = 0; i < 30; i++) Go(Key.Down);
        Assert.Equal("120 120", Go());
        Go(Key.Enter);
        Assert.Equal(["120"], opened);
    }

    [AvaloniaFact]
    public void Batch_selection_tracks_items_not_recycled_tiles()
    {
        var (g, items) = Many(10_000);
        g.SelectionMode = SelectionMode.Multiple;
        using var stage = new Stage(g, width: 600, height: 400);
        g.Selection.Select(2);
        g.Selection.Select(9_995);
        g.ScrollIntoView(9_995);
        Stage.Run();
        var tile = (ListBoxItem)g.ContainerFromIndex(9_995)!;
        Assert.True(tile.IsSelected);
        Assert.Equal("9995", Shown(g, tile));
        Assert.InRange(Tiles_(g).Length, 1, 20);
        object? activated = null;
        g.Activated += (_, e) => activated = e.Item;
        tile.Focus();
        stage.Press(Key.Enter);
        Assert.Equal("9995", activated);
        Assert.Equal(["2", "9995"], g.SelectedItems!.Cast<string>().Order().ToArray());

        // A filter removes an unrelated item; both choices keep their identities.
        items.RemoveAt(1);
        Stage.Run();
        g.Scroll!.Offset = default;
        Stage.Run();
        Assert.Equal(["2", "9995"], g.SelectedItems!.Cast<string>().Order().ToArray());
        var firstChoice = (ListBoxItem)g.ContainerFromIndex(1)!;
        Assert.Equal("2", Shown(g, firstChoice));
        Assert.True(firstChoice.IsSelected);
        Assert.All(Tiles_(g), t => Assert.Equal(Shown(g, t) is "2" or "9995", t.IsSelected));
    }

    [AvaloniaFact]
    public void Page_dots_follow_the_page()
    {
        var pager = new PipsPager { NumberOfPages = 5, SelectedPageIndex = 1 };
        using var stage = new Stage(pager);
        var dots = pager.GetVisualDescendants().OfType<ListBoxItem>().ToArray();
        Assert.Equal([8, 22, 8, 8, 8], dots.Select(d => stage.Part<Border>(d, "Dot").Bounds.Width));
        stage.Click(dots[3]);
        Assert.Equal(3, pager.SelectedPageIndex);
        stage.Click(stage.Part<Button>(pager, "PART_NextButton"));
        Assert.Equal(4, pager.SelectedPageIndex);
        // All of it shows.
        Assert.All(dots, d => Assert.InRange(stage.Bounds(d).Right, 0, stage.Bounds(pager).Right));
    }
}
