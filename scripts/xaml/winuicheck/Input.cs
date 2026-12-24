// Presses keys as Windows does, without the keyboard of the computer.
using System.Runtime.InteropServices;

namespace WinUiCheck;

static class Input
{
    [DllImport("user32.dll")] static extern nint GetFocus();
    [DllImport("user32.dll")] static extern bool PostMessage(nint window, uint message, nint w, nint l);

    /// <summary>Presses a key in the window of this thread that has the keys.</summary>
    public static void Key(int key)
    {
        const int WM_KEYDOWN = 0x100, WM_KEYUP = 0x101;
        PostMessage(GetFocus(), WM_KEYDOWN, key, 1);
        PostMessage(GetFocus(), WM_KEYUP, key, unchecked((nint)0xC0000001));
    }
}
