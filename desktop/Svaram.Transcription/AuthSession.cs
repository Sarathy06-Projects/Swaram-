namespace Svaram.Transcription;

public sealed record AuthSession(string Email, string AccessToken, DateTimeOffset ExpiresAt);
