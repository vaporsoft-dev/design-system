using System.Collections.ObjectModel;
using System.Globalization;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace Vaporsoft.Tests;

public class CompareViewTests
{
    static string Rows(params (string, string)[][] sets) => string.Join(" ", Compared.Of(sets[0], sets[1]).Select(r => $"{(r.Sign == "" ? "=" : r.Sign == "−" ? "-" : r.Sign)}{r.Name}"));

    [Fact]
    public void It_finds_every_change_in_any_order()
    {
        (string, string)[] a = [("cpu", "8"), ("ram", "16"), ("gpu", "none"), ("disk", "512")], b = [("disk", "1024"), ("fan", "2"), ("cpu", "8"), ("ram", "16")];
        Assert.Equal("~disk +fan =cpu =ram -gpu", Rows(a, b));
        Assert.Equal("=cpu =ram +gpu ~disk -fan", Rows(b, a));
        // Gone at the start stands at the start, and a name can come more than once.
        Assert.Equal("-x =y", Rows([("x", "1"), ("y", "1")], [("y", "1")]));
        Assert.Equal("=n ~n +n", Rows([("n", "1"), ("n", "2")], [("n", "1"), ("n", "3"), ("n", "4")]));
        Assert.Equal("", Rows([], []));
        Assert.Equal("cpu: 8, the same", Compared.Of(a, b)[2].Spoken);
    }

    [AvaloniaFact]
    public void Only_changes_hides_the_rest_and_the_lists_are_followed()
    {
        var after = new ObservableCollection<(string, object)> { ("CPU", 9), ("RAM", 16.0), ("Fan", true) };
        var view = new CompareView { Before = new Dictionary<string, int> { ["CPU"] = 8, ["RAM"] = 16, ["GPU"] = 1 }, After = after };
        using var stage = new Stage(view, width: 600, height: 400);
        string Names() => string.Join(" ", view.GetVisualDescendants().OfType<Border>().Where(b => b.Classes.Contains("compared")).Select(b => ((Compared)b.DataContext!).Name));
        Assert.Equal("CPU RAM GPU Fan", Names());
        Assert.Equal("1 changed, 1 added, 1 removed", stage.Part<TextBlock>(view, "PART_Count").Text);
        stage.Click(view.FindDescendantOfType<ToggleSwitch>()!);
        Assert.Equal((true, "CPU GPU Fan"), (view.OnlyChanges, Names()));
        after.RemoveAt(2);
        after[0] = ("CPU", 8);
        after.Add(("GPU", 1));
        Stage.Run();
        Assert.Equal(("No differences", ""), (stage.Part<TextBlock>(view, "PART_Count").Text, Names()));
        Assert.True(stage.Part<TextBlock>(view, "Same").IsVisible);
    }
}

public class TipPanelTests
{
    [Fact]
    public void Amounts_are_read_as_people_write_them()
    {
        Assert.Equal([5m, 5.5m, 5.5m, null, null, null, null, null, null], new[] { "5", " 5.5 ", "5,50", "5.555", "0", "-3", "501", "abc", "" }.Select(t => Money.Read(t, 1, 500)));
        Assert.Equal([2m, 4, 8], Money.List("2, 4; x 8 4 0"));
        Assert.Equal(["$4", "4 €"], new[] { Money.Write(4, "${0}"), Money.Write(4, "{0} €") });
    }

    [AvaloniaFact]
    public void A_wrong_amount_cannot_go_out()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        var tip = new TipPanel { Amount = 4 };
        var sent = new List<string>();
        tip.Sent += (_, e) => sent.Add($"{e.Amount} {e.Message ?? "-"}");
        using var stage = new Stage(tip, height: 500);
        var (send, own) = (stage.Part<Button>(tip, "PART_Send"), stage.Part<TextBox>(tip, "PART_Own"));
        var amounts = stage.Part<ListBox>(tip, "PART_Amounts");
        Assert.Equal(("Tip $4", 1, true), (send.Content, amounts.SelectedIndex, send.IsEnabled));
        stage.Click(send);
        stage.Focus(own);
        foreach (var wrong in new[] { "0", "600", "1.234", "x" })
        {
            own.Text = wrong;
            Stage.Run();
            Assert.Equal(("Tip", false, -1, 0m, true), (send.Content, send.IsEnabled, amounts.SelectedIndex, tip.Amount, stage.Part<TextBlock>(tip, "Wrong").IsVisible));
            stage.Press(Key.Enter);
        }
        Assert.Equal("From $1 to $500.", tip.Limits);
        own.Text = "12.50";
        tip.Message = " Thanks! ";
        Stage.Run();
        Assert.Equal(("Tip $12.50", 12.5m, false), (send.Content, tip.Amount, stage.Part<TextBlock>(tip, "Wrong").IsVisible));
        stage.Press(Key.Enter);
        // A set amount takes the place of the own one.
        stage.Click(amounts.ContainerFromIndex(2)!);
        Assert.Equal(("Tip $8", "", 8m), (send.Content, own.Text, tip.Amount));
        tip.IsSending = true;
        stage.Click(send);
        Assert.Equal(["4 -", "12.50 Thanks!"], sent.Select(s => s.Replace("12.5 ", "12.50 ")));
    }

    [AvaloniaFact]
    public void An_amount_from_the_app_shows_where_it_belongs()
    {
        var tip = new TipPanel { Amount = 30, Format = "{0} €", Amounts = "5 10 9000" };
        using var stage = new Stage(tip, height: 500);
        Assert.Equal(("Tip 30 €", "30"), (stage.Part<Button>(tip, "PART_Send").Content, stage.Part<TextBox>(tip, "PART_Own").Text));
        // One that is over the limit is not offered.
        Assert.Equal(2, stage.Part<ListBox>(tip, "PART_Amounts").ItemCount);
    }
}

public class LockedContentTests
{
    static IEnumerable<AutomationPeer> All(AutomationPeer p) => p.GetChildren().SelectMany(All).Prepend(p);

    [AvaloniaFact]
    public void What_is_locked_cannot_be_reached()
    {
        var secret = new Button { Content = "Secret" };
        var locked = new LockedContent { Title = "For supporters", Reason = "It comes with a tier.", Action = "See the tiers", Content = secret };
        var (presses, asks) = (0, 0);
        secret.Click += (_, _) => presses++;
        locked.ActionClick += (_, _) => asks++;
        using var stage = new Stage(locked);
        bool Heard() => All(ControlAutomationPeer.CreatePeerForElement(locked)).Any(p => "Secret".Equals(p.GetName(), StringComparison.OrdinalIgnoreCase));
        for (var i = 0; i < 6; i++) { stage.Press(Key.Tab); Assert.False(secret.IsKeyboardFocusWithin); }
        stage.Click(secret);
        Assert.Equal((0, false), (presses, Heard()));
        stage.Click(stage.Part<Button>(locked, "PART_Action"));
        Assert.Equal(1, asks);
        locked.IsLocked = false;
        Stage.Run();
        stage.Click(secret);
        Assert.Equal((1, true, false), (presses, Heard(), stage.Part<Border>(locked, "Cover").IsVisible));
        // Locked again, the focus does not stay inside.
        locked.IsLocked = true;
        Stage.Run();
        Assert.False(secret.IsKeyboardFocusWithin);
        Assert.False(Heard());
    }
}
