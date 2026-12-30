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

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public async System.Threading.Tasks.Task Boundary_cue_settles_without_promoting_pointer_to_keyboard(string theme)
    {
        var nav = new ItemNavigator { ItemCount = 3 };
        using var stage = new Stage(nav, theme, width: 240, height: 120);
        var next = stage.Part<Button>(nav, "PART_Next");
        var previous = stage.Part<Button>(nav, "PART_Previous");
        stage.Window.Background = new SolidColorBrush(Stage.Token("Vs.Brush.Bg"));
        var cue = stage.Part<Border>(nav, "PART_NextArrival");
        var first = stage.Part<Border>(nav, "PART_PreviousArrival");
        Assert.Equal(0d, first.Opacity);
        Assert.Equal(default, cue.BorderThickness);
        Assert.True(stage.Bounds(next).Contains(stage.Bounds(cue)));
        Assert.True(stage.Bounds(previous).Contains(stage.Bounds(first)));
        Assert.Equal(0d, cue.Opacity);
        Assert.False(cue.IsHitTestVisible);
        Motion.IsReduced = false;
        try
        {
            stage.Click(next);
            Assert.Equal(0d, cue.Opacity);
            stage.Click(next);
            Assert.True(nav.IsFocused);
            Assert.DoesNotContain(":focus-visible", nav.Classes);
            await System.Threading.Tasks.Task.Delay(100);
            Stage.Run();
            Assert.InRange(cue.Opacity, 0.01, 0.36);
            Assert.Equal(0d, first.Opacity);
            RecipeTests.Keep(stage.Window, $"ItemNavigator-boundary-entry-{theme}");
            await System.Threading.Tasks.Task.Delay(650);
            Stage.Run();
            Assert.Equal(0d, cue.Opacity);
            RecipeTests.Keep(stage.Window, $"ItemNavigator-boundary-rest-{theme}");
            stage.Press(Key.End); // Blocked repeat is not another arrival.
            Assert.Equal(0d, cue.Opacity);
            stage.Focus(previous);
            stage.Press(Key.Home);
            Assert.True(nav.IsFocused);
            Assert.Contains(":focus-visible", nav.Classes);
            await System.Threading.Tasks.Task.Delay(100);
            Stage.Run();
            Assert.InRange(first.Opacity, 0.01, 0.36);
            Assert.Equal(0d, cue.Opacity);
            nav.ItemCount = 1; // Discard the old collection's transient cue immediately.
            Assert.Equal(0d, first.Opacity);
            nav.ItemCount = 0;
            Assert.Equal(0d, cue.Opacity);
            nav.ItemCount = 2;
            Motion.IsReduced = true;
            stage.Click(next);
            Assert.Equal(0d, cue.Opacity);
        }
        finally { Motion.IsReduced = true; }
    }

    [AvaloniaTheory, InlineData("Light"), InlineData("Dark")]
    public void Keyboard_can_take_over_the_pointer_focused_host_without_a_focus_hop(string theme)
    {
        var nav = new ItemNavigator { ItemCount = 3, SelectedIndex = 1 };
        using var stage = new Stage(nav, theme, width: 240, height: 120);
        var previous = stage.Part<Button>(nav, "PART_Previous");
        var ring = stage.Part<Border>(nav, "PART_TakeoverFocus");
        Assert.False(ring.IsHitTestVisible);
        stage.Click(previous);
        Assert.True(nav.IsFocused);
        Assert.False(ring.IsVisible);
        var hops = 0;
        nav.LostFocus += (_, _) => hops++;
        stage.Press(Key.End);
        Assert.Equal(2, nav.SelectedIndex);
        Assert.True(nav.IsFocused);
        Assert.True(ring.IsVisible || nav.Classes.Contains(":focus-visible"));
        Assert.Equal(0, hops);
        RecipeTests.Keep(stage.Window, $"ItemNavigator-keyboard-takeover-{theme}");
        stage.Press(Key.End); // Cannot advance, but the focus indication is still needed.
        Assert.True(ring.IsVisible || nav.Classes.Contains(":focus-visible"));
        stage.Click(previous);
        Assert.False(ring.IsVisible);
        Assert.False(nav.IsFocused); // The still-enabled button has ordinary pointer focus.
        stage.Focus(nav);
        Assert.Contains(":focus-visible", nav.Classes);
        Assert.False(ring.IsVisible); // Don't draw a second ring over the framework adorner.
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
    public void User_intent_is_separate_from_count_index_and_data_context_updates()
    {
        var first = new Selection { Count = 2, Index = 1 };
        var second = new Selection { Count = 1, Index = 0 };
        var nav = new ItemNavigator { DataContext = first };
        nav.Bind(ItemNavigator.ItemCountProperty, new Binding(nameof(Selection.Count)) { Mode = BindingMode.OneWay });
        nav.Bind(ItemNavigator.SelectedIndexProperty, new Binding(nameof(Selection.Index)) { Mode = BindingMode.OneWay });
        var invoked = new List<int>();
        nav.SelectionInvoked += (sender, e) =>
        {
            Assert.Same(nav, sender);
            Assert.Equal(nav.SelectedIndex, e.SelectedIndex);
            invoked.Add(e.SelectedIndex);
            ((Selection)nav.DataContext!).Index = e.SelectedIndex;
        };
        using var stage = new Stage(nav);
        Assert.Equal((2, 1), (nav.ItemCount, nav.SelectedIndex));
        nav.DataContext = second; // Same attached template, a different model and count.
        Stage.Run();
        Assert.Equal((1, 0), (nav.ItemCount, nav.SelectedIndex));
        Assert.Equal(1, first.Index);
        Assert.Empty(invoked);
        nav.DataContext = first;
        Stage.Run();
        Assert.Equal((2, 1), (nav.ItemCount, nav.SelectedIndex));
        var prior = stage.Part<Button>(nav, "PART_Previous");
        stage.Click(prior);
        Assert.Equal(0, first.Index);
        Assert.Equal(new[] { 0 }, invoked);
        stage.Focus(nav);
        stage.Press(Key.Home); // Already at start.
        stage.Press(Key.End);
        Assert.Equal(1, first.Index);
        Assert.Equal(new[] { 0, 1 }, invoked);
        stage.Press(Key.End); // Blocked repeat.
        first.Index = 0; // Model-driven.
        Stage.Run();
        first.Count = 0; // Internal normalization to -1.
        Stage.Run();
        Assert.Equal(-1, nav.SelectedIndex);
        Assert.Equal(0, first.Index);
        Assert.Equal(new[] { 0, 1 }, invoked);
        stage.Window.Content = new Border(); // Removing a template is not user selection.
        Stage.Run();
        Assert.Equal(new[] { 0, 1 }, invoked);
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

    [AvaloniaTheory]
    [InlineData("Light", ItemNavigatorLook.Inline)]
    [InlineData("Light", ItemNavigatorLook.Framed)]
    [InlineData("Dark", ItemNavigatorLook.Inline)]
    [InlineData("Dark", ItemNavigatorLook.Framed)]
    public void Digit_slots_keep_the_total_and_gap_stationary(string theme, ItemNavigatorLook look)
    {
        foreach (var count in new[] { 12, 50 })
        {
            var nav = new ItemNavigator { Look = look, ItemCount = count, Width = 160 };
            using var stage = new Stage(nav, theme, width: 200, height: 64);
            var current = stage.Part<TextBlock>(nav, "PART_Current");
            var sizer = stage.Part<TextBlock>(nav, "PART_DigitSizer");
            var total = stage.Part<TextBlock>(nav, "PART_Total");
            var position = stage.Part<StackPanel>(nav, "PART_Position");
            var baseline = stage.Bounds(position);
            var anchor = stage.Bounds(total).Left;
            var right = stage.Bounds(current).Right;
            var reserve = stage.Bounds(sizer);
            Assert.Equal(2, sizer.Text!.Length);
            Assert.Equal(0, sizer.Opacity);
            Assert.Equal(AccessibilityView.Raw, AutomationProperties.GetAccessibilityView(sizer));
            foreach (var number in new[] { 1, 9, 10, 12, count })
            {
                nav.SelectedIndex = number - 1;
                Stage.Run();
                Assert.Equal(number.ToString(), current.Text);
                Assert.Equal(anchor, stage.Bounds(total).Left, 1);
                Assert.Equal(baseline.Left, stage.Bounds(position).Left, 1);
                Assert.Equal(baseline.Width, stage.Bounds(position).Width, 1);
                Assert.Equal(right, stage.Bounds(current).Right, 1);
                Assert.Equal(8, stage.Bounds(total).Left - stage.Bounds(current).Right, 1);
                Assert.Equal(reserve.Width, stage.Bounds(sizer).Width, 1);
                Assert.True(stage.Bounds(current).Left >= reserve.Left - .2);
                Assert.True(stage.Bounds(total).Right <= stage.Bounds(nav).Right);
            }
        }

        var sheet = new StackPanel { Spacing = 10 };
        sheet.Children.Add(new TextBlock { Text = "DIGIT ALIGNMENT  /  SAMPLE", Classes = { "key" } });
        sheet.Children.Add(new TextBlock { Text = "Stable position.", Classes = { "h2" }, FontSize = 24 });
        foreach (var count in new[] { 12, 50 })
        {
            var rows = new StackPanel { Spacing = 4 };
            foreach(var number in new[] { 1, 9, 10, 12, count }.Distinct())
                rows.Children.Add(new ItemNavigator { Look = look, ItemCount = count, SelectedIndex = number - 1 });
            sheet.Children.Add(new SpecChip { Title = $"{count} items", Content = rows });
        }
        using var capture = new Stage(sheet, theme, width: 244, height: 520);
        capture.Window.Padding = new Thickness(12);
        capture.Window.Background = new SolidColorBrush(Stage.Token("Vs.Brush.Bg"));
        Stage.Run();
        RecipeTests.Keep(capture.Window, $"ItemNavigator-digits-{look.ToString().ToLowerInvariant()}-{theme.ToLowerInvariant()}");
    }

    [AvaloniaTheory]
    [InlineData("Light", ItemNavigatorLook.Inline)]
    [InlineData("Light", ItemNavigatorLook.Framed)]
    [InlineData("Dark", ItemNavigatorLook.Inline)]
    [InlineData("Dark", ItemNavigatorLook.Framed)]
    public void Hardware_sample_looks_like_real_component_cards_and_detail(string theme, ItemNavigatorLook look)
    {
        var surface = new StackPanel { Spacing = 12 };
        surface.Children.Add(new TextBlock { Text = "AKIRA  /  OVERVIEW     •     SAMPLE DATA", Classes = { "key" } });
        surface.Children.Add(new TextBlock { Text = "Main components.", Classes = { "h2" }, FontSize = 30 });
        var collection = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), RowDefinitions = new RowDefinitions("Auto,Auto"), ColumnSpacing = 12, RowSpacing = 12 };
        surface.Children.Add(collection);
        var samples = new[]
        {
            ("Graphics", "gpu", "Radeon RX 7600", "8 GB GDDR6 · PCIe 4.0", "Driver 24.10.1", 2, 0),
            ("Displays", "display", "Demo Panel B", "1920 × 1080 · 144 Hz", "Secondary · Extended", 2, 1),
            ("Processor", "cpu", "Demo 8-Core Processor", "8 cores · 16 threads", "3.80 GHz · Socket 1", 2, 0),
            ("Memory", "ram", "DDR5 16 GB", "5600 MT/s · DIMM B1", "32 GB installed · 2 modules", 2, 1),
        };
        var navs = new List<ItemNavigator>();
        foreach (var (label, glyph, name, detail, more, count, index) in samples)
        {
            var icon = new Icon { Kind = glyph, Size = 16, Width = 16, Height = 16, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0,4,0,0), Foreground = new SolidColorBrush(Stage.Token("Vs.Brush.Carmine")) };
            DockPanel.SetDock(icon, Dock.Left);
            var text = new TextBlock { Text = name, Classes = { "h3" }, TextWrapping = TextWrapping.Wrap, MaxLines = 2, TextTrimming = TextTrimming.CharacterEllipsis };
            var title = new DockPanel { HorizontalSpacing = 8, Children = { icon, text } };
            var nav = new ItemNavigator { ItemCount = count, SelectedIndex = index, Look = look, Margin = new Thickness(0,8,0,0) };
            navs.Add(nav);
            var facts = new StackPanel
            {
                Spacing = 4,
                Children = { title, new TextBlock { Text = detail, Classes = { "mono", "small", "soft" } },
                    new TextBlock { Text = more, Classes = { "mono", "small", "soft" } } }
            };
            var content = new Grid { MinHeight = 145, RowDefinitions = new RowDefinitions("*,Auto"), Children = { facts, nav } };
            Grid.SetRow(nav, 1);
            var card = new SpecChip { Title = label, Content = content };
            Grid.SetRow(card, (navs.Count - 1) / 2);
            Grid.SetColumn(card, (navs.Count - 1) % 2);
            collection.Children.Add(card);
        }
        using (var stage = new Stage(surface, theme, width: 640, height: 550))
        {
            stage.Window.Padding = new Thickness(24);
            stage.Window.Background = new SolidColorBrush(Stage.Token("Vs.Brush.Bg"));
            Stage.Run();
            foreach (var nav in navs)
            {
                var bounds = stage.Bounds(nav);
                Assert.Equal(32, bounds.Height, 1);
                Assert.True(bounds.Right <= stage.Window.Bounds.Right && bounds.Bottom <= stage.Window.Bounds.Bottom, $"Card navigator {bounds} exceeds the sample window {stage.Window.Bounds}.");
            }
            for (var index = 0; index < navs.Count; index += 2)
                Assert.Equal(stage.Bounds(navs[index]).Bottom, stage.Bounds(navs[index+1]).Bottom, 1);
            foreach (var card in collection.Children) Assert.True(stage.Bounds(card).Bottom <= stage.Window.Bounds.Bottom - 12);
            RecipeTests.Keep(stage.Window, $"ItemNavigator-Akira-overview-{look.ToString().ToLowerInvariant()}-{theme.ToLowerInvariant()}");
        }

        var heading = new StackPanel
        {
            Spacing = 8,
            Children =
            {
                new TextBlock { Text = "AKIRA  /  HARDWARE    •    SAMPLE", Classes = { "key" } },
                new TextBlock { Text = "Displays.", Classes = { "h2" }, FontSize = 26 },
                new TextBlock { Text = "Demo Panel A", Classes = { "h3" }, TextWrapping = TextWrapping.Wrap },
                new ItemNavigator { Look = look, ItemCount = 2, SelectedIndex = 0 },
                new Section { Title = "Display information", Items = { new Detail { Title = "Resolution", Value = "3840 × 2160" }, new Detail { Title = "Refresh", Value = "60 Hz" },
                    new Detail { Title = "Role", Value = "Primary" }, new Detail { Title = "Mode", Value = "Extended" } } }
            }
        };
        using var narrow = new Stage(heading, theme, width: 320, height: 394);
        narrow.Window.Padding = new Thickness(16);
        narrow.Window.Background = new SolidColorBrush(Stage.Token("Vs.Brush.Bg"));
        Stage.Run();
        RecipeTests.Keep(narrow.Window, $"ItemNavigator-Akira-detail-{look.ToString().ToLowerInvariant()}-{theme.ToLowerInvariant()}");
    }

    public sealed class Selection : INotifyPropertyChanged
    {
        int _index;
        int _count;
        public int Count
        {
            get => _count;
            set
            {
                if (_count == value) return;
                _count = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Count)));
            }
        }
        public event PropertyChangedEventHandler? PropertyChanged;
        public int Index
        {
            get => _index;
            set { if (value == _index) return; _index = value; PropertyChanged?.Invoke(this, new(nameof(Index))); }
        }
    }
}
