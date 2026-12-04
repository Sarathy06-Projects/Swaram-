namespace Svaram.Transcription;

public interface ISvaramAuthClient
{
    AuthSession? CurrentSession { get; }
    Task<AuthSession> SignInAsync(string email, string password, CancellationToken cancellationToken = default);
    Task<AuthSession> SignUpAsync(string name, string email, string password, CancellationToken cancellationToken = default);
    Task<string> GetAccessTokenAsync(CancellationToken cancellationToken = default);
    Task SignOutAsync(CancellationToken cancellationToken = default);
}
