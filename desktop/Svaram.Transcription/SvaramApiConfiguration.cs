namespace Svaram.Transcription;

public sealed class SvaramApiConfiguration
{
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
        new(Environment.GetEnvironmentVariable("SVARAM_API_BASE_URL") ?? "http://localhost:3000");
}
