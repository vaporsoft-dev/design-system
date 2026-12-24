using System;
using System.Linq;
#if WINUI
using System.Collections.Generic;
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Foundation;
using Key = Windows.System.VirtualKey;
using KeyEventArgs = Microsoft.UI.Xaml.Input.KeyRoutedEventArgs;
using Vector = Windows.Foundation.Point;
#else
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
#endif

namespace Vaporsoft;

/// <summary>A pixel of a picture.</summary>
/// <param name="X">The column.</param>
/// <param name="Y">The row.</param>
public readonly record struct PixelPoint(int X, int Y);

/// <summary>A stroke on a PixelCanvas.</summary>
/// <param name="at">The pixel.</param>
/// <param name="isRight">Whether the right button draws.</param>
public sealed partial class PixelStrokeEventArgs(PixelPoint at, bool isRight) : EventArgs
{
    /// <summary>The column of the picture. Always inside it, also when the pointer has left it.</summary>
    public int X => at.X;
    /// <summary>The row of the picture. Always inside it, also when the pointer has left it.</summary>
    public int Y => at.Y;
    /// <summary>Whether the right button of the mouse draws. false for the left one, a pen and a finger.</summary>
    public bool IsRightButton => isRight;
    /// <summary>Whether Shift is held, such as for a straight line.</summary>
    public bool IsShift { get; } = Held.Shift;
    /// <summary>Whether Ctrl is held.</summary>
    public bool IsControl { get; } = Held.Control;
}

[TemplatePart(Name = "PART_Surface", Type = typeof(PixelSurface))]
public partial class PixelCanvas
{
    PixelSurface? _surface;
    Pointers _pointers = null!;
    int _width, _height;
    bool _keeping;
    // What the held button does: draws, and is at this pixel, or pans from this point.
    PixelPoint? _stroke;
    (Point From, Vector Pan)? _pan;

    /// <summary>Defines the <see cref="Frame"/> property.</summary>
    public static readonly DependencyProperty FrameProperty = DependencyProperty.Register(nameof(Frame), typeof(object), typeof(PixelCanvas), new PropertyMetadata(null));
    /// <summary>Defines the <see cref="Hovered"/> property.</summary>
    public static readonly DependencyProperty HoveredProperty = DependencyProperty.Register(nameof(Hovered), typeof(object), typeof(PixelCanvas), new PropertyMetadata(null));

    /// <summary>Where the picture is now, for what an Overlay draws. null without a picture.</summary>
    public PixelFrame? Frame => (PixelFrame?)GetValue(FrameProperty);
    /// <summary>The pixel under the pointer, for a status bar. null beside the picture.</summary>
    public PixelPoint? Hovered => (PixelPoint?)GetValue(HoveredProperty);

    /// <summary>A button was pressed on the picture that PanWith leaves for drawing.</summary>
    public event EventHandler<PixelStrokeEventArgs>? StrokeStarted;
    /// <summary>The stroke came to another pixel. A fast one skips some, so draw a line from the last one.</summary>
    public event EventHandler<PixelStrokeEventArgs>? StrokeMoved;
    /// <summary>The button was let go: keep what was drawn.</summary>
    public event EventHandler<PixelStrokeEventArgs>? StrokeEnded;
    /// <summary>Esc was pressed or the pointer was lost: take back what was drawn.</summary>
    public event EventHandler? StrokeCancelled;

    partial void Made() => _pointers = new(this, () => _surface) { Pressed = Start, Dragged = Drag, Released = End, Lost = Cancel, Over = p => Hover(p), Gone = () => Hover(null), Wheel = Turn };

    /// <summary>Shows what the app has drawn into the bitmaps.</summary>
    public void Refresh() => _surface?.Redraw();

    /// <summary>Shows the whole picture.</summary>
    public void Fit()
    {
        Kit.Write(this, ZoomProperty, 1.0);
        Kit.Write(this, PanProperty, default(Vector));
    }

    /// <summary>Zooms in on the middle.</summary>
    public void ZoomIn() => ZoomBy(PixelFrame.Step, new(Room.Width / 2, Room.Height / 2));
    /// <summary>Zooms out from the middle.</summary>
    public void ZoomOut() => ZoomBy(1 / PixelFrame.Step, new(Room.Width / 2, Room.Height / 2));

    Size Room => _surface == null ? default : new(_surface.ActualWidth, _surface.ActualHeight);

    /// <summary>Zooms and keeps a point of the canvas in its place.</summary>
    /// <param name="factor">2 for twice as large.</param>
    /// <param name="at">A point on the canvas.</param>
    public void ZoomBy(double factor, Point at)
    {
        if (Frame is not { } f) return;
        var before = Zoom;
        // A value beside a whole step, from the wheel of a touchpad, still ends at exactly 1.
        Kit.Write(this, ZoomProperty, before * factor is < 1.001 ? 1 : Kept(before * factor));
        if (Zoom == before) return;
        var (x, y) = f.PanFor(Zoom / before, _width, _height, Room.Width, Room.Height, at.X, at.Y);
        Move(x, y);
    }

    double Kept(double zoom) => double.IsFinite(zoom) ? Math.Clamp(zoom, 1, Math.Max(1, MaxZoom)) : 1;

    bool Move(double panX, double panY)
    {
        var (x, y) = PixelFrame.Limit(_width, _height, Room.Width, Room.Height, Zoom, panX, panY);
        if (Pan.X == x && Pan.Y == y) return false;
        Kit.Write(this, PanProperty, new Vector(x, y));
        return true;
    }

    /// <inheritdoc/>
#if WINUI
    protected
#else
    public
#endif
    override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _surface = GetTemplateChild("PART_Surface") as PixelSurface;
        if (_surface == null) return;
#if WINUI
        Tree.Clip(_surface.Parent as FrameworkElement);
#endif
        _surface.Canvas = this;
        _surface.SizeChanged += (_, _) => { Move(Pan.X, Pan.Y); Place(); };
        Place();
    }

    partial void Changed(DependencyPropertyChangedEventArgs e)
    {
        if (_keeping) return;
        var p = e.Property;
        if (p == SourceProperty)
        {
            var (width, height) = (Source?.PixelWidth ?? 0, Source?.PixelHeight ?? 0);
            var same = width == _width && height == _height;
            (_width, _height) = (width, height);
            if (!same) { _pointers.Let(); Cancel(); Move(Pan.X, Pan.Y); }
            Place();
        }
        else if (p == ZoomProperty || p == MaxZoomProperty)
        {
            _keeping = true;
            if (Kept(Zoom) != Zoom) Kit.Write(this, ZoomProperty, Kept(Zoom));
            Move(Pan.X, Pan.Y);
            _keeping = false;
            Place();
        }
        else if (p == PanProperty) Place();
        else if (p == LayersProperty || p == ShowGridProperty || p == BackdropProperty || p == CheckerSizeProperty) Refresh();
    }

    void Place()
    {
        var frame = PixelFrame.Of(_width, _height, Room.Width, Room.Height, Zoom, Pan.X, Pan.Y);
        if (frame != Frame) SetValue(FrameProperty, frame);
        Refresh();
    }

    // The pixel under a point: where it is, or the nearest one of the picture.
    PixelPoint? At(Point p, bool nearest)
    {
        if (Frame is not { } f) return null;
        var (x, y) = f.PixelAt(p.X, p.Y);
        if (nearest) return new(Math.Clamp(x, 0, _width - 1), Math.Clamp(y, 0, _height - 1));
        return x >= 0 && y >= 0 && x < _width && y < _height ? new(x, y) : null;
    }

    // ---------- the pointer ----------

    bool Start(Point p, Press button)
    {
#if WINUI
        Focus(FocusState.Pointer);
#else
        Focus();
#endif
        if (button == Press.Middle || (button == Press.Right && PanWith != CanvasPan.Middle) || (button == Press.Left && PanWith == CanvasPan.Any))
        {
            _pan = (p, Pan);
            Grab(true);
            return true;
        }
        if (At(p, false) is not { } at) return false;
        _stroke = at;
        StrokeStarted?.Invoke(this, new(at, button == Press.Right));
        return _stroke != null;
    }

    void Drag(Point p)
    {
        if (_pan is { } pan) Move(pan.Pan.X + p.X - pan.From.X, pan.Pan.Y + p.Y - pan.From.Y);
        else if (_stroke is { } before && At(p, true) is { } at && at != before)
        {
            _stroke = at;
            StrokeMoved?.Invoke(this, new(at, _pointers.Button == Press.Right));
        }
    }

    void End(Point p)
    {
        Grab(false);
        if (_stroke is not { } at) return;
        _stroke = null;
        StrokeEnded?.Invoke(this, new(at, _pointers.Last == Press.Right));
    }

    void Cancel()
    {
        Grab(false);
        if (_stroke == null) return;
        _stroke = null;
        StrokeCancelled?.Invoke(this, EventArgs.Empty);
    }

    void Hover(Point? p)
    {
        var at = p is { } point ? At(point, false) : null;
        if (at != Hovered) SetValue(HoveredProperty, at);
    }

    bool Turn(Point p, double steps)
    {
        if (Frame == null || steps == 0) return false;
        ZoomBy(Math.Pow(PixelFrame.Step, steps), p);
        // Also at the end of the zoom, so that the page does not start to scroll.
        return true;
    }

    // The pointer shows that it moves the picture.
    void Grab(bool on)
    {
        if (!on) _pan = null;
#if WINUI
        ProtectedCursor = on ? InputSystemCursor.Create(InputSystemCursorShape.SizeAll) : null;
#else
        if (on) Cursor = Cursors.SizeAll;
        else ClearValue(CursorProperty);
#endif
    }

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnKeyDown(e);
        if (e.Handled || Frame == null || Held.Control || Held.Alt || Held.Windows) return;
        switch (e.Key)
        {
            case Key.Escape when _stroke != null: _pointers.Let(); Cancel(); break;
            case Key.Left when Move(Pan.X + PixelFrame.PanStep, Pan.Y): break;
            case Key.Right when Move(Pan.X - PixelFrame.PanStep, Pan.Y): break;
            case Key.Up when Move(Pan.X, Pan.Y + PixelFrame.PanStep): break;
            case Key.Down when Move(Pan.X, Pan.Y - PixelFrame.PanStep): break;
            case Key.Add or Keys.Plus: ZoomIn(); break;
            case Key.Subtract or Keys.Minus: ZoomOut(); break;
            case Keys.Zero or Keys.PadZero: Fit(); break;
            default: return;
        }
        e.Handled = true;
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    sealed partial class Peer(PixelCanvas owner) : FrameworkElementAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Image;
        protected override string GetClassNameCore() => nameof(PixelCanvas);
    }
}

/// <summary>Draws the backdrop, the pictures and the grid of a PixelCanvas. Used by its template.</summary>
#if WINUI
public sealed partial class PixelSurface : Grid
#else
public sealed class PixelSurface : FrameworkElement
#endif
{
    // The smallest pixel that still has room for a line beside it.
    const double GridFrom = 6;

    static DependencyProperty Colour(string name) => DependencyProperty.Register(name, typeof(Brush), typeof(PixelSurface), new PropertyMetadata(null, (d, _) => ((PixelSurface)d).Redraw()));

    /// <summary>Defines the <see cref="Light"/> property.</summary>
    public static readonly DependencyProperty LightProperty = Colour(nameof(Light));
    /// <summary>Defines the <see cref="Dark"/> property.</summary>
    public static readonly DependencyProperty DarkProperty = Colour(nameof(Dark));
    /// <summary>Defines the <see cref="Line"/> property.</summary>
    public static readonly DependencyProperty LineProperty = Colour(nameof(Line));
    /// <summary>One colour of the checkerboard.</summary>
    public Brush? Light { get => (Brush?)GetValue(LightProperty); set => SetValue(LightProperty, value); }
    /// <summary>The other colour of the checkerboard.</summary>
    public Brush? Dark { get => (Brush?)GetValue(DarkProperty); set => SetValue(DarkProperty, value); }
    /// <summary>The colour of the grid.</summary>
    public Brush? Line { get => (Brush?)GetValue(LineProperty); set => SetValue(LineProperty, value); }

    internal PixelCanvas? Canvas { get; set; }

#if WINUI
    // WinUI 3 has no drawing of its own and always softens a picture that it makes larger, so the pixels are painted here.
    readonly Image _image = new() { Stretch = Stretch.Fill, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
    WriteableBitmap? _painted;
    uint[] _pixels = [];
    bool _waiting;

    /// <summary>Makes the surface.</summary>
    public PixelSurface()
    {
        // The whole surface takes the pointer, not only the picture.
        Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
        Children.Add(_image);
        Loaded += (_, _) => Redraw();
    }

    // Many changes in a row cost one drawing.
    internal void Redraw()
    {
        if (_waiting) return;
        _waiting = DispatcherQueue.TryEnqueue(Paint);
    }

    void Paint()
    {
        _waiting = false;
        if (XamlRoot == null || Canvas is not { Source: { } picture, Frame: { } frame } canvas) { _image.Source = _painted = null; return; }
        var screen = XamlRoot.RasterizationScale;
        var (width, height) = ((int)Math.Round(ActualWidth * screen), (int)Math.Round(ActualHeight * screen));
        if (width <= 0 || height <= 0) return;
        if (_painted?.PixelWidth != width || _painted.PixelHeight != height)
        {
            _image.Source = _painted = new(width, height);
            (_image.Width, _image.Height) = (width / screen, height / screen);
            _pixels = new uint[width * height];
        }
        var pictures = new List<PixelPainter.Picture>();
        foreach (var layer in (canvas.Layers?.OfType<WriteableBitmap>() ?? []).Prepend(picture)) pictures.Add(new(MemoryOf(layer), layer.PixelWidth, layer.PixelHeight));
        PixelPainter.Paint(_pixels, width, height, new(frame.Scale * screen, frame.Left * screen, frame.Top * screen), pictures, canvas.Backdrop switch
        {
            CanvasBackdrop.Checker => (Of(Light), Of(Dark)),
            CanvasBackdrop.Light => (0xFFFFFFFF, 0xFFFFFFFF),
            CanvasBackdrop.Dark => (0xFF050608, 0xFF050608),
            _ => (0, 0),
        }, frame.Checker(canvas.CheckerSize), canvas.ShowGrid && frame.Scale >= GridFrom ? Of(Line) : 0);
        System.Runtime.InteropServices.MemoryMarshal.AsBytes(_pixels.AsSpan()).ToArray().CopyTo(_painted.PixelBuffer);
        _painted.Invalidate();
    }

    static uint[] MemoryOf(WriteableBitmap bitmap)
    {
        var pixels = new uint[bitmap.PixelWidth * bitmap.PixelHeight];
        bitmap.PixelBuffer.ToArray().AsSpan().CopyTo(System.Runtime.InteropServices.MemoryMarshal.AsBytes(pixels.AsSpan()));
        return pixels;
    }

    static uint Of(Brush? brush) => brush is SolidColorBrush { Color: var c, Opacity: var o } ? PixelPainter.Premultiplied((byte)Math.Round(c.A * o), c.R, c.G, c.B) : 0;
#else
    static readonly Brush White = Frozen(Colors.White), Black = Frozen(Color.FromRgb(5, 6, 8));

    static Brush Frozen(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    /// <summary>Makes the surface.</summary>
    public PixelSurface() => ClipToBounds = true;

    internal void Redraw() => InvalidateVisual();

    /// <inheritdoc/>
    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        var context = drawingContext;
        // The whole surface takes the pointer, not only the picture.
        var all = new Rect(RenderSize);
        context.DrawRectangle(Brushes.Transparent, null, all);
        if (Canvas is not { Source: { } picture, Frame: { } frame } canvas) return;
        // Edges on whole pixels of the screen, or they would be soft.
        var screen = VisualTreeHelper.GetDpi(this).DpiScaleX;
        double Snap(double v) => Math.Round(v * screen) / screen;
        var (columns, rows) = (picture.PixelWidth, picture.PixelHeight);
        double X(int column) => Snap(frame.Left + column * frame.Scale);
        double Y(int row) => Snap(frame.Top + row * frame.Scale);
        var art = new Rect(new Point(X(0), Y(0)), new Point(X(columns), Y(rows)));
        var seen = Rect.Intersect(art, all);
        if (seen.IsEmpty || seen.Width <= 0 || seen.Height <= 0) return;

        if (canvas.Backdrop is CanvasBackdrop.Light or CanvasBackdrop.Dark) context.DrawRectangle(canvas.Backdrop == CanvasBackdrop.Light ? White : Black, null, seen);
        else if (canvas.Backdrop == CanvasBackdrop.Checker)
        {
            context.DrawRectangle(Light, null, seen);
            var step = frame.Checker(canvas.CheckerSize);
            var squares = new StreamGeometry();
            using (var draw = squares.Open())
                for (var row = First(seen.Top - art.Top, step); row < rows && Y(row) < seen.Bottom; row += step)
                    for (var column = First(seen.Left - art.Left, step); column < columns && X(column) < seen.Right; column += step)
                    {
                        if ((column / step + row / step) % 2 != 0) continue;
                        var (left, top, right, bottom) = (X(column), Y(row), X(Math.Min(columns, column + step)), Y(Math.Min(rows, row + step)));
                        draw.BeginFigure(new(left, top), true, true);
                        draw.PolyLineTo([new(right, top), new(right, bottom), new(left, bottom)], false, false);
                    }
            squares.Freeze();
            context.DrawGeometry(Dark, null, squares);
        }

        // Every pixel stays a square when it is larger than one of the screen; smaller ones are mixed.
        var pictures = new DrawingGroup();
        RenderOptions.SetBitmapScalingMode(pictures, frame.Scale * screen >= 1 ? BitmapScalingMode.NearestNeighbor : BitmapScalingMode.HighQuality);
        foreach (var image in (canvas.Layers?.OfType<BitmapSource>() ?? []).Prepend(picture)) pictures.Children.Add(new ImageDrawing(image, art));
        context.DrawDrawing(pictures);

        if (!canvas.ShowGrid || Line == null || frame.Scale < GridFrom) return;
        var thin = 1 / screen;
        for (var column = First(seen.Left - art.Left, 1); column <= columns && X(column) <= seen.Right; column++) context.DrawRectangle(Line, null, new(Math.Min(X(column), art.Right - thin), seen.Top, thin, seen.Height));
        for (var row = First(seen.Top - art.Top, 1); row <= rows && Y(row) <= seen.Bottom; row++) context.DrawRectangle(Line, null, new(seen.Left, Math.Min(Y(row), art.Bottom - thin), seen.Width, thin));

        int First(double from, int step) => Math.Max(0, (int)(from / frame.Scale) / step * step);
    }
#endif
}
