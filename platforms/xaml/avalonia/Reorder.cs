using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Vaporsoft;

/// <summary>Says which row was moved, and where to.</summary>
public sealed class ReorderEventArgs : RoutedEventArgs
{
    internal ReorderEventArgs(object source, object? item, object? parent, int from, int to) : base(Reorder.MovedEvent, source) => (Item, Parent, From, To) = (item, parent, from, to);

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
/// Lets people drag the rows of a ListBox, a TreeView or a <see cref="Table"/> into another order, or move them with Alt+Up and Alt+Down.
/// A line shows where the row lands. Esc, or letting go outside the list, cancels. The list isn't changed: move the item when <see cref="MovedEvent"/> says so.
/// </summary>
/// <remarks>A table that is sorted has its order already, so its rows can't be moved.</remarks>
/// <example><code>
/// &lt;ListBox ItemsSource="{Binding Layers}" vs:Reorder.IsEnabled="True" vs:Reorder.Moved="MoveLayer"/&gt;
/// </code></example>
public static class Reorder
{
    const double Threshold = 4, Edge = 24, Speed = 8;

    /// <summary>Lets people move the rows of a list. Set it on a ListBox, a TreeView or a Table.</summary>
    public static readonly AttachedProperty<bool> IsEnabledProperty = AvaloniaProperty.RegisterAttached<Control, bool>("IsEnabled", typeof(Reorder));

    /// <summary>Whether this row can be moved. Set it on a ListBoxItem or a TreeViewItem.</summary>
    public static readonly AttachedProperty<bool> CanMoveProperty = AvaloniaProperty.RegisterAttached<Control, bool>("CanMove", typeof(Reorder), true);

    /// <summary>Makes a part of the row its grip. Rows with a grip are dragged by it alone.</summary>
    public static readonly AttachedProperty<bool> IsGripProperty = AvaloniaProperty.RegisterAttached<Control, bool>("IsGrip", typeof(Reorder));

    /// <summary>A row was moved to another place.</summary>
    public static readonly RoutedEvent<ReorderEventArgs> MovedEvent = RoutedEvent.Register<ReorderEventArgs>("Moved", RoutingStrategies.Bubble, typeof(Reorder));

    static readonly AttachedProperty<Drag?> DragProperty = AvaloniaProperty.RegisterAttached<Control, Drag?>("Drag", typeof(Reorder));

    static Reorder()
    {
        IsEnabledProperty.Changed.AddClassHandler<Control>((list, e) =>
        {
            list.GetValue(DragProperty)?.Dispose();
            list.SetValue(DragProperty, e.GetNewValue<bool>() ? new Drag(list) : null);
        });
        IsGripProperty.Changed.AddClassHandler<Control>((grip, e) => grip.Cursor = e.GetNewValue<bool>() ? new Cursor(StandardCursorType.SizeNorthSouth) : null);
    }

    /// <summary>Whether people can move the rows of a list.</summary>
    public static bool GetIsEnabled(Control list) => list.GetValue(IsEnabledProperty);
    /// <summary>Sets whether people can move the rows of a list.</summary>
    public static void SetIsEnabled(Control list, bool value) => list.SetValue(IsEnabledProperty, value);
    /// <summary>Whether a row can be moved.</summary>
    public static bool GetCanMove(Control row) => row.GetValue(CanMoveProperty);
    /// <summary>Sets whether a row can be moved.</summary>
    public static void SetCanMove(Control row, bool value) => row.SetValue(CanMoveProperty, value);
    /// <summary>Whether a part of a row is its grip.</summary>
    public static bool GetIsGrip(Control part) => part.GetValue(IsGripProperty);
    /// <summary>Sets whether a part of a row is its grip.</summary>
    public static void SetIsGrip(Control part, bool value) => part.SetValue(IsGripProperty, value);
    /// <summary>Follows the moves in a list.</summary>
    public static void AddMovedHandler(Interactive list, EventHandler<ReorderEventArgs> handler) => list.AddHandler(MovedEvent, handler);
    /// <summary>Stops following the moves in a list.</summary>
    public static void RemoveMovedHandler(Interactive list, EventHandler<ReorderEventArgs> handler) => list.RemoveHandler(MovedEvent, handler);

    // What one list needs: the row that is held, and the line.
    sealed class Drag : IDisposable
    {
        readonly Control _list;
        readonly Line _line = new();
        readonly DispatcherTimer _scrolling;
        ItemsControl? _owner;
        ScrollViewer? _view;
        Point _pressed, _at;
        bool _moving;
        int _from, _to;
        TopLevel? _top;

        public Drag(Control list)
        {
            _list = list;
            _scrolling = new(TimeSpan.FromMilliseconds(30), DispatcherPriority.Input, (_, _) => Scroll());
            _scrolling.Stop();
            // Before the list, which keeps a press on a row for itself.
            list.AddHandler(InputElement.PointerPressedEvent, Press, RoutingStrategies.Tunnel);
            list.AddHandler(InputElement.PointerMovedEvent, Move, RoutingStrategies.Tunnel);
            list.AddHandler(InputElement.PointerReleasedEvent, Release, RoutingStrategies.Tunnel);
            list.AddHandler(InputElement.PointerCaptureLostEvent, Lost);
            list.AddHandler(InputElement.KeyDownEvent, Keys, RoutingStrategies.Tunnel);
            AutomationProperties.SetAcceleratorKey(list, "Alt+Up, Alt+Down");
        }

        public void Dispose()
        {
            End();
            _list.RemoveHandler(InputElement.PointerPressedEvent, Press);
            _list.RemoveHandler(InputElement.PointerMovedEvent, Move);
            _list.RemoveHandler(InputElement.PointerReleasedEvent, Release);
            _list.RemoveHandler(InputElement.PointerCaptureLostEvent, Lost);
            _list.RemoveHandler(InputElement.KeyDownEvent, Keys);
            _list.ClearValue(AutomationProperties.AcceleratorKeyProperty);
        }

        // ---------- rows ----------

        // The row of this list that a control is in, and not one of a list inside a row.
        Control? RowOf(object? source)
        {
            Control? found = null;
            for (var v = source as Visual; v != null && v != _list; v = v.GetVisualParent())
            {
                if (_list is TreeView && v is TreeViewItem node) return node;
                if (v is ListBoxItem or TableRow) found = (Control)v;
            }
            return found;
        }

        static ItemsControl? Owner(Control row) => ItemsControl.ItemsControlFromItemContainer(row);

        bool Allowed(Control row) => GetCanMove(row) && _list is not Table { SortColumn: not null } && Owner(row) is { ItemCount: > 1 };

        // Without the rows that are inside it.
        static double Height(Control row) => row is TreeViewItem { IsExpanded: true, Presenter: { } inside } && inside.TranslatePoint(default, row) is { } end ? end.Y : row.Bounds.Height;

        static bool HasGrip(Control row) => row.GetVisualDescendants().TakeWhile(v => v is not TreeViewItem).Any(v => v is Control c && GetIsGrip(c));

        // ---------- pointer ----------

        void Press(object? sender, PointerPressedEventArgs e)
        {
            End();
            if (!e.GetCurrentPoint(_list).Properties.IsLeftButtonPressed || e.KeyModifiers != KeyModifiers.None) return;
            if (RowOf(e.Source) is not { } row || !Allowed(row)) return;
            var parts = ((Visual)e.Source!).GetSelfAndVisualAncestors().TakeWhile(v => v != row).OfType<Control>().ToArray();
            var grip = parts.Any(GetIsGrip);
            // A press on a button or a text box in the row is meant for it. A finger without a grip scrolls.
            if (!grip && (parts.Any(p => p is Button or TextBox or Slider) || e.Pointer.Type == PointerType.Touch || HasGrip(row))) return;
            if (grip) e.PreventGestureRecognition();
            // Not the row itself, since a list gives it to another item when it scrolls.
            _owner = Owner(row)!;
            _view = row.FindAncestorOfType<ScrollViewer>();
            (_from, _pressed) = (_owner.IndexFromContainer(row), e.GetPosition(_list));
        }

        void Move(object? sender, PointerEventArgs e)
        {
            if (_owner == null) return;
            _at = e.GetPosition(_list);
            if (!_moving)
            {
                var way = _at - _pressed;
                if (Math.Abs(way.X) < Threshold && Math.Abs(way.Y) < Threshold) return;
                _moving = true;
                // Only now, since a press that stays where it is selects the row.
                e.Pointer.Capture(_list);
                _top = TopLevel.GetTopLevel(_list);
                _top?.AddHandler(InputElement.KeyDownEvent, Escape, RoutingStrategies.Tunnel);
                _line.Show(_list);
            }
            Aim();
            _scrolling.IsEnabled = Way != 0;
            e.Handled = true;
        }

        void Release(object? sender, PointerReleasedEventArgs e)
        {
            var (owner, from, to, moving) = (_owner, _from, _to, _moving);
            // Let go outside the list means never mind.
            var inside = new Rect(_list.Bounds.Size).Contains(e.GetPosition(_list));
            End();
            if (!moving) return;
            e.Pointer.Capture(null);
            e.Handled = true;
            if (inside && owner is not null && owner.IsAttachedToVisualTree()) Report(owner, from, to);
        }

        void Lost(object? sender, PointerCaptureLostEventArgs e) { if (_moving) End(); }

        void Escape(object? sender, KeyEventArgs e)
        {
            if (e.Key != Key.Escape) return;
            End();
            e.Handled = true;
        }

        void End()
        {
            _owner = null;
            _view = null;
            _moving = false;
            _scrolling.Stop();
            _top?.RemoveHandler(InputElement.KeyDownEvent, Escape);
            _top = null;
            _line.Hide();
        }

        // Where the row would land, and the line there.
        void Aim()
        {
            var owner = _owner!;
            var rows = new List<(int Index, Control Row, double Top)>();
            foreach (var row in owner.GetRealizedContainers())
                if (row.IsVisible && row.TranslatePoint(default, _list) is { } top) rows.Add((owner.IndexFromContainer(row), row, top.Y));
            if (rows.Count == 0) return;
            rows.Sort((a, b) => a.Index.CompareTo(b.Index));
            var gap = Order.Gap(rows.ConvertAll(r => (r.Top, Height(r.Row))), _at.Y);
            var last = rows[^1];
            _to = Order.Landing(_from, gap < rows.Count ? rows[gap].Index : last.Index + 1);
            // In a tree the line starts where the names of its level start.
            var left = last.Row is TreeViewItem { HeaderPresenter: { } head } ? head.TranslatePoint(default, _list)?.X ?? 0 : last.Row.TranslatePoint(default, _list)!.Value.X;
            _line.Place(left, gap < rows.Count ? rows[gap].Top : last.Top + last.Row.Bounds.Height, last.Row.TranslatePoint(new(last.Row.Bounds.Width, 0), _list)!.Value.X);
        }

        // Near an edge the list scrolls on by itself.
        int Way => _at.Y < Edge ? -1 : _at.Y > _list.Bounds.Height - Edge ? 1 : 0;

        void Scroll()
        {
            if (_view is not { } view || Way == 0) { _scrolling.Stop(); return; }
            var y = Math.Clamp(view.Offset.Y + Way * Speed, 0, Math.Max(0, view.Extent.Height - view.Viewport.Height));
            if (y == view.Offset.Y) { _scrolling.Stop(); return; }
            view.Offset = view.Offset.WithY(y);
            view.UpdateLayout();
            Aim();
        }

        // ---------- keys ----------

        void Keys(object? sender, KeyEventArgs e)
        {
            var by = e.KeyModifiers != KeyModifiers.Alt ? 0 : e.Key switch { Key.Up => -1, Key.Down => 1, _ => 0 };
            if (by == 0 || _moving || RowOf(e.Source) is not { } row) return;
            e.Handled = true;
            if (!Allowed(row) || Owner(row) is not { } owner) return;
            var from = owner.IndexFromContainer(row);
            if (from + by >= 0 && from + by < owner.ItemCount) Report(owner, from, from + by);
        }

        void Report(ItemsControl owner, int from, int to)
        {
            if (from == to || from < 0 || Math.Max(from, to) >= owner.ItemCount) return;
            var item = owner.Items[from] is Table.Slot slot ? slot.Item : owner.Items[from];
            var parent = owner is TreeViewItem above && Owner(above) is { } around ? around.ItemFromContainer(above) : null;
            var (selected, focused) = (Selected == item, owner.ContainerFromIndex(from)?.IsKeyboardFocusWithin == true);
            _list.RaiseEvent(new ReorderEventArgs(_list, item, parent, from, to));
            // A list makes a new row for an item that moved, and forgets that it was selected. After the next layout it is there.
            Dispatcher.UIThread.Post(() =>
            {
                if (_list is Table || owner.ItemCount <= to) return;
                if (!Equals(owner.Items[to], item)) return;
                if (selected && Selected != item) Selected = item;
                if (focused && owner.ContainerFromIndex(to) is { IsKeyboardFocusWithin: false } now) now.Focus(NavigationMethod.Directional);
            }, DispatcherPriority.Loaded);
        }

        object? Selected
        {
            get => _list switch { TreeView t => t.SelectedItem, SelectingItemsControl s => s.SelectedItem, Table t => t.SelectedItem, _ => null };
            set { if (_list is TreeView t) t.SelectedItem = value; else if (_list is SelectingItemsControl s) s.SelectedItem = value; }
        }
    }

    // The line where the row lands, above the list and out of the way of the pointer.
    sealed class Line : Border
    {
        public Line()
        {
            Height = 2;
            IsHitTestVisible = false;
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left;
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top;
            this[!BackgroundProperty] = new Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension("Vs.Brush.Carmine");
        }

        public void Show(Control list)
        {
            if (AdornerLayer.GetAdornerLayer(list) is not { } layer) return;
            AdornerLayer.SetAdornedElement(this, list);
            AdornerLayer.SetIsClipEnabled(this, true);
            layer.Children.Add(this);
        }

        public void Hide() => (Parent as AdornerLayer)?.Children.Remove(this);

        public void Place(double left, double y, double right)
        {
            Width = Math.Max(0, right - left);
            Margin = new(left, Math.Max(0, y - 1), 0, 0);
        }
    }
}
