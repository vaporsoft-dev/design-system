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

// Each tint lives inside one arrow, behind its glyph. It never paints the count,
// intercepts input, changes layout, or substitutes for the keyboard focus adorner.
internal sealed class NavigatorBoundaryCue
{
    const double RiseMs = 100, DurationMs = 480, Peak = 0.36;
    readonly DispatcherTimer _clock = new() { Interval = TimeSpan.FromMilliseconds(16) };
    readonly Stopwatch _elapsed = new();
    Border? _previous, _next, _active;

    internal NavigatorBoundaryCue() => _clock.Tick += (_, _) =>
    {
        var ms = _elapsed.Elapsed.TotalMilliseconds;
        if (ms >= DurationMs || Motion.IsReduced || _active == null) { Clear(); return; }
        var t = ms < RiseMs ? ms / RiseMs : (DurationMs - ms) / (DurationMs - RiseMs);
        _active.Opacity = Peak * t * t * (3 - 2 * t);
    };

    internal void Attach(Border? previous, Border? next)
    {
        Clear();
        _previous = previous;
        _next = next;
    }

    internal void Arrive(int count, int index)
    {
        Clear();
        if (Motion.IsReduced || count < 2) return;
        _active = index == 0 ? _previous : index == count - 1 ? _next : null;
        if (_active == null) return;
        _elapsed.Restart();
        _clock.Start();
    }

    internal void Clear()
    {
        _clock.Stop();
        _elapsed.Reset();
        if (_active != null) _active.Opacity = 0;
        _active = null;
    }
}
