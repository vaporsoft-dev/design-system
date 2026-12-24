using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace Vaporsoft.Tests;

public class ToolbarTests
{
    static string Lines(double width, params double[] widths) => Stretching(width, widths, new double[widths.Length]);
    static string Stretching(double width, double[] widths, double[] grows) => string.Join(" ", Strip.Break(width, 8, widths, grows).Select(l => l.Count));

    [Fact]
    public void Lines_break_where_the_least_space_is_empty()
    {
        Assert.Equal("3", Lines(316, 100, 100, 100));
        Assert.Equal("2 1", Lines(315, 100, 100, 100));
        // From the left as many as fit would be 3 and 1, with one line almost empty.
        Assert.Equal("2 2", Lines(340, 100, 100, 100, 100));
        // A group wider than the bar has a line of its own.
        Assert.Equal("1 1 1", Lines(200, 100, 400, 100));
        Assert.Equal("", Lines(200));
        Assert.Equal("3", Lines(double.PositiveInfinity, 100, 100, 100));
    }

    [Fact]
    public void A_group_that_stretches_leaves_no_empty_space()
    {
        Assert.Equal("1 2", Stretching(300, [200, 100, 100], [double.PositiveInfinity, 0, 0]));
        // Two that stretch would fill two lines as well as one: one is enough.
        Assert.Equal("2", Stretching(300, [100, 100], [double.PositiveInfinity, double.PositiveInfinity]));
        Assert.Equal((1, 50.0), Strip.Growth([0, 50, 80], 0, 3));
    }

    static Toolbar Bar() => new()
    {
        Items =
        {
            new ToolGroup { Items = { new Tool("brush"), new Tool("eraser"), new Tool("line"), new Tool("rectangle") } },
            new ToolGroup { Items = { new Tool("undo"), new Tool("redo") } },
            new ToolGroup { Stretch = true, MaxWidth = 300, Items = { new TextBlock { Text = "Size" }, new Slider { MinWidth = 120 } } },
            new ToolGroup { Items = { new Tool("zoom-in"), new Tool("zoom-out"), new TextBlock { Text = "100%" } } },
            new ToolGroup { AtEnd = true, Items = { new Button { Content = "Save" } } },
        },
    };

    sealed class Tool : Button
    {
        protected override Type StyleKeyOverride => typeof(Button);
        public Tool(string icon) { Icon.SetLead(this, icon); ToolTip.SetTip(this, icon); }
    }

    [AvaloniaFact]
    public void At_every_width_groups_stay_whole_and_nothing_is_cut_off()
    {
        var bar = Bar();
        using var stage = new Stage(bar, width: 1640, height: 500);
        for (var width = 1600; width >= 400; width -= 40)
        {
            bar.Width = width;
            Stage.Run();
            var room = stage.Bounds(bar);
            var groups = bar.GetVisualDescendants().OfType<ToolGroup>().ToList();
            var placed = groups.ConvertAll(g => stage.Bounds(g));
            Assert.All(placed, p => Assert.True(room.Deflate(8).Inflate(0.5).Contains(p), $"{width}: {p} in {room}"));
            for (var i = 1; i < placed.Count; i++)
                Assert.True(placed[i].Top == placed[i - 1].Top ? placed[i].Left >= placed[i - 1].Right + 17 : placed[i].Top >= placed[i - 1].Bottom + 8, $"{width}: {placed[i - 1]} {placed[i]}");
            foreach (var g in groups)
            {
                var tools = g.Items.Cast<Control>().Select(c => stage.Bounds(c)).ToList();
                Assert.All(tools, t => Assert.True(stage.Bounds(g).Inflate(0.5).Contains(t), $"{width}: {t}"));
                Assert.True(tools.Max(t => t.Center.Y) - tools.Min(t => t.Center.Y) <= 1.5);
                // A hairline only between two groups on a line.
                var before = groups.IndexOf(g) - 1;
                Assert.Equal(before >= 0 && !g.AtEnd && placed[before].Top == placed[before + 1].Top, stage.Part<Border>(g, "Hair").IsVisible);
            }
            Assert.Equal(room.Right - 9, placed[^1].Right, 1.0);
            Assert.True(placed[2].Width <= 300.5);
        }
    }

    [AvaloniaFact]
    public void Arrow_keys_go_from_button_to_button()
    {
        var bar = Bar();
        using var stage = new Stage(bar, width: 900);
        var buttons = bar.GetVisualDescendants().OfType<Button>().ToList();
        stage.Focus(buttons[3]);
        stage.Press(Key.Right);
        Assert.True(buttons[4].IsFocused);
        stage.Press(Key.Left);
        stage.Press(Key.Left);
        Assert.True(buttons[2].IsFocused);
        stage.Press(Key.End);
        Assert.True(buttons[^1].IsFocused);
        stage.Press(Key.Right);
        Assert.True(buttons[^1].IsFocused);
        stage.Press(Key.Home);
        stage.Press(Key.Left);
        Assert.True(buttons[0].IsFocused);
    }
}
