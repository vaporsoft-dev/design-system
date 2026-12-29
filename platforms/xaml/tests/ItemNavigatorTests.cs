using System.ComponentModel;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace Vaporsoft.Tests;

public class ItemNavigatorTests
{
    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void Keys_and_arrows_stay_in_the_collection(string theme)
    {
        var nav = new ItemNavigator { ItemCount = 3 };
        using var stage = new Stage(nav, theme, width: 180, height: 100);
        var previous = stage.Part<Button>(nav, "PART_Previous");
        var next = stage.Part<Button>(nav, "PART_Next");
        var position = stage.Part<TextBlock>(nav, "PART_Position");
        Assert.Equal((0, "1 of 3", false, true), (nav.SelectedIndex, position.Text, previous.IsEnabled, next.IsEnabled));
        Assert.Equal("Previous item", AutomationProperties.GetName(previous));
        Assert.Equal("Next item", AutomationProperties.GetName(next));
        stage.Click(next);
        Assert.Equal((1, "2 of 3"), (nav.SelectedIndex, position.Text));
        stage.Click(next);
        Assert.Equal((2, "3 of 3", true, false), (nav.SelectedIndex, position.Text, previous.IsEnabled, next.IsEnabled));
        stage.Click(next);
        Assert.Equal(2, nav.SelectedIndex);
        stage.Focus(nav);
        stage.Press(Key.Home);
        Assert.Equal(0, nav.SelectedIndex);
        stage.Press(Key.Left);
        Assert.Equal(0, nav.SelectedIndex);
        stage.Press(Key.Right);
        Assert.Equal(1, nav.SelectedIndex);
        stage.Press(Key.End);
        Assert.Equal(2, nav.SelectedIndex);
        stage.Focus(previous);
        stage.Press(Key.Left);
        Assert.Equal(1, nav.SelectedIndex);
        Assert.Equal("2 of 3", AutomationProperties.GetName(position));
        Assert.All(new Control[] { previous, next, position }, part =>
        {
            var bounds = stage.Bounds(part);
            Assert.True(bounds.Width > 0);
            Assert.InRange(bounds.Right, 0, stage.Window.Bounds.Width);
        });
    }

    [AvaloniaFact]
    public void Inventory_changes_clamp_and_keep_a_meaningful_count()
    {
        var nav = new ItemNavigator();
        using var stage = new Stage(nav);
        var position = stage.Part<TextBlock>(nav, "PART_Position");
        var previous = stage.Part<Button>(nav, "PART_Previous");
        var next = stage.Part<Button>(nav, "PART_Next");
        Assert.Equal((-1, "0 of 0", false, false), (nav.SelectedIndex, position.Text, previous.IsEnabled, next.IsEnabled));
        nav.ItemCount = 50;
        nav.SelectedIndex = 49;
        Stage.Run();
        Assert.Equal((49, "50 of 50"), (nav.SelectedIndex, position.Text));
        nav.ItemCount = 1;
        Stage.Run();
        Assert.Equal((0, "1 of 1", false, false), (nav.SelectedIndex, position.Text, previous.IsEnabled, next.IsEnabled));
        nav.ItemCount = 0;
        nav.SelectedIndex = 100;
        Assert.Equal(-1, nav.SelectedIndex);
        nav.ItemCount = -100;
        Assert.Equal((-1, "0 of 0"), (nav.SelectedIndex, position.Text));
        nav.ItemCount = int.MaxValue;
        nav.SelectedIndex = int.MaxValue;
        Assert.Equal(int.MaxValue - 1, nav.SelectedIndex);
        Assert.False(next.IsEnabled);
    }

    [AvaloniaFact]
    public void User_navigation_preserves_two_way_binding()
    {
        var model = new Selection { Index = 1 };
        var nav = new ItemNavigator { ItemCount = 4, DataContext = model };
        nav.Bind(ItemNavigator.SelectedIndexProperty, new Binding(nameof(Selection.Index)) { Mode = BindingMode.TwoWay });
        using var stage = new Stage(nav);
        var next = stage.Part<Button>(nav, "PART_Next");
        Assert.Equal(1, nav.SelectedIndex);
        stage.Click(next);
        Assert.Equal(2, model.Index);
        model.Index = 0;
        Stage.Run();
        Assert.Equal(0, nav.SelectedIndex);
        stage.Click(next);
        Assert.Equal(1, model.Index);
    }

    [AvaloniaTheory]
    [InlineData("Light", 660)]
    [InlineData("Dark", 660)]
    [InlineData("Light", 280)]
    [InlineData("Dark", 280)]
    public void Navigator_composes_with_cards_and_detail_headings_without_clipping(string theme, double width)
    {
        var selected = new ItemNavigator { ItemCount = 3, SelectedIndex = 1 };
        var end = new ItemNavigator { ItemCount = 12, SelectedIndex = 11 };
        var single = new ItemNavigator { ItemCount = 1 };
        var empty = new ItemNavigator();
        var examples = new WrapPanel { Orientation = Orientation.Horizontal };
        var contents = new (string Title, string Text, ItemNavigator Navigator)[]
        {
            ("Card selection", "Example item B", selected), ("Detail heading", "Twelve available items", end),
            ("Single item", "No other items", single), ("Empty collection", "Nothing to select", empty),
        };
        foreach (var (title, text, nav) in contents)
        {
            var name = new TextBlock { Text = text, Classes = { "value" }, TextWrapping = TextWrapping.Wrap };
            var panel = new StackPanel { Spacing = 8, Children = { name, nav } };
            examples.Children.Add(new SpecChip { Title = title, Width = 246, Margin = new Thickness(0, 0, 12, 12), Content = panel });
        }
        var surface = new StackPanel
        {
            Spacing = 10,
            Children =
            {
                new TextBlock { Text = "ITEM NAVIGATOR", Classes = { "key" } },
                new TextBlock { Text = "One of several.", Classes = { "h2" } },
                examples,
            }
        };
        using var stage = new Stage(surface, theme, width: width, height: width < 300 ? 580 : 340);
        stage.Window.Padding = new Thickness(width < 300 ? 10 : 24);
        stage.Window.Background = new SolidColorBrush(Stage.Token("Vs.Brush.Bg"));
        Stage.Run();
        foreach (var nav in new[] { selected, end, single, empty })
        {
            var p = stage.Part<TextBlock>(nav, "PART_Position");
            var navBounds = stage.Bounds(nav);
            Assert.InRange(navBounds.Right, 0, stage.Window.Bounds.Right);
            Assert.InRange(navBounds.Bottom, 0, stage.Window.Bounds.Bottom);
            Assert.True(stage.Bounds(p).Width > 0);
            Assert.Equal(p.Text, AutomationProperties.GetName(p));
        }
        Assert.Equal("2 of 3", stage.Part<TextBlock>(selected, "PART_Position").Text);
        RecipeTests.Keep(stage.Window, $"ItemNavigator-desktop-{theme.ToLowerInvariant()}-{(width < 300 ? "narrow" : "wide")}");
    }

    public sealed class Selection : INotifyPropertyChanged
    {
        int _index;
        public event PropertyChangedEventHandler? PropertyChanged;
        public int Index
        {
            get => _index;
            set { if (value == _index) return; _index = value; PropertyChanged?.Invoke(this, new(nameof(Index))); }
        }
    }
}
