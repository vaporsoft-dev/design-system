using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Vaporsoft;

namespace Sample;

public partial class EditorPage : AppPage
{
    const int Side = 32, Nothing = 0;
    readonly int[] _pixels = new int[Side * Side];
    int[] _before = [];
    (int X, int Y) _last;

    public WriteableBitmap Picture { get; } = new(new PixelSize(Side, Side), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul);

    public EditorPage()
    {
        DataContext = this;
        InitializeComponent();
    }

    void Start(object? sender, PixelStrokeEventArgs e)
    {
        _before = [.. _pixels];
        _last = (e.X, e.Y);
        Draw(sender, e);
    }

    // From the last pixel to this one, since a fast stroke skips some.
    void Draw(object? sender, PixelStrokeEventArgs e)
    {
        var (dx, dy) = (e.X - _last.X, e.Y - _last.Y);
        var steps = Math.Max(1, Math.Max(Math.Abs(dx), Math.Abs(dy)));
        var with = Eraser.IsChecked == true ? Nothing : unchecked((int)Paint.Color.ToUInt32());
        for (var i = 0; i <= steps; i++)
            _pixels[(_last.Y + dy * i / steps) * Side + _last.X + dx * i / steps] = with;
        _last = (e.X, e.Y);
        Show();
    }

    void TakeBack(object? sender, EventArgs e)
    {
        _before.CopyTo(_pixels, 0);
        Show();
    }

    void Show()
    {
        using (var to = Picture.Lock())
            for (var row = 0; row < Side; row++) Marshal.Copy(_pixels, row * Side, to.Address + row * to.RowBytes, Side);
        Canvas.Refresh();
    }

    void ZoomIn(object? sender, RoutedEventArgs e) => Canvas.ZoomIn();
    void ZoomOut(object? sender, RoutedEventArgs e) => Canvas.ZoomOut();

    async void Clear(object? sender, RoutedEventArgs e)
    {
        if (!await Dialog.ConfirmAsync(this, "Clear the picture?", "Everything you drew goes away. You can’t undo this.", "Clear it", danger: true)) return;
        Array.Clear(_pixels);
        Show();
    }
}
