using System.Runtime.InteropServices;
using System.Threading;
using WpfClipboard = System.Windows.Clipboard;
using WpfTextDataFormat = System.Windows.TextDataFormat;

namespace Svaram.Desktop;

public sealed class TextInsertionService(TargetWindowService targetWindowService) : ITextInsertionService
{
    public void CaptureTarget() => targetWindowService.Capture();

    public async Task InsertAsync(string text, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(text))
        {
            throw new InvalidOperationException("There is no text to insert.");
        }

        var target = targetWindowService.GetUsableTarget();
        var priorClipboard = WpfClipboard.GetDataObject();
        var clipboardSequence = GetClipboardSequenceNumber();
        var insertedClipboardSequence = 0u;
        var restoreClipboard = false;

        try
        {
            if (!SetForegroundWindow(target))
            {
                throw new InvalidOperationException("Windows could not restore the original target application.");
            }

            await Task.Delay(150, cancellationToken);
            if (GetForegroundWindow() != target)
            {
                throw new InvalidOperationException("Focus changed; text was not inserted.");
            }

            WpfClipboard.SetText(text, WpfTextDataFormat.UnicodeText);
            insertedClipboardSequence = GetClipboardSequenceNumber();
            SendPasteShortcut();
            restoreClipboard = true;
            await Task.Delay(750, cancellationToken);
        }
        finally
        {
            if (restoreClipboard &&
                GetClipboardSequenceNumber() == insertedClipboardSequence &&
                insertedClipboardSequence != clipboardSequence)
            {
                if (priorClipboard is null)
                {
                    WpfClipboard.Clear();
                }
                else
                {
                    WpfClipboard.SetDataObject(priorClipboard, true);
                }
            }
        }
    }

    private static void SendPasteShortcut()
    {
        var inputs = new[]
        {
            new INPUT { Type = 1, Union = new InputUnion { Keyboard = new KEYBDINPUT { VirtualKey = 0x11 } } },
            new INPUT { Type = 1, Union = new InputUnion { Keyboard = new KEYBDINPUT { VirtualKey = 0x56 } } },
            new INPUT { Type = 1, Union = new InputUnion { Keyboard = new KEYBDINPUT { VirtualKey = 0x56, Flags = 0x0002 } } },
            new INPUT { Type = 1, Union = new InputUnion { Keyboard = new KEYBDINPUT { VirtualKey = 0x11, Flags = 0x0002 } } },
        };
        if (SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>()) != inputs.Length)
        {
            throw new InvalidOperationException("Windows did not accept the paste command.");
        }
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetForegroundWindow(IntPtr window);

    [DllImport("user32.dll")]
    private static extern uint GetClipboardSequenceNumber();

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint count, INPUT[] inputs, int size);

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint Type;
        public InputUnion Union;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)]
        public KEYBDINPUT Keyboard;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort VirtualKey;
        public ushort ScanCode;
        public uint Flags;
        public uint Time;
        public IntPtr ExtraInfo;
    }
}
