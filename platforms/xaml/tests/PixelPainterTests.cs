using System;
using System.Linq;
using Xunit;

namespace Vaporsoft.Tests;

/// <summary>The painter behind the PixelCanvas of WinUI 3. The other platforms draw with their own graphics.</summary>
public class PixelPainterTests
{
    const uint Red = 0xFFFF0000, Blue = 0xFF0000FF, White = 0xFFFFFFFF, Black = 0xFF000000;

    static uint[] Paint(int width, int height, PixelFrame frame, (uint, uint) backdrop, int step, uint line, params PixelPainter.Picture[] pictures)
    {
        var into = new uint[width * height];
        PixelPainter.Paint(into, width, height, frame, pictures, backdrop, step, line);
        return into;
    }

    [Fact]
    public void A_pixel_stays_a_square_with_hard_edges()
    {
        var all = Paint(8, 4, new(4, 0, 0), default, 1, 0, new PixelPainter.Picture([Red, Blue], 2, 1));
        for (var y = 0; y < 4; y++) for (var x = 0; x < 8; x++) Assert.Equal(x < 4 ? Red : Blue, all[y * 8 + x]);
    }

    [Fact]
    public void Beside_the_picture_nothing_is_painted()
    {
        var all = Paint(5, 5, new(1, 2, 2), (White, Black), 1, 0, new PixelPainter.Picture([Red], 1, 1));
        Assert.Equal(Red, all[2 * 5 + 2]);
        Assert.Equal(1, all.Count(p => p != 0));
    }

    [Fact]
    public void The_checkerboard_shows_through_and_starts_dark()
    {
        var all = Paint(4, 4, new(1, 0, 0), (White, Black), 2, 0, new PixelPainter.Picture(new uint[16], 4, 4));
        Assert.Equal([Black, Black, White, White], all[..4]);
        Assert.Equal([White, White, Black, Black], all[8..12]);
    }

    [Fact]
    public void A_layer_that_is_half_clear_mixes_and_can_have_other_pixels()
    {
        var half = PixelPainter.Premultiplied(128, 255, 0, 0);
        var all = Paint(4, 1, new(2, 0, 0), default, 1, 0, new PixelPainter.Picture([Blue, Blue], 2, 1), new PixelPainter.Picture([half, 0, 0, Red], 4, 1));
        Assert.Equal([0xFF80007F, Blue, Blue, Red], all);
    }

    [Fact]
    public void Smaller_than_the_screen_it_is_the_mean()
    {
        var all = Paint(1, 1, new(0.5, 0, 0), default, 1, 0, new PixelPainter.Picture([White, Black, Black, White], 2, 2));
        Assert.Equal(0xFF808080, all[0]);
    }

    [Fact]
    public void The_grid_stands_on_every_edge_and_the_last_one_inside()
    {
        var all = Paint(9, 9, new(4, 0, 0), default, 1, Black, new PixelPainter.Picture([White, White, White, White], 2, 2));
        for (var x = 0; x < 8; x++) Assert.Equal(x is 0 or 4 or 7 ? Black : White, all[1 * 9 + x]);
        Assert.Equal(0u, all[1 * 9 + 8]);
    }

    // Any place and any size, against the plain way to do it.
    [Fact]
    public void It_paints_what_the_slow_way_does()
    {
        var random = new Random(7);
        for (var round = 0; round < 200; round++)
        {
            var (w, h, scale) = (random.Next(1, 9), random.Next(1, 9), random.Next(1, 7));
            var (left, top) = (random.Next(-30, 20), random.Next(-30, 20));
            var pixels = Enumerable.Range(0, w * h).Select(_ => 0xFF000000 | (uint)random.Next(1 << 24)).ToArray();
            var all = Paint(24, 20, new(scale, left, top), default, 1, 0, new PixelPainter.Picture(pixels, w, h));
            for (var y = 0; y < 20; y++)
                for (var x = 0; x < 24; x++)
                {
                    var (column, row) = ((int)Math.Floor((x - left) / (double)scale), (int)Math.Floor((y - top) / (double)scale));
                    Assert.Equal(column >= 0 && row >= 0 && column < w && row < h ? pixels[row * w + column] : 0, all[y * 24 + x]);
                }
        }
    }

    [Fact]
    public void An_arrow_key_goes_to_the_next_tile()
    {
        var fit = new Tiles(4, 100, 0);
        Assert.Equal(1, fit.Go(0, 1, 0, 10));
        Assert.Equal(0, fit.Go(0, -1, 0, 10));
        Assert.Equal(4, fit.Go(0, 0, 1, 10));
        Assert.Equal(9, fit.Go(7, 0, 1, 10));
        Assert.Equal(8, fit.Go(8, 0, 1, 10));
        Assert.Equal(3, fit.Go(3, 0, -1, 10));
    }
}
