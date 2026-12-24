using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;

namespace Vaporsoft
{
    /// <summary>
    /// Wires a <see cref="VsWindowFrame"/> to the Window it fills: turns the system decorations off, moves
    /// the window from the title bar, resizes it from the edges and grip, runs the caption keys (minimise,
    /// maximise and restore, close, keep on top, full screen, roll up, snap to a place on the screen), takes F11 for full screen, and
    /// keeps the frame's focused, maximised, full screen and pinned looks in step with the window.
    /// <code>VsChrome.Attach(this, Frame);   // in the window's constructor, after InitializeComponent()</code>
    /// Dispose the result to unwire. When a view model takes the keys through the frame's ActionCommand,
    /// pass captionKeys: false so the window is left to it.
    /// </summary>
    public static class VsChrome
    {
        /// <summary>Wires the frame to the window. Dispose the result to undo it.</summary>
        public static IDisposable Attach(Window window, VsWindowFrame frame, bool captionKeys = true)
        {
            window.WindowDecorations = WindowDecorations.None;
            var before = WindowState.Normal;
            double height = 0, least = 0; // from before it was rolled up

            void Sync()
            {
                frame.IsActive = window.IsActive;
                frame.IsMaximised = window.WindowState == WindowState.Maximized;
                frame.IsFullScreen = window.WindowState == WindowState.FullScreen;
                frame.IsPinned = window.Topmost;
                frame.EdgeResize = window.CanResize;
            }
            void ToggleMax()
            {
                if (window.WindowState == WindowState.FullScreen) return;
                window.WindowState = window.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
            }
            void ToggleFull()
            {
                if (window.WindowState == WindowState.FullScreen) window.WindowState = before == WindowState.Minimized ? WindowState.Normal : before;
                else { before = window.WindowState; window.WindowState = WindowState.FullScreen; }
            }
            // A window that sizes itself to its content rolls up by itself.
            void ToggleCollapse()
            {
                if (window.WindowState != WindowState.Normal) return;
                frame.IsCollapsed = !frame.IsCollapsed;
                if (window.SizeToContent is SizeToContent.Height or SizeToContent.WidthAndHeight) return;
                if (frame.IsCollapsed) { (height, least) = (window.Height, window.MinHeight); window.MinHeight = 0; window.Height = frame.BarHeight + 1; }
                else { window.Height = height; window.MinHeight = least; }
            }
            // A place on the screen that the window is on, without the taskbar.
            void Place(Rect zone)
            {
                if (window.Screens.ScreenFromWindow(window) is not { } screen) return;
                if (window.WindowState != WindowState.Normal) window.WindowState = WindowState.Normal;
                var area = screen.WorkingArea;
                window.Position = new(area.X + (int)(zone.X * area.Width), area.Y + (int)(zone.Y * area.Height));
                (window.Width, window.Height) = (zone.Width * area.Width / screen.Scaling, zone.Height * area.Height / screen.Scaling);
            }
            void OnDrag(PointerPressedEventArgs e) { if (window.WindowState == WindowState.Normal || window.WindowState == WindowState.Maximized) window.BeginMoveDrag(e); }
            void OnResize(WindowEdge edge, PointerPressedEventArgs e) { if (window.WindowState == WindowState.Normal && window.CanResize) window.BeginResizeDrag(edge, e); }
            void OnAction(VsWindowRequest request)
            {
                if (!captionKeys) return;
                switch (request.Action)
                {
                    case VsWindowAction.Minimise: window.WindowState = WindowState.Minimized; break;
                    case VsWindowAction.Maximise:
                    case VsWindowAction.Restore: ToggleMax(); break;
                    case VsWindowAction.Close: window.Close(); break;
                    case VsWindowAction.Pin: window.Topmost = !window.Topmost; break;
                    case VsWindowAction.FullScreen: ToggleFull(); break;
                    case VsWindowAction.Collapse: ToggleCollapse(); break;
                    case VsWindowAction.Snap when request.Zone is { } zone: Place(zone); break;
                }
            }
            void OnChanged(object? s, AvaloniaPropertyChangedEventArgs e)
            {
                var n = e.Property.Name;
                if (n is nameof(Window.WindowState) or nameof(Window.IsActive) or nameof(Window.Topmost) or nameof(Window.CanResize)) Sync();
            }
            void OnKey(object? s, KeyEventArgs e)
            {
                if (e.Key == Key.F11 && frame.ShowFullScreen) { ToggleFull(); e.Handled = true; }
            }

            frame.DragRequested += OnDrag;
            frame.ResizeRequested += OnResize;
            frame.ActionRequested += OnAction;
            window.PropertyChanged += OnChanged;
            window.KeyDown += OnKey;
            Sync();
            return new Unwire(() =>
            {
                frame.DragRequested -= OnDrag;
                frame.ResizeRequested -= OnResize;
                frame.ActionRequested -= OnAction;
                window.PropertyChanged -= OnChanged;
                window.KeyDown -= OnKey;
            });
        }

        private sealed class Unwire(Action undo) : IDisposable
        {
            private Action? _undo = undo;
            public void Dispose() { _undo?.Invoke(); _undo = null; }
        }
    }
}
