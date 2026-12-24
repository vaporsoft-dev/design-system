using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace Vaporsoft.Tests;

public class ChoiceCardTests
{
    static ChoiceCards Three() => new() { ItemsSource = new[] { new { Name = "Blank", What = "Start with nothing." }, new { Name = "Picture", What = "Take its size." }, new { Name = "Copy", What = "Start from another one that you made before, with all of its layers." } }, TitleBinding = new Binding("Name"), TextBinding = new Binding("What") };

    [AvaloniaFact]
    public void One_is_always_chosen_by_mouse_and_by_keys()
    {
        var cards = Three();
        cards.Width = 540;
        using var stage = new Stage(cards, width: 700);
        var all = cards.GetVisualDescendants().OfType<ChoiceCard>().ToArray();
        Assert.Equal(0, cards.SelectedIndex);
        cards.SelectedIndex = -1;
        Assert.Equal(0, cards.SelectedIndex);
        stage.Click(all[1]);
        stage.Click(all[1]);
        Assert.Equal([false, true, false], all.Select(c => c.IsSelected));
        stage.Press(Key.Right);
        Assert.Equal(2, cards.SelectedIndex);
        stage.Press(Key.Right);
        Assert.Equal(2, cards.SelectedIndex);
        stage.Press(Key.Up);
        Assert.Equal(1, cards.SelectedIndex);
        Assert.Equal("Picture, Take its size.", AutomationProperties.GetName(all[1]));
    }

    [AvaloniaFact]
    public void They_are_equally_large_and_stand_below_each_other_with_less_room()
    {
        var cards = Three();
        cards.Width = 528;
        using var stage = new Stage(cards, width: 700);
        var all = cards.GetVisualDescendants().OfType<ChoiceCard>().ToArray();
        Assert.All(all, c => Assert.Equal((168.0, all[0].Bounds.Height), (c.Bounds.Width, c.Bounds.Height)));
        cards.Width = 200;
        Stage.Run();
        Assert.All(all, c => Assert.Equal((0.0, 200.0), (c.Bounds.X, c.Bounds.Width)));
        Assert.Equal(all[0].Bounds.Bottom + 12, all[1].Bounds.Y);
    }
}

public class PackageCardTests
{
    static string Seen(PackageCard card) => string.Join(" ", card.GetVisualDescendants().OfType<PackagePart>().Where(p => p.Bounds.Width > 0).Select(p => p.Title));

    [AvaloniaFact]
    public void At_every_width_the_pages_hold_all_parts_once()
    {
        var parts = new ObservableCollection<string>(Enumerable.Range(1, 11).Select(i => $"part{i}.png"));
        var card = new PackageCard { Title = "cards.zip", Size = "4.2 MB", ItemsSource = parts };
        using var stage = new Stage(card, width: 1300);
        for (var width = 200; width <= 1200; width += 100)
        {
            card.Width = width;
            Stage.Run();
            Stage.Run();
            var columns = Math.Max(1, (width - 18 + 16) / 176);
            Assert.Equal(Math.Max(1, (int)Math.Ceiling(11.0 / (2 * columns))), card.Pages);
            var seen = new List<string>();
            var height = card.Bounds.Height;
            for (card.Page = 0; ; card.Page++)
            {
                Stage.Run();
                Assert.Equal(height, card.Bounds.Height);
                seen.AddRange(Seen(card).Split(' '));
                if (card.Page == card.Pages - 1) break;
            }
            Assert.Equal(parts, seen);
            Assert.Equal($"{card.Pages} / {card.Pages}", stage.Part<TextBlock>(card, "PART_Page").Text);
        }
    }

    [AvaloniaFact]
    public void The_page_stays_in_range_when_parts_go_away()
    {
        var parts = new ObservableCollection<string>(Enumerable.Range(1, 9).Select(i => $"{i}.png"));
        var card = new PackageCard { ItemsSource = parts, Width = 360, Lines = 1 };
        using var stage = new Stage(card);
        Assert.Equal((5, "1.png 2.png"), (card.Pages, Seen(card)));
        for (var i = 0; i < 6; i++) stage.Click(stage.Part<Button>(card, "PART_Next"));
        Assert.Equal((4, "9.png"), (card.Page, Seen(card)));
        while (parts.Count > 3) parts.RemoveAt(0);
        Stage.Run();
        Stage.Run();
        Assert.Equal((2, 1, "9.png"), (card.Pages, card.Page, Seen(card)));
        parts.RemoveAt(0);
        Stage.Run();
        Assert.Equal((1, "8.png 9.png", false), (card.Pages, Seen(card), stage.Part<StackPanel>(card, "Pager").IsVisible));
        card.Lines = 0;
        Stage.Run();
        Assert.Equal(1, card.Pages);
    }

    [AvaloniaFact]
    public void A_part_shows_the_icon_of_its_type()
    {
        string? Icon(string title, string? icon = null) => new PackagePart { Title = title, Icon = icon }.ShownIcon;
        Assert.Equal(["folder", "file/png", "file", null, "cube"], new[] { Icon("cards/"), Icon("a.png"), Icon("a.zzzz"), Icon("Pivot at the bottom"), Icon("a.png", "cube") });
        Assert.Equal("cards/, 120", AutomationProperties.GetName(new PackagePart { Title = "cards/", Detail = "120" }));
    }
}
