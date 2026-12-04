using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Automation;

namespace Svaram.Desktop;

public sealed class TargetWindowService
{
    private IntPtr _targetWindow;
    private bool _targetIsPassword;
    private bool _targetIsUnverified;

    public bool HasTarget => _targetWindow != IntPtr.Zero;

    public void Capture()
    {
        var foreground = GetForegroundWindow();
        if (foreground == IntPtr.Zero)
        {
            _targetWindow = IntPtr.Zero;
            _targetIsUnverified = true;
            return;
        }

        GetWindowThreadProcessId(foreground, out var processId);
        if (processId == Environment.ProcessId)
        {
            _targetWindow = IntPtr.Zero;
            _targetIsPassword = false;
            _targetIsUnverified = false;
            return;
        }

        _targetWindow = foreground;
        (_targetIsPassword, _targetIsUnverified) = InspectFocusedControl();
    }

    public IntPtr GetUsableTarget()
    {
        if (_targetWindow == IntPtr.Zero || !IsWindow(_targetWindow))
        {
            throw new InvalidOperationException("The original target window is no longer available.");
        }
        if (_targetIsPassword)
        {
            throw new InvalidOperationException("Text was not inserted because the original field is a password field.");
        }
        if (_targetIsUnverified)
        {
            throw new InvalidOperationException("Svaram could not verify the original field is safe to receive text.");
        }

        GetWindowThreadProcessId(_targetWindow, out var processId);
        if (processId == Environment.ProcessId)
        {
            throw new InvalidOperationException("Text was not inserted into a Svaram window.");
        }
        return _targetWindow;
    }

    private static (bool IsPassword, bool IsUnverified) InspectFocusedControl()
    {
        try
        {
            var focused = AutomationElement.FocusedElement;
            return focused is null
                ? (false, true)
                : ((bool)focused.GetCurrentPropertyValue(AutomationElement.IsPasswordProperty), false);
        }
        catch (ElementNotAvailableException)
        {
            return (false, true);
        }
        catch (InvalidOperationException)
        {
            return (false, true);
        }
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

    [DllImport("user32.dll")]
    private static extern bool IsWindow(IntPtr window);
}
