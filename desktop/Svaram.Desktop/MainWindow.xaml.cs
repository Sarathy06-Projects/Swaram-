using System.Windows;
using System.Windows.Threading;
using System.ComponentModel;
using System.Windows.Interop;
using Svaram.Transcription;

namespace Svaram.Desktop;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel _viewModel;
    private readonly DispatcherTimer _elapsedTimer;
    private readonly ISvaramAuthClient _authClient;
    private readonly FloatingBubbleWindow _bubble;
    private GlobalHotkey? _hotkey;
    private TrayController? _tray;
    private bool _isExiting;

    public MainWindow(
        MainWindowViewModel viewModel,
        ISvaramAuthClient authClient,
        FloatingBubbleWindow bubble)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _authClient = authClient;
        _bubble = bubble;
        DataContext = viewModel;

        _elapsedTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        _elapsedTimer.Tick += (_, _) =>
        {
            _viewModel.RefreshElapsed();
            if (_viewModel.IsMaximumDurationReached)
            {
                _viewModel.StopAtLimitCommand.Execute(null);
            }
        };
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        SourceInitialized += OnSourceInitialized;
        Closing += OnClosing;
        Closed += OnClosed;
        _tray = new TrayController(this, () =>
        {
            _isExiting = true;
            System.Windows.Application.Current.Shutdown();
        });
    }

    public void CloseForExit()
    {
        _isExiting = true;
        Close();
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        var source = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
        if (source is null)
        {
            _viewModel.SetStatus("Global shortcut could not be initialized.");
            return;
        }
        try
        {
            _hotkey = new GlobalHotkey(source, _viewModel.ToggleRecordingFromShortcut);
        }
        catch (InvalidOperationException exception)
        {
            _viewModel.SetStatus(exception.Message);
        }
        _bubble.Show();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainWindowViewModel.IsRecording))
        {
            if (_viewModel.IsRecording)
            {
                _elapsedTimer.Start();
            }
            else
            {
                _elapsedTimer.Stop();
            }
        }
    }

    private async void OnAccountClick(object sender, RoutedEventArgs e)
    {
        if (_authClient.CurrentSession is not null)
        {
            try
            {
                await _authClient.SignOutAsync();
                _viewModel.NotifyAuthenticationChanged();
            }
            catch (Exception exception)
            {
                _viewModel.SetStatus($"Sign out failed: {exception.Message}");
            }
            return;
        }

        await ShowAuthenticationDialogAsync();
    }

    private async void OnTranscribeClick(object sender, RoutedEventArgs e)
    {
        if (_authClient.CurrentSession is null)
        {
            var authenticated = await ShowAuthenticationDialogAsync();
            if (!authenticated)
            {
                return;
            }
        }
        if (_viewModel.TranscribeCommand.CanExecute(null))
        {
            _viewModel.TranscribeCommand.Execute(null);
        }
        else
        {
            _viewModel.SetStatus("Stop a recording before transcribing it.");
        }
    }

    private Task<bool> ShowAuthenticationDialogAsync()
    {
        var dialog = new AuthWindow(_authClient) { Owner = this };
        var signedIn = dialog.ShowDialog() == true;
        _viewModel.NotifyAuthenticationChanged();
        return Task.FromResult(signedIn);
    }

    private void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (!_isExiting)
        {
            e.Cancel = true;
            Hide();
        }
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _hotkey?.Dispose();
        _tray?.Dispose();
        _bubble.CloseForExit();
    }
}