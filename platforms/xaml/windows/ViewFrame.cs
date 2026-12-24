using System;
using System.Diagnostics;
#if WINUI
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Key = Windows.System.VirtualKey;
using KeyEventArgs = Microsoft.UI.Xaml.Input.KeyRoutedEventArgs;
using Vector = Windows.Foundation.Point;
#else
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
#endif

namespace Vaporsoft;

[TemplatePart(Name = "PART_View", Type = typeof(FrameworkElement))]
[TemplatePart(Name = "PART_Front", Type = typeof(ButtonBase))]
[TemplatePart(Name = "PART_Back", Type = typeof(ButtonBase))]
[TemplatePart(Name = "PART_Side", Type = typeof(ButtonBase))]
[TemplatePart(Name = "PART_Top", Type = typeof(ButtonBase))]
[TemplatePart(Name = "PART_Reset", Type = typeof(ButtonBase))]
public partial class ViewFrame
{
    const double Step = 15, Notch = 1.1, Nudge = 0.05;

    readonly Stopwatch _clock = new();
    DispatcherTimer? _turning;
    FrameworkElement? _view;
    Pointers? _pointers;
    Camera? _home;
    Point _at;
    bool _moves, _setting;

    /// <summary>The camera changed: draw again. Many changes in one go come as one.</summary>
    public event EventHandler? ViewChanged;

    partial void Made()
    {
        Loaded += (_, _) => { _home ??= Camera; Watch(); };
        Unloaded += (_, _) => Watch();
    }

    partial void Changed(DependencyPropertyChangedEventArgs e)
    {
        var p = e.Property;
        if (p == IsTurningProperty) Watch();
        else if (_setting) return;
        else if (p == YawProperty || p == PitchProperty || p == ZoomProperty || p == OffsetProperty || p == MinZoomProperty || p == MaxZoomProperty)
        {
            // Values from the app stay within the limits too.
            Set(new(Camera.Around(Yaw), Camera.Above(Pitch), double.IsFinite(Zoom) ? Math.Max(MinZoom, Math.Min(MaxZoom, Zoom)) : 1, Offset.X, Offset.Y));
            if (p != MinZoomProperty && p != MaxZoomProperty) ViewChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    Camera Camera
    {
        get => new(Yaw, Pitch, Zoom, Offset.X, Offset.Y);
        set { if (Set(value)) ViewChanged?.Invoke(this, EventArgs.Empty); }
    }

    bool Set(Camera to)
    {
        if (to == Camera) return false;
        _setting = true;
        Kit.Write(this, YawProperty, to.Yaw);
        Kit.Write(this, PitchProperty, to.Pitch);
        Kit.Write(this, ZoomProperty, to.Zoom);
        Kit.Write(this, OffsetProperty, new Vector(to.X, to.Y));
        _setting = false;
        return true;
    }

    // ---------- views ----------

    /// <summary>Shows the model from the front.</summary>
    public void Front() => Look(0, 0);
    /// <summary>Shows the model from the back.</summary>
    public void Back() => Look(180, 0);
    /// <summary>Shows the right side of the model.</summary>
    public void Side() => Look(90, 0);
    /// <summary>Shows the model from above.</summary>
    public void Top() => Look(0, Camera.Steepest);

    void Look(double yaw, double pitch)
    {
        Kit.Write(this, IsTurningProperty, false);
        Camera = Camera with { Yaw = yaw, Pitch = pitch };
    }

    /// <summary>Goes back to the view it started with, and stops the turntable.</summary>
    public void Reset()
    {
        Kit.Write(this, IsTurningProperty, false);
        Camera = _home ?? new(0, 0, 1, 0, 0);
    }

    /// <summary>Makes the model a step larger.</summary>
    public void ZoomIn() => Camera = Camera.Grow(Notch, 0, 0, MinZoom, MaxZoom);
    /// <summary>Makes the model a step smaller.</summary>
    public void ZoomOut() => Camera = Camera.Grow(1 / Notch, 0, 0, MinZoom, MaxZoom);

    // ---------- turntable ----------

    void Watch()
    {
        var wanted = IsTurning && IsLoaded && !Motion.IsReduced;
        if (wanted == (_turning != null)) return;
        if (!wanted) { _turning!.Stop(); _turning = null; return; }
        _clock.Restart();
        _turning = new() { Interval = TimeSpan.FromMilliseconds(16) };
        _turning.Tick += (_, _) => Tick();
        _turning.Start();
    }

    // Hidden or held it stands still and looks only twice a second, and then goes on from where it is.
    void Tick()
    {
        var time = _clock.Elapsed;
        _clock.Restart();
        var shows = Shows && ActualWidth >= 1 && ActualHeight >= 1;
        if (_turning != null) _turning.Interval = TimeSpan.FromMilliseconds(shows ? 16 : 500);
        if (Motion.IsReduced) Watch();
        else if (shows && _pointers?.Button == null) Camera = Camera.Turn(TurnSpeed * Math.Min(1, time.TotalSeconds), 0);
    }

#if WINUI
    bool Shows => XamlRoot?.IsHostVisible == true;
#else
    bool Shows => IsVisible && Window.GetWindow(this)?.WindowState != WindowState.Minimized;
#endif

    // ---------- pointer and keys ----------

    /// <inheritdoc/>
#if WINUI
    protected
#else
    public
#endif
    override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        void On(string part, Action act) { if (GetTemplateChild(part) is ButtonBase b) b.Click += (_, _) => act(); }
        On("PART_Front", Front);
        On("PART_Back", Back);
        On("PART_Side", Side);
        On("PART_Top", Top);
        On("PART_Reset", Reset);
        _view = GetTemplateChild("PART_View") as FrameworkElement;
#if WINUI
        Tree.Clip(_view);
#endif
        if (_view != null) _pointers = new(_view) { Pressed = Press, Dragged = Drag, Wheel = Wheel, Twice = Reset };
    }

    bool Press(Point at, Press button)
    {
#if WINUI
        Focus(FocusState.Pointer);
#else
        Focus();
#endif
        _moves = button != Vaporsoft.Press.Left || Held.Shift;
        _at = at;
        return true;
    }

    void Drag(Point at)
    {
        var (x, y) = (at.X - _at.X, at.Y - _at.Y);
        _at = at;
        Camera = _moves ? Camera.Move(x / Tall, y / Tall) : Camera.Drag(x, y);
    }

    double Tall => Math.Max(1, _view!.ActualHeight);

    bool Wheel(Point at, double steps)
    {
        if (steps == 0) return false;
        Camera = Camera.Grow(Math.Pow(Notch, steps), (at.X - _view!.ActualWidth / 2) / Tall, (at.Y - _view.ActualHeight / 2) / Tall, MinZoom, MaxZoom);
        return true;
    }

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnKeyDown(e);
        // Not for the buttons below the view.
        if (e.Handled || !ReferenceEquals(e.OriginalSource, this) || Held.Control || Held.Alt || Held.Windows) return;
        var (x, y) = e.Key switch { Key.Left => (-1, 0), Key.Right => (1, 0), Key.Up => (0, 1), Key.Down => (0, -1), _ => (0, 0) };
        if (x != 0 || y != 0) Camera = Held.Shift ? Camera.Move(x * Nudge, -y * Nudge) : Camera.Turn(x * Step, y * Step);
        else if (e.Key is Keys.Plus or Key.Add) ZoomIn();
        else if (e.Key is Keys.Minus or Key.Subtract) ZoomOut();
        else if (e.Key == Key.Home) Reset();
        else return;
        e.Handled = true;
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    // A screen reader says where the model is seen from.
    sealed partial class Peer(ViewFrame frame) : FrameworkElementAutomationPeer(frame), IValueProvider
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Image;
        protected override string GetClassNameCore() => nameof(ViewFrame);
        public bool IsReadOnly => true;
        public string Value => $"{frame.Yaw:0}° around, {frame.Pitch:0}° above, {frame.Zoom:P0}";
        public void SetValue(string value) => throw new InvalidOperationException();
#if WINUI
        protected override object? GetPatternCore(PatternInterface patternInterface) => patternInterface == PatternInterface.Value ? this : base.GetPatternCore(patternInterface);
#else
        public override object? GetPattern(PatternInterface patternInterface) => patternInterface == PatternInterface.Value ? this : base.GetPattern(patternInterface);
#endif
    }
}
