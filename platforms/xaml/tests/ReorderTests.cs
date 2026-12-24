using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Markup.Xaml;
using Avalonia.VisualTree;

namespace Vaporsoft.Tests;

public class ReorderTests
{
    public sealed record Row(string Name, double Share = 0) { public ObservableCollection<Row> Rows { get; init; } = []; public override string ToString() => Name; }

    static ObservableCollection<Row> Abcd() => [new("a"), new("b"), new("c"), new("d")];
    static string Order(IEnumerable<Row> rows) => string.Concat(rows.Select(r => r.Name));

    // A list of a, b, c and d that moves its rows when it is told to.
    static (ListBox List, ObservableCollection<Row> Rows, List<string> Log) List()
    {
        var (rows, log) = (Abcd(), new List<string>());
        var list = new ListBox { ItemsSource = rows, Width = 200, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top };
        Reorder.SetIsEnabled(list, true);
        Reorder.AddMovedHandler(list, (_, e) => { log.Add($"{e.Item} {e.From} {e.To}"); rows.Move(e.From, e.To); });
        return (list, rows, log);
    }

    static Border? Line(Control list) => AdornerLayer.GetAdornerLayer(list)!.Children.OfType<Border>().SingleOrDefault(b => b.Height == 2);

    // From the middle of one row to a place that is a share of another one down from its top.
    static void Drag(Stage stage, Control from, Control to, double part, bool drop = true)
    {
        stage.Window.MouseDown(stage.Point(from), MouseButton.Left);
        var end = stage.Bounds(to);
        stage.Window.MouseMove(new(end.Center.X, end.Y + end.Height * part));
        Stage.Run();
        if (drop) stage.Window.MouseUp(new(end.Center.X, end.Y + end.Height * part), MouseButton.Left);
        Stage.Run();
    }

    [Fact]
    public void A_row_counts_as_passed_from_its_middle()
    {
        (double, double)[] rows = [(0, 20), (20, 20), (40, 40)];
        Assert.Equal([0, 0, 1, 1, 2, 2, 3], new double[] { -5, 9, 10, 29, 31, 59, 61 }.Select(y => Vaporsoft.Order.Gap(rows, y)));
        // Taken out first: a row that goes down lands one lower than the gap.
        Assert.Equal([0, 1, 1, 2], new[] { 0, 1, 2, 3 }.Select(gap => Vaporsoft.Order.Landing(1, gap)));
    }

    [AvaloniaFact]
    public void The_mouse_and_the_keys_give_the_same_order()
    {
        var (list, rows, log) = List();
        using var stage = new Stage(list);
        Control At(int i) => list.ContainerFromIndex(i)!;
        Drag(stage, At(0), At(2), 0.8);
        Assert.Equal("bcad", Order(rows));
        Drag(stage, At(3), At(0), 0.2);
        Assert.Equal("dbca", Order(rows));
        Drag(stage, At(1), At(2), 0.2);
        Assert.Equal("dbca", Order(rows));
        Assert.Equal(["a 0 2", "d 3 0"], log);

        list.SelectedIndex = 0;
        stage.Focus(At(0));
        stage.Press(Key.Down, RawInputModifiers.Alt);
        stage.Press(Key.Down, RawInputModifiers.Alt);
        Assert.Equal("bcda", Order(rows));
        Assert.Equal(("d", 2), (list.SelectedItem!.ToString(), list.SelectedIndex));
        Assert.True(At(2).IsKeyboardFocusWithin);
        stage.Press(Key.Down, RawInputModifiers.Alt);
        stage.Press(Key.Down, RawInputModifiers.Alt);
        Assert.Equal("bcad", Order(rows));
        Assert.Equal(5, log.Count);
        // Without Alt the keys go through the rows as always.
        stage.Press(Key.Up);
        Assert.Equal("a", list.SelectedItem!.ToString());
    }

    [AvaloniaFact]
    public void The_line_shows_the_place_and_Esc_or_letting_go_outside_cancels()
    {
        var (list, rows, _) = List();
        using var stage = new Stage(list);
        Control At(int i) => list.ContainerFromIndex(i)!;
        Drag(stage, At(0), At(2), 0.8, drop: false);
        Assert.Equal(stage.Bounds(At(3)).Y, stage.Bounds(Line(list)!).Center.Y, 0.6);
        Assert.Equal(stage.Bounds(At(3)).Width, Line(list)!.Bounds.Width);
        stage.Press(Key.Escape);
        Assert.Null(Line(list));
        stage.Window.MouseUp(stage.Point(At(2)), MouseButton.Left);
        Stage.Run();
        Assert.Equal("abcd", Order(rows));

        Drag(stage, At(0), At(2), 0.8, drop: false);
        stage.Window.MouseMove(new(390, 290));
        stage.Window.MouseUp(new(390, 290), MouseButton.Left);
        Stage.Run();
        Assert.Null(Line(list));
        Assert.Equal("abcd", Order(rows));
        // A press that stays where it is selects.
        stage.Click(At(1));
        Assert.Equal("b", list.SelectedItem!.ToString());
    }

    [AvaloniaFact]
    public void Rows_with_a_grip_are_dragged_by_it_alone_and_some_stay()
    {
        var (list, rows, _) = List();
        list.ItemTemplate = new FuncDataTemplate<Row>((_, _) =>
        {
            var grip = new Icon { Kind = "grip" };
            Reorder.SetIsGrip(grip, true);
            return new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, Children = { grip, new TextBlock { Text = "Name of the row" } } };
        });
        using var stage = new Stage(list);
        Control At(int i) => list.ContainerFromIndex(i)!;
        Drag(stage, At(0), At(2), 0.8);
        Assert.Equal("abcd", Order(rows));
        Drag(stage, At(0).FindDescendantOfType<Icon>()!, At(2), 0.8);
        Assert.Equal("bcad", Order(rows));
        Reorder.SetCanMove(At(0), false);
        Drag(stage, At(0).FindDescendantOfType<Icon>()!, At(2), 0.8);
        stage.Focus(At(0));
        stage.Press(Key.Down, RawInputModifiers.Alt);
        Assert.Equal("bcad", Order(rows));
        Reorder.SetIsEnabled(list, false);
        Drag(stage, At(1).FindDescendantOfType<Icon>()!, At(3), 0.8);
        Assert.Equal("bcad", Order(rows));
    }

    [AvaloniaFact]
    public async System.Threading.Tasks.Task A_long_list_scrolls_on_near_its_edge()
    {
        var rows = new ObservableCollection<Row>(Enumerable.Range(0, 200).Select(i => new Row($"{i}")));
        var list = new ListBox { ItemsSource = rows, Height = 200 };
        Reorder.SetIsEnabled(list, true);
        (int From, int To) moved = default;
        Reorder.AddMovedHandler(list, (_, e) => { moved = (e.From, e.To); rows.Move(e.From, e.To); });
        using var stage = new Stage(list);
        var bottom = stage.Bounds(list).Bottom - 6;
        stage.Window.MouseDown(stage.Point(list.ContainerFromIndex(1)!), MouseButton.Left);
        stage.Window.MouseMove(new(100, bottom));
        for (var i = 0; i < 60 && list.Scroll!.Offset.Y < 100; i++) await System.Threading.Tasks.Task.Delay(20);
        Assert.True(list.Scroll!.Offset.Y >= 100);
        stage.Window.MouseUp(new(100, bottom), MouseButton.Left);
        Stage.Run();
        Assert.Equal(1, moved.From);
        Assert.InRange(moved.To, 7, 20);
    }

    [AvaloniaFact]
    public void In_a_tree_a_row_moves_with_what_is_in_it_and_stays_in_its_parent()
    {
        ObservableCollection<Row> top = [new("a") { Rows = [new("1"), new("2"), new("3")] }, new("b") { Rows = [new("4")] }];
        var tree = new TreeView { ItemsSource = top, Width = 200, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top, ItemTemplate = new FuncTreeDataTemplate<Row>((r, _) => new TextBlock { Text = r.Name }, r => r.Rows) };
        Reorder.SetIsEnabled(tree, true);
        var log = new List<string>();
        Reorder.AddMovedHandler(tree, (_, e) => { log.Add($"{e.Item} in {e.Parent} {e.From} {e.To}"); (e.Parent is Row p ? p.Rows : top).Move(e.From, e.To); });
        using var stage = new Stage(tree);
        TreeViewItem At(params int[] path) => path.Aggregate((ItemsControl)tree, (at, i) => (ItemsControl)at.ContainerFromIndex(i)!) as TreeViewItem ?? throw new InvalidOperationException();
        At(0).IsExpanded = At(1).IsExpanded = true;
        Stage.Run();
        Assert.Equal(28 * 6, stage.Bounds(At(1, 0)).Bottom - stage.Bounds(At(0)).Y);
        Drag(stage, At(0, 0), At(0, 2), 0.2, drop: false);
        // The line starts at the names of the level.
        Assert.Equal(stage.Bounds(At(0, 1).HeaderPresenter!).X, stage.Bounds(Line(tree)!).X, 0.6);
        stage.Window.MouseUp(stage.Bounds(At(0, 2)).TopLeft + new Point(100, 5), MouseButton.Left);
        Stage.Run();
        Assert.Equal("213", Order(top[0].Rows));
        // Past its parent it is still the last one in it.
        Drag(stage, At(0, 0), At(1, 0), 0.5);
        Assert.Equal("132", Order(top[0].Rows));
        // Folders move past each other with all that is in them.
        Drag(stage, At(1).HeaderPresenter!, At(0), 0.02);
        Assert.Equal("ba", Order(top));
        stage.Focus(At(1, 1));
        stage.Press(Key.Up, RawInputModifiers.Alt);
        Assert.Equal("312", Order(top[1].Rows));
        Assert.Equal(["1 in a 0 1", "2 in a 0 2", "b in  1 0", "3 in a 1 0"], log);
    }

    [AvaloniaFact]
    public void A_table_moves_its_rows_unless_it_is_sorted()
    {
        var rows = Abcd();
        var table = new Table { ItemsSource = rows, Width = 300, Columns = { new Column { Title = "Name", Binding = new Binding("Name") } } };
        Reorder.SetIsEnabled(table, true);
        Reorder.AddMovedHandler(table, (_, e) => rows.Move(e.From, e.To));
        using var stage = new Stage(table);
        TableRow At(int i) => table.GetVisualDescendants().OfType<TableRow>().OrderBy(r => stage.Bounds(r).Y).ElementAt(i);
        Drag(stage, At(0), At(2), 0.8);
        Assert.Equal("bcad", Order(rows));
        stage.Click(At(0));
        stage.Press(Key.Down, RawInputModifiers.Alt);
        Assert.Equal("cbad", Order(rows));
        Assert.Equal("b", table.SelectedItem!.ToString());
        stage.Click(table.GetVisualDescendants().OfType<TableHeader>().Single());
        Drag(stage, At(0), At(2), 0.8);
        stage.Focus(At(1));
        stage.Press(Key.Down, RawInputModifiers.Alt);
        Assert.Equal("cbad", Order(rows));
    }

    [AvaloniaFact]
    public void Written_in_a_view_it_calls_the_method_there()
    {
        var view = new MovedView();
        using var stage = new Stage(view);
        var list = view.FindDescendantOfType<ListBox>()!;
        Assert.Equal("Alt+Up, Alt+Down", AutomationProperties.GetAcceleratorKey(list));
        Drag(stage, list.ContainerFromIndex(0)!, list.ContainerFromIndex(1)!, 0.8);
        Assert.Equal("0 1", view.Moved);
    }
}

/// <summary>A view with a list whose event is named in its markup.</summary>
public class MovedView : UserControl
{
    public string? Moved { get; private set; }
    public MovedView() => AvaloniaRuntimeXamlLoader.Load("""
        <UserControl xmlns="https://github.com/avaloniaui" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" xmlns:vs="urn:vaporsoft" x:Class="Vaporsoft.Tests.MovedView">
          <ListBox VerticalAlignment="Top" vs:Reorder.IsEnabled="True" vs:Reorder.Moved="Move"><ListBoxItem>One</ListBoxItem><ListBoxItem>Two</ListBoxItem></ListBox>
        </UserControl>
        """, typeof(MovedView).Assembly, this);
    public void Move(object? sender, ReorderEventArgs e) => Moved = $"{e.From} {e.To}";
}

public class TableOptionTests
{
    static Table Table(params Column[] columns)
    {
        var table = new Table { ItemsSource = new ReorderTests.Row[] { new("a", 0.25), new("b", 1), new("c") }, Width = 300, RowShare = new Binding("Share") };
        table.Columns.AddRange(columns);
        return table;
    }
    static string Headers(Table t) => string.Join(" ", t.GetVisualDescendants().OfType<TableHeader>().Select(h => h.Content));

    [AvaloniaFact]
    public void A_hidden_column_leaves_its_room_to_the_others()
    {
        Column name = new() { Title = "Name", Binding = new Binding("Name") }, share = new() { Title = "Share", Binding = new Binding("Share"), Width = new(100), IsVisible = false };
        var table = Table(name, share);
        using var stage = new Stage(table);
        double Width() => table.GetVisualDescendants().OfType<TableCell>().First().Bounds.Width;
        Assert.Equal(("Name", 298.0), (Headers(table), Width()));
        share.IsVisible = true;
        Stage.Run();
        Assert.Equal(("Name Share", 198.0), (Headers(table), Width()));
        Assert.Equal(6, table.GetVisualDescendants().OfType<TableCell>().Count());
        name.IsVisible = false;
        Stage.Run();
        Assert.Equal("Share", Headers(table));
    }

    [AvaloniaFact]
    public void The_first_click_sorts_as_the_column_says()
    {
        Column a = new() { Title = "A", Binding = new Binding("Share"), IsNumber = true }, b = new() { Title = "B", Binding = new Binding("Share"), IsNumber = true, FirstSort = SortOrder.Ascending };
        var table = Table(a, b);
        using var stage = new Stage(table);
        var headers = table.GetVisualDescendants().OfType<TableHeader>().ToArray();
        stage.Click(headers[0]);
        Assert.Equal("bac", string.Concat(table.Items));
        stage.Click(headers[1]);
        Assert.Equal("cab", string.Concat(table.Items));
        stage.Click(headers[1]);
        Assert.Equal("bac", string.Concat(table.Items));
    }

    [AvaloniaFact]
    public void The_share_shows_behind_the_row()
    {
        var table = Table(new Column { Title = "Name", Binding = new Binding("Name") });
        using var stage = new Stage(table);
        var rows = table.GetVisualDescendants().OfType<TableRow>().Select(stage.Bounds).OrderBy(r => r.Y).ToArray();
        var tint = Avalonia.Media.Color.Parse("#F7E9EA");
        bool Filled(int row, double at) => stage.Pixel(rows[row].X + rows[row].Width * at, rows[row].Y + 4) == tint;
        Assert.Equal([true, false, true, false], [Filled(0, 0.2), Filled(0, 0.3), Filled(1, 0.97), Filled(2, 0.2)]);
    }

    [AvaloniaFact]
    public void The_menu_of_a_row_knows_its_item()
    {
        var copy = new MenuItem { [!HeaderedSelectingItemsControl.HeaderProperty] = new Binding("Name") };
        var menu = new MenuFlyout { Items = { copy } };
        var table = Table(new Column { Title = "Name", Binding = new Binding("Name") });
        table.RowMenu = menu;
        using var stage = new Stage(table);
        var at = stage.Point(table.GetVisualDescendants().OfType<TableRow>().ElementAt(1));
        stage.Window.MouseDown(at, MouseButton.Right);
        stage.Window.MouseUp(at, MouseButton.Right);
        Stage.Run();
        Assert.True(menu.IsOpen);
        Assert.Equal(("b", "b"), (copy.Header, table.SelectedItem!.ToString()));
    }
}

public class SplitterTests
{
    [AvaloniaFact]
    public void A_split_handle_is_seven_wide_and_moves_by_mouse_and_keys()
    {
        var grip = new GridSplitter { [Grid.ColumnProperty] = 1 };
        var grid = new Grid { ColumnDefinitions = new("100,Auto,*"), Width = 300, Height = 100, Children = { grip } };
        using var stage = new Stage(grid);
        Assert.Equal(7, grip.Bounds.Width);
        var at = stage.Point(grip);
        stage.Window.MouseDown(at, MouseButton.Left);
        stage.Window.MouseMove(at + new Point(40, 0));
        stage.Window.MouseUp(at + new Point(40, 0), MouseButton.Left);
        Stage.Run();
        Assert.Equal(140, grid.ColumnDefinitions[0].ActualWidth);
        stage.Focus(grip);
        stage.Press(Key.Left);
        Assert.True(grid.ColumnDefinitions[0].ActualWidth < 140);
    }
}
