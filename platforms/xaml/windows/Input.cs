using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
#if WINUI
using System.Linq;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml;
using Windows.Foundation;
using Windows.System;
using Windows.UI.Core;
#else
using System.Windows;
using System.Windows.Automation;
using System.Windows.Input;
using System.Windows.Media;
#endif

namespace Vaporsoft;

/// <summary>A button of the mouse. A pen and a finger are the left one.</summary>
enum Press
{
    Left,
    Middle,
    Right,
}

/// <summary>The keys that change what another key or the pointer does.</summary>
static class Held
{
#if WINUI
    public static bool Shift => Down(VirtualKey.Shift);
    public static bool Control => Down(VirtualKey.Control);
    public static bool Alt => Down(VirtualKey.Menu);
    public static bool Windows => Down(VirtualKey.LeftWindows) || Down(VirtualKey.RightWindows);
    static bool Down(VirtualKey key) => InputKeyboardSource.GetKeyStateForCurrentThread(key).HasFlag(CoreVirtualKeyStates.Down);
#else
    public static bool Shift => Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);
    public static bool Control => Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
    public static bool Alt => Keyboard.Modifiers.HasFlag(ModifierKeys.Alt);
    public static bool Windows => Keyboard.Modifiers.HasFlag(ModifierKeys.Windows);
#endif
    public static bool Nothing => !Shift && !Control && !Alt && !Windows;
}

/// <summary>Finds what stands around an element.</summary>
static class Tree
{
    /// <summary>The nearest element of a kind: this one, or one that holds it.</summary>
    public static T? Above<T>(object? from) where T : DependencyObject
    {
        for (var at = from as DependencyObject; at != null; at = Parent(at)) if (at is T found) return found;
        return null;
    }

    /// <summary>Names an element for a screen reader by its title and what stands below it.</summary>
    public static void Say(DependencyObject element, string? title, string? more) => AutomationProperties.SetName(element, string.IsNullOrEmpty(more) ? title ?? "" : $"{title}, {more}");

#if WINUI
    /// <summary>Hides what lies outside an element. In WPF that is ClipToBounds.</summary>
    public static void Clip(FrameworkElement? element)
    {
        if (element != null) element.SizeChanged += (_, e) => element.Clip = new() { Rect = new(new(), e.NewSize) };
    }
#endif

    /// <summary>Whether an element is in another one, or is it.</summary>
    public static bool IsIn(object? what, DependencyObject around)
    {
        for (var at = what as DependencyObject; at != null; at = Parent(at)) if (ReferenceEquals(at, around)) return true;
        return false;
    }

    /// <summary>All elements of a kind in this one, from the first to the last.</summary>
    public static IEnumerable<T> Below<T>(DependencyObject from) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(from); i++)
        {
            var child = VisualTreeHelper.GetChild(from, i);
            if (child is T found) yield return found;
            foreach (var more in Below<T>(child)) yield return more;
        }
    }

    /// <summary>Does something right after what is going on now, such as a layout.</summary>
    public static void Later(DependencyObject on, Action act) =>
#if WINUI
        on.DispatcherQueue.TryEnqueue(() => act());
#else
        on.Dispatcher.BeginInvoke(act);
#endif

    /// <summary>What an element stands in. From a list that is open it leads back to the field that it belongs to.</summary>
    public static DependencyObject? Parent(DependencyObject of) =>
#if WINUI
        VisualTreeHelper.GetParent(of) ?? (of as FrameworkElement)?.Parent;
#else
        of is Visual ? VisualTreeHelper.GetParent(of) ?? LogicalTreeHelper.GetParent(of) : LogicalTreeHelper.GetParent(of);
#endif
}

/// <summary>What WPF and WinUI 3 name differently about keys, and what a key types.</summary>
static class Keys
{
#if WINUI
    public const VirtualKey Plus = (VirtualKey)187, Minus = (VirtualKey)189, Zero = VirtualKey.Number0, PadZero = VirtualKey.NumberPad0;

    /// <summary>The name of a key, such as K, F3 and D1.</summary>
    public static string Name(KeyRoutedEventArgs e) => e.Key is >= VirtualKey.Number0 and <= VirtualKey.Number9 ? $"D{e.Key - VirtualKey.Number0}" : e.Key.ToString();
    /// <summary>What a key types, such as / and ?, or null.</summary>
    public static string? Symbol(KeyRoutedEventArgs e) => Symbol((uint)e.Key);
#else
    public const Key Plus = Key.OemPlus, Minus = Key.OemMinus, Zero = Key.D0, PadZero = Key.NumPad0;

    /// <summary>The name of a key, such as K, F3 and D1. With Alt WPF has it in another place.</summary>
    public static string Name(KeyEventArgs e) => Of(e).ToString();
    /// <summary>What a key types, such as / and ?, or null.</summary>
    public static string? Symbol(KeyEventArgs e) => Symbol((uint)KeyInterop.VirtualKeyFromKey(Of(e)));
    static Key Of(KeyEventArgs e) => e.Key == Key.System ? e.SystemKey : e.Key;
#endif

    static string? Symbol(uint key)
    {
        // Only Shift counts: with Ctrl a key types something that can't be seen. The last 4 leaves a dead key for the next letter alone.
        var (state, typed) = (new byte[256], new char[4]);
        if (Held.Shift) state[0x10] = 0x80;
        return ToUnicode(key, MapVirtualKey(key, 0), state, typed, typed.Length, 4) == 1 ? typed[0].ToString() : null;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int ToUnicode(uint key, uint scan, byte[] state, [Out] char[] typed, int length, uint flags);

    [DllImport("user32.dll", EntryPoint = "MapVirtualKeyW")]
    static extern uint MapVirtualKey(uint key, uint kind);
}

/// <summary>What the pointer does on an element, in the same words for WPF and WinUI 3.</summary>
sealed class Pointers
{
    readonly FrameworkElement _on;
    readonly Func<UIElement?> _place;
#if WINUI
    Pointer? _held;
#else
    bool _held;
#endif
    Press _button;

    /// <summary>Answers whether it wants the pointer until the button is let go.</summary>
    public Func<Point, Press, bool>? Pressed { get; init; }
    /// <summary>With the button held it gets every place between two frames, also outside the element.</summary>
    public Action<Point>? Dragged { get; init; }
    /// <summary>The held button was let go.</summary>
    public Action<Point>? Released { get; init; }
    /// <summary>The pointer was taken away while the button was held.</summary>
    public Action? Lost { get; init; }
    /// <summary>The pointer is over the element, with or without a button.</summary>
    public Action<Point>? Over { get; init; }
    /// <summary>The pointer has left the element.</summary>
    public Action? Gone { get; init; }
    /// <summary>Two quick presses of the left button.</summary>
    public Action? Twice { get; init; }
    /// <summary>The wheel turned by so many steps, up is more than 0. Answers whether it was used.</summary>
    public Func<Point, double, bool>? Wheel { get; init; }

    /// <param name="on">Takes the pointer.</param>
    /// <param name="place">The element that the points are measured on, or null while there is none.</param>
    public Pointers(FrameworkElement on, Func<UIElement?>? place = null)
    {
        _on = on;
        _place = place ?? (() => on);
#if WINUI
        on.PointerPressed += (_, e) =>
        {
            if (e.Handled || _held != null || _place() is not { } at) return;
            var point = e.GetCurrentPoint(at);
            var button = point.Properties switch { { IsRightButtonPressed: true } => Press.Right, { IsMiddleButtonPressed: true } => Press.Middle, _ => Press.Left };
            if (Pressed?.Invoke(point.Position, button) != true) return;
            _button = button;
            if (on.CapturePointer(e.Pointer)) _held = e.Pointer;
            else Lost?.Invoke();
            e.Handled = true;
        };
        on.PointerMoved += (_, e) =>
        {
            if (_place() is not { } at) return;
            if (_held?.PointerId == e.Pointer.PointerId) foreach (var between in e.GetIntermediatePoints(at).Reverse()) { if (_held == null) break; Dragged?.Invoke(between.Position); }
            Over?.Invoke(e.GetCurrentPoint(at).Position);
        };
        on.PointerReleased += (_, e) =>
        {
            if (_held?.PointerId != e.Pointer.PointerId || _place() is not { } at) return;
            Let();
            Released?.Invoke(e.GetCurrentPoint(at).Position);
            e.Handled = true;
        };
        on.DoubleTapped += (_, e) => { if (Twice == null) return; Twice(); e.Handled = true; };
        on.PointerCanceled += (_, _) => Taken();
        on.PointerCaptureLost += (_, _) => Taken();
        on.PointerExited += (_, _) => Gone?.Invoke();
        on.PointerWheelChanged += (_, e) =>
        {
            if (e.Handled || _place() is not { } at) return;
            var point = e.GetCurrentPoint(at);
            if (!point.Properties.IsHorizontalMouseWheel && Wheel?.Invoke(point.Position, point.Properties.MouseWheelDelta / 120.0) == true) e.Handled = true;
        };
#else
        on.MouseDown += (_, e) =>
        {
            if (e.Handled || _held || _place() is not { } at || e.ChangedButton is not (MouseButton.Left or MouseButton.Middle or MouseButton.Right)) return;
            var button = Of(e.ChangedButton);
            if (e.ClickCount == 2 && button == Press.Left) Twice?.Invoke();
            if (Pressed?.Invoke(e.GetPosition(at), button) != true) return;
            _button = button;
            if (!(_held = on.CaptureMouse())) Lost?.Invoke();
            e.Handled = true;
        };
        on.MouseMove += (_, e) =>
        {
            if (_place() is not { } at) return;
            if (_held) Dragged?.Invoke(e.GetPosition(at));
            Over?.Invoke(e.GetPosition(at));
        };
        on.MouseUp += (_, e) =>
        {
            if (!_held || Of(e.ChangedButton) != _button || _place() is not { } at) return;
            Let();
            Released?.Invoke(e.GetPosition(at));
            e.Handled = true;
        };
        on.LostMouseCapture += (_, e) => { if (e.OriginalSource == on) Taken(); };
        on.MouseLeave += (_, _) => Gone?.Invoke();
        on.MouseWheel += (_, e) => { if (!e.Handled && _place() is { } at && Wheel?.Invoke(e.GetPosition(at), e.Delta / 120.0) == true) e.Handled = true; };
#endif
    }

    /// <summary>The button that is held, or null.</summary>
#if WINUI
    public Press? Button => _held != null ? _button : null;
#else
    public Press? Button => _held ? _button : null;

    static Press Of(MouseButton button) => button switch { MouseButton.Right => Press.Right, MouseButton.Middle => Press.Middle, _ => Press.Left };
#endif

    /// <summary>The button that is held, or was held last.</summary>
    public Press Last => _button;

    /// <summary>Lets the pointer go before the button is.</summary>
    public void Let()
    {
#if WINUI
        if (_held is not { } held) return;
        _held = null;
        _on.ReleasePointerCapture(held);
#else
        if (!_held) return;
        _held = false;
        _on.ReleaseMouseCapture();
#endif
    }

    void Taken()
    {
        if (Button == null) return;
        Let();
        Lost?.Invoke();
    }
}
