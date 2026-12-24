// A picture of a window as the screen would show it, with its shadows and popups, also while it is outside the screen.
using System.Runtime.InteropServices;

namespace WinUiCheck;

static partial class Picture
{
    [StructLayout(LayoutKind.Sequential)] struct Rect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] struct Header { public int Size, Width, Height; public short Planes, Bits; public int Compression, ImageSize, X, Y, Used, Important; }

    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool GetClientRect(nint window, out Rect rect);
    [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool PrintWindow(nint window, nint dc, uint flags);
    [LibraryImport("gdi32.dll")] private static partial nint CreateCompatibleDC(nint dc);
    [LibraryImport("gdi32.dll")] private static partial nint CreateDIBSection(nint dc, in Header header, uint usage, out nint bits, nint section, uint offset);
    [LibraryImport("gdi32.dll")] private static partial nint SelectObject(nint dc, nint thing);
    [LibraryImport("gdi32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool DeleteObject(nint thing);
    [LibraryImport("gdi32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static partial bool DeleteDC(nint dc);

    const uint ClientOnly = 1, FullContent = 2;

    /// <summary>The pixels of a window, as blue, green, red and alpha.</summary>
    public static (byte[] Pixels, int Width, int Height) Of(nint window)
    {
        GetClientRect(window, out var size);
        var header = new Header { Size = Marshal.SizeOf<Header>(), Width = size.Right, Height = -size.Bottom, Planes = 1, Bits = 32 };
        var dc = CreateCompatibleDC(0);
        var bitmap = CreateDIBSection(dc, header, 0, out var bits, 0, 0);
        var before = SelectObject(dc, bitmap);
        PrintWindow(window, dc, ClientOnly | FullContent);
        var pixels = new byte[size.Right * size.Bottom * 4];
        Marshal.Copy(bits, pixels, 0, pixels.Length);
        SelectObject(dc, before);
        DeleteObject(bitmap);
        DeleteDC(dc);
        for (var i = 3; i < pixels.Length; i += 4) pixels[i] = 255;
        return (pixels, size.Right, size.Bottom);
    }
}
