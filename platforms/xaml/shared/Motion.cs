using System;
using System.Runtime.InteropServices;

namespace Vaporsoft;

/// <summary>Whether the person wants less movement on the screen.</summary>
public static class Motion
{
    static bool? _reduced;

    /// <summary>
    /// Nothing moves by itself while this is on, such as the turntable of a ViewFrame. On Windows it starts as the
    /// setting "Animation effects" says. An app on another system can set it, or offer it in its own settings.
    /// </summary>
    public static bool IsReduced
    {
        get => _reduced ??= OperatingSystem.IsWindows() && SystemParametersInfo(0x1042, 0, out var animates, 0) != 0 && animates == 0;
        set => _reduced = value;
    }

    // SPI_GETCLIENTAREAANIMATION
    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")]
    static extern int SystemParametersInfo(uint action, uint parameter, out int value, uint change);
}
