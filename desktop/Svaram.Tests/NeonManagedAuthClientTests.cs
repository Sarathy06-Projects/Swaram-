using System.Net;
using System.Text;
using System.Text.Json;
using Svaram.Transcription;

namespace Svaram.Tests;

public class NeonManagedAuthClientTests
{
    [Fact]
    public async Task SignInAsync_RetrievesAccessTokenFromTheTokenEndpoint()
    {
        var token = CreateJwt(DateTimeOffset.UtcNow.AddMinutes(10));
        var handler = new AuthResponseHandler(token);
        using var client = new NeonManagedAuthClient(
            new SvaramApiConfiguration("https://api.example.test"),
            handler);

        var session = await client.SignInAsync("user@example.test", "password");

        Assert.Equal(token, session.AccessToken);
        Assert.Equal(
            new[] { "/api/auth/sign-in/email", "/api/auth/token" },
            handler.RequestPaths);
    }

    private static string CreateJwt(DateTimeOffset expiry)
    {
        var header = Encode("{}");
        var payload = Encode(JsonSerializer.Serialize(new { exp = expiry.ToUnixTimeSeconds() }));
        return $"{header}.{payload}.signature";
    }

    private static string Encode(string value) =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes(value))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');

    private sealed class AuthResponseHandler(string token) : HttpMessageHandler
    {
        public List<string> RequestPaths { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestPaths.Add(request.RequestUri!.AbsolutePath);
            var content = request.RequestUri.AbsolutePath.EndsWith("/token", StringComparison.Ordinal)
                ? JsonSerializer.Serialize(new { token })
                : "{}";
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(content, Encoding.UTF8, "application/json"),
            });
        }
    }
}
