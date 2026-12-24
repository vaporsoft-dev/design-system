// The sums behind RangeSlider, SizeField and ColorPicker, for every platform alike.
#nullable enable
using System;
using System.Globalization;

namespace Vaporsoft
{
    /// <summary>A range between two limits.</summary>
    internal static class RangeSums
    {
        /// <summary>A pointer position on the rail, preserving the exact decimal endpoints.</summary>
        internal static double At(double fraction, double min, double max) =>
            fraction <= 0 ? min : fraction >= 1 ? max : min + (max - min) * fraction;

        /// <summary>The value on a step, counted from the minimum, and within the limits.</summary>
        internal static double Snap(double value, double min, double max, double step)
        {
            if (!(max > min) || value <= min) return min;
            // The endpoint is reachable even if it is not a whole step from min.
            if (value >= max) return max;
            // As a decimal, or a step of 0.1 would give 0.30000000000000004.
            if (step > 0) value = Math.Round(min + Math.Round((value - min) / step) * step, 10);
            return Math.Max(min, Math.Min(max, value));
        }

        /// <summary>Which end a press takes: the nearer one. null when both are there, and the first move decides.</summary>
        internal static bool? TakesStart(double at, double start, double end) =>
            Math.Abs(at - start) < Math.Abs(at - end) ? true : Math.Abs(at - start) > Math.Abs(at - end) ? false : at < start ? true : at > end ? false : start < end ? true : (bool?)null;
    }

    /// <summary>Two sides that keep their ratio.</summary>
    internal static class SizeSums
    {
        /// <summary>The other side for a new one, and the new one again: both from 1 to the maximum.</summary>
        /// <param name="side">The new length.</param>
        /// <param name="ratio">The other side divided by this one.</param>
        /// <param name="max">The longest a side can be.</param>
        internal static (int Side, int Other) Follow(int side, double ratio, int max)
        {
            side = Math.Max(1, Math.Min(max, side));
            // The other side would get too long: the largest size with this ratio.
            if (side * ratio > max) side = Math.Max(1, (int)Math.Round(max / ratio));
            return (side, (int)Math.Max(1, Math.Min(max, Math.Round(side * ratio))));
        }
    }

    /// <summary>A colour as a picker shows it: a hue from 0 to 360, and how strong and how bright it is from 0 to 1.</summary>
    internal readonly record struct Hsv(double Hue, double Strength, double Light)
    {
        /// <summary>The colour. Black and grey have no hue and keep the one that was there.</summary>
        internal static Hsv Of(byte r, byte g, byte b, Hsv before)
        {
            double max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), by = max - min;
            if (max == 0) return new Hsv(before.Hue, before.Strength, 0);
            if (by == 0) return new Hsv(before.Hue, 0, max / 255);
            var hue = max == r ? (g - b) / by : max == g ? 2 + (b - r) / by : 4 + (r - g) / by;
            hue = (hue * 60 + 360) % 360;
            // Red is at both ends of the strip.
            return new Hsv(hue == 0 && before.Hue == 360 ? 360 : hue, by / max, max / 255);
        }

        internal (byte R, byte G, byte B) Rgb
        {
            get
            {
                var (hue, strength, light) = this;
                byte Part(double n)
                {
                    var k = (n + hue / 60) % 6;
                    return (byte)Math.Round(255 * (light - light * strength * Math.Max(0, Math.Min(1, Math.Min(k, 4 - k)))));
                }
                return (Part(5), Part(3), Part(1));
            }
        }

        /// <summary>Reads #A11F31, A11F31 and #A13. null for anything else.</summary>
        internal static (byte R, byte G, byte B)? Read(string? text)
        {
            var hex = (text ?? "").Trim().TrimStart('#');
            if (hex.Length == 3) hex = string.Concat(hex[0], hex[0], hex[1], hex[1]) + hex[2] + hex[2];
            return hex.Length == 6 && int.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var rgb) ? ((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb) : ((byte, byte, byte)?)null;
        }
    }
}
