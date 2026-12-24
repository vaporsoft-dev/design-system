using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.UI;
using Microsoft.UI.Input;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Windows.Foundation;
using Windows.Graphics;
using Windows.System;
using SystemWindow = Microsoft.UI.Windowing.AppWindow;

// Members whose name says all have no summary.
#pragma warning disable CS1591

namespace Vaporsoft
{
    /// <summary>How the minimise, maximise and close keys take the pointer.</summary>
    public enum VsCaptionKeys
    {
        /// <summary>Windows owns them as non-client caption buttons: Windows 11 shows snap layouts on the maximise key, and
        /// Windows runs the click. The keys still draw themselves; VsChrome forwards hover and press to them.</summary>
        Native,
        /// <summary>Plain XAML buttons (Passthrough regions) that VsChrome runs. No snap layouts.</summary>
        Xaml,
    }

    /// <summary>
    /// Wires a <see cref="VsTitleBar"/> to the Window it sits in, the WinUI 3 way:
    /// <list type="bullet">
    /// <item>the content extends into the title bar (<c>AppWindow.TitleBar.ExtendsContentIntoTitleBar</c>) and the system
    /// caption buttons go (<c>OverlappedPresenter.SetBorderAndTitleBar(true, false)</c>; the border, its resize edges and
    /// the window shadow stay native);</item>
    /// <item><c>InputNonClientPointerSource</c> marks the bar as the Caption region (move, double-click to maximise, the
    /// system menu on right-click, Aero Snap), the parts and the other keys as Passthrough, and the minimise, maximise and
    /// close keys as the Minimize, Maximize and Close regions, so Windows 11 shows snap layouts on the maximise key;</item>
    /// <item>the regions follow every layout pass, DPI change and the system's own resets;</item>
    /// <item>focus (<c>Window.Activated</c>), maximised and full screen (<c>AppWindow.Changed</c>) and pin
    /// (<c>OverlappedPresenter.IsAlwaysOnTop</c>) are kept in step with the bar;</item>
    /// <item>the keys run: full screen swaps to <c>AppWindowPresenterKind.FullScreen</c> and back (also F11), pin toggles
    /// always-on-top, collapse folds the window to its bar, and snap gives it a place on its screen.</item>
    /// </list>
    /// <code>VsChrome.Attach(this, TitleBar);   // in the window's constructor, after InitializeComponent()</code>
    /// Dispose the result to unwire. Requires Windows App SDK 1.4 or later (InputNonClientPointerSource); built against 2.7.
    /// </summary>
    public static class VsChrome
    {
        public static IDisposable Attach(Window window, VsTitleBar bar, VsCaptionKeys captionKeys = VsCaptionKeys.Native, bool squareCorners = true)
            => new Wiring(window, bar, captionKeys, squareCorners);

        private sealed class Wiring : IDisposable
        {
            private readonly Window _window;
            private readonly VsTitleBar _bar;
            private readonly VsCaptionKeys _mode;
            private readonly SystemWindow _app;
            private readonly OverlappedPresenter? _overlapped; // kept to come back to from full screen
            private readonly InputNonClientPointerSource _nonClient;
            private readonly KeyboardAccelerator _f11 = new() { Key = VirtualKey.F11 };
            private readonly UIElement? _acceleratorHost;
            private readonly Dictionary<NonClientRegionKind, RectInt32[]> _applied = new();
            private int _expandedHeight; // window height before a collapse, in physical pixels
            private bool _queued, _disposed;

            private static readonly NonClientRegionKind[] Kinds =
                { NonClientRegionKind.Caption, NonClientRegionKind.Passthrough, NonClientRegionKind.Minimize, NonClientRegionKind.Maximize, NonClientRegionKind.Close };

            public Wiring(Window window, VsTitleBar bar, VsCaptionKeys mode, bool squareCorners)
            {
                _window = window;
                _bar = bar;
                _mode = mode;
                _app = window.AppWindow;

                // Draw into the title bar. The XAML Window's own ExtendsContentIntoTitleBar is left off on purpose: it would
                // install WinUI's default drag strip and keep resetting the Caption region that this wiring sets.
                var tb = _app.TitleBar;
                tb.ExtendsContentIntoTitleBar = true;
                tb.IconShowOptions = IconShowOptions.HideIconAndSystemMenu; // otherwise a click at the top left opens the system menu
                tb.ButtonBackgroundColor = Colors.Transparent;              // in case a presenter brings the system buttons back
                tb.ButtonInactiveBackgroundColor = Colors.Transparent;
                _overlapped = _app.Presenter as OverlappedPresenter;
                HideSystemCaption();
                if (squareCorners) SquareCorners();

                _nonClient = InputNonClientPointerSource.GetForWindowId(_app.Id);
                _nonClient.PointerEntered += OnNonClientEntered;
                _nonClient.PointerExited += OnNonClientExited;
                _nonClient.PointerPressed += OnNonClientPressed;
                _nonClient.PointerReleased += OnNonClientReleased;
                _nonClient.RegionsChanged += OnRegionsChanged;

                _window.Activated += OnActivated;
                _window.Closed += OnClosed;
                _app.Changed += OnAppWindowChanged;
                _bar.ActionRequested += OnAction;
                _bar.Placed += UpdateRegions;
                _bar.LayoutUpdated += OnLayout;
                _bar.Loaded += OnBarLoaded;
                if (_bar.XamlRoot != null) _bar.XamlRoot.Changed += OnXamlRootChanged;

                // F11 anywhere in the window, while the bar has a full screen key.
                _acceleratorHost = _window.Content ?? _bar;
                _f11.Invoked += OnF11;
                _acceleratorHost.KeyboardAccelerators.Add(_f11);

                Sync();
                UpdateRegions();
            }

            public void Dispose() => Unwire(clearRegions: true);

            private void Unwire(bool clearRegions)
            {
                if (_disposed) return;
                _disposed = true;
                _nonClient.PointerEntered -= OnNonClientEntered;
                _nonClient.PointerExited -= OnNonClientExited;
                _nonClient.PointerPressed -= OnNonClientPressed;
                _nonClient.PointerReleased -= OnNonClientReleased;
                _nonClient.RegionsChanged -= OnRegionsChanged;
                _window.Activated -= OnActivated;
                _window.Closed -= OnClosed;
                _app.Changed -= OnAppWindowChanged;
                _bar.ActionRequested -= OnAction;
                _bar.Placed -= UpdateRegions;
                _bar.LayoutUpdated -= OnLayout;
                _bar.Loaded -= OnBarLoaded;
                if (_bar.XamlRoot != null) _bar.XamlRoot.Changed -= OnXamlRootChanged;
                _f11.Invoked -= OnF11;
                _acceleratorHost?.KeyboardAccelerators.Remove(_f11);
                if (clearRegions) foreach (var kind in Kinds) _nonClient.ClearRegionRects(kind);
                _applied.Clear();
            }

            // ---------- window ----------

            private void HideSystemCaption() => _overlapped?.SetBorderAndTitleBar(true, false);

            /// <summary>House style: square corners. Windows 11 rounds top-level windows unless asked not to.</summary>
            private void SquareCorners()
            {
                const int DWMWA_WINDOW_CORNER_PREFERENCE = 33, DWMWCP_DONOTROUND = 1;
                var hwnd = Win32Interop.GetWindowFromWindowId(_app.Id);
                var value = DWMWCP_DONOTROUND;
                try { DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref value, sizeof(int)); }
                catch (DllNotFoundException) { } // not on Windows
                catch (EntryPointNotFoundException) { } // Windows 10 has no corner preference: its corners are square already
            }

            [DllImport("dwmapi.dll")]
            private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

            private bool IsFullScreen => _app.Presenter.Kind == AppWindowPresenterKind.FullScreen;

            private void Sync()
            {
                var full = IsFullScreen;
                _bar.IsFullScreen = full;
                _bar.IsMaximised = !full && _overlapped?.State == OverlappedPresenterState.Maximized;
                _bar.IsPinned = _overlapped?.IsAlwaysOnTop == true;
            }

            private void OnActivated(object sender, WindowActivatedEventArgs e)
            {
                _bar.IsActive = e.WindowActivationState != WindowActivationState.Deactivated;
                QueueRegions(); // Windows can reset the caption button regions on activation (microsoft-ui-xaml #10379)
            }

            private void OnAppWindowChanged(SystemWindow sender, AppWindowChangedEventArgs e)
            {
                if (!e.DidPresenterChange && !e.DidSizeChange) return;
                Sync();
                QueueRegions(); // a restore can clear the regions without moving the keys
            }

            // The window is going: unhook, but leave its regions alone.
            private void OnClosed(object sender, WindowEventArgs e) => Unwire(clearRegions: false);

            private void OnAction(object? sender, VsWindowRequest request)
            {
                switch (request.Action)
                {
                    case VsWindowAction.Minimise: _overlapped?.Minimize(); break;
                    case VsWindowAction.Maximise:
                    case VsWindowAction.Restore:
                        if (IsFullScreen || _overlapped == null) break;
                        if (_overlapped.State == OverlappedPresenterState.Maximized) _overlapped.Restore(); else _overlapped.Maximize();
                        break;
                    case VsWindowAction.Close: _window.Close(); break;
                    case VsWindowAction.Pin:
                        if (_overlapped != null) _overlapped.IsAlwaysOnTop = !_overlapped.IsAlwaysOnTop;
                        Sync();
                        break;
                    case VsWindowAction.FullScreen: ToggleFullScreen(); break;
                    case VsWindowAction.Collapse: ToggleCollapse(); break;
                    case VsWindowAction.Snap when request.Zone is { } zone: Snap(zone); break;
                }
            }

            /// <summary>A place on the screen that the window is on, without the taskbar.</summary>
            private void Snap(Rect zone)
            {
                if (IsFullScreen) return;
                _overlapped?.Restore();
                var area = DisplayArea.GetFromWindowId(_app.Id, DisplayAreaFallback.Nearest).WorkArea;
                _app.MoveAndResize(new RectInt32(area.X + (int)(zone.X * area.Width), area.Y + (int)(zone.Y * area.Height), (int)Math.Round(zone.Width * area.Width), (int)Math.Round(zone.Height * area.Height)));
            }

            private void ToggleFullScreen()
            {
                if (IsFullScreen)
                {
                    if (_overlapped != null) _app.SetPresenter(_overlapped); else _app.SetPresenter(AppWindowPresenterKind.Default);
                    HideSystemCaption(); // keep the system caption buttons away after the switch back
                }
                else _app.SetPresenter(AppWindowPresenterKind.FullScreen);
                Sync();
            }

            /// <summary>Folds the window to its title bar and back (tool palettes).</summary>
            private void ToggleCollapse()
            {
                if (IsFullScreen || _bar.XamlRoot == null) return;
                if (!_bar.IsCollapsed)
                {
                    _expandedHeight = _app.Size.Height;
                    var frame = _app.Size.Height - _app.ClientSize.Height;
                    var barHeight = (int)Math.Ceiling(_bar.ActualHeight * _bar.XamlRoot.RasterizationScale);
                    _overlapped?.Restore();
                    _app.Resize(new SizeInt32(_app.Size.Width, frame + barHeight));
                    _bar.IsCollapsed = true;
                }
                else
                {
                    _app.Resize(new SizeInt32(_app.Size.Width, _expandedHeight));
                    _bar.IsCollapsed = false;
                }
            }

            private void OnF11(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs e)
            {
                if (!_bar.ShowFullScreen) return;
                ToggleFullScreen();
                e.Handled = true;
            }

            // ---------- non-client hover and press on the keys Windows owns ----------

            private static ChromeRole RoleOf(NonClientRegionKind kind) => kind switch
            {
                NonClientRegionKind.Minimize => ChromeRole.Minimise,
                NonClientRegionKind.Maximize => ChromeRole.Maximise,
                NonClientRegionKind.Close => ChromeRole.Close,
                _ => ChromeRole.More,
            };

            private void Pointer(NonClientRegionKind kind, bool over, bool pressed)
            {
                if (RoleOf(kind) is not ChromeRole.More and var role) _bar.KeyOf(role)?.Point(over, pressed);
            }

            private void OnNonClientEntered(InputNonClientPointerSource s, NonClientPointerEventArgs e) => Pointer(e.RegionKind, true, false);
            private void OnNonClientExited(InputNonClientPointerSource s, NonClientPointerEventArgs e) => Pointer(e.RegionKind, false, false);
            private void OnNonClientPressed(InputNonClientPointerSource s, NonClientPointerEventArgs e) => Pointer(e.RegionKind, true, true);
            // Windows itself runs the click on release; the key only redraws.
            private void OnNonClientReleased(InputNonClientPointerSource s, NonClientPointerEventArgs e) => Pointer(e.RegionKind, e.IsPointInRegion, false);

            // ---------- regions ----------

            private void OnLayout(object? sender, object e) => UpdateRegions();
            private void OnBarLoaded(object sender, RoutedEventArgs e)
            {
                _bar.XamlRoot.Changed -= OnXamlRootChanged;
                _bar.XamlRoot.Changed += OnXamlRootChanged;
                UpdateRegions();
            }
            private void OnXamlRootChanged(XamlRoot sender, XamlRootChangedEventArgs e) => UpdateRegions();

            /// <summary>Puts our regions back when Windows resets them (it does after some activations and restores).</summary>
            private void OnRegionsChanged(InputNonClientPointerSource s, NonClientRegionsChangedEventArgs e)
            {
                foreach (var kind in e.ChangedRegions)
                    if (_applied.TryGetValue(kind, out var mine) && !Same(mine, s.GetRegionRects(kind))) { _applied.Remove(kind); QueueRegions(); }
            }

            private void QueueRegions()
            {
                if (_queued) return;
                _queued = _bar.DispatcherQueue.TryEnqueue(() => { _queued = false; UpdateRegions(); });
            }

            private void UpdateRegions()
            {
                if (_disposed || _bar.XamlRoot == null || !_bar.IsLoaded) return;
                var scale = _bar.XamlRoot.RasterizationScale;
                var full = IsFullScreen;

                // The whole bar moves the window (not in full screen); everything that takes clicks is cut out of it.
                var caption = full ? Array.Empty<RectInt32>() : _bar.Spine is { } spine ? Rects(scale, _bar, spine) : Rects(scale, _bar);
                var native = new Dictionary<NonClientRegionKind, RectInt32[]>
                {
                    [NonClientRegionKind.Minimize] = Array.Empty<RectInt32>(),
                    [NonClientRegionKind.Maximize] = Array.Empty<RectInt32>(),
                    [NonClientRegionKind.Close] = Array.Empty<RectInt32>(),
                };
                var passthrough = new List<FrameworkElement>();
                foreach (var (role, part) in _bar.Pressable)
                {
                    var kind = role switch
                    {
                        ChromeRole.Minimise => NonClientRegionKind.Minimize,
                        ChromeRole.Maximise => NonClientRegionKind.Maximize,
                        ChromeRole.Close => NonClientRegionKind.Close,
                        _ => NonClientRegionKind.Passthrough,
                    };
                    if (kind != NonClientRegionKind.Passthrough && _mode == VsCaptionKeys.Native) native[kind] = Rects(scale, part);
                    else passthrough.Add(part);
                }
                if (_bar.Spine is { } column) passthrough.AddRange(column.Pressable);

                Apply(NonClientRegionKind.Caption, caption);
                Apply(NonClientRegionKind.Passthrough, Rects(scale, passthrough.ToArray()));
                foreach (var (kind, rects) in native) Apply(kind, rects);
            }

            private void Apply(NonClientRegionKind kind, RectInt32[] rects)
            {
                if (_applied.TryGetValue(kind, out var old) && Same(old, rects)) return; // LayoutUpdated runs often: only send changes
                _applied[kind] = rects;
                if (rects.Length == 0) _nonClient.ClearRegionRects(kind);
                else _nonClient.SetRegionRects(kind, rects);
            }

            /// <summary>The bounds of the visible elements, in client pixels.</summary>
            private static RectInt32[] Rects(double scale, params FrameworkElement[] elements)
            {
                var list = new List<RectInt32>();
                foreach (var el in elements)
                {
                    if (el.Visibility != Visibility.Visible || el.ActualWidth <= 0 || el.ActualHeight <= 0 || el.XamlRoot == null) continue;
                    var r = el.TransformToVisual(null).TransformBounds(new Rect(0, 0, el.ActualWidth, el.ActualHeight));
                    list.Add(new RectInt32(
                        (int)Math.Round(r.X * scale), (int)Math.Round(r.Y * scale),
                        (int)Math.Round(r.Width * scale), (int)Math.Round(r.Height * scale)));
                }
                return list.ToArray();
            }

            private static bool Same(RectInt32[] a, RectInt32[] b) =>
                a.Length == b.Length && a.Zip(b).All(p => p.First.X == p.Second.X && p.First.Y == p.Second.Y && p.First.Width == p.Second.Width && p.First.Height == p.Second.Height);
        }
    }
}
