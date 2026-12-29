using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;

namespace Vaporsoft.Tests;

public class CardPanelEdgesTests
{
    [AvaloniaTheory, InlineData(1), InlineData(1.25), InlineData(1.5), InlineData(2)]
    public void Full_lines_stay_inside_the_panel_at_irregular_widths(double scaling)
    {
        var cards = new CardPanel { MinCardWidth = 144, Spacing = 12, LineSpacing = 12, Background = Brushes.Magenta, ClipToBounds = true };
        using var stage = new Stage(cards, width: 1100, height: 450);
        stage.Window.SetRenderScaling(scaling);
        foreach (var count in new[] { 1, 2, 3, 4, 8 })
        {
            cards.Children.Clear();
            for (int i = 0; i < count; ++i)
                cards.Children.Add(new Border { Height = 40, BorderThickness = new Thickness(1 / scaling), BorderBrush = Brushes.Lime, Background = Brushes.Blue });
            for (int width = 286; width < 1000; width += 7)
            {
                stage.Window.Width = width + 40;
                Stage.Run();
                var panels = cards.Children.Where(x => x.IsVisible).GroupBy(x => x.Bounds.Y).ToArray();
                var columns = panels[0].Count();
                var expected = Math.Min(count, Math.Max(1, (int)((cards.Bounds.Width + 12.01) / 156)));
                Assert.Equal(expected, columns);
                Assert.Equal(count, panels.Sum(row => row.Count()));
                foreach (var row in panels)
                {
                    var children = row.OrderBy(x => x.Bounds.X).ToArray();
                    var right = children[^1].Bounds.Right;
                    Assert.True(right <= cards.Bounds.Width + 1e-6,
                        $"child right {right:F4} > panel width {cards.Bounds.Width:F4}; count {count}, width {width}, scale {scaling}, row {row.Key}");
                    Assert.Equal(0, children[0].Bounds.X, 6);
                    if (children.Length == columns) Assert.InRange(cards.Bounds.Width - right, 0 - 1e-6, 1 / scaling + 1e-6);
                    Assert.True(children.Max(x => x.Bounds.Width) - children.Min(x => x.Bounds.Width) <= 1 / scaling + 1e-6);
                    for (var i = 1; i < children.Length; i++)
                        Assert.InRange(children[i].Bounds.X - children[i-1].Bounds.Right, 12 - 1 / scaling - 1e-6, 12 + 1 / scaling + 1e-6);
                }
            }
        }
    }
    sealed class WidthProbe : Control
    {
        public double SeenWidth { get; private set; }
        protected override Size MeasureOverride(Size availableSize)
        {
            SeenWidth = availableSize.Width;
            return new(availableSize.Width, availableSize.Width < 148 ? 38 : 22);
        }
    }

    [AvaloniaTheory, InlineData(1, true), InlineData(1.25, true), InlineData(1.5, true), InlineData(2, true), InlineData(1.25, false)]
    public void The_measure_width_is_the_rendered_width_even_for_wrap_sensitive_cards(double scale, bool round)
    {
        var cards = new CardPanel { MinCardWidth = 144, Spacing = 12, UseLayoutRounding = round, Width = round ? Math.Round(307 * scale) / scale : 307.25 };
        var a = new WidthProbe { UseLayoutRounding = round };
        var b = new WidthProbe { UseLayoutRounding = round };
        cards.Children.Add(a);
        cards.Children.Add(b);
        using var stage = new Stage(cards, width: 500, height: 150);
        stage.Window.SetRenderScaling(scale);
        Stage.Run();
        foreach (var child in new[] { a, b })
        {
            Assert.Equal(child.SeenWidth, child.Bounds.Width, 6);
            Assert.True(child.Bounds.Height >= (child.Bounds.Width < 148 ? 38 : 22));
        }
        Assert.Equal(cards.Bounds.Width, b.Bounds.Right, 6);
    }

    [AvaloniaTheory, InlineData("Light", 1, 307), InlineData("Light", 1.25, 307), InlineData("Light", 1.5, 307), InlineData("Light", 2, 461),
        InlineData("Dark", 1, 307), InlineData("Dark", 1.25, 307), InlineData("Dark", 1.5, 307), InlineData("Dark", 2, 461)]
    public void The_trailing_border_is_really_painted_inside_a_clipping_host(string theme, double scaling, int width)
    {
        var count = scaling == 2 ? 3 : 2;
        var cardPanel = new CardPanel { MinCardWidth = 144, Spacing = 12, Background = Brushes.Magenta, ClipToBounds = true };
        for (int i = 0; i < count; ++i)
            cardPanel.Children.Add(new Border { Height = 56, BorderThickness = new Thickness(1 / scaling), BorderBrush = Brushes.Lime, Background = Brushes.Blue });
        var clippingParent = new Border { ClipToBounds = true, Child = cardPanel };
        using var stage = new Stage(clippingParent, theme, width: width + 40, height: 120);
        stage.Window.SetRenderScaling(scaling);
        Stage.Run();
        // Use the final theme's actual token after Stage sets the requested variant.
        var border = (Border)cardPanel.Children[^1];
        var ink = Stage.Token("Vs.Brush.LineStrong");
        foreach (Border card in cardPanel.Children) card.BorderBrush = new SolidColorBrush(ink);
        Stage.Run();
        var last = stage.Bounds(border);
        var paper = stage.Bounds(cardPanel);
        Assert.Equal(paper.Right, last.Right, 6);
        var pixelX = (int)Math.Round(last.Right * scaling) - 1;
        var pixelY = (int)Math.Round(last.Center.Y * scaling);
        Assert.Equal(ink, stage.Pixel(pixelX, pixelY));
        Assert.Equal(Colors.Blue, stage.Pixel(pixelX - 2, pixelY));
        if (Environment.GetEnvironmentVariable("VS_CARD_CAPTURE") is { Length: > 0 } folder)
        {
            Directory.CreateDirectory(folder);
            AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
            using var bitmap = stage.Window.CaptureRenderedFrame()!;
            using var file = File.Create(Path.Combine(folder, $"card-edge-{theme}-{scaling * 100:0}.png"));
            bitmap.Save(file, new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
        }
    }
}
