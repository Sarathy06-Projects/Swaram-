using System.Diagnostics;
using System.IO;
using NAudio.Wave;
using Svaram.Core;

namespace Svaram.Audio;

public sealed class WaveRecordingService : IRecordingService
{
    private readonly object _sync = new();
    private WaveInEvent? _capture;
    private WaveFileWriter? _writer;
    private TaskCompletionSource<StoppedEventArgs>? _stopped;
    private Stopwatch? _stopwatch;
    private string? _filePath;

    public bool IsRecording
    {
        get
        {
            lock (_sync)
            {
                return _capture is not null;
            }
        }
    }

    public TimeSpan Elapsed
    {
        get
        {
            lock (_sync)
            {
                return _stopwatch?.Elapsed ?? TimeSpan.Zero;
            }
        }
    }

    public Task StartAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_sync)
        {
            if (_capture is not null)
            {
                throw new InvalidOperationException("A recording is already in progress.");
            }

            var directory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Svaram",
                "recordings");
            Directory.CreateDirectory(directory);

            _filePath = Path.Combine(directory, $"{Guid.NewGuid():N}.wav");
            _stopped = new TaskCompletionSource<StoppedEventArgs>(
                TaskCreationOptions.RunContinuationsAsynchronously);

            var capture = new WaveInEvent
            {
                WaveFormat = new WaveFormat(44100, 16, 1),
                BufferMilliseconds = 100,
                NumberOfBuffers = 3
            };
            var writer = new WaveFileWriter(_filePath, capture.WaveFormat);

            capture.DataAvailable += OnDataAvailable;
            capture.RecordingStopped += OnRecordingStopped;
            _capture = capture;
            _writer = writer;
            _stopwatch = Stopwatch.StartNew();

            try
            {
                capture.StartRecording();
            }
            catch
            {
                capture.DataAvailable -= OnDataAvailable;
                capture.RecordingStopped -= OnRecordingStopped;
                capture.Dispose();
                writer.Dispose();
                File.Delete(_filePath);
                _capture = null;
                _writer = null;
                _stopped = null;
                _stopwatch = null;
                _filePath = null;
                throw;
            }
        }

        return Task.CompletedTask;
    }

    public async Task<RecordingResult> StopAsync()
    {
        WaveInEvent capture;
        Task<StoppedEventArgs> stoppedTask;

        lock (_sync)
        {
            capture = _capture ?? throw new InvalidOperationException("No recording is in progress.");
            stoppedTask = _stopped!.Task;
        }

        capture.StopRecording();
        var stopped = await stoppedTask.ConfigureAwait(false);
        string filePath;
        TimeSpan duration;

        lock (_sync)
        {
            filePath = _filePath!;
            duration = _stopwatch!.Elapsed;
            capture.DataAvailable -= OnDataAvailable;
            capture.RecordingStopped -= OnRecordingStopped;
            _writer!.Dispose();
            capture.Dispose();
            _capture = null;
            _writer = null;
            _stopped = null;
            _stopwatch = null;
            _filePath = null;
        }

        if (stopped.Exception is not null)
        {
            throw new IOException($"Recording stopped unexpectedly. The audio file was retained at {filePath}.", stopped.Exception);
        }

        return new RecordingResult(filePath, duration);
    }

    public async Task CancelAsync()
    {
        if (!IsRecording)
        {
            return;
        }

        var result = await StopAsync().ConfigureAwait(false);
        File.Delete(result.FilePath);
    }

    public void Dispose()
    {
        if (IsRecording)
        {
            StopAsync().GetAwaiter().GetResult();
        }
    }

    private void OnDataAvailable(object? sender, WaveInEventArgs args)
    {
        lock (_sync)
        {
            _writer?.Write(args.Buffer, 0, args.BytesRecorded);
        }
    }

    private void OnRecordingStopped(object? sender, StoppedEventArgs args)
    {
        lock (_sync)
        {
            _stopped?.TrySetResult(args);
        }
    }
}
