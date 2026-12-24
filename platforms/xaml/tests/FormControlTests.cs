using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using Path = Avalonia.Controls.Shapes.Path;

namespace Vaporsoft.Tests;

public class FormControlTests
{
    static T With<T>(T control, string cls, object? content = null) where T : ContentControl
    {
        control.Classes.Add(cls);
        control.Content = content;
        control.HorizontalAlignment = HorizontalAlignment.Left;
        control.VerticalAlignment = VerticalAlignment.Top;
        return control;
    }

    [AvaloniaTheory, InlineData(false, false, false), InlineData(true, true, false), InlineData(null, false, true)]
    public void Check_box_shows_the_mark_of_its_state(bool? value, bool check, bool bar)
    {
        var box = With(new CheckBox { IsThreeState = true, IsChecked = value }, "cbx", "Label");
        using var stage = new Stage(box);
        Assert.Equal(check, stage.Part<Path>(box, "Check").IsVisible);
        Assert.Equal(bar, stage.Part<Rectangle>(box, "Bar").IsVisible);
        var fill = ((ISolidColorBrush)stage.Part<Border>(box, "Box").Background!).Color;
        Assert.Equal(value == false ? Stage.Token("Vs.Brush.Panel") : Stage.Token("Vs.Brush.CarmineFill"), fill);
    }

    [AvaloniaFact]
    public void Space_turns_a_check_box_on()
    {
        var box = With(new CheckBox(), "cbx", "Label");
        using var stage = new Stage(box);
        stage.Focus(box);
        stage.Press(Key.Space);
        Assert.True(box.IsChecked);
    }

    [AvaloniaTheory, InlineData("cbx", 16), InlineData("swi", 36), InlineData("rdo", 16)]
    public void Without_a_label_the_control_is_only_its_box(string cls, double width)
    {
        ContentControl control = cls == "rdo" ? With(new RadioButton(), cls) : With(new CheckBox(), cls);
        using var stage = new Stage(control);
        Assert.Equal(width, control.Bounds.Width);
    }

    [AvaloniaTheory]
    [InlineData("cbx", "Light"), InlineData("cbx", "Dark"), InlineData("rdo", "Light"), InlineData("swi", "Dark"), InlineData("btn", "Light"), InlineData("btn", "Dark")]
    public void Keyboard_focus_draws_the_whole_ring_two_pixels_outside(string cls, string theme)
    {
        Control control = cls switch
        {
            "rdo" => With(new RadioButton(), cls, "Label"),
            "btn" => With(new Button(), cls, "Label"),
            _ => With(new CheckBox(), cls, "Label"),
        };
        using var stage = new Stage(control, theme);
        stage.Focus(control);
        // The ring goes around the box of a choice, and around the whole of a button.
        Visual ringed = cls == "btn" ? control : (Visual)control.GetVisualDescendants().OfType<Control>().Single(c => c.Name is "Box" or "Track");
        var r = stage.Bounds(ringed);
        var focus = Stage.Token("Vs.Brush.Focus");
        foreach (var (x, y) in new[] { (r.Left - 3, r.Center.Y), (r.Right + 3, r.Center.Y), (r.Center.X, r.Top - 3), (r.Center.X, r.Bottom + 3) })
            Assert.Equal(focus, stage.Pixel(Math.Floor(x), Math.Floor(y)));
    }

    [AvaloniaTheory, InlineData("Light"), InlineData("Dark")]
    public void Select_paints_one_background_behind_an_item(string theme)
    {
        var select = new ComboBox { Classes = { "sel" }, ItemsSource = new[] { "One", "Two" }, SelectedIndex = 1, Width = 160 };
        using var stage = new Stage(select, theme);
        select.IsDropDownOpen = true;
        Stage.Run();
        var item = (ComboBoxItem)select.ContainerFromIndex(1)!;
        foreach (var p in item.GetVisualDescendants().OfType<ContentPresenter>())
            Assert.True(p.Background is null or ISolidColorBrush { Color.A: 0 }, "The text has a background of its own");
    }

    [AvaloniaFact]
    public void Select_sits_in_the_middle_of_a_taller_row()
    {
        var select = new ComboBox { Classes = { "sel" }, Width = 160 };
        var row = new Panel { Height = 80, VerticalAlignment = VerticalAlignment.Top, Children = { select } };
        using var stage = new Stage(row);
        Assert.Equal(stage.Bounds(row).Center.Y, stage.Bounds(select).Center.Y, 0.6);
    }

    [AvaloniaTheory, InlineData("Light"), InlineData("Dark")]
    public void Tabs_on_a_studio_bar_are_readable_and_have_no_separators(string theme)
    {
        var tabs = new TabStrip { Classes = { "vs-tabs" }, ItemsSource = new[] { "One", "Two" }, SelectedIndex = 0 };
        using var stage = new Stage(new VsWindowFrame { Classes = { "studio" }, Title = "Title", Tabs = tabs, Width = 360, Height = 200 }, theme);
        foreach (var tab in tabs.GetVisualDescendants().OfType<TabStripItem>())
        {
            Assert.Equal(new Thickness(0), stage.Part<Border>(tab, "Tab").BorderThickness);
            Assert.True(Contrast(((ISolidColorBrush)tab.Foreground!).Color, Stage.Token("Vs.Brush.BrandInk")) >= 4.5);
        }
    }

    static double Contrast(Color a, Color b)
    {
        static double Light(Color c)
        {
            static double Lin(byte v) => v / 255.0 is var s && s <= 0.04045 ? v / 255.0 / 12.92 : Math.Pow((v / 255.0 + 0.055) / 1.055, 2.4);
            return 0.2126 * Lin(c.R) + 0.7152 * Lin(c.G) + 0.0722 * Lin(c.B);
        }
        var (x, y) = (Light(a), Light(b));
        return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
    }
}
