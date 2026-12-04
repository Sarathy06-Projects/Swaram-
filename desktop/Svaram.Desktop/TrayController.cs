using System.Drawing;
using Forms = System.Windows.Forms;

namespace Svaram.Desktop;

public sealed class TrayController : IDisposable
{
    private readonly Forms.NotifyIcon _icon;
    private readonly MainWindow _mainWindow;

    public TrayController(MainWindow mainWindow, Action exitApplication)
    {
        _mainWindow = mainWindow;
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Open Svaram", null, (_, _) => ShowWindow());
        menu.Items.Add("Exit", null, (_, _) => exitApplication());

        _icon = new Forms.NotifyIcon
        {
            Text = "Svaram",
            Icon = SystemIcons.Application,
            ContextMenuStrip = menu,
            Visible = true,
        };
        _icon.DoubleClick += (_, _) => ShowWindow();
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
    }

    private void ShowWindow()
    {
        _mainWindow.Show();
        if (_mainWindow.WindowState == System.Windows.WindowState.Minimized)
        {
            _mainWindow.WindowState = System.Windows.WindowState.Normal;
        }
        _mainWindow.Activate();
    }
}
