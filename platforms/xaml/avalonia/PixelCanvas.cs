using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Media.Immutable;

namespace Vaporsoft;

/// <summary>A stroke on a PixelCanvas.</summary>
/// <param name="x">The column.</param>
/// <param name="y">The row.</param>
/// <param name="button">The mouse button that draws.</param>
/// <param name="keys">The keys that are held.</param>
public sealed class PixelStrokeEventArgs(int x, int y, MouseButton button, KeyModifiers keys) : EventArgs
{
    /// <summary>The column of the picture. Always inside it, also when the pointer has left it.</summary>
    public int X { get; } = x;
    /// <summary>The row of the picture. Always inside it, also when the pointer has left it.</summary>
    public int Y { get; } = y;
    /// <summary>The mouse button that draws. The left one for a pen and a finger.</summary>
    public MouseButton Button { get; } = button;
    /// <summary>The keys that are held, such as Shift for a straight line.</summary>
    public KeyModifiers KeyModifiers { get; } = keys;
}

[TemplatePart("PART_Surface", typeof(PixelSurface))]
[PseudoClasses(":panning")]
public partial class PixelCanvas
{
    PixelSurface? _surface;
    PixelSize _size;
    PixelFrame? _frame;
    PixelPoint? _hovered;
    // What the pressed button does: draws with a stroke at this pixel, or pans from this point.
    (PixelPoint At, MouseButton Button, IPointer Pointer)? _stroke;
    (Point From, Vector Pan, IPointer Pointer)? _pan;

    /// <summary>Defines the <see cref="Frame"/> property.</summary>
    public static readonly DirectProperty<PixelCanvas, PixelFrame?> FrameProperty = AvaloniaProperty.RegisterDirect<PixelCanvas, PixelFrame?>(nameof(Frame), o => o.Frame);
    /// <summary>Defines the <see cref="Hovered"/> property.</summary>
    public static readonly DirectProperty<PixelCanvas, PixelPoint?> HoveredProperty = AvaloniaProperty.RegisterDirect<PixelCanvas, PixelPoint?>(nameof(Hovered), o => o.Hovered);

    static PixelCanvas() => FocusableProperty.OverrideDefaultValue<PixelCanvas>(true);

    static double KeepZoom(AvaloniaObject o, double v) => double.IsFinite(v) ? Math.Clamp(v, 1, Math.Max(1, ((PixelCanvas)o).MaxZoom)) : 1;

    /// <summary>Where the picture is now, for what an Overlay draws. null without a picture.</summary>
    public PixelFrame? Frame { get => _frame; private set => SetAndRaise(FrameProperty, ref _frame, value); }
    /// <summary>The pixel under the pointer, for a status bar. null beside the picture.</summary>
    public PixelPoint? Hovered { get => _hovered; private set => SetAndRaise(HoveredProperty, ref _hovered, value); }

    /// <summary>A button was pressed on the picture that PanWith leaves for drawing.</summary>
    public event EventHandler<PixelStrokeEventArgs>? StrokeStarted;
    /// <summary>The stroke came to another pixel. A fast one skips some, so draw a line from the last one.</summary>
    public event EventHandler<PixelStrokeEventArgs>? StrokeMoved;
    /// <summary>The button was let go: keep what was drawn.</summary>
    public event EventHandler<PixelStrokeEventArgs>? StrokeEnded;
    /// <summary>Esc was pressed or the pointer was lost: take back what was drawn.</summary>
    public event EventHandler? StrokeCancelled;

    /// <summary>Shows what the app has drawn into the bitmaps.</summary>
    public void Refresh() => _surface?.InvalidateVisual();

    /// <summary>Shows the whole picture.</summary>
    public void Fit()
    {
        SetCurrentValue(ZoomProperty, 1);
        SetCurrentValue(PanProperty, default);
    }

    /// <summary>Zooms in on the middle.</summary>
    public void ZoomIn() => ZoomBy(PixelFrame.Step, Middle);
    /// <summary>Zooms out from the middle.</summary>
    public void ZoomOut() => ZoomBy(1 / PixelFrame.Step, Middle);

    Size Room => _surface?.Bounds.Size ?? default;
    Point Middle => new(Room.Width / 2, Room.Height / 2);

    /// <summary>Zooms and keeps a point of the canvas in its place.</summary>
    /// <param name="factor">2 for twice as large.</param>
    /// <param name="at">A point on the canvas.</param>
    public void ZoomBy(double factor, Point at)
    {
        if (Frame is not { } f) return;
        var before = Zoom;
        // A value beside a whole step, from the wheel of a touchpad, still ends at exactly 1.
        SetCurrentValue(ZoomProperty, before * factor is < 1.001 ? 1 : before * factor);
        if (Zoom == before) return;
        var (x, y) = f.PanFor(Zoom / before, _size.Width, _size.Height, Room.Width, Room.Height, at.X, at.Y);
        Move(new(x, y));
    }

    bool Move(Vector pan)
    {
        var (x, y) = PixelFrame.Limit(_size.Width, _size.Height, Room.Width, Room.Height, Zoom, pan.X, pan.Y);
        var before = Pan;
        SetCurrentValue(PanProperty, new Vector(x, y));
        return Pan != before;
    }

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnApplyTemplate(e);
        _surface = e.NameScope.Find<PixelSurface>("PART_Surface");
        if (_surface == null) return;
        _surface.Canvas = this;
        _surface.SizeChanged += (_, _) => { Move(Pan); Place(); };
        Place();
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);
        base.OnPropertyChanged(change);
        var p = change.Property;
        if (p == SourceProperty)
        {
            var size = Source?.PixelSize ?? default;
            var same = size == _size;
            _size = size;
            if (!same) { Cancel(); Move(Pan); }
            Place();
        }
        else if (p == MaxZoomProperty) CoerceValue(ZoomProperty);
        else if (p == ZoomProperty) { Move(Pan); Place(); }
        else if (p == PanProperty) Place();
        else if (p == LayersProperty || p == ShowGridProperty || p == BackdropProperty || p == CheckerSizeProperty) Refresh();
    }

    void Place()
    {
        Frame = PixelFrame.Of(_size.Width, _size.Height, Room.Width, Room.Height, Zoom, Pan.X, Pan.Y);
        Refresh();
    }

    // The pixel under a point: where it is, or the nearest one of the picture.
    PixelPoint? At(Point p, bool nearest)
    {
        if (Frame is not { } f) return null;
        var (x, y) = f.PixelAt(p.X, p.Y);
        if (nearest) return new(Math.Clamp(x, 0, _size.Width - 1), Math.Clamp(y, 0, _size.Height - 1));
        return x >= 0 && y >= 0 && x < _size.Width && y < _size.Height ? new(x, y) : null;
    }

    bool Pans(MouseButton b) => b == MouseButton.Middle || (b == MouseButton.Right && PanWith != CanvasPan.Middle) || (b == MouseButton.Left && PanWith == CanvasPan.Any);

    /// <inheritdoc/>
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnPointerPressed(e);
        if (e.Handled || _surface == null) return;
        Focus();
        if (_stroke != null || _pan != null) return;
        var point = e.GetCurrentPoint(_surface);
        var button = point.Properties.PointerUpdateKind.GetMouseButton();
        if (Pans(button)) { _pan = (point.Position, Pan, e.Pointer); PseudoClasses.Set(":panning", true); }
        else if (button is MouseButton.Left or MouseButton.Right && At(point.Position, false) is { } at)
        {
            _stroke = (at, button, e.Pointer);
            StrokeStarted?.Invoke(this, new(at.X, at.Y, button, e.KeyModifiers));
        }
        else return;
        e.Pointer.Capture(this);
        e.Handled = true;
    }

    /// <inheritdoc/>
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnPointerMoved(e);
        if (_surface == null) return;
        var point = e.GetPosition(_surface);
        if (_pan is { } pan && pan.Pointer == e.Pointer) Move(pan.Pan + (point - pan.From));
        else if (_stroke is { } stroke && stroke.Pointer == e.Pointer)
            // Every place between two frames counts for a stroke.
            foreach (var between in e.GetIntermediatePoints(_surface))
            {
                if (_stroke == null || At(between.Position, true) is not { } at || at == _stroke.Value.At) continue;
                _stroke = (at, stroke.Button, stroke.Pointer);
                StrokeMoved?.Invoke(this, new(at.X, at.Y, stroke.Button, e.KeyModifiers));
            }
        Hovered = At(point, false);
    }

    /// <inheritdoc/>
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnPointerReleased(e);
        if (_stroke is { } stroke && stroke.Pointer == e.Pointer && e.InitialPressMouseButton == stroke.Button)
        {
            _stroke = null;
            StrokeEnded?.Invoke(this, new(stroke.At.X, stroke.At.Y, stroke.Button, e.KeyModifiers));
        }
        if (_stroke == null) { Still(); e.Pointer.Capture(null); }
    }

    /// <inheritdoc/>
    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        Still();
        Cancel();
    }

    /// <inheritdoc/>
    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        Hovered = null;
    }

    /// <inheritdoc/>
    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnPointerWheelChanged(e);
        if (e.Handled || Frame == null || e.Delta.Y == 0) return;
        ZoomBy(Math.Pow(PixelFrame.Step, e.Delta.Y), e.GetPosition(_surface));
        // Also at the end of the zoom, so that the page does not start to scroll.
        e.Handled = true;
    }

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnKeyDown(e);
        if (e.Handled || Frame == null) return;
        if (e.Key == Key.Escape) { if (_stroke == null) return; Cancel(); }
        else if (e.KeyModifiers is not (KeyModifiers.None or KeyModifiers.Shift)) return;
        else if (e.Key is Key.Add or Key.OemPlus) ZoomIn();
        else if (e.Key is Key.Subtract or Key.OemMinus) ZoomOut();
        else if (e.Key is Key.D0 or Key.NumPad0) Fit();
        else if (e.Key is Key.Left or Key.Right or Key.Up or Key.Down)
        {
            var by = e.Key switch { Key.Left => new Vector(1, 0), Key.Right => new(-1, 0), Key.Up => new(0, 1), _ => new Vector(0, -1) };
            if (!Move(Pan + by * PixelFrame.PanStep)) return;
        }
        else return;
        e.Handled = true;
    }

    void Still()
    {
        _pan = null;
        PseudoClasses.Set(":panning", false);
    }

    void Cancel()
    {
        if (_stroke == null) return;
        _stroke = null;
        StrokeCancelled?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    sealed class Peer(PixelCanvas owner) : ControlAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Image;
    }
}

/// <summary>Draws the backdrop, the pictures and the grid of a PixelCanvas.</summary>
public sealed class PixelSurface : Control
{
    /// <summary>Defines the <see cref="Light"/> property.</summary>
    public static readonly StyledProperty<IBrush?> LightProperty = AvaloniaProperty.Register<PixelSurface, IBrush?>(nameof(Light));
    /// <summary>Defines the <see cref="Dark"/> property.</summary>
    public static readonly StyledProperty<IBrush?> DarkProperty = AvaloniaProperty.Register<PixelSurface, IBrush?>(nameof(Dark));
    /// <summary>Defines the <see cref="Line"/> property.</summary>
    public static readonly StyledProperty<IBrush?> LineProperty = AvaloniaProperty.Register<PixelSurface, IBrush?>(nameof(Line));
    /// <summary>One colour of the checkerboard.</summary>
    public IBrush? Light { get => GetValue(LightProperty); set => SetValue(LightProperty, value); }
    /// <summary>The other colour of the checkerboard.</summary>
    public IBrush? Dark { get => GetValue(DarkProperty); set => SetValue(DarkProperty, value); }
    /// <summary>The colour of the grid.</summary>
    public IBrush? Line { get => GetValue(LineProperty); set => SetValue(LineProperty, value); }

    // The smallest pixel that still has room for a line beside it.
    const double GridFrom = 6;
    static readonly IBrush White = new ImmutableSolidColorBrush(Colors.White), Black = new ImmutableSolidColorBrush(Color.Parse("#050608"));

    static PixelSurface()
    {
        AffectsRender<PixelSurface>(LightProperty, DarkProperty, LineProperty);
        ClipToBoundsProperty.OverrideDefaultValue<PixelSurface>(true);
    }

    internal PixelCanvas? Canvas { get; set; }

    /// <inheritdoc/>
    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        // The whole surface takes the pointer, not only the picture.
        context.FillRectangle(Brushes.Transparent, new(Bounds.Size));
        if (Canvas is not { Source: { } picture, Frame: { } frame } canvas) return;
        // Edges on whole pixels of the screen, or they would be soft.
        var screen = TopLevel.GetTopLevel(this)?.RenderScaling ?? 1;
        double Snap(double v) => Math.Round(v * screen) / screen;
        var (columns, rows) = (picture.PixelSize.Width, picture.PixelSize.Height);
        double X(int column) => Snap(frame.Left + column * frame.Scale);
        double Y(int row) => Snap(frame.Top + row * frame.Scale);
        var art = new Rect(new Point(X(0), Y(0)), new Point(X(columns), Y(rows)));
        var seen = art.Intersect(new(Bounds.Size));
        if (seen.Width <= 0 || seen.Height <= 0) return;

        if (canvas.Backdrop is CanvasBackdrop.Light or CanvasBackdrop.Dark) context.FillRectangle(canvas.Backdrop == CanvasBackdrop.Light ? White : Black, seen);
        else if (canvas.Backdrop == CanvasBackdrop.Checker && Light != null && Dark != null)
        {
            context.FillRectangle(Light, seen);
            var step = frame.Checker(canvas.CheckerSize);
            var squares = new StreamGeometry();
            using (var draw = squares.Open())
                for (var row = First(seen.Top - art.Top, step); row < rows && Y(row) < seen.Bottom; row += step)
                    for (var column = First(seen.Left - art.Left, step); column < columns && X(column) < seen.Right; column += step)
                    {
                        if ((column / step + row / step) % 2 != 0) continue;
                        var (left, top, right, bottom) = (X(column), Y(row), X(Math.Min(columns, column + step)), Y(Math.Min(rows, row + step)));
                        draw.BeginFigure(new(left, top), true);
                        draw.LineTo(new(right, top));
                        draw.LineTo(new(right, bottom));
                        draw.LineTo(new(left, bottom));
                        draw.EndFigure(true);
                    }
            context.DrawGeometry(Dark, null, squares);
        }

        // Every pixel stays a square when it is larger than one of the screen; smaller ones are mixed.
        using (context.PushRenderOptions(new() { BitmapInterpolationMode = frame.Scale * screen >= 1 ? BitmapInterpolationMode.None : BitmapInterpolationMode.MediumQuality }))
            foreach (var image in (canvas.Layers?.OfType<Bitmap>() ?? []).Prepend(picture))
                context.DrawImage(image, new(image.PixelSize.ToSize(1)), art);

        if (!canvas.ShowGrid || Line == null || frame.Scale < GridFrom) return;
        var thin = 1 / screen;
        for (var column = First(seen.Left - art.Left, 1); column <= columns && X(column) <= seen.Right; column++) context.FillRectangle(Line, new(Math.Min(X(column), art.Right - thin), seen.Top, thin, seen.Height));
        for (var row = First(seen.Top - art.Top, 1); row <= rows && Y(row) <= seen.Bottom; row++) context.FillRectangle(Line, new(seen.Left, Math.Min(Y(row), art.Bottom - thin), seen.Width, thin));

        int First(double from, int step) => Math.Max(0, (int)(from / frame.Scale) / step * step);
    }
}
