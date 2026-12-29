using System;
using System.Diagnostics;
#if AVALONIA
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
#elif WINUI
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
#else
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
#endif

namespace Vaporsoft;

// Arrival is not keyboard focus. Fade only the rail on the side that was reached;
// never change the focus adorner, button style, hit testing, or layout.
internal sealed class NavigatorBoundaryCue
{
    const double DurationMs = 420;
    readonly DispatcherTimer _clock = new() { Interval = TimeSpan.FromMilliseconds(20) };
    readonly Stopwatch _elapsed = new();
    Border? _mark;

    internal NavigatorBoundaryCue() => _clock.Tick += (_, _) =>
    {
        double remaining = 1 - _elapsed.Elapsed.TotalMilliseconds / DurationMs;
        if (remaining <= 0 || Motion.IsReduced || _mark == null) Clear();
        else _mark.Opacity = 0.8 * remaining * remaining;
    };

    internal void Attach(Border? mark) { Clear(); _mark = mark; }

    internal void Arrive(int count, int index)
    {
        if (Motion.IsReduced || _mark == null || count < 2 || (index != 0 && index != count - 1)) return;
        _mark.BorderThickness = index == 0 ? new Thickness(2, 0, 0, 0) : new Thickness(0, 0, 2, 0);
        _mark.Opacity = 0.8;
        _elapsed.Restart();
        _clock.Start();
    }

    internal void Clear()
    {
        _clock.Stop();
        _elapsed.Reset();
        if (_mark != null) _mark.Opacity = 0;
    }
}
