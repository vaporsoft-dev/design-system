using System.ComponentModel;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace Vaporsoft.Tests;

public class ItemNavigatorTests
{
    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void Keys_and_arrows_stay_in_the_collection(string theme)
    {
        var nav = new ItemNavigator { ItemCount = 3 };
        using var stage = new Stage(nav, theme, width: 200, height: 100);
        var previous = stage.Part<Button>(nav, "PART_Previous");
        var next = stage.Part<Button>(nav, "PART_Next");
        var position = stage.Part<StackPanel>(nav, "PART_Position");
        Assert.Equal((0, "1 of 3", false, true), (nav.SelectedIndex, AutomationProperties.GetName(position), previous.IsEnabled, next.IsEnabled));
        Assert.Equal("Previous item", AutomationProperties.GetName(previous));
        Assert.Equal("Next item", AutomationProperties.GetName(next));
        stage.Click(next);
        Assert.Equal((1, "2 of 3"), (nav.SelectedIndex, AutomationProperties.GetName(position)));
        stage.Click(next);
        Assert.Equal((2, "3 of 3", true, false), (nav.SelectedIndex, AutomationProperties.GetName(position), previous.IsEnabled, next.IsEnabled));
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
        var position = stage.Part<StackPanel>(nav, "PART_Position");
        var previous = stage.Part<Button>(nav, "PART_Previous");
        var next = stage.Part<Button>(nav, "PART_Next");
        Assert.Equal((-1, "0 of 0", false, false), (nav.SelectedIndex, AutomationProperties.GetName(position), previous.IsEnabled, next.IsEnabled));
        nav.ItemCount = 50;
        nav.SelectedIndex = 49;
        Stage.Run();
        Assert.Equal((49, "50 of 50"), (nav.SelectedIndex, AutomationProperties.GetName(position)));
        nav.ItemCount = 1;
        Stage.Run();
        Assert.Equal((0, "1 of 1", false, false), (nav.SelectedIndex, AutomationProperties.GetName(position), previous.IsEnabled, next.IsEnabled));
        nav.ItemCount = 0;
        nav.SelectedIndex = 100;
        Assert.Equal(-1, nav.SelectedIndex);
        nav.ItemCount = -100;
        Assert.Equal((-1, "0 of 0"), (nav.SelectedIndex, AutomationProperties.GetName(position)));
        nav.ItemCount = int.MaxValue;
        nav.SelectedIndex = int.MaxValue;
        Assert.Equal(int.MaxValue - 1, nav.SelectedIndex);
        Assert.False(next.IsEnabled);
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void Framed_reuses_hover_and_keeps_visible_keyboard_focus(string theme)
    {
        var nav = new ItemNavigator { Look = ItemNavigatorLook.Framed, Width = 180, ItemCount = 3, SelectedIndex = 1 };
        using var stage = new Stage(nav, theme, width: 240, height: 120);
        stage.Window.Background = new SolidColorBrush(Stage.Token("Vs.Brush.Bg"));
        var next = stage.Part<Button>(nav, "PART_Next");
        var previous = stage.Part<Button>(nav, "PART_Previous");
        Assert.Equal(32, nav.Bounds.Height, 1);
        Assert.Equal(32, stage.Part<Border>(nav, "PART_Rail").Bounds.Height, 1);
        Assert.Contains("ghost", next.Classes);
        stage.Point(next);
        Stage.Run();
        Assert.Equal(Stage.Token("Vs.Brush.btn-sm-g-vc-app.Background2"), ((ISolidColorBrush)next.Background!).Color);
        stage.Focus(previous);
        stage.Press(Key.Home);
        Assert.True(nav.IsFocused);
        Assert.NotNull(nav.FocusAdorner);
        Assert.False(previous.IsEnabled);
        RecipeTests.Keep(stage.Window, $"ItemNavigator-framed-focus-{theme.ToLowerInvariant()}");
    }

    [AvaloniaTheory]
    [InlineData(ItemNavigatorLook.Inline)]
    [InlineData(ItemNavigatorLook.Framed)]
    public void Keys_stay_anchored_when_position_gains_a_digit(ItemNavigatorLook look)
    {
        var nav = new ItemNavigator { Look = look, Width = 180, ItemCount = 50, SelectedIndex = 8 };
        using var stage = new Stage(nav, width: 220);
        var before = stage.Part<Button>(nav, "PART_Previous");
        var after = stage.Part<Button>(nav, "PART_Next");
        var left = stage.Bounds(before).Left;
        var right = stage.Bounds(after).Right;
        stage.Click(after);
        Assert.Equal(9, nav.SelectedIndex);
        Assert.Equal("10 of 50", AutomationProperties.GetName(stage.Part<StackPanel>(nav, "PART_Position")));
        Assert.Equal(left, stage.Bounds(before).Left, 1);
        Assert.Equal(right, stage.Bounds(after).Right, 1);
        stage.Focus(nav);
        stage.Press(Key.End);
        Assert.False(after.IsEnabled);
        Assert.Equal(right, stage.Bounds(after).Right, 1);
        stage.Press(Key.Home);
        Assert.False(before.IsEnabled);
        Assert.Equal(left, stage.Bounds(before).Left, 1);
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
    [InlineData("Light", 600, ItemNavigatorLook.Inline)]
    [InlineData("Light", 600, ItemNavigatorLook.Framed)]
    [InlineData("Dark", 600, ItemNavigatorLook.Inline)]
    [InlineData("Dark", 600, ItemNavigatorLook.Framed)]
    [InlineData("Light", 280, ItemNavigatorLook.Inline)]
    [InlineData("Light", 280, ItemNavigatorLook.Framed)]
    [InlineData("Dark", 280, ItemNavigatorLook.Inline)]
    [InlineData("Dark", 280, ItemNavigatorLook.Framed)]
    public void Navigator_composes_with_cards_and_detail_headings_without_clipping(string theme, double width, ItemNavigatorLook look)
    {
        var selected = new ItemNavigator { Look = look, ItemCount = 3, SelectedIndex = 1 };
        var end = new ItemNavigator { Look = look, ItemCount = 12, SelectedIndex = 11 };
        var single = new ItemNavigator { Look = look, ItemCount = 1 };
        var empty = new ItemNavigator { Look = look };
        var examples = new WrapPanel { Orientation = Orientation.Horizontal };
        var contents = new (string Title, string Text, ItemNavigator Navigator)[]
        {
            ("CARD SELECTION", "Example item B", selected), ("DETAIL HEADER", "Twelve items", end),
            ("SINGLE ITEM", "No other items", single), ("EMPTY COLLECTION", "Nothing to select", empty),
        };
        foreach (var (title, text, nav) in contents)
        {
            var name = new TextBlock { Text = text, Classes = { "h3" }, FontSize = 16, LineHeight = 21, TextWrapping = TextWrapping.Wrap };
            var panel = new StackPanel { Spacing = 8, Children = { name, nav } };
            examples.Children.Add(new SpecChip { Title = title, Width = 246, Margin = new Thickness(0, 0, 12, 12), Content = panel });
        }
        var surface = new StackPanel
        {
            Spacing = 10,
            Children =
            {
                new TextBlock { Text = "ITEM NAVIGATOR   /   " + (look == ItemNavigatorLook.Inline ? "01" : "02"), Classes = { "key" } },
                new TextBlock { Text = look == ItemNavigatorLook.Inline ? "Inline navigation." : "Framed navigation.", Classes = { "h2" }, FontSize = width < 300 ? 24 : 32, TextWrapping = TextWrapping.Wrap },
                examples,
            }
        };
        using var stage = new Stage(surface, theme, width: width, height: width < 300 ? 580 : 340);
        stage.Window.Padding = new Thickness(width < 300 ? 10 : 24);
        stage.Window.Background = new SolidColorBrush(Stage.Token("Vs.Brush.Bg"));
        Stage.Run();
        foreach (var nav in new[] { selected, end, single, empty })
        {
            var p = stage.Part<StackPanel>(nav, "PART_Position");
            var navBounds = stage.Bounds(nav);
            Assert.InRange(navBounds.Right, 0, stage.Window.Bounds.Right);
            Assert.InRange(navBounds.Bottom, 0, stage.Window.Bounds.Bottom);
            Assert.True(stage.Bounds(p).Width > 0);
            var current = stage.Part<TextBlock>(nav, "PART_Current");
            var total = stage.Part<TextBlock>(nav, "PART_Total");
            Assert.True(current.FontSize > total.FontSize);
            Assert.NotEqual(current.Foreground, total.Foreground);
            var before = stage.Bounds(stage.Part<Button>(nav, "PART_Previous"));
            var after = stage.Bounds(stage.Part<Button>(nav, "PART_Next"));
            var glyph = stage.Part<Button>(nav, "PART_Previous").GetVisualDescendants().OfType<Icon>().First(icon => icon.Kind == "chevron-left");
            Assert.True(glyph.Bounds.Width >= 16 && glyph.Bounds.Height >= 16, $"Arrow glyph is too small: {glyph.Bounds}.");
            Assert.Equal(32, navBounds.Height, 1);
            Assert.Equal(32, before.Width, 1);
            Assert.Equal(32, before.Height, 1);
            Assert.Equal(32, after.Width, 1);
            Assert.Equal(32, after.Height, 1);
            Assert.Equal(AutomationProperties.GetItemStatus(nav), AutomationProperties.GetName(p));

            var position = stage.Bounds(p);
            if (look == ItemNavigatorLook.Inline)
            {
                Assert.Equal(navBounds.Left, position.Left, 1);
                Assert.True(before.Right <= after.Left);
                Assert.Equal(navBounds.Right, after.Right, 1);
            }
            else
            {
                Assert.Equal(navBounds.Left, before.Left, 1);
                Assert.Equal(navBounds.Right, after.Right, 1);
                Assert.InRange(position.Left, before.Right, after.Left);
            }
            Assert.Equal($"{nav.SelectedIndex + 1} of {Math.Max(0, nav.ItemCount)}", AutomationProperties.GetName(p));
        }
        Assert.Equal("2 of 3", AutomationProperties.GetName(stage.Part<StackPanel>(selected, "PART_Position")));
        RecipeTests.Keep(stage.Window, $"ItemNavigator-desktop-{look.ToString().ToLowerInvariant()}-{theme.ToLowerInvariant()}-{(width < 300 ? "narrow" : "wide")}");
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
