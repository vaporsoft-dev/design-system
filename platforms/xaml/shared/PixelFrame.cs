// Where a picture lies on a PixelCanvas, for every platform alike.
#nullable enable
using System;

namespace Vaporsoft
{
    /// <summary>Where the picture of a PixelCanvas is on it: the size of one pixel of the picture, and its top left corner.</summary>
    /// <param name="Scale">How wide a pixel of the picture is on the canvas.</param>
    /// <param name="Left">The left edge of the picture on the canvas.</param>
    /// <param name="Top">The top edge of the picture on the canvas.</param>
    public readonly record struct PixelFrame(double Scale, double Left, double Top)
    {
        internal const double Step = 1.25, PanStep = 24;

        /// <summary>The column and row under a point of the canvas. Not limited to the picture, so -1 is the first one beside it.</summary>
        /// <param name="x">Across the canvas.</param>
        /// <param name="y">Down the canvas.</param>
        public (int X, int Y) PixelAt(double x, double y) => ((int)Math.Floor((x - Left) / Scale), (int)Math.Floor((y - Top) / Scale));

        /// <summary>Where a pixel of the picture is on the canvas: its left and top edge. It is as wide and as high as Scale.</summary>
        /// <param name="x">The column.</param>
        /// <param name="y">The row.</param>
        public (double X, double Y) PointOf(int x, int y) => (Left + x * Scale, Top + y * Scale);

        /// <summary>The frame of a picture: at zoom 1 it just fits. null while one of them has no size.</summary>
        internal static PixelFrame? Of(int width, int height, double roomX, double roomY, double zoom, double panX, double panY)
        {
            if (width <= 0 || height <= 0 || !(roomX > 0) || !(roomY > 0)) return null;
            var scale = Math.Min(roomX / width, roomY / height) * zoom;
            return new PixelFrame(scale, (roomX - width * scale) / 2 + panX, (roomY - height * scale) / 2 + panY);
        }

        /// <summary>A pan that keeps a picture that is larger than the canvas over all of it, and a smaller one inside.</summary>
        internal static (double X, double Y) Limit(int width, int height, double roomX, double roomY, double zoom, double panX, double panY)
        {
            if (Of(width, height, roomX, roomY, zoom, 0, 0) is not { } f) return (panX, panY);
            return (Math.Max(-Math.Abs(f.Left), Math.Min(Math.Abs(f.Left), panX)), Math.Max(-Math.Abs(f.Top), Math.Min(Math.Abs(f.Top), panY)));
        }

        /// <summary>The pan that keeps the point under the pointer where it is while the zoom changes by a factor.</summary>
        internal (double X, double Y) PanFor(double factor, int width, int height, double roomX, double roomY, double atX, double atY)
        {
            var scale = Scale * factor;
            return (atX - (atX - Left) * factor - (roomX - width * scale) / 2, atY - (atY - Top) * factor - (roomY - height * scale) / 2);
        }

        /// <summary>How many pixels of the picture one square of the checkerboard covers: as many as asked, doubled until it can be seen.</summary>
        internal int Checker(int asked)
        {
            var n = Math.Max(1, asked);
            while (n * Scale < 4 && n < 1 << 20) n *= 2;
            return n;
        }
    }
}
