#if WINUI
using System;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.Foundation;
using Windows.System;

namespace Vaporsoft;

/// <summary>
/// A bar between two columns or two rows of a Grid that people drag, or move with the arrow keys. WPF and Avalonia have one of their own; WinUI 3 does not.
/// Give it a column or a row for itself, as wide as the bar. It keeps the least and the largest sizes of its neighbours.
/// </summary>
/// <example><code>
/// &lt;Grid ColumnDefinitions="240,Auto,*"&gt; &lt;vs:GridSplitter Grid.Column="1"/&gt; &lt;/Grid&gt;
/// </code></example>
public sealed partial class GridSplitter : Control
{
    const double Step = 16;

    readonly Pointers _pointers;
    double _before, _after, _from;
    bool _over;

    /// <summary>Defines the <see cref="IsActive"/> property.</summary>
    public static readonly DependencyProperty IsActiveProperty = Kit.State<GridSplitter>(nameof(IsActive));
    /// <summary>Whether the pointer is over it, or it is being moved, or it has the focus of the keyboard.</summary>
    public bool IsActive => (bool)GetValue(IsActiveProperty);

    void Light() => SetValue(IsActiveProperty, _over || _pointers.Button != null || FocusState == FocusState.Keyboard);

    /// <summary>Makes a bar.</summary>
    public GridSplitter()
    {
        DefaultStyleKey = typeof(GridSplitter);
        // The bar moves with the pointer, so the points are the ones of the grid around it.
        _pointers = new(this, () => Parent as UIElement)
        {
            Pressed = (at, button) =>
            {
                if (button != Press.Left || !Start()) return false;
                Focus(FocusState.Pointer);
                _from = Flat ? at.Y : at.X;
                return true;
            },
            Released = _ => Light(),
            Lost = Light,
            Dragged = at => Move((Flat ? at.Y : at.X) - _from),
        };
        PointerEntered += (_, _) => { _over = true; Light(); };
        PointerExited += (_, _) => { _over = false; Light(); };
        GotFocus += (_, _) => Light();
        LostFocus += (_, _) => Light();
        Loaded += (_, _) => ProtectedCursor = InputSystemCursor.Create(Flat ? InputSystemCursorShape.SizeNorthSouth : InputSystemCursorShape.SizeWestEast);
    }

    // Between two rows it lies flat: it has a row of its own, and its grid has no column on both sides.
    bool Flat => Parent is Grid grid && !(Grid.GetColumn(this) is > 0 and var column && column < grid.ColumnDefinitions.Count - 1);

    int At => Flat ? Grid.GetRow(this) : Grid.GetColumn(this);

    bool Start()
    {
        if (Parent is not Grid grid || At < 1 || At + 1 >= (Flat ? grid.RowDefinitions.Count : grid.ColumnDefinitions.Count)) return false;
        (_before, _after) = Flat ? (grid.RowDefinitions[At - 1].ActualHeight, grid.RowDefinitions[At + 1].ActualHeight) : (grid.ColumnDefinitions[At - 1].ActualWidth, grid.ColumnDefinitions[At + 1].ActualWidth);
        return true;
    }

    void Move(double by)
    {
        var grid = (Grid)Parent;
        if (Flat)
        {
            var (a, b) = (grid.RowDefinitions[At - 1], grid.RowDefinitions[At + 1]);
            by = Limit(by, a.MinHeight, a.MaxHeight, b.MinHeight, b.MaxHeight);
            (a.Height, b.Height) = Sizes(a.Height, b.Height, by);
        }
        else
        {
            var (a, b) = (grid.ColumnDefinitions[At - 1], grid.ColumnDefinitions[At + 1]);
            by = Limit(by, a.MinWidth, a.MaxWidth, b.MinWidth, b.MaxWidth);
            (a.Width, b.Width) = Sizes(a.Width, b.Width, by);
        }
    }

    double Limit(double by, double leastA, double mostA, double leastB, double mostB) =>
        Math.Max(Math.Max(leastA - _before, _after - mostB), Math.Min(Math.Min(mostA - _before, _after - leastB), by));

    // A side that takes a share of the room still takes one. Of two shares both change, and with other columns beside them their sum stays.
    (GridLength, GridLength) Sizes(GridLength a, GridLength b, double by)
    {
        var (first, second) = (Math.Max(0, _before + by), Math.Max(0, _after - by));
        if (a.IsStar && b.IsStar && first + second > 0)
        {
            var sum = a.Value + b.Value;
            return (new(sum * first / (first + second), GridUnitType.Star), new(sum * second / (first + second), GridUnitType.Star));
        }
        return (a.IsStar ? a : new(first), b.IsStar ? b : new(second));
    }

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnKeyDown(e);
        var by = e.Key == (Flat ? VirtualKey.Up : VirtualKey.Left) ? -Step : e.Key == (Flat ? VirtualKey.Down : VirtualKey.Right) ? Step : 0;
        if (e.Handled || by == 0 || !Held.Nothing || !Start()) return;
        Move(by);
        e.Handled = true;
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    // A screen reader can move it, by pixels.
    sealed partial class Peer(GridSplitter bar) : FrameworkElementAutomationPeer(bar), ITransformProvider
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Thumb;
        protected override string GetClassNameCore() => nameof(GridSplitter);
        protected override string GetNameCore() => AutomationProperties.GetName(bar) is { Length: > 0 } own ? own : "Split";
        protected override object? GetPatternCore(PatternInterface patternInterface) => patternInterface == PatternInterface.Transform ? this : base.GetPatternCore(patternInterface);
        public bool CanMove => true;
        public bool CanResize => false;
        public bool CanRotate => false;
        public void Move(double x, double y) { if (bar.Start()) bar.Move(bar.Flat ? y : x); }
        public void Resize(double width, double height) => throw new InvalidOperationException();
        public void Rotate(double degrees) => throw new InvalidOperationException();
    }
}
#endif
