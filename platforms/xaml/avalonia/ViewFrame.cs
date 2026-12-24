using System;
using System.Diagnostics;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Threading;

namespace Vaporsoft;

[TemplatePart("PART_View", typeof(Control))]
[TemplatePart("PART_Front", typeof(Button))]
[TemplatePart("PART_Back", typeof(Button))]
[TemplatePart("PART_Side", typeof(Button))]
[TemplatePart("PART_Top", typeof(Button))]
[TemplatePart("PART_Reset", typeof(Button))]
[PseudoClasses(":panning")]
public partial class ViewFrame
{
    const double Step = 15, Notch = 1.1, Nudge = 0.05;

    static double CoerceYaw(AvaloniaObject o, double value) => Vaporsoft.Camera.Around(value);
    static double CoercePitch(AvaloniaObject o, double value) => Vaporsoft.Camera.Above(value);
    static double CoerceZoom(AvaloniaObject o, double value) => o is ViewFrame f && double.IsFinite(value) ? Math.Max(f.MinZoom, Math.Min(f.MaxZoom, value)) : 1;

    readonly Stopwatch _clock = new();
    DispatcherTimer? _turning;
    Control? _view;
    Camera? _home;
    Point? _held;
    bool _moves, _setting;

    /// <summary>The camera changed: draw again. Many changes in one go come as one.</summary>
    public event EventHandler? ViewChanged;

    static ViewFrame()
    {
        FocusableProperty.OverrideDefaultValue<ViewFrame>(true);
        foreach (var p in new AvaloniaProperty[] { YawProperty, PitchProperty, ZoomProperty, OffsetProperty }) p.Changed.AddClassHandler<ViewFrame>((f, _) => f.Changed());
        IsTurningProperty.Changed.AddClassHandler<ViewFrame>((f, _) => f.Watch());
        MinZoomProperty.Changed.AddClassHandler<ViewFrame>((f, _) => f.CoerceValue(ZoomProperty));
        MaxZoomProperty.Changed.AddClassHandler<ViewFrame>((f, _) => f.CoerceValue(ZoomProperty));
    }

    Camera Camera
    {
        get => new(Yaw, Pitch, Zoom, Offset.X, Offset.Y);
        set
        {
            if (value == Camera) return;
            _setting = true;
            SetCurrentValue(YawProperty, value.Yaw);
            SetCurrentValue(PitchProperty, value.Pitch);
            SetCurrentValue(ZoomProperty, value.Zoom);
            SetCurrentValue(OffsetProperty, new(value.X, value.Y));
            _setting = false;
            Changed();
        }
    }

    void Changed() { if (!_setting) ViewChanged?.Invoke(this, EventArgs.Empty); }

    // ---------- views ----------

    /// <summary>Shows the model from the front.</summary>
    public void Front() => Look(0, 0);
    /// <summary>Shows the model from the back.</summary>
    public void Back() => Look(180, 0);
    /// <summary>Shows the right side of the model.</summary>
    public void Side() => Look(90, 0);
    /// <summary>Shows the model from above.</summary>
    public void Top() => Look(0, Vaporsoft.Camera.Steepest);

    void Look(double yaw, double pitch)
    {
        SetCurrentValue(IsTurningProperty, false);
        Camera = Camera with { Yaw = yaw, Pitch = pitch };
    }

    /// <summary>Goes back to the view it started with, and stops the turntable.</summary>
    public void Reset()
    {
        SetCurrentValue(IsTurningProperty, false);
        Camera = _home ?? new(0, 0, 1, 0, 0);
    }

    /// <summary>Makes the model a step larger.</summary>
    public void ZoomIn() => Camera = Camera.Grow(Notch, 0, 0, MinZoom, MaxZoom);
    /// <summary>Makes the model a step smaller.</summary>
    public void ZoomOut() => Camera = Camera.Grow(1 / Notch, 0, 0, MinZoom, MaxZoom);

    // ---------- turntable ----------

    void Watch()
    {
        var wanted = IsTurning && TopLevel.GetTopLevel(this) != null && !Motion.IsReduced;
        if (wanted == (_turning != null)) return;
        if (!wanted) { _turning!.Stop(); _turning = null; return; }
        _clock.Restart();
        _turning = new(TimeSpan.FromMilliseconds(16), DispatcherPriority.Render, (_, _) => Tick());
        _turning.Start();
    }

    // Hidden or held it stands still and looks only twice a second, and then goes on from where it is.
    void Tick()
    {
        var time = _clock.Elapsed;
        _clock.Restart();
        var shows = IsEffectivelyVisible && Bounds is { Width: >= 1, Height: >= 1 } && TopLevel.GetTopLevel(this) is not Window { WindowState: WindowState.Minimized };
        if (_turning != null) _turning.Interval = TimeSpan.FromMilliseconds(shows ? 16 : 500);
        if (Motion.IsReduced) Watch();
        else if (shows && _held == null) Turn(time);
    }

    internal bool Turns => _turning != null;

    internal void Turn(TimeSpan time) => Camera = Camera.Turn(TurnSpeed * Math.Min(1, time.TotalSeconds), 0);

    /// <inheritdoc/>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _home ??= Camera;
        Watch();
    }

    /// <inheritdoc/>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _turning?.Stop();
        _turning = null;
    }

    // ---------- pointer and keys ----------

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _view = e.NameScope.Find<Control>("PART_View");
        void On(string part, Action act) { if (e.NameScope.Find<Button>(part) is { } b) b.Click += (_, _) => act(); }
        On("PART_Front", Front);
        On("PART_Back", Back);
        On("PART_Side", Side);
        On("PART_Top", Top);
        On("PART_Reset", Reset);
        if (_view == null) return;
        _view.PointerPressed += Press;
        _view.PointerMoved += Drag;
        _view.PointerReleased += (_, a) => { if (_held != null) a.Pointer.Capture(null); Let(); };
        _view.PointerCaptureLost += (_, _) => Let();
        _view.PointerWheelChanged += Wheel;
        _view.DoubleTapped += (_, _) => Reset();
    }

    void Press(object? sender, PointerPressedEventArgs e)
    {
        var p = e.GetCurrentPoint(_view).Properties;
        if (_held != null || !(p.IsLeftButtonPressed || p.IsRightButtonPressed || p.IsMiddleButtonPressed)) return;
        Focus(NavigationMethod.Pointer);
        _moves = !p.IsLeftButtonPressed || e.KeyModifiers == KeyModifiers.Shift;
        _held = e.GetPosition(_view);
        PseudoClasses.Set(":panning", _moves);
        e.Pointer.Capture(_view);
        e.PreventGestureRecognition();
        e.Handled = true;
    }

    void Drag(object? sender, PointerEventArgs e)
    {
        if (_held is not { } from) return;
        var at = e.GetPosition(_view);
        _held = at;
        var way = at - from;
        Camera = _moves ? Camera.Move(way.X / Tall, way.Y / Tall) : Camera.Drag(way.X, way.Y);
        e.Handled = true;
    }

    void Let() { _held = null; PseudoClasses.Set(":panning", false); }

    double Tall => Math.Max(1, _view!.Bounds.Height);

    void Wheel(object? sender, PointerWheelEventArgs e)
    {
        if (e.Delta.Y == 0) return;
        var at = e.GetPosition(_view) - new Point(_view!.Bounds.Width / 2, _view.Bounds.Height / 2);
        Camera = Camera.Grow(Math.Pow(Notch, e.Delta.Y), at.X / Tall, at.Y / Tall, MinZoom, MaxZoom);
        e.Handled = true;
    }

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        // Not for the buttons below the view.
        if (e.Handled || e.Source != this || (e.KeyModifiers & ~KeyModifiers.Shift) != 0) return;
        var (x, y) = e.Key switch { Key.Left => (-1, 0), Key.Right => (1, 0), Key.Up => (0, 1), Key.Down => (0, -1), _ => (0, 0) };
        if (x != 0 || y != 0) Camera = e.KeyModifiers == KeyModifiers.Shift ? Camera.Move(x * Nudge, -y * Nudge) : Camera.Turn(x * Step, y * Step);
        else if (e.Key is Key.OemPlus or Key.Add || e.KeySymbol == "+") ZoomIn();
        else if (e.Key is Key.OemMinus or Key.Subtract || e.KeySymbol == "-") ZoomOut();
        else if (e.Key == Key.Home) Reset();
        else return;
        e.Handled = true;
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    // A screen reader says where the model is seen from.
    sealed class Peer(ViewFrame frame) : ContentControlAutomationPeer(frame), IValueProvider
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Image;
        protected override bool IsContentElementCore() => true;
        protected override bool IsControlElementCore() => true;
        public bool IsReadOnly => true;
        public string? Value => $"{frame.Yaw:0}° around, {frame.Pitch:0}° above, {frame.Zoom:P0}";
        public void SetValue(string? value) => throw new InvalidOperationException();
    }
}
