using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;

namespace Vaporsoft.Tests;

public sealed class TableRecyclerTests
{
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Recycled_rows_keep_their_cells_when_scrolling_filtering_and_refreshing(bool share)
    {
        var input = Enumerable.Range(0, 535).Select(i => new Task($"Process {i:D3}", i)).ToArray();
        var name = new Column { Title = "Name", Binding = CompiledBinding.Create((Task t) => t.Name) };
        var value = new Column { Title = "Value", Binding = CompiledBinding.Create((Task t) => t.Load), IsNumber = true };
        var table = new Table { ItemsSource = input, Columns = {name, value} };
        if (share) table.RowShare = CompiledBinding.Create((Task t) => t.Load);
        using var stage = new Stage(table);
        var list = table.GetVisualDescendants().OfType<TableRows>().Single();

        void Check()
        {
            Stage.Run();
            var rows = list.GetRealizedContainers().Cast<TableRow>().ToArray();
            Assert.NotEmpty(rows);
            foreach (var row in rows)
            {
                var item = (Task)table.Items.ElementAt(list.IndexFromContainer(row))!;
                var cells = row.GetVisualDescendants().OfType<TableCell>().ToArray();
                Assert.True(cells.Length == 2, $"row {list.IndexFromContainer(row)}; content = {row.Content?.GetType()}; expected two cells, got {cells.Length}");
                Assert.Equal(item.Name, cells[0].Text);
                Assert.Equal(item.Load.ToString(), cells[1].Text);
            }
        }

        Check();
        foreach (var offset in new[]{10, 25, 75, 200, 520, 15, 0})
        {
            list.ScrollIntoView(offset);
            Stage.Run();
            Check();
        }
        table.SortColumn = value;
        table.SortDescending = true;
        Check();
        table.ItemsSource = input.Take(3).ToArray();
        Check();
        table.ItemsSource = Array.Empty<Task>();
        Stage.Run();
        table.ItemsSource = input.Reverse().ToArray();
        Check();
        table.SelectedItem = input[354];
        Check();
        Assert.Same(input[354], table.SelectedItem);
    }
}
