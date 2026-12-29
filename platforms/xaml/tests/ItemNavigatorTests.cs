using System.ComponentModel;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Input;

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
