namespace Svaram.Transcription;

public interface ISvaramTranscriptionClient
{
    Task<TranscriptionResult> TranscribeAsync(
        string audioFilePath,
        TimeSpan recordingDuration,
        CancellationToken cancellationToken = default);
}
