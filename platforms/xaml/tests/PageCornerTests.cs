using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace Vaporsoft.Tests;

public class PageCornerTests
{
    [AvaloniaTheory, InlineData("Light", 1), InlineData("Light", 1.25), InlineData("Light", 1.5),
        InlineData("Dark", 1), InlineData("Dark", 1.25), InlineData("Dark", 1.5)]
    public void Live_corner_override_paints_and_clips_only_selected_page_corners(string theme, double scaling)
    {
        var page = new Border { Background = Brushes.Lime };
        var foot = new Border { Background = Brushes.Blue, Height = 28 };
        var frame = new VsWindowFrame { Look = WindowLook.Tray, Content = page, Footer = foot,
            Sidebar = new Border(), SidebarWidth = 120 };
        using var host = new Stage(frame, theme, 800, 500);
        host.Window.SetRenderScaling(scaling);
        Stage.Run();
        Assert.Equal(scaling, host.Window.RenderScaling);
        Color Pixel(double x, double y) => host.Pixel(x * scaling, y * scaling);
        var stage = host.Part<VsWindowStage>(frame, "PART_Stage");
        var paper = (Border)stage.Children[0];
        var sheet = host.Bounds(page);
        var footer = host.Bounds(foot);
        Assert.Equal(new CornerRadius(8, 0, 0, 0), paper.CornerRadius);
        Assert.Null(host.Part<ContentPresenter>(stage, "PART_ContentPresenter").Clip);
        var presenter = host.Part<ContentPresenter>(stage, "PART_ContentPresenter");
        var originalClip = new RectangleGeometry(new Rect(0, 0, 10000, 10000));
        presenter.Clip = originalClip; // template-provided value must survive toggling the option
        frame.PageCornerRadius = new CornerRadius(32, 0, 32, 0);
        Stage.Run();
        Assert.Equal(frame.PageCornerRadius.Value, paper.CornerRadius);
        Assert.NotEqual(Colors.Lime, Pixel(sheet.X + 2, sheet.Y + 2));
        Assert.Equal(Colors.Lime, Pixel(sheet.Right - 3, sheet.Y + 2));
        Assert.Equal(Colors.Lime, Pixel(sheet.X + 50, sheet.Y + 3));
        Assert.NotEqual(Colors.Blue, Pixel(footer.Right - 3, footer.Bottom - 3));
        Assert.Equal(Colors.Blue, Pixel(footer.X + 2, footer.Bottom - 3));
        Capture("left", theme, scaling, host);
        frame.IsSidebarOpen = false;
        frame.PageCornerRadius = new CornerRadius(0, 32, 0, 32);
        Stage.Run();
        sheet = host.Bounds(page);
        footer = host.Bounds(foot);
        Assert.Equal(Colors.Lime, Pixel(sheet.X + 2, sheet.Y + 2));
        Assert.NotEqual(Colors.Lime, Pixel(sheet.Right - 3, sheet.Y + 2));
        Assert.Equal(Colors.Blue, Pixel(footer.Right - 3, footer.Bottom - 3));
        Assert.NotEqual(Colors.Blue, Pixel(footer.X + 2, footer.Bottom - 3));
        Capture("right", theme, scaling, host);
        frame.PageCornerRadius = new CornerRadius(0);
        Stage.Run();
        Assert.Equal(default, paper.CornerRadius);
        Assert.Equal(Colors.Lime, Pixel(sheet.Right - 3, sheet.Y + 2));
        Capture("square", theme, scaling, host);
        frame.IsSidebarOpen = true;
        frame.PageCornerRadius = null;
        Stage.Run();
        Assert.Equal(new CornerRadius(8, 0, 0, 0), paper.CornerRadius);
        Assert.Same(originalClip, presenter.Clip);
    }

    // Optional review receipts. The actual native-framework raster, not a resized screenshot.
    static void Capture(string shape, string theme, double scaling, Stage stage)
    {
        if (Environment.GetEnvironmentVariable("VS_FRAME_CAPTURE") is not { Length: > 0 } folder) return;
        Directory.CreateDirectory(folder);
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
        using var bitmap = stage.Window.CaptureRenderedFrame()!;
        var expected = PixelSize.FromSize(stage.Window.ClientSize, scaling);
        Assert.Equal(expected, bitmap.PixelSize);
        using var file = File.Create(Path.Combine(folder, $"tray-{shape}-{theme}-{scaling * 100:0}.png"));
        bitmap.Save(file, new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
    }

    [AvaloniaTheory, InlineData("Light"), InlineData("Dark")]
    public void Tabs_and_command_row_clip_to_the_same_sheet_but_sidebar_and_caption_do_not(string theme)
    {
        var frame = new VsWindowFrame { Look = WindowLook.Tray, Sidebar = new Border(),
            PageCornerRadius = new CornerRadius(72, 0, 0, 0), Content = new Border() };
        var tabs = new ChromeTabs();
        tabs.Children.Add(new ChromeKey { Text = "Devices" });
        frame.Tools.Add(tabs);
        var history = new HistoryKeys { CanGoBack = true };
        frame.Tools.Add(history);
        using var host = new Stage(frame, theme, 800, 500);
        var stage = host.Part<VsWindowStage>(frame, "PART_Stage");
        var paper = (Border)stage.Children[0];
        var tabRow = tabs.GetVisualAncestors().OfType<Control>().Single(v => v.GetVisualParent() == stage);
        var commands = history.GetVisualAncestors().OfType<Control>().Single(v => v.GetVisualParent() == stage);
        var side = host.Part<ContentPresenter>(stage, "PART_Sidebar");
        var caption = host.Part<VsTitleBar>(stage, "PART_TitleBar");
        Assert.NotSame(tabRow, commands);
        Assert.NotNull(tabRow.Clip); Assert.NotNull(commands.Clip);
        var box = host.Bounds(paper);
        foreach (var layer in new[] { tabRow, commands })
        {
            var bounds = host.Bounds(layer);
            Assert.False(layer.Clip!.FillContains(new Point(box.X + 2 - bounds.X, box.Y + 2 - bounds.Y)));
            Assert.True(layer.Clip.FillContains(new Point(box.X + 80 - bounds.X, box.Y + 3 - bounds.Y)));
        }
        Assert.Null(side.Clip); Assert.Null(caption.Clip);
    }

    [AvaloniaFact]
    public void AppWindow_forwards_override_and_other_looks_do_not_inherit_a_Tray_clip()
    {
        var window = new AppWindow { Look = WindowLook.Tray, Width = 800, Height = 500,
            PageCornerRadius = new CornerRadius(12), Content = new Border(), Sidebar = new Border() };
        window.Show();
        try
        {
            Stage.Run();
            var frame = window.GetVisualDescendants().OfType<VsWindowFrame>().Single();
            var stage = frame.GetVisualDescendants().OfType<VsWindowStage>().Single();
            var page = stage.Children.OfType<ContentPresenter>().Single(p => p.Name == "PART_ContentPresenter");
            Assert.Equal(window.PageCornerRadius, frame.PageCornerRadius);
            Assert.NotNull(page.Clip);
            foreach (var look in new[] { WindowLook.Lines, WindowLook.Chamber, WindowLook.Bench })
            {
                window.Look = look;
                Stage.Run();
                Assert.Null(page.Clip);
            }
        }
        finally { window.Close(); }
    }
}
