using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Input.KeyboardAndMouse;

namespace Wcam.App;

internal sealed class HotkeyWindow : NativeWindow
{
    private const int HotkeyId = 1;

    public HotkeyWindow()
    {
        Create(0, 0, HWND.HWND_MESSAGE);
    }

    public event Action? Pressed;

    public bool Register(Hotkey hotkey)
    {
        Unregister();
        var modifiers = (HOT_KEY_MODIFIERS)hotkey.Modifiers | HOT_KEY_MODIFIERS.MOD_NOREPEAT;
        return PInvoke.RegisterHotKey(Handle, HotkeyId, modifiers, hotkey.VirtualKey);
    }

    public void Unregister() => PInvoke.UnregisterHotKey(Handle, HotkeyId);

    protected override LRESULT OnMessage(uint message, WPARAM wParam, LPARAM lParam)
    {
        if (message != PInvoke.WM_HOTKEY)
        {
            return base.OnMessage(message, wParam, lParam);
        }
        Pressed?.Invoke();
        return new LRESULT(0);
    }
}
