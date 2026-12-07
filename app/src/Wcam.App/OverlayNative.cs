using Avalonia.Controls;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using Windows.Win32.UI.WindowsAndMessaging;

namespace Wcam.App;

internal static class OverlayNative
{
    private const ushort KeyDownBit = 0x8000;

    public static void Prepare(Window window, bool activates = false)
    {
        if (window.TryGetPlatformHandle() is not { } platform)
        {
            return;
        }
        var handle = new HWND(platform.Handle);
        nint style = PInvoke.GetWindowLongPtr(handle, WINDOW_LONG_PTR_INDEX.GWL_EXSTYLE);
        WINDOW_EX_STYLE extra = activates
            ? WINDOW_EX_STYLE.WS_EX_TOOLWINDOW
            : WINDOW_EX_STYLE.WS_EX_NOACTIVATE | WINDOW_EX_STYLE.WS_EX_TOOLWINDOW;
        nint overlay = (nint)extra;
        PInvoke.SetWindowLongPtr(handle, WINDOW_LONG_PTR_INDEX.GWL_EXSTYLE, style | overlay);
    }

    public static void HideFromCapture(nint handle, bool hidden) =>
        PInvoke.SetWindowDisplayAffinity(
            new HWND(handle),
            hidden ? WINDOW_DISPLAY_AFFINITY.WDA_EXCLUDEFROMCAPTURE : WINDOW_DISPLAY_AFFINITY.WDA_NONE);

    public static nint Handle(Window window) => window.TryGetPlatformHandle()?.Handle ?? 0;

    public static (int X, int Y) Cursor()
    {
        PInvoke.GetCursorPos(out System.Drawing.Point point);
        return (point.X, point.Y);
    }

    public static bool ControlDown() =>
        ((ushort)PInvoke.GetAsyncKeyState((int)VIRTUAL_KEY.VK_CONTROL) & KeyDownBit) != 0;
}
