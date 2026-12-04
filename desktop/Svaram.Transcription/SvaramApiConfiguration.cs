namespace Svaram.Transcription;

public sealed class SvaramApiConfiguration
{
#if DEBUG
    private const string DefaultApiBaseUrl = "http://localhost:3000";
#else
    private const string DefaultApiBaseUrl = "https://svaram-backend.vercel.app";
#endif

    public SvaramApiConfiguration(string baseUrl)
    {
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttps && !uri.IsLoopback))
        {
            throw new ArgumentException("The API URL must be HTTPS, except for localhost development.", nameof(baseUrl));
        }

        BaseUri = new Uri(uri.AbsoluteUri.TrimEnd('/') + "/");
    }

    public Uri BaseUri { get; }

    public static SvaramApiConfiguration FromEnvironment() =>
        new(Environment.GetEnvironmentVariable("SVARAM_API_BASE_URL") ?? DefaultApiBaseUrl);
}
