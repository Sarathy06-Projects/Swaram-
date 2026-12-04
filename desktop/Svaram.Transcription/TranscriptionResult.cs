namespace Svaram.Transcription;

public sealed record TranscriptionResult(
    string SessionId,
    string ProviderRequestId,
    string Transcript,
    double DurationSeconds,
    string? DetectedLanguage);
