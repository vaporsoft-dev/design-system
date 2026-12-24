using System;
using System.Collections.Generic;
using System.Linq;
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
using ListBase = Microsoft.UI.Xaml.Controls.ListViewBase;
using RowBase = Microsoft.UI.Xaml.Controls.Primitives.SelectorItem;
#else
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using ListBase = System.Windows.Controls.ListBox;
using RowBase = System.Windows.Controls.ListBoxItem;
#endif

namespace Vaporsoft;

/// <summary>Says which row was moved, and where to.</summary>
#if WINUI
public sealed partial class ReorderEventArgs : EventArgs
{
    internal ReorderEventArgs(object? item, object? parent, int from, int to)
#else
public sealed class ReorderEventArgs : RoutedEventArgs
{
    internal ReorderEventArgs(object? item, object? parent, int from, int to) : base(Reorder.MovedEvent)
#endif
    {
        (Item, Parent, From, To) = (item, parent, from, to);
    }

    /// <summary>The item of the row.</summary>
    public object? Item { get; }

    /// <summary>In a tree the item that the row is in, or null at the top. A row stays in it.</summary>
    public object? Parent { get; }

    /// <summary>The index it had.</summary>
    public int From { get; }

    /// <summary>The index it gets, as in <c>ObservableCollection.Move(From, To)</c>.</summary>
    public int To { get; }
}

/// <summary>
/// Lets people drag the rows of a list or a <see cref="Table"/> into another order, or move them with Alt+Up and Alt+Down. In WPF also the ones of a TreeView; the one of WinUI 3 has CanReorderItems of its own.
/// A line shows where the row lands. Esc, or letting go outside the list, cancels. The list isn't changed: move the item when Moved says so.
/// </summary>
/// <remarks>A table that is sorted has its order already, so its rows can't be moved.</remarks>
public static class Reorder
{
    const double Threshold = 4, Edge = 24, Speed = 8;

    static DependencyProperty Of<T>(string name, object? value, PropertyChangedCallback? changed = null) => DependencyProperty.RegisterAttached(name, typeof(T), typeof(Reorder), new PropertyMetadata(value, changed));

    /// <summary>Lets people move the rows of a list. Set it on a list or a Table.</summary>
    public static readonly DependencyProperty IsEnabledProperty = Of<bool>("IsEnabled", false, (d, e) =>
    {
        if (d is not Control list) return;
        (list.GetValue(DragProperty) as Drag)?.Dispose();
        list.SetValue(DragProperty, (bool)e.NewValue ? new Drag(list) : null);
    });

    /// <summary>Whether this row can be moved. Set it on the container of the row.</summary>
    public static readonly DependencyProperty CanMoveProperty = Of<bool>("CanMove", true);

    /// <summary>Makes a part of the row its grip. Rows with a grip are dragged by it alone.</summary>
    public static readonly DependencyProperty IsGripProperty = Of<bool>("IsGrip", false, (d, e) =>
    {
#if !WINUI
        if (d is FrameworkElement grip) grip.Cursor = (bool)e.NewValue ? Cursors.SizeNS : null;
#endif
    });

    static readonly DependencyProperty DragProperty = Of<object>("Drag", null);

    /// <summary>Whether people can move the rows of a list.</summary>
    public static bool GetIsEnabled(DependencyObject list) => (bool)list.GetValue(IsEnabledProperty);
    /// <summary>Sets whether people can move the rows of a list.</summary>
    public static void SetIsEnabled(DependencyObject list, bool value) => list.SetValue(IsEnabledProperty, value);
    /// <summary>Whether a row can be moved.</summary>
    public static bool GetCanMove(DependencyObject row) => (bool)row.GetValue(CanMoveProperty);
    /// <summary>Sets whether a row can be moved.</summary>
    public static void SetCanMove(DependencyObject row, bool value) => row.SetValue(CanMoveProperty, value);
    /// <summary>Whether a part of a row is its grip.</summary>
    public static bool GetIsGrip(DependencyObject part) => (bool)part.GetValue(IsGripProperty);
    /// <summary>Sets whether a part of a row is its grip.</summary>
    public static void SetIsGrip(DependencyObject part, bool value) => part.SetValue(IsGripProperty, value);

#if WINUI
    // WinUI 3 has no routed events of one's own, so a list keeps who follows it.
    static readonly DependencyProperty MovedProperty = Of<object>("Moved", null);

    /// <summary>Follows the moves in a list.</summary>
    public static void AddMovedHandler(DependencyObject list, EventHandler<ReorderEventArgs> handler) => list.SetValue(MovedProperty, (EventHandler<ReorderEventArgs>?)list.GetValue(MovedProperty) + handler);
    /// <summary>Stops following the moves in a list.</summary>
    public static void RemoveMovedHandler(DependencyObject list, EventHandler<ReorderEventArgs> handler) => list.SetValue(MovedProperty, (EventHandler<ReorderEventArgs>?)list.GetValue(MovedProperty) - handler);

    static void Tell(Control list, ReorderEventArgs e) => ((EventHandler<ReorderEventArgs>?)list.GetValue(MovedProperty))?.Invoke(list, e);
#else
    /// <summary>A row was moved to another place.</summary>
    public static readonly RoutedEvent MovedEvent = EventManager.RegisterRoutedEvent("Moved", RoutingStrategy.Bubble, typeof(EventHandler<ReorderEventArgs>), typeof(Reorder));
    /// <summary>Follows the moves in a list.</summary>
    public static void AddMovedHandler(DependencyObject list, EventHandler<ReorderEventArgs> handler) => ((UIElement)list).AddHandler(MovedEvent, handler);
    /// <summary>Stops following the moves in a list.</summary>
    public static void RemoveMovedHandler(DependencyObject list, EventHandler<ReorderEventArgs> handler) => ((UIElement)list).RemoveHandler(MovedEvent, handler);

    static void Tell(Control list, ReorderEventArgs e) => list.RaiseEvent(e);
#endif

    // What one list needs: the row that is held, and the line.
    sealed class Drag : IDisposable
    {
        readonly Control _list;
        readonly Line _line = new();
        readonly DispatcherTimer _scrolling = new() { Interval = TimeSpan.FromMilliseconds(30) };
        ItemsControl? _owner;
        ScrollViewer? _view;
        Point _pressed, _at;
        bool _moving;
        int _from, _to;

        public Drag(Control list)
        {
            _list = list;
            _scrolling.Tick += (_, _) => Scroll();
            AutomationProperties.SetAcceleratorKey(list, "Alt+Up, Alt+Down");
            list.PreviewKeyDown += Keyed;
#if WINUI
            // A row handles the pointer itself, so the list listens to what is handled too.
            _press = new((_, e) => { if (e.GetCurrentPoint(list) is { Properties.IsLeftButtonPressed: true } p) Press(e.OriginalSource, p.Position, e.Pointer.PointerDeviceType == Microsoft.UI.Input.PointerDeviceType.Touch); });
            _move = new((_, e) => { if (_owner != null && Move(e.GetCurrentPoint(list).Position)) { if (!_captured) _captured = list.CapturePointer(e.Pointer); e.Handled = true; } });
            _release = new((_, e) => { if (_owner == null) return; if (_captured) { _captured = false; list.ReleasePointerCapture(e.Pointer); } if (Release(e.GetCurrentPoint(list).Position)) e.Handled = true; });
            _lost = new((_, e) => { if (_captured && ReferenceEquals(e.OriginalSource, list)) End(); });
            list.AddHandler(UIElement.PointerPressedEvent, _press, true);
            list.AddHandler(UIElement.PointerMovedEvent, _move, true);
            list.AddHandler(UIElement.PointerReleasedEvent, _release, true);
            list.AddHandler(UIElement.PointerCaptureLostEvent, _lost, true);
#else
            // Before the list, which keeps a press on a row for itself.
            list.PreviewMouseLeftButtonDown += Pressed;
            list.PreviewMouseMove += Moved;
            list.PreviewMouseLeftButtonUp += Released;
            list.LostMouseCapture += Lost;
#endif
        }

#if WINUI
        readonly PointerEventHandler _press, _move, _release, _lost;
        bool _captured;

        void Unhook()
        {
            _list.RemoveHandler(UIElement.PointerPressedEvent, _press);
            _list.RemoveHandler(UIElement.PointerMovedEvent, _move);
            _list.RemoveHandler(UIElement.PointerReleasedEvent, _release);
            _list.RemoveHandler(UIElement.PointerCaptureLostEvent, _lost);
        }
#else
        void Pressed(object sender, MouseButtonEventArgs e) => Press(e.OriginalSource, e.GetPosition(_list), e.StylusDevice?.TabletDevice.Type == TabletDeviceType.Touch);

        void Moved(object sender, MouseEventArgs e)
        {
            if (_owner == null) return;
            if (e.LeftButton != MouseButtonState.Pressed) { End(); return; }
            var started = _moving;
            if (!Move(e.GetPosition(_list))) return;
            // Only now, since a press that stays where it is selects the row.
            if (!started) _list.CaptureMouse();
            e.Handled = true;
        }

        void Released(object sender, MouseButtonEventArgs e)
        {
            var at = e.GetPosition(_list);
            var moving = _moving;
            if (Release(at)) e.Handled = true;
            if (moving) _list.ReleaseMouseCapture();
        }

        void Lost(object sender, MouseEventArgs e) { if (_moving && e.OriginalSource == _list) End(); }

        void Unhook()
        {
            _list.PreviewMouseLeftButtonDown -= Pressed;
            _list.PreviewMouseMove -= Moved;
            _list.PreviewMouseLeftButtonUp -= Released;
            _list.LostMouseCapture -= Lost;
        }
#endif

        public void Dispose()
        {
            End();
            Unhook();
            _list.PreviewKeyDown -= Keyed;
            _list.ClearValue(AutomationProperties.AcceleratorKeyProperty);
        }

        // ---------- rows ----------

        // The row of this list that an element is in, and not one of a list inside a row.
        Control? RowOf(object? source)
        {
            Control? found = null;
            for (var v = source as DependencyObject; v != null && v != _list; v = Tree.Parent(v))
            {
#if !WINUI
                if (_list is TreeView && v is TreeViewItem node) return node;
#endif
                if (v is RowBase row) found = row;
            }
            return found;
        }

        static ItemsControl? Owner(Control row) => ItemsControl.ItemsControlFromItemContainer(row);

        bool Allowed(Control row) => GetCanMove(row) && _list is not Table { SortColumn: not null } && Owner(row) is { Items.Count: > 1 };

        // The rows that exist, from the first to the last.
        static IEnumerable<Control> Rows(ItemsControl owner) => Tree.Below<Control>(owner).Where(c => (c is RowBase || c is TreeViewItem) && Owner(c) == owner);

#if WINUI
        static int IndexOf(ItemsControl owner, Control row) => owner.IndexFromContainer(row);
        static Control? RowAt(ItemsControl owner, int index) => owner.ContainerFromIndex(index) as Control;
        static double Height(Control row) => row.ActualHeight;
        static double Indent(Control row, UIElement on) => row.TransformToVisual(on).TransformPoint(default).X;
        static bool Shows(Control row) => row.Visibility == Visibility.Visible && row.ActualHeight > 0;
        static Point Place(UIElement of, Point p, UIElement on) => of.TransformToVisual(on).TransformPoint(p);
#else
        static int IndexOf(ItemsControl owner, Control row) => owner.ItemContainerGenerator.IndexFromContainer(row);
        static Control? RowAt(ItemsControl owner, int index) => owner.ItemContainerGenerator.ContainerFromIndex(index) as Control;
        // Without the rows that are inside it.
        static double Height(Control row) => row is TreeViewItem { IsExpanded: true } node && Tree.Below<ItemsPresenter>(node).FirstOrDefault() is { IsVisible: true } inside ? inside.TranslatePoint(default, row).Y : row.ActualHeight;
        // In a tree the line starts where the names of its level start.
        static double Indent(Control row, UIElement on) => row is TreeViewItem && Tree.Below<ContentPresenter>(row).FirstOrDefault() is { } head ? head.TranslatePoint(default, on).X : row.TranslatePoint(default, on).X;
        static bool Shows(Control row) => row.IsVisible;
        static Point Place(UIElement of, Point p, UIElement on) => of.TranslatePoint(p, on);
#endif

        // ---------- the pointer ----------

        void Press(object source, Point at, bool touch)
        {
            End();
            if (!Held.Nothing || RowOf(source) is not { } row || !Allowed(row)) return;
            bool grip = false, own = false;
            for (var v = source as DependencyObject; v != null && v != row; v = Tree.Parent(v))
            {
                grip |= GetIsGrip(v);
                own |= v is ButtonBase or TextBox or RangeBase;
            }
            // A press on a button or a text box in the row is meant for it. A finger without a grip scrolls.
            if (!grip && (own || touch || HasGrip(row))) return;
            // Not the row itself, since a list gives it to another item when it scrolls.
            _owner = Owner(row)!;
            _view = Tree.Above<ScrollViewer>(row);
            (_from, _pressed) = (IndexOf(_owner, row), at);
        }

        static bool HasGrip(Control row) => Tree.Below<FrameworkElement>(row).TakeWhile(v => v is not TreeViewItem).Any(GetIsGrip);

        bool Move(Point at)
        {
            _at = at;
            if (!_moving)
            {
                if (Math.Abs(at.X - _pressed.X) < Threshold && Math.Abs(at.Y - _pressed.Y) < Threshold) return false;
                _moving = true;
                _line.Show(_list);
            }
            Aim();
            if (Way != 0) _scrolling.Start(); else _scrolling.Stop();
            return true;
        }

        bool Release(Point at)
        {
            var (owner, from, to, moving) = (_owner, _from, _to, _moving);
            End();
            if (!moving) return false;
            // Let go outside the list means never mind.
            if (owner is { IsLoaded: true } && at.X >= 0 && at.Y >= 0 && at.X <= _list.ActualWidth && at.Y <= _list.ActualHeight) Report(owner, from, to);
            return true;
        }

        void End()
        {
            _owner = null;
            _view = null;
            _moving = false;
            _scrolling.Stop();
            _line.Hide();
        }

        // Where the row would land, and the line there.
        void Aim()
        {
            var owner = _owner!;
            var rows = Rows(owner).Where(Shows).Select(r => (Index: IndexOf(owner, r), Row: r, Top: Place(r, default, _list).Y)).Where(r => r.Index >= 0).OrderBy(r => r.Index).ToList();
            if (rows.Count == 0) return;
            var gap = Order.Gap(rows.ConvertAll(r => (r.Top, Height(r.Row))), _at.Y);
            var last = rows[^1];
            _to = Order.Landing(_from, gap < rows.Count ? rows[gap].Index : last.Index + 1);
            _line.Place(Indent(last.Row, _list), gap < rows.Count ? rows[gap].Top : last.Top + last.Row.ActualHeight, Place(last.Row, new(last.Row.ActualWidth, 0), _list).X);
        }

        // Near an edge the list scrolls on by itself.
        int Way => _at.Y < Edge ? -1 : _at.Y > _list.ActualHeight - Edge ? 1 : 0;

        void Scroll()
        {
            if (_view is not { } view || Way == 0) { _scrolling.Stop(); return; }
            var before = view.VerticalOffset;
#if WINUI
            view.ChangeView(null, before + Way * Speed, null, true);
#else
            // A list that scrolls by rows counts its offset in rows, and gets one of them at a time.
            _scrolling.Interval = TimeSpan.FromMilliseconds(view.CanContentScroll ? 90 : 30);
            view.ScrollToVerticalOffset(before + Way * (view.CanContentScroll ? 1 : Speed));
#endif
            view.UpdateLayout();
            if (view.VerticalOffset == before) _scrolling.Stop();
            Aim();
        }

        // ---------- keys ----------

        void Keyed(object sender, KeyEventArgs e)
        {
            if (_moving && e.Key == Key.Escape)
            {
                End();
#if !WINUI
                _list.ReleaseMouseCapture();
#endif
                e.Handled = true;
                return;
            }
#if WINUI
            var key = e.Key;
#else
            var key = e.Key == Key.System ? e.SystemKey : e.Key;
#endif
            var by = !Held.Alt || Held.Shift || Held.Control ? 0 : key switch { Key.Up => -1, Key.Down => 1, _ => 0 };
            if (by == 0 || _moving || RowOf(e.OriginalSource) is not { } row) return;
            e.Handled = true;
            if (!Allowed(row) || Owner(row) is not { } owner) return;
            var from = IndexOf(owner, row);
            if (from + by >= 0 && from + by < owner.Items.Count) Report(owner, from, from + by);
        }

        void Report(ItemsControl owner, int from, int to)
        {
            if (from == to || from < 0 || Math.Max(from, to) >= owner.Items.Count) return;
            var item = owner.Items[from] is Table.Slot slot ? slot.Item : owner.Items[from];
#if WINUI
            object? parent = null;
            var focused = RowAt(owner, from) is { FocusState: not FocusState.Unfocused };
#else
            var parent = owner is TreeViewItem above && Owner(above) is { } around ? around.ItemContainerGenerator.ItemFromContainer(above) : null;
            var focused = RowAt(owner, from)?.IsKeyboardFocusWithin == true;
#endif
            var selected = owner is ListBase list && Equals(list.SelectedItem, item);
            Tell(_list, new(item, parent, from, to));
            // A list makes a new row for an item that moved, and forgets that it was selected. After the next layout it is there.
            Tree.Later(_list, () =>
            {
                if (_list is Table || owner.Items.Count <= to || !Equals(owner.Items[to], item)) return;
                if (selected && owner is ListBase now && !Equals(now.SelectedItem, item)) now.SelectedItem = item;
                owner.UpdateLayout();
#if WINUI
                if (focused) RowAt(owner, to)?.Focus(FocusState.Keyboard);
#else
                if (focused) RowAt(owner, to)?.Focus();
#endif
            });
        }
    }

    // The line where the row lands, above the list and out of the way of the pointer.
#if WINUI
    sealed class Line
    {
        readonly Border _line = new() { Height = 2, IsHitTestVisible = false };
        readonly Popup _popup = new() { IsHitTestVisible = false };
        FrameworkElement? _list;

        public void Show(FrameworkElement list)
        {
            _list = list;
            _line.Background = VaporsoftTheme.BrushOf("Carmine", list.ActualTheme);
            (_popup.XamlRoot, _popup.Child) = (list.XamlRoot, _line);
            _popup.IsOpen = true;
        }

        public void Hide() => _popup.IsOpen = false;

        public void Place(double left, double y, double right)
        {
            if (_list == null) return;
            var at = _list.TransformToVisual(null).TransformPoint(new(Math.Max(0, left), Math.Clamp(y - 1, 0, Math.Max(0, _list.ActualHeight - 2))));
            (_popup.HorizontalOffset, _popup.VerticalOffset) = (at.X, at.Y);
            _line.Width = Math.Max(0, Math.Min(right, _list.ActualWidth) - Math.Max(0, left));
        }
    }
#else
    sealed class Line
    {
        Mark? _mark;

        public void Show(UIElement list)
        {
            if (AdornerLayer.GetAdornerLayer(list) is { } layer) layer.Add(_mark = new(list));
        }

        public void Hide()
        {
            if (_mark == null) return;
            (VisualTreeHelper.GetParent(_mark) as AdornerLayer)?.Remove(_mark);
            _mark = null;
        }

        public void Place(double left, double y, double right) => _mark?.Place(new(left, Math.Max(0, y - 1), Math.Max(0, right - left), 2));

        sealed class Mark : Adorner
        {
            Rect _at;

            public Mark(UIElement list) : base(list) => (IsHitTestVisible, IsClipEnabled) = (false, true);

            public void Place(Rect at)
            {
                _at = at;
                InvalidateVisual();
            }

            protected override void OnRender(DrawingContext drawingContext) => drawingContext.DrawRectangle(TryFindResource("Vs.Brush.Carmine") as Brush, null, Rect.Intersect(_at, new(AdornedElement.RenderSize)));
        }
    }
#endif
}
