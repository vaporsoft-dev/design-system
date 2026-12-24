using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;

namespace Vaporsoft.Tests;

public class ViewFrameTests
{
    static readonly Camera Start = new(0, 0, 1, 0, 0);

    [Fact]
    public void Angles_stay_in_range()
    {
        Assert.Equal([0.0, 350, 10, 0, 0], new[] { 360, -10, 730, double.NaN, double.PositiveInfinity }.Select(Camera.Around));
        Assert.Equal([89.0, -89, 45, 0], new[] { 120, -500, 45, double.NaN }.Select(Camera.Above));
        // Down shows more of the top, to the right shows the left side.
        Assert.Equal((315.0, 45.0), (Start.Drag(100, 100).Yaw, Start.Drag(100, 100).Pitch));
    }

    [Fact]
    public void Zooming_keeps_what_is_at_the_pointer()
    {
        var c = Start.Grow(2, 0.25, -0.1, 0.25, 8);
        // What was there at zoom 1 is still there: the middle plus twice the way.
        Assert.Equal((2.0, 0.25, -0.1), (c.Zoom, c.X + 0.25 * 2, c.Y - 0.1 * 2));
        Assert.Equal(8, Start.Grow(100, 0, 0, 0.25, 8).Zoom);
        Assert.Equal(0.25, Start.Grow(0.01, 0, 0, 0.25, 8).Zoom);
        Assert.Equal((0.5, -0.5), (Start.Move(9, -9).X, Start.Move(9, -9).Y));
    }

    static (ViewFrame, Stage, Control View) Frame(double yaw = 30, double pitch = 20)
    {
        var frame = new ViewFrame { Yaw = yaw, Pitch = pitch, Width = 320, Height = 240, Content = new Border() };
        var stage = new Stage(frame);
        return (frame, stage, stage.Part<Panel>(frame, "PART_View"));
    }

    [AvaloniaFact]
    public void The_mouse_turns_moves_and_zooms()
    {
        var (f, stage, view) = Frame();
        using var _ = stage;
        var draws = 0;
        f.ViewChanged += (_, _) => draws++;
        var at = stage.Point(view);
        stage.Window.MouseDown(at, MouseButton.Left);
        stage.Window.MouseMove(at + new Point(20, 40));
        stage.Window.MouseUp(at + new Point(20, 40), MouseButton.Left);
        Assert.Equal((21.0, 38.0, 1), (f.Yaw, f.Pitch, draws));
        stage.Window.MouseMove(at);
        stage.Window.MouseDown(at, MouseButton.Right);
        stage.Window.MouseMove(at + new Point(view.Bounds.Height / 4, 0));
        stage.Window.MouseUp(at + new Point(view.Bounds.Height / 4, 0), MouseButton.Right);
        Assert.Equal((21.0, 0.25), (f.Yaw, Math.Round(f.Offset.X, 6)));
        stage.Window.MouseWheel(at, new(0, 2));
        Assert.Equal(1.21, f.Zoom, 6);
        // Let go, it stays.
        stage.Window.MouseMove(at + new Point(50, 50));
        Assert.Equal(21, f.Yaw);
        stage.Click(stage.Part<Button>(f, "PART_Reset"));
        Assert.Equal((30.0, 20.0, 1.0, default(Vector)), (f.Yaw, f.Pitch, f.Zoom, f.Offset));
    }

    [AvaloniaFact]
    public void The_keys_and_the_buttons_show_the_sides()
    {
        var (f, stage, _) = Frame(0, 0);
        using var __ = stage;
        stage.Focus(f);
        stage.Press(Key.Left);
        stage.Press(Key.Up);
        Assert.Equal((345.0, 15.0), (f.Yaw, f.Pitch));
        stage.Press(Key.OemPlus);
        stage.Press(Key.Right, RawInputModifiers.Shift);
        Assert.Equal((1.1, 0.05), (Math.Round(f.Zoom, 6), Math.Round(f.Offset.X, 6)));
        stage.Press(Key.Home);
        Assert.Equal((0.0, 0.0, 1.0), (f.Yaw, f.Pitch, f.Zoom));
        foreach (var (name, yaw, pitch) in new[] { ("Back", 180.0, 0.0), ("Side", 90, 0), ("Top", 0, 89), ("Front", 0, 0) })
        {
            stage.Click(stage.Part<Button>(f, "PART_" + name));
            Assert.Equal((yaw, pitch), (f.Yaw, f.Pitch));
        }
        Assert.Equal("0° around, 0° above, 100%", ((IValueProvider)ControlAutomationPeer.CreatePeerForElement(f)).Value!.Replace(" %", "%"));
        f.ShowTools = false;
        Stage.Run();
        Assert.Equal(238, stage.Part<Panel>(f, "PART_View").Bounds.Height);
    }

    [AvaloniaFact]
    public async System.Threading.Tasks.Task The_turntable_stands_still_when_hidden_or_with_less_motion()
    {
        var (f, stage, _) = Frame(350);
        using var __ = stage;
        async System.Threading.Tasks.Task<bool> Moves() { await System.Threading.Tasks.Task.Delay(60); var was = f.Yaw; await System.Threading.Tasks.Task.Delay(120); return f.Yaw != was; }
        try
        {
            Motion.IsReduced = false;
            Assert.False(f.Turns);
            f.IsTurning = true;
            f.Turn(TimeSpan.FromSeconds(0.5));
            Assert.Equal(5, f.Yaw, 3.0);
            Assert.True(await Moves());
            var parent = (Window)stage.Window;
            f.IsVisible = false;
            Assert.False(await Moves());
            f.IsVisible = true;
            await System.Threading.Tasks.Task.Delay(500);
            Assert.True(await Moves());
            stage.Click(stage.Part<Button>(f, "PART_Side"));
            Assert.Equal((false, false, 90.0), (f.IsTurning, f.Turns, f.Yaw));
            Motion.IsReduced = true;
            f.IsTurning = true;
            Assert.False(f.Turns);
            // Taken out of the window it owns no timer.
            Motion.IsReduced = false;
            f.IsTurning = false;
            f.IsTurning = true;
            Assert.True(f.Turns);
            stage.Window.Content = null;
            Stage.Run();
            Assert.False(f.Turns);
        }
        finally { Motion.IsReduced = false; }
    }
}
