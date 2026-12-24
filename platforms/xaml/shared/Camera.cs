using System;

namespace Vaporsoft;

/// <summary>Where a model is seen from. The same for every platform.</summary>
/// <param name="Yaw">How far around it, in degrees from 0 to 360. 90 is its right side.</param>
/// <param name="Pitch">How far above it, in degrees from -89 to 89.</param>
/// <param name="Zoom">How large it is.</param>
/// <param name="X">How far it is moved to the right, in heights of the view.</param>
/// <param name="Y">How far it is moved down, in heights of the view.</param>
readonly record struct Camera(double Yaw, double Pitch, double Zoom, double X, double Y)
{
    /// <summary>The steepest angle. At 90 a camera that looks at a point has no up.</summary>
    internal const double Steepest = 89;
    const double PerPixel = 0.45;

    internal static double Around(double degrees) => double.IsFinite(degrees) ? (degrees % 360 + 360) % 360 : 0;
    internal static double Above(double degrees) => double.IsFinite(degrees) ? Math.Clamp(degrees, -Steepest, Steepest) : 0;

    internal Camera Turn(double yaw, double pitch) => this with { Yaw = Around(Yaw + yaw), Pitch = Above(Pitch + pitch) };

    /// <summary>A drag takes the model along: to the right shows its left side, down shows its top.</summary>
    internal Camera Drag(double x, double y) => Turn(-x * PerPixel, y * PerPixel);

    internal Camera Move(double x, double y) => this with { X = Math.Clamp(X + x, -Reach, Reach), Y = Math.Clamp(Y + y, -Reach, Reach) };

    // Half of the model can leave the view, more would lose it.
    double Reach => 0.5 * Math.Max(1, Zoom);

    /// <summary>Makes it larger or smaller, and keeps what is at a point where it is.</summary>
    /// <param name="by">How many times larger.</param>
    /// <param name="x">The point, in heights of the view from its middle.</param>
    /// <param name="y">The same, downwards.</param>
    /// <param name="least">The smallest zoom.</param>
    /// <param name="most">The largest zoom.</param>
    internal Camera Grow(double by, double x, double y, double least, double most)
    {
        var zoom = Math.Max(least, Math.Min(most, Zoom * by));
        var real = zoom / Zoom;
        return (this with { Zoom = zoom, X = x - (x - X) * real, Y = y - (y - Y) * real }).Move(0, 0);
    }
}
