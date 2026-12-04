using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Svaram.Core;
using Svaram.Transcription;
using WpfClipboard = System.Windows.Clipboard;
using WpfTextDataFormat = System.Windows.TextDataFormat;

namespace Svaram.Desktop;

public sealed class MainWindowViewModel : INotifyPropertyChanged
{
    private readonly IRecordingService _recordingService;
    private readonly RecordingDurationPolicy _durationPolicy;
    private readonly ISvaramAuthClient _authClient;
    private readonly ISvaramTranscriptionClient _transcriptionClient;
    private readonly ITextInsertionService _textInsertionService;
    private string _status = "Ready. Recording starts only when you choose Start.";
    private string _elapsedText = "00:00";
    private bool _isRecording;
    private bool _isTranscribing;
    private string? _savedFilePath;
    private string _transcript = string.Empty;
    private string _language = string.Empty;
    private TimeSpan _recordingDuration;

    public MainWindowViewModel(
        IRecordingService recordingService,
        RecordingDurationPolicy durationPolicy,
        ISvaramAuthClient authClient,
        ISvaramTranscriptionClient transcriptionClient,
        ITextInsertionService textInsertionService)
    {
        _recordingService = recordingService;
        _durationPolicy = durationPolicy;
        _authClient = authClient;
        _transcriptionClient = transcriptionClient;
        _textInsertionService = textInsertionService;
        StartCommand = new AsyncCommand(StartAsync, () => !IsRecording);
        StopCommand = new AsyncCommand(() => FinishRecordingAsync(false), () => IsRecording);
        StopAtLimitCommand = new AsyncCommand(() => FinishRecordingAsync(true), () => IsRecording);
        CancelCommand = new AsyncCommand(CancelAsync, () => IsRecording);
        TranscribeCommand = new AsyncCommand(TranscribeAsync, () => SavedFilePath is not null && !IsTranscribing);
        InsertCommand = new AsyncCommand(InsertAsync, () => !string.IsNullOrWhiteSpace(Transcript));
        CopyCommand = new AsyncCommand(CopyAsync, () => !string.IsNullOrWhiteSpace(Transcript));
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ICommand StartCommand { get; }
    public ICommand StopCommand { get; }
    public ICommand StopAtLimitCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand TranscribeCommand { get; }
    public ICommand InsertCommand { get; }
    public ICommand CopyCommand { get; }

    public bool IsAuthenticated => _authClient.CurrentSession is not null;
    public string AccountText => _authClient.CurrentSession is { } session
        ? $"Signed in as {session.Email}"
        : "Not signed in";

    public string Status
    {
        get => _status;
        private set => SetField(ref _status, value);
    }

    public string ElapsedText
    {
        get => _elapsedText;
        private set => SetField(ref _elapsedText, value);
    }

    public bool IsRecording
    {
        get => _isRecording;
        private set
        {
            if (SetField(ref _isRecording, value))
            {
                NotifyCommandsCanExecuteChanged();
            }
        }
    }

    public bool IsTranscribing
    {
        get => _isTranscribing;
        private set
        {
            if (SetField(ref _isTranscribing, value))
            {
                ((AsyncCommand)TranscribeCommand).NotifyCanExecuteChanged();
            }
        }
    }

    public string? SavedFilePath
    {
        get => _savedFilePath;
        private set
        {
            if (SetField(ref _savedFilePath, value))
            {
                ((AsyncCommand)TranscribeCommand).NotifyCanExecuteChanged();
            }
        }
    }

    public string Transcript
    {
        get => _transcript;
        set
        {
            if (SetField(ref _transcript, value))
            {
                ((AsyncCommand)InsertCommand).NotifyCanExecuteChanged();
                ((AsyncCommand)CopyCommand).NotifyCanExecuteChanged();
                OnPropertyChanged(nameof(WordCount));
                OnPropertyChanged(nameof(CharacterCount));
            }
        }
    }

    public string Language
    {
        get => _language;
        private set => SetField(ref _language, value);
    }

    public int WordCount => string.IsNullOrWhiteSpace(Transcript)
        ? 0
        : Transcript.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;

    public int CharacterCount => Transcript.Length;

    public string DurationText => _recordingDuration.ToString(@"mm\:ss");

    public void CaptureTextTarget() => _textInsertionService.CaptureTarget();

    public void ToggleRecordingFromShortcut()
    {
        if (IsTranscribing)
        {
            Status = "Wait for the current transcription to finish.";
            return;
        }
        if (IsRecording)
        {
            StopCommand.Execute(null);
            return;
        }
        CaptureTextTarget();
        StartCommand.Execute(null);
    }

    public void NotifyAuthenticationChanged()
    {
        OnPropertyChanged(nameof(IsAuthenticated));
        OnPropertyChanged(nameof(AccountText));
    }

    public void SetStatus(string status)
    {
        Status = status;
    }

    public bool IsMaximumDurationReached =>
        IsRecording && _durationPolicy.HasReachedLimit(_recordingService.Elapsed);

    public void UpdateElapsed(TimeSpan elapsed)
    {
        ElapsedText = elapsed.ToString(@"mm\:ss");
    }

    public void RefreshElapsed()
    {
        UpdateElapsed(_recordingService.Elapsed);
    }

    private async Task StartAsync()
    {
        try
        {
            SavedFilePath = null;
            Transcript = string.Empty;
            Language = string.Empty;
            await _recordingService.StartAsync();
            IsRecording = true;
            Status = "Recording locally. Nothing is being uploaded.";
        }
        catch (Exception exception)
        {
            Status = $"Could not start recording: {exception.Message}";
        }
    }

    private async Task FinishRecordingAsync(bool maximumDurationReached)
    {
        try
        {
            var result = await _recordingService.StopAsync();
            IsRecording = false;
            UpdateElapsed(result.Duration);
            _recordingDuration = result.Duration;
            OnPropertyChanged(nameof(DurationText));
            SavedFilePath = result.FilePath;
            Status = maximumDurationReached
                ? "The five-minute local limit was reached. Recording saved; cloud transcription is not connected yet."
                : "Recording saved locally. Cloud transcription is not connected yet.";
        }
        catch (Exception exception)
        {
            IsRecording = _recordingService.IsRecording;
            Status = $"Could not finish recording: {exception.Message}";
        }
    }

    private async Task CancelAsync()
    {
        try
        {
            await _recordingService.CancelAsync();
            IsRecording = false;
            ElapsedText = "00:00";
            SavedFilePath = null;
            Status = "Recording cancelled and temporary audio deleted.";
        }
        catch (Exception exception)
        {
            IsRecording = _recordingService.IsRecording;
            Status = $"Could not cancel recording: {exception.Message}";
        }
    }

    private async Task TranscribeAsync()
    {
        if (!IsAuthenticated)
        {
            Status = "Sign in before starting cloud transcription.";
            return;
        }
        if (SavedFilePath is null)
        {
            Status = "There is no saved recording to transcribe.";
            return;
        }

        IsTranscribing = true;
        Status = "Requesting authorization and uploading the stopped recording…";
        try
        {
            var result = await _transcriptionClient.TranscribeAsync(
                SavedFilePath,
                _recordingDuration);
            Transcript = result.Transcript;
            Language = result.DetectedLanguage ?? "Multilingual";
            var audioFilePath = SavedFilePath;
            SavedFilePath = null;
            if (File.Exists(audioFilePath))
            {
                File.Delete(audioFilePath);
            }
            Status = "Transcription complete. Review or edit the text before inserting.";
        }
        catch (Exception exception)
        {
            Status = $"Transcription did not complete. The recording was retained for retry. {exception.Message}";
        }
        finally
        {
            IsTranscribing = false;
        }
    }

    private async Task InsertAsync()
    {
        try
        {
            await _textInsertionService.InsertAsync(Transcript);
            Status = "Text inserted into the original application.";
        }
        catch (Exception exception)
        {
            Status = $"Text could not be inserted. Use Copy instead. {exception.Message}";
        }
    }

    private Task CopyAsync()
    {
        try
        {
            WpfClipboard.SetText(Transcript, WpfTextDataFormat.UnicodeText);
            Status = "Transcript copied.";
        }
        catch (Exception exception)
        {
            Status = $"Could not copy the transcript: {exception.Message}";
        }
        return Task.CompletedTask;
    }

    private void NotifyCommandsCanExecuteChanged()
    {
        ((AsyncCommand)StartCommand).NotifyCanExecuteChanged();
        ((AsyncCommand)StopCommand).NotifyCanExecuteChanged();
        ((AsyncCommand)StopAtLimitCommand).NotifyCanExecuteChanged();
        ((AsyncCommand)CancelCommand).NotifyCanExecuteChanged();
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        return true;
    }
}
