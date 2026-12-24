using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Vaporsoft;

namespace Sample;

public sealed partial class EditorPage : AppPage
{
    const int Side = 32, Nothing = 0;
    readonly int[] _pixels = new int[Side * Side];
    int[] _before = [];
    (int X, int Y) _last;

    readonly WriteableBitmap _picture = new(Side, Side);

    public EditorPage()
    {
        InitializeComponent();
        Canvas.Source = _picture;
        // What the canvas and the color picker say, in the toolbar.
        Paint.RegisterPropertyChangedCallback(ColorPicker.ColorProperty, (_, _) => Swatch.Background = new SolidColorBrush(Paint.Color));
        Canvas.RegisterPropertyChangedCallback(PixelCanvas.ZoomProperty, (_, _) => Tell());
        Canvas.RegisterPropertyChangedCallback(PixelCanvas.HoveredProperty, (_, _) => Tell());
        Swatch.Background = new SolidColorBrush(Paint.Color);
        Tell();
    }

    void Tell() => (Zoomed.Text, Spot.Text) = ($"{Canvas.Zoom:P0}", $"{Canvas.Hovered}");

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
        var with = Eraser.IsChecked == true ? Nothing : Paint.Color is var c ? c.A << 24 | c.R << 16 | c.G << 8 | c.B : 0;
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
        MemoryMarshal.AsBytes<int>(_pixels).ToArray().CopyTo(_picture.PixelBuffer);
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
