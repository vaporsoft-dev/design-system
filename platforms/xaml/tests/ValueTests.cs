using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace Vaporsoft.Tests;

public class RangeSliderTests
{
    static (Stage, RangeSlider) Show(double start, double end, double step = 0)
    {
        var range = new RangeSlider { Start = start, End = end, Step = step, Width = 200 };
        return (new Stage(range), range);
    }
    static Point At(Stage stage, RangeSlider r, double value) => stage.Bounds(r).Position + new Point(r.Bounds.Width * value / 100, 11);
    static void Drag(Stage stage, RangeSlider r, params double[] values)
    {
        stage.Window.MouseDown(At(stage, r, values[0]), MouseButton.Left);
        foreach (var v in values.Skip(1)) stage.Window.MouseMove(At(stage, r, v), RawInputModifiers.LeftMouseButton);
        stage.Window.MouseUp(At(stage, r, values[^1]), MouseButton.Left);
        Stage.Run();
    }

    [AvaloniaTheory]
    [InlineData(20, 60, 25, 10, 10, 60)]
    [InlineData(20, 60, 55, 90, 20, 90)]
    [InlineData(20, 60, 20, 95, 60, 60)] // the start stops at the end
    [InlineData(20, 60, 60, 5, 20, 20)]
    [InlineData(50, 50, 50, 30, 30, 50)] // both at one place: the way it goes decides
    [InlineData(50, 50, 50, 70, 50, 70)]
    [InlineData(100, 100, 100, 80, 80, 100)]
    [InlineData(0, 0, 0, 40, 0, 40)]
    [InlineData(20, 60, 45, 45, 20, 45)]
    public void The_nearer_end_is_dragged_and_never_past_the_other(double start, double end, double from, double to, double wantStart, double wantEnd)
    {
        var (stage, range) = Show(start, end);
        using var _ = stage;
        Drag(stage, range, from, to);
        Assert.Equal((wantStart, wantEnd), (Math.Round(range.Start, 6), Math.Round(range.End, 6)));
    }

    [AvaloniaFact]
    public void The_keys_move_the_end_with_the_focus_by_steps()
    {
        var (stage, range) = Show(20, 60, step: 5);
        using var _ = stage;
        var knobs = range.GetVisualDescendants().OfType<RangeKnob>().ToList();
        stage.Focus(knobs[0]);
        stage.Press(Key.Right);
        Assert.Equal(25, range.Start);
        stage.Press(Key.PageUp);
        stage.Press(Key.End);
        Assert.Equal((60, 60), (range.Start, range.End));
        stage.Press(Key.Tab);
        Assert.True(knobs[1].IsFocused);
        stage.Press(Key.Home);
        stage.Press(Key.Up);
        Assert.Equal((60, 65), (range.Start, range.End));
        range.Step = 0.1;
        range.Minimum = 0.05;
        range.End = 0.3;
        range.Start = 0.1;
        stage.Press(Key.Down);
        Assert.Equal(0.1, range.End);
        var peer = (IRangeValueProvider)ControlAutomationPeer.CreatePeerForElement(knobs[1]);
        Assert.Equal(("To", 0.1, 100.0), (ControlAutomationPeer.CreatePeerForElement(knobs[1]).GetName(), peer.Value, peer.Maximum));
        peer.SetValue(9999);
        Assert.Equal(100, range.End);
    }

    [AvaloniaTheory]
    [InlineData(0, 100, 30)]
    [InlineData(0.25, 2.25, 0.6)]
    [InlineData(-9.5, 0.28, 3)]
    public void A_partial_last_step_preserves_both_endpoints(double min, double max, double step)
    {
        var (stage, range) = Show(min, min + step, step);
        using var _ = stage;
        range.Minimum = min;
        range.Maximum = max;
        var knobs = range.GetVisualDescendants().OfType<RangeKnob>().ToList();
        stage.Focus(knobs[1]);
        stage.Press(Key.End);
        var upper = (IRangeValueProvider)ControlAutomationPeer.CreatePeerForElement(knobs[1]);
        Assert.Equal((max, max, max), (range.End, upper.Value, upper.Maximum));
        stage.Focus(knobs[0]);
        stage.Press(Key.End);
        Assert.Equal(max, range.Start);
        stage.Press(Key.Home);
        Assert.Equal(min, range.Start);
        upper.SetValue(min + step);
        Drag(stage, range, step / (max - min) * 100, 100);
        Assert.Equal(max, upper.Value);
    }

    [AvaloniaFact]
    public void A_ramp_shows_in_both_sliders()
    {
        var red = new SolidColorBrush(Colors.Red);
        var (range, slider) = (new RangeSlider { Start = 40, End = 60, Track = red }, new Slider { Maximum = 100, Value = 50 });
        SliderTrack.SetBrush(slider, red);
        using var stage = new Stage(new StackPanel { Children = { range, slider } });
        var (a, b) = (stage.Bounds(range), stage.Bounds(slider));
        Assert.Equal(Colors.Red, stage.Pixel(a.Center.X, a.Center.Y - 3));
        Assert.NotEqual(Colors.Red, stage.Pixel(a.X + a.Width * 0.2, a.Center.Y - 3));
        Assert.Equal((Colors.Red, Colors.Red), (stage.Pixel(b.X + b.Width * 0.2, b.Center.Y), stage.Pixel(b.X + b.Width * 0.8, b.Center.Y - 3)));
    }
}

public class SizeFieldTests
{
    static (Stage, SizeField, NumericUpDown, NumericUpDown) Show(int width, int height, bool linked = true)
    {
        var field = new SizeField { PixelWidth = width, PixelHeight = height, IsLinked = linked };
        var stage = new Stage(field);
        return (stage, field, stage.Part<NumericUpDown>(field, "PART_Width"), stage.Part<NumericUpDown>(field, "PART_Height"));
    }

    [AvaloniaTheory]
    [InlineData(64, 48, 128, 128, 96)]
    [InlineData(64, 48, 6, 6, 4)] // 4.5 rounds to the even neighbour
    [InlineData(64, 48, 2, 2, 2)] // 1.5 rounds the other way
    [InlineData(100, 1, 7, 7, 1)]
    [InlineData(10, 20, 16384, 8192, 16384)] // the height can't get longer, so the width can't either
    [InlineData(64, 48, 99999, 16384, 12288)]
    [InlineData(3, 7, 1, 1, 2)]
    public void Typing_the_width_keeps_the_ratio(int width, int height, int typed, int wantWidth, int wantHeight)
    {
        var (stage, field, w, h) = Show(width, height);
        using var _ = stage;
        w.Value = typed;
        Assert.Equal((wantWidth, wantHeight), (field.PixelWidth, field.PixelHeight));
        Assert.Equal((wantWidth, wantHeight), (w.Value, h.Value));
    }

    [AvaloniaFact]
    public void Typing_digit_by_digit_does_not_wear_the_ratio_down()
    {
        var (stage, field, w, h) = Show(640, 360);
        using var _ = stage;
        foreach (var typed in new[] { 1, 19, 192, 1920 }) w.Value = typed;
        Assert.Equal((1920, 1080), (field.PixelWidth, field.PixelHeight));
        w.Value = null;
        Assert.Equal(1920, field.PixelWidth);
        h.Value = 720;
        Assert.Equal((1280, 720), (field.PixelWidth, field.PixelHeight));
        field.IsLinked = false;
        h.Value = 1280;
        Assert.Equal((1280, 1280), (field.PixelWidth, field.PixelHeight));
        field.IsLinked = true;
        w.Value = 5;
        Assert.Equal((5, 5), (field.PixelWidth, field.PixelHeight));
        // What the app sets is a new size, not something typed.
        field.PixelWidth = 10;
        Assert.Equal((10, 5), (field.PixelWidth, field.PixelHeight));
        field.PixelHeight = 20;
        w.Value = 30;
        Assert.Equal((30, 60), (field.PixelWidth, field.PixelHeight));
    }

    [AvaloniaFact]
    public void Five_digits_fit()
    {
        var (stage, _, w, _) = Show(16384, 16384);
        using var __ = stage;
        var text = w.GetVisualDescendants().OfType<Avalonia.Controls.Presenters.TextPresenter>().Single();
        Assert.True(text.Bounds.Width >= text.TextLayout.Width);
    }
}

public class ColorPickerTests
{
    static (Stage, ColorPicker) Show(ColorPicker picker) => (new Stage(picker), picker);

    [Fact]
    public void Colors_come_back_as_they_were()
    {
        for (var i = 0; i < 4096; i++)
        {
            var (r, g, b) = ((byte)(i >> 8), (byte)((i >> 4 & 15) * 17), (byte)((i & 15) * 17));
            r = (byte)((r & 15) * 17);
            Assert.Equal((r, g, b), Hsv.Of(r, g, b, default).Rgb);
        }
        Assert.Equal(120, Hsv.Of(0, 0, 0, new(120, 0.4, 1)).Hue);
        Assert.Equal(new Hsv(120, 0, 1), Hsv.Of(255, 255, 255, new(120, 0.4, 1)));
        Assert.Equal(((byte)0xA1, (byte)0x1F, (byte)0x31), Hsv.Read(" a11f31 "));
        Assert.Equal(((byte)0xFF, (byte)0x00, (byte)0xAA), Hsv.Read("#f0a"));
        Assert.All(new[] { null, "", "#", "#12", "#12345", "#1234567", "#GGGGGG", "-12345", "+12345", "red" }, t => Assert.Null(Hsv.Read(t)));
    }

    [AvaloniaFact]
    public void A_wrong_hex_changes_nothing_and_a_right_one_works_while_typing()
    {
        var (stage, picker) = Show(new() { Color = Color.Parse("#80A11F31") });
        using var _ = stage;
        var hex = stage.Part<TextBox>(picker, "PART_Hex");
        stage.Focus(hex);
        hex.Text = "#12GG99";
        Stage.Run();
        Assert.Equal(Color.Parse("#80A11F31"), picker.Color);
        stage.Press(Key.Enter);
        Assert.Equal("#12GG99", hex.Text);
        stage.Focus(stage.Part<ColorSquare>(picker, "PART_Square"));
        Assert.Equal("#A11F31", hex.Text);
        stage.Focus(hex);
        hex.Text = "00ff00";
        Stage.Run();
        Assert.Equal((Color.Parse("#8000FF00"), "00ff00"), (picker.Color, hex.Text));
        hex.Text = "#abc";
        stage.Press(Key.Enter);
        Assert.Equal((Color.Parse("#80AABBCC"), "#AABBCC"), (picker.Color, hex.Text));
    }

    [AvaloniaFact]
    public void The_square_and_the_strip_pick_and_black_keeps_the_hue()
    {
        var (stage, picker) = Show(new() { Color = Color.FromRgb(0, 0, 255) });
        using var _ = stage;
        var (square, hue) = (stage.Part<ColorSquare>(picker, "PART_Square"), stage.Part<Slider>(picker, "PART_Hue"));
        var at = stage.Bounds(square);
        Assert.Equal(240, hue.Value);
        stage.Window.MouseDown(at.BottomRight - new Point(1, 1), MouseButton.Left);
        stage.Window.MouseMove(new Point(at.X - 50, at.Bottom + 50), RawInputModifiers.LeftMouseButton);
        Assert.Equal((Colors.Black, 240.0), (picker.Color, hue.Value));
        stage.Window.MouseMove(at.TopRight + new Point(9, -9), RawInputModifiers.LeftMouseButton);
        stage.Window.MouseUp(at.TopRight, MouseButton.Left);
        Assert.Equal(Colors.Blue, picker.Color);
        hue.Value = 120;
        Assert.Equal(Color.FromRgb(0, 255, 0), picker.Color);
        stage.Press(Key.Down, RawInputModifiers.Shift);
        stage.Press(Key.Left);
        Assert.Equal(Color.FromRgb(2, 230, 2), picker.Color);
        var middle = stage.Pixel(at.Right - 2, at.Top + 40);
        Assert.True(middle.G > 100 && middle.R < 12 && middle.B < 12, middle.ToString());
    }

    [AvaloniaFact]
    public void Colors_can_be_kept_and_taken_out()
    {
        var saved = new ObservableCollection<Color> { Colors.Red, Colors.Lime };
        var (stage, picker) = Show(new() { Color = Colors.Blue, Swatches = saved, CanKeep = true });
        using var _ = stage;
        var (list, keep) = (stage.Part<ListBox>(picker, "PART_Swatches"), stage.Part<Button>(picker, "PART_Keep"));
        Assert.Equal((null, "plus"), (list.SelectedItem, Icon.GetLead(keep)));
        stage.Click(keep);
        Assert.Equal([Colors.Red, Colors.Lime, Colors.Blue], saved);
        Assert.Equal((Colors.Blue, "minus"), (list.SelectedItem, Icon.GetLead(keep)));
        stage.Click(list.ContainerFromIndex(1)!);
        Assert.Equal(Colors.Lime, picker.Color);
        stage.Click(keep);
        Assert.Equal([Colors.Red, Colors.Blue], saved);
        Assert.Equal(Colors.Lime, picker.Color);
        // A list that can't change is only shown.
        picker.Swatches = new[] { Colors.Red };
        stage.Click(keep);
        picker.Color = Colors.Red;
        Assert.Equal(Colors.Red, list.SelectedItem);
    }
}
