using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Svaram.Transcription;

public sealed class NeonManagedAuthClient : ISvaramAuthClient, IDisposable
{
    private readonly HttpClient _httpClient;
    private AuthSession? _currentSession;

    public NeonManagedAuthClient(SvaramApiConfiguration configuration)
        : this(configuration, CreateHttpHandler())
    {
    }

    internal NeonManagedAuthClient(SvaramApiConfiguration configuration, HttpMessageHandler handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        _httpClient = new HttpClient(handler) { BaseAddress = configuration.BaseUri };
        _httpClient.Timeout = TimeSpan.FromSeconds(20);
    }

    public AuthSession? CurrentSession => _currentSession;

    public Task<AuthSession> SignInAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default) =>
        AuthenticateAsync(
            "api/auth/sign-in/email",
            new { email, password },
            email,
            cancellationToken);

    public async Task<AuthSession> SignUpAsync(
        string name,
        string email,
        string password,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.PostAsJsonAsync(
            "api/auth/sign-up/email",
            new { name, email, password },
            cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw await CreateAuthExceptionAsync(response, cancellationToken);
        }

        return await RefreshSessionAsync(email, cancellationToken);
    }

    public async Task<string> GetAccessTokenAsync(CancellationToken cancellationToken = default)
    {
        if (_currentSession is null || _currentSession.ExpiresAt <= DateTimeOffset.UtcNow.AddMinutes(1))
        {
            var email = _currentSession?.Email ?? throw new InvalidOperationException("Sign in to Svaram first.");
            await RefreshSessionAsync(email, cancellationToken);
        }

        return _currentSession!.AccessToken;
    }

    public async Task SignOutAsync(CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.PostAsync("api/auth/sign-out", null, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw await CreateAuthExceptionAsync(response, cancellationToken);
        }
        _currentSession = null;
    }

    public void Dispose() => _httpClient.Dispose();

    private async Task<AuthSession> AuthenticateAsync(
        string path,
        object body,
        string email,
        CancellationToken cancellationToken)
    {
        using var response = await _httpClient.PostAsJsonAsync(path, body, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw await CreateAuthExceptionAsync(response, cancellationToken);
        }
        return await RefreshSessionAsync(email, cancellationToken);
    }

    private async Task<AuthSession> RefreshSessionAsync(
        string email,
        CancellationToken cancellationToken)
    {
        using var response = await _httpClient.GetAsync("api/auth/token", cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw await CreateAuthExceptionAsync(response, cancellationToken);
        }

        using var json = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync(cancellationToken),
            cancellationToken: cancellationToken);
        if (!json.RootElement.TryGetProperty("token", out var tokenValue) ||
            tokenValue.ValueKind != JsonValueKind.String ||
            string.IsNullOrWhiteSpace(tokenValue.GetString()))
        {
            throw new InvalidOperationException("The auth service returned no access token. Sign in again.");
        }

        var token = tokenValue.GetString()!;
        var expiresAt = GetTokenExpiry(token);
        _currentSession = new AuthSession(email, token, expiresAt);
        return _currentSession;
    }

    private static HttpMessageHandler CreateHttpHandler()
    {
        return new HttpClientHandler
        {
            CookieContainer = new CookieContainer(),
            UseCookies = true,
            AllowAutoRedirect = false,
        };
    }

    private static DateTimeOffset GetTokenExpiry(string token)
    {
        var segments = token.Split('.');
        if (segments.Length != 3)
        {
            throw new InvalidOperationException("The auth service returned an invalid JWT.");
        }
        var payload = segments[1].Replace('-', '+').Replace('_', '/');
        payload = payload.PadRight(payload.Length + ((4 - payload.Length % 4) % 4), '=');
        using var json = JsonDocument.Parse(Convert.FromBase64String(payload));
        if (!json.RootElement.TryGetProperty("exp", out var exp) || !exp.TryGetInt64(out var seconds))
        {
            throw new InvalidOperationException("The auth service returned a token without an expiry.");
        }
        return DateTimeOffset.FromUnixTimeSeconds(seconds);
    }

    private static async Task<Exception> CreateAuthExceptionAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var detail = "Authentication failed. Check your account and try again.";
        try
        {
            using var json = await JsonDocument.ParseAsync(
                await response.Content.ReadAsStreamAsync(cancellationToken),
                cancellationToken: cancellationToken);
            if (json.RootElement.TryGetProperty("message", out var message) &&
                message.ValueKind == JsonValueKind.String &&
                !string.IsNullOrWhiteSpace(message.GetString()))
            {
                detail = message.GetString()!;
            }
        }
        catch (JsonException)
        {
        }
        return new HttpRequestException(detail, null, response.StatusCode);
    }
}
