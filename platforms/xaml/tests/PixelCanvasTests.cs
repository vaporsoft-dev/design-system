using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace Vaporsoft.Tests;

public class PixelFrameTests
{
    [Theory, InlineData(16, 16, 300, 200), InlineData(64, 32, 517, 333), InlineData(3, 200, 400, 401), InlineData(1000, 700, 640, 480)]
    public void The_point_under_the_pointer_stays_at_every_zoom_step(int width, int height, double roomX, double roomY)
    {
        double zoom = 1, panX = 0, panY = 0;
        var (atX, atY) = (roomX * 0.55, roomY * 0.52);
        var frame = PixelFrame.Of(width, height, roomX, roomY, zoom, panX, panY)!.Value;
        Assert.True(frame.Left >= -1e-9 && frame.Top >= -1e-9 && (Math.Abs(frame.Left) < 1e-9 || Math.Abs(frame.Top) < 1e-9));
        var under = ((atX - frame.Left) / frame.Scale, (atY - frame.Top) / frame.Scale);
        for (; zoom < 16; zoom *= PixelFrame.Step)
        {
            (panX, panY) = frame.PanFor(PixelFrame.Step, width, height, roomX, roomY, atX, atY);
            frame = PixelFrame.Of(width, height, roomX, roomY, zoom * PixelFrame.Step, panX, panY)!.Value;
            Assert.Equal(under.Item1, (atX - frame.Left) / frame.Scale, 6);
            Assert.Equal(under.Item2, (atY - frame.Top) / frame.Scale, 6);
            for (var x = 0; x < width; x += Math.Max(1, width / 7))
            {
                var (left, top) = frame.PointOf(x, height - 1);
                Assert.Equal((x, height - 1), frame.PixelAt(left + frame.Scale / 2, top + frame.Scale / 2));
                Assert.Equal(x - 1, frame.PixelAt(left - frame.Scale / 100, top).X);
            }
        }
    }

    [Fact]
    public void The_pan_keeps_a_large_picture_over_the_canvas_and_a_small_one_inside()
    {
        // 100 by 50 on 200 by 200 fits at scale 2: 50 free above and below.
        Assert.Equal((0.0, 50.0), PixelFrame.Limit(100, 50, 200, 200, 1, 500, 500));
        Assert.Equal((-300.0, -100.0), PixelFrame.Limit(100, 50, 200, 200, 4, -999, -999));
        Assert.Equal((7.0, 8.0), PixelFrame.Limit(0, 0, 200, 200, 4, 7, 8));
        Assert.Null(PixelFrame.Of(0, 10, 200, 200, 1, 0, 0));
        Assert.Null(PixelFrame.Of(10, 10, 0, 200, 1, 0, 0));
        Assert.Equal((1, 4, 6), (new PixelFrame(5, 0, 0).Checker(1), new PixelFrame(1, 0, 0).Checker(1), new PixelFrame(3, 0, 0).Checker(6)));
        Assert.Equal((-1, -1), new PixelFrame(10, 0, 0).PixelAt(-0.4, -0.4));
    }
}

public class PixelCanvasTests
{
    static WriteableBitmap Picture(int width, int height, Func<int, int, uint> bgra)
    {
        var picture = new WriteableBitmap(new PixelSize(width, height), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul);
        using var to = picture.Lock();
        for (var y = 0; y < height; y++) for (var x = 0; x < width; x++) System.Runtime.InteropServices.Marshal.WriteInt32(to.Address, y * to.RowBytes + x * 4, unchecked((int)bgra(x, y)));
        return picture;
    }
    // Each pixel has a colour of its own: red says the column, green the row.
    static WriteableBitmap Numbered(int width = 16, int height = 8) => Picture(width, height, (x, y) => 0xFF000000 | (uint)(x * 15) << 16 | (uint)(y * 30) << 8);

    static (Stage, PixelCanvas) Show(PixelCanvas canvas, string theme = "Light", double width = 400)
    {
        canvas.BorderThickness = default;
        return (new Stage(canvas, theme, width: width), canvas);
    }
    static Point Center(Stage stage, PixelCanvas canvas, int x, int y)
    {
        var f = canvas.Frame!.Value;
        var (left, top) = f.PointOf(x, y);
        return stage.Bounds(canvas).Position + new Point(left + f.Scale / 2, top + f.Scale / 2);
    }

    [AvaloniaTheory, InlineData(1.0), InlineData(1.25), InlineData(1.5), InlineData(2.0)]
    public void What_is_drawn_is_what_is_under_the_pointer_at_every_scale_of_the_screen(double scaling)
    {
        var (stage, canvas) = Show(new() { Source = Numbered() }, width: 437);
        using var _ = stage;
        stage.Window.SetRenderScaling(scaling);
        Stage.Run();
        for (var step = 0; step < 8; step++)
        {
            foreach (var at in new[] { new Point(180, 150), new(218, 150), new(230.5, 141.5), new(260, 171) })
            {
                stage.Window.MouseMove(at);
                Stage.Run();
                var under = canvas.Hovered!.Value;
                var f = canvas.Frame!.Value;
                var inside = stage.Window.TranslatePoint(at, canvas)!.Value - new Point(f.Left, f.Top);
                // Too near to the edge of a pixel to say which one the screen shows.
                double Edge(double v) => Math.Min(v % f.Scale, f.Scale - v % f.Scale);
                if (Edge(inside.X) < 1 || Edge(inside.Y) < 1) continue;
                var seen = stage.Pixel(at.X * scaling, at.Y * scaling);
                Assert.Equal((under.X, under.Y), ((int)Math.Round(seen.R / 15.0), (int)Math.Round(seen.G / 30.0)));
            }
            stage.Window.MouseWheel(new Point(218, 150), new Vector(0, 1));
            Stage.Run();
        }
        Assert.Equal(Math.Pow(1.25, 8), canvas.Zoom, 6);
    }

    [AvaloniaFact]
    public void A_stroke_starts_on_the_picture_visits_pixels_and_ends_inside()
    {
        var (stage, canvas) = Show(new() { Source = Numbered() });
        using var _ = stage;
        var log = new List<string>();
        canvas.StrokeStarted += (_, e) => log.Add($"start {e.X},{e.Y} {e.Button}");
        canvas.StrokeMoved += (_, e) => log.Add($"{e.X},{e.Y}");
        canvas.StrokeEnded += (_, e) => log.Add($"end {e.X},{e.Y}");
        canvas.StrokeCancelled += (_, _) => log.Add("cancel");
        void Down(int x, int y, MouseButton b = MouseButton.Left) => stage.Window.MouseDown(Center(stage, canvas, x, y), b);
        void To(int x, int y) => stage.Window.MouseMove(Center(stage, canvas, x, y), RawInputModifiers.LeftMouseButton);
        void Up(int x, int y, MouseButton b = MouseButton.Left) { stage.Window.MouseUp(Center(stage, canvas, x, y), b); Stage.Run(); }

        Down(2, 3); To(2, 3); To(3, 3); To(40, 3); Up(40, 3);
        Assert.Equal(["start 2,3 Left", "3,3", "15,3", "end 15,3"], log);
        log.Clear();
        // Beside the picture nothing starts.
        Down(5, -2); To(5, 2); Up(5, 2);
        Assert.Empty(log);
        Down(1, 1); To(2, 1); stage.Press(Key.Escape); To(3, 1); Up(3, 1);
        Assert.Equal(["start 1,1 Left", "2,1", "cancel"], log);
        log.Clear();
        Down(1, 1);
        canvas.Source = Numbered(4, 4);
        Up(1, 1);
        Assert.Equal(["start 1,1 Left", "cancel"], log);
        log.Clear();
        canvas.PanWith = CanvasPan.Middle;
        Down(1, 1, MouseButton.Right); Up(1, 1, MouseButton.Right);
        Assert.Equal(["start 1,1 Right", "end 1,1"], log);
    }

    [AvaloniaFact]
    public void The_middle_button_and_the_keys_pan_and_zoom()
    {
        var (stage, canvas) = Show(new() { Source = Numbered() });
        using var _ = stage;
        stage.Focus(canvas);
        stage.Press(Key.Left);
        Assert.Equal(default, canvas.Pan);
        stage.Press(Key.Add);
        stage.Press(Key.OemPlus);
        Assert.Equal(1.5625, canvas.Zoom, 9);
        stage.Press(Key.Right);
        Assert.Equal(new Vector(-24, 0), canvas.Pan);
        stage.Window.MouseDown(new Point(200, 150), MouseButton.Middle);
        stage.Window.MouseMove(new Point(210, 155), RawInputModifiers.MiddleMouseButton);
        Assert.Equal(new Vector(-14, 5), canvas.Pan);
        stage.Window.MouseMove(new Point(2000, 1550), RawInputModifiers.MiddleMouseButton);
        var f = canvas.Frame!.Value;
        Assert.Equal(0, f.Left, 6);
        stage.Window.MouseUp(new Point(2000, 1550), MouseButton.Middle);
        stage.Press(Key.Subtract);
        stage.Press(Key.Subtract);
        Assert.Equal(1, canvas.Zoom);
        stage.Press(Key.Add);
        stage.Press(Key.D0);
        Assert.Equal((1.0, default(Vector)), (canvas.Zoom, canvas.Pan));
        canvas.Zoom = 99;
        Assert.Equal(16, canvas.Zoom);
        canvas.MaxZoom = 4;
        Assert.Equal(4, canvas.Zoom);
        canvas.Zoom = double.NaN;
        Assert.Equal(1, canvas.Zoom);
    }

    [AvaloniaTheory, InlineData("Light"), InlineData("Dark")]
    public void The_backdrop_the_layers_and_the_grid_show(string theme)
    {
        var canvas = new PixelCanvas { Source = Picture(8, 4, (_, _) => 0) };
        var (stage, _) = Show(canvas, theme);
        using var __ = stage;
        Color At(int x, int y) { var p = Center(stage, canvas, x, y); return stage.Pixel(p.X, p.Y); }
        Assert.Equal((Stage.Token("Vs.Brush.Line"), Stage.Token("Vs.Brush.Bg")), (At(0, 0), At(1, 0)));
        Assert.Equal(At(0, 0), At(1, 1));
        canvas.CheckerSize = 2;
        Assert.Equal((At(0, 0), At(2, 2)), (At(1, 1), At(1, 0)));
        canvas.Backdrop = CanvasBackdrop.Dark;
        Assert.Equal(Color.Parse("#050608"), At(3, 3));
        canvas.Backdrop = CanvasBackdrop.None;
        Assert.Equal(Stage.Token("Vs.Brush.Well"), At(3, 3));
        canvas.Layers = new[] { Picture(8, 4, (x, y) => x == 3 && y == 3 ? 0xFFFF0000 : 0) };
        Assert.Equal((Colors.Red, Stage.Token("Vs.Brush.Well")), (At(3, 3), At(2, 3)));
        var edge = Center(stage, canvas, 2, 1) - new Point(canvas.Frame!.Value.Scale / 2, 0);
        var plain = stage.Pixel(Math.Round(edge.X), edge.Y);
        canvas.ShowGrid = true;
        Assert.NotEqual(plain, stage.Pixel(Math.Round(edge.X), edge.Y));
    }

    [AvaloniaFact]
    public void What_the_app_draws_shows_after_Refresh()
    {
        var picture = Numbered();
        var (stage, canvas) = Show(new() { Source = picture });
        using var _ = stage;
        var at = Center(stage, canvas, 5, 5);
        stage.Pixel(at.X, at.Y);
        using (var to = picture.Lock()) System.Runtime.InteropServices.Marshal.WriteInt32(to.Address, 5 * to.RowBytes + 5 * 4, unchecked((int)0xFFFFFFFF));
        canvas.Refresh();
        Assert.Equal(Colors.White, stage.Pixel(at.X, at.Y));
        // Without a picture there is nothing to be under the pointer.
        canvas.Source = null;
        stage.Window.MouseMove(at);
        Assert.Equal((null, null), (canvas.Frame, canvas.Hovered));
    }
}
