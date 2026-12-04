namespace Svaram.Core;

public interface IRecordingService : IDisposable
{
    bool IsRecording { get; }
    TimeSpan Elapsed { get; }

    Task StartAsync(CancellationToken cancellationToken = default);
    Task<RecordingResult> StopAsync();
    Task CancelAsync();
}
