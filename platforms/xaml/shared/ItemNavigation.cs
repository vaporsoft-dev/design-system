using System;
using System.Globalization;

namespace Vaporsoft;

/// <summary>Finite, non-wrapping item navigation, shared by the desktop frameworks.</summary>
internal static class ItemNavigation
{
    internal static int Normalize(int count, int index) => count <= 0 ? -1 : Math.Clamp(index, 0, count - 1);
    internal static bool CanPrevious(int count, int index) => Normalize(count, index) > 0;
    internal static bool CanNext(int count, int index) => count > 1 && Normalize(count, index) < count - 1;
    internal static int Previous(int count, int index) => CanPrevious(count, index) ? Normalize(count, index) - 1 : Normalize(count, index);
    internal static int Next(int count, int index) => CanNext(count, index) ? Normalize(count, index) + 1 : Normalize(count, index);
    internal static string Position(int count, int index) =>
        string.Create(CultureInfo.CurrentCulture, $"{Normalize(count, index) + 1} of {Math.Max(0, count)}");
}

/// <summary>A successful user request to select another item.</summary>
public sealed class ItemNavigationEventArgs(int selectedIndex) : EventArgs
{
    /// <summary>The zero-based index accepted by the navigator.</summary>
    public int SelectedIndex { get; } = selectedIndex;
}
