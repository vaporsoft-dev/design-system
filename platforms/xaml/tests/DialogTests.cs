using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace Vaporsoft.Tests;

public class DialogTests
{
    static Dialog Named(string title) => new() { Title = title, Content = "Text", Actions = { new Button { Content = "Cancel", IsCancel = true }, new Button { Content = "Go", Classes = { "primary" } } } };
    static object? Focused(Stage stage) => stage.Window.FocusManager!.GetFocusedElement();
    static T Done<T>(Task<T> task)
    {
        Stage.Run();
        // Answers continue on the pool: give them a moment.
        task.Wait(TimeSpan.FromSeconds(5));
        Assert.True(task.IsCompleted);
        return task.Result;
    }

    [AvaloniaFact]
    public void Stacked_dialogs_close_from_the_top_with_Esc_and_the_focus_goes_back()
    {
        var button = new Button { Content = "Open" };
        using var stage = new Stage(button, width: 1067, height: 526);
        stage.Focus(button);
        var (first, second) = (Named("First"), Named("Second"));
        var one = Dialog.ShowAsync<string>(button, first);
        Stage.Run();
        Assert.Same(first.Actions[0], Focused(stage));
        var two = Dialog.ShowAsync<string>(first, second);
        Stage.Run();
        Assert.Same(second.Actions[0], Focused(stage));
        stage.Press(Key.Escape);
        Assert.Equal((false, true), (second.IsOpen, first.IsOpen));
        Assert.Null(Done(two));
        Assert.Same(first.Actions[0], Focused(stage));
        stage.Press(Key.Escape);
        Assert.Null(Done(one));
        Assert.Same(button, Focused(stage));
    }

    [AvaloniaFact]
    public void Tab_and_code_never_take_the_focus_out()
    {
        var (field, search) = (new TextBox(), new SearchField { Shortcut = "Ctrl K" });
        using var stage = new Stage(new StackPanel { Children = { field, search, new Button() } }, width: 600);
        var dialog = Named("Question");
        _ = Dialog.ShowAsync<object>(field, dialog);
        Stage.Run();
        for (var i = 0; i < 12; i++)
        {
            stage.Press(Key.Tab, i < 6 ? RawInputModifiers.None : RawInputModifiers.Shift);
            Assert.True(dialog.IsVisualAncestorOf((Visual)Focused(stage)!));
        }
        field.Focus();
        Stage.Run();
        Assert.True(dialog.IsKeyboardFocusWithin);
        stage.Press(Key.K, RawInputModifiers.Control);
        Assert.True(dialog.IsKeyboardFocusWithin);
        // The button with the focus goes grey: the keys still reach the dialog.
        ((Button)dialog.Actions[0]).Focus();
        Stage.Run();
        ((Button)dialog.Actions[0]).IsEnabled = false;
        Stage.Run();
        Assert.True(dialog.IsKeyboardFocusWithin);
    }

    [AvaloniaFact]
    public void Enter_and_Esc_press_the_buttons_of_the_top_dialog_only()
    {
        var pressed = new List<string>();
        Button Make(string name, bool ok) { var b = new Button { Content = name, IsDefault = ok, IsCancel = !ok }; b.Click += (_, _) => pressed.Add(name); return b; }
        using var stage = new Stage(new StackPanel { Children = { Make("page ok", true), Make("page cancel", false) } }, width: 600);
        var below = new Dialog { Actions = { Make("below cancel", false), Make("below ok", true) } };
        var top = new Dialog { Content = new TextBox(), Actions = { Make("top cancel", false), Make("top ok", true) } };
        _ = Dialog.ShowAsync<object>(stage.Window, below);
        _ = Dialog.ShowAsync<object>(stage.Window, top);
        Stage.Run();
        Assert.IsType<TextBox>(Focused(stage));
        stage.Press(Key.Enter);
        stage.Press(Key.Escape);
        Assert.Equal(["top ok", "top cancel"], pressed);
        Assert.Equal((false, true), (top.IsOpen, below.IsOpen));
    }

    [AvaloniaFact]
    public void Answers_come_from_Close_and_from_Confirm()
    {
        using var stage = new Stage(new Button());
        var form = Named("Form");
        var number = Dialog.ShowAsync<int>(stage.Window, form);
        Stage.Run();
        form.Close(7);
        Assert.Equal(7, Done(number));

        foreach (var yes in new[] { true, false })
        {
            var sure = Dialog.ConfirmAsync(stage.Window, "Delete?", "Gone.", "Delete it", danger: true);
            Stage.Run();
            var dialog = stage.Window.GetVisualDescendants().OfType<Dialog>().Single();
            Assert.Equal("Cancel", ((Button)Focused(stage)!).Content);
            stage.Click(dialog.Actions[yes ? 1 : 0]);
            Assert.Equal(yes, Done(sure));
        }
    }

    [AvaloniaFact]
    public void The_app_can_keep_it_open_and_a_click_outside_closes_only_when_asked()
    {
        using var stage = new Stage(new Button(), width: 600);
        var (dialog, busy) = (Named("Saving"), true);
        dialog.Dismissing += (_, e) => e.Cancel = busy;
        _ = Dialog.ShowAsync<object>(stage.Window, dialog);
        Stage.Run();
        stage.Press(Key.Escape);
        stage.Click(stage.Part<Button>(dialog, "PART_Close"));
        Assert.True(dialog.IsOpen);
        busy = false;
        void Outside() { stage.Window.MouseDown(new Point(8, 100), MouseButton.Left); stage.Window.MouseUp(new Point(8, 100), MouseButton.Left); Stage.Run(); }
        Outside();
        Assert.True(dialog.IsOpen);
        dialog.ClosesOutside = true;
        Outside();
        Assert.False(dialog.IsOpen);
        // The same one again, and the window closes over it.
        var again = Dialog.ShowAsync<object>(stage.Window, dialog);
        Stage.Run();
        Assert.Throws<InvalidOperationException>(() => { try { Dialog.ShowAsync<object>(stage.Window, dialog).Wait(); } catch (AggregateException x) { throw x.InnerException!; } });
        stage.Window.Close();
        Assert.Null(Done(again));
    }

    [AvaloniaTheory, InlineData(DialogSize.Small, 420), InlineData(DialogSize.Medium, 520), InlineData(DialogSize.Large, 640), InlineData(DialogSize.Wide, 800)]
    public void Every_size_fits_a_small_window_and_scrolls_inside(DialogSize size, double width)
    {
        using var stage = new Stage(new Border(), width: 1067, height: 526);
        var rows = new StackPanel();
        for (var i = 0; i < 60; i++) rows.Children.Add(new TextBlock { Text = $"Row {i}" });
        var dialog = new Dialog { Title = "Item metadata", Size = size, Content = rows, Actions = { new Button { Content = "Cancel", IsCancel = true }, new Button { Content = "Save" } } };
        _ = Dialog.ShowAsync<object>(stage.Window, dialog);
        Stage.Run();
        var at = stage.Bounds(dialog);
        Assert.Equal(width, at.Width);
        Assert.True(at.Top >= 24 && at.Bottom <= 502 && at.Center.X is > 533 and < 534.1, at.ToString());
        Assert.All(dialog.Actions, a => Assert.True(at.Contains(stage.Bounds(a))));
        var scroll = stage.Part<ScrollViewer>(dialog, "Scroll");
        Assert.True(scroll.Extent.Height > scroll.Viewport.Height);
        // A window narrower than the dialog.
        stage.Window.Width = 400;
        Stage.Run();
        Assert.Equal(352, stage.Bounds(dialog).Width);
    }

    [AvaloniaFact]
    public void The_title_bar_stays_free_and_only_the_top_dims()
    {
        var clicked = 0;
        var tool = new Button { Content = "Tool" };
        tool.Click += (_, _) => clicked++;
        var window = new AppWindow { Title = "App", Width = 700, Height = 400, Content = new Border(), Tools = { tool }, Look = WindowLook.Windows };
        window.Show();
        Stage.Run();
        var (first, second) = (Named("First"), Named("Second"));
        _ = Dialog.ShowAsync<object>(window, first);
        _ = Dialog.ShowAsync<object>(window, second);
        Stage.Run();
        var layers = window.GetVisualDescendants().OfType<DialogLayer>().ToList();
        Assert.All(layers, l => Assert.Equal(36, new Rect(l.Bounds.Size).TransformToAABB(l.TransformToVisual(window)!.Value).Top, 2.0));
        Assert.Equal([Colors.Transparent, Stage.Token("Vs.Brush.Scrim")], layers.Select(l => ((ISolidColorBrush)l.Background!).Color));
        Assert.True(tool.Bounds.Width > 0);
        Assert.False(tool.IsEffectivelyEnabled);
        second.Close();
        first.Close();
        Stage.Run();
        Assert.True(tool.IsEffectivelyEnabled);
        window.Close();
    }

    [AvaloniaFact]
    public void It_has_a_name_and_no_foot_without_buttons()
    {
        var dialog = new Dialog { Title = "About", Content = "Text" };
        using var stage = new Stage(dialog, width: 600);
        Assert.Equal("About", AutomationProperties.GetName(dialog));
        Assert.False(stage.Part<Border>(dialog, "Foot").IsVisible);
        dialog.Note = "Saved";
        Stage.Run();
        Assert.True(stage.Part<Border>(dialog, "Foot").IsVisible);
    }
}
