using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace Svaram.Desktop;

public sealed class GlobalHotkey : IDisposable
{
    private const int HotkeyId = 0x5356;
    private const uint ModControl = 0x0002;
    private const uint ModShift = 0x0004;
    private const uint ModNoRepeat = 0x4000;
    private const uint VirtualKeySpace = 0x20;
    private const int WmHotkey = 0x0312;
    private readonly HwndSource _source;
    private readonly Action _onPressed;
    private bool _registered;

    public GlobalHotkey(HwndSource source, Action onPressed)
    {
        _source = source;
        _onPressed = onPressed;
        _source.AddHook(WindowHook);
        _registered = RegisterHotKey(_source.Handle, HotkeyId, ModControl | ModShift | ModNoRepeat, VirtualKeySpace);
        if (!_registered)
        {
            _source.RemoveHook(WindowHook);
            throw new InvalidOperationException("Ctrl+Shift+Space could not be registered; another app may already use it.");
        }
    }

    public void Dispose()
    {
        if (_registered)
        {
            UnregisterHotKey(_source.Handle, HotkeyId);
            _registered = false;
        }
        _source.RemoveHook(WindowHook);
    }

    private IntPtr WindowHook(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == WmHotkey && wParam.ToInt32() == HotkeyId)
        {
            handled = true;
            _onPressed();
        }
        return IntPtr.Zero;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint virtualKey);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr window, int id);
}
