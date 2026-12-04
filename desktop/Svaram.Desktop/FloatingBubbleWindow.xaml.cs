using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using Forms = System.Windows.Forms;

namespace Svaram.Desktop;

public partial class FloatingBubbleWindow : Window
{
    private readonly MainWindowViewModel _viewModel;
    private readonly string _positionFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Svaram",
        "bubble-position.json");
    private bool _isExiting;

    public FloatingBubbleWindow(MainWindowViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;
        SourceInitialized += OnSourceInitialized;
        _viewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(MainWindowViewModel.IsRecording))
            {
                BubbleButton.Background = _viewModel.IsRecording
                    ? System.Windows.Media.Brushes.IndianRed
                    : new System.Windows.Media.SolidColorBrush(
                        System.Windows.Media.Color.FromRgb(40, 98, 71));
            }
        };
    }

    public void CloseForExit()
    {
        _isExiting = true;
        Close();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Left = SystemParameters.WorkArea.Right - Width - 24;
        Top = SystemParameters.WorkArea.Bottom - Height - 100;
        LoadSavedPosition();
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        var style = GetWindowLong(hwnd, -20);
        SetWindowLong(hwnd, -20, style | 0x08000000);
        SourceInitialized -= OnSourceInitialized;
    }

    private void OnClick(object sender, RoutedEventArgs e)
    {
        if (_viewModel.IsRecording)
        {
            _viewModel.StopCommand.Execute(null);
        }
        else
        {
            _viewModel.CaptureTextTarget();
            _viewModel.StartCommand.Execute(null);
        }
    }

    private void OnDrag(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
            SavePosition();
        }
    }

    private void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (!_isExiting)
        {
            e.Cancel = true;
            Hide();
        }
    }

    private void LoadSavedPosition()
    {
        try
        {
            if (!File.Exists(_positionFile))
            {
                return;
            }
            var position = JsonSerializer.Deserialize<BubblePosition>(File.ReadAllText(_positionFile));
            if (position is null)
            {
                return;
            }
            var screen = Forms.Screen.AllScreens.FirstOrDefault(candidate =>
                position.Left >= candidate.WorkingArea.Left &&
                position.Left < candidate.WorkingArea.Right &&
                position.Top >= candidate.WorkingArea.Top &&
                position.Top < candidate.WorkingArea.Bottom);
            if (screen is not null)
            {
                Left = position.Left;
                Top = position.Top;
            }
        }
        catch (IOException)
        {
        }
        catch (JsonException)
        {
        }
    }

    private void SavePosition()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_positionFile)!);
        File.WriteAllText(_positionFile, JsonSerializer.Serialize(new BubblePosition(Left, Top)));
    }

    private sealed record BubblePosition(double Left, double Top);

    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern IntPtr GetWindowLongPtr(IntPtr window, int index);

    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern IntPtr SetWindowLongPtr(IntPtr window, int index, IntPtr value);

    private static int GetWindowLong(IntPtr window, int index) => IntPtr.Size == 8
        ? (int)GetWindowLongPtr(window, index).ToInt64()
        : GetWindowLong32(window, index);

    private static void SetWindowLong(IntPtr window, int index, int value)
    {
        if (IntPtr.Size == 8)
        {
            SetWindowLongPtr(window, index, new IntPtr(value));
        }
        else
        {
            SetWindowLong32(window, index, value);
        }
    }

    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong32(IntPtr window, int index);

    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
    private static extern int SetWindowLong32(IntPtr window, int index, int value);
}
