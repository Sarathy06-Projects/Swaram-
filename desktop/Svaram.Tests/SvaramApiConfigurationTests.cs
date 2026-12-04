using Svaram.Transcription;

namespace Svaram.Tests;

public class SvaramApiConfigurationTests
{
    [Fact]
    public void FromEnvironment_UsesTheBuildDefaultWhenUnset()
    {
        const string variableName = "SVARAM_API_BASE_URL";
        var previousValue = Environment.GetEnvironmentVariable(variableName);

        try
        {
            Environment.SetEnvironmentVariable(variableName, null);
            var configuration = SvaramApiConfiguration.FromEnvironment();
#if DEBUG
            Assert.Equal("http://localhost:3000/", configuration.BaseUri.AbsoluteUri);
#else
            Assert.Equal("https://svaram-backend.vercel.app/", configuration.BaseUri.AbsoluteUri);
#endif
        }
        finally
        {
            Environment.SetEnvironmentVariable(variableName, previousValue);
        }
    }

    [Fact]
    public void FromEnvironment_PrefersTheConfiguredApiOrigin()
    {
        const string variableName = "SVARAM_API_BASE_URL";
        var previousValue = Environment.GetEnvironmentVariable(variableName);

        try
        {
            Environment.SetEnvironmentVariable(variableName, "https://api.example.test");
            var configuration = SvaramApiConfiguration.FromEnvironment();

            Assert.Equal("https://api.example.test/", configuration.BaseUri.AbsoluteUri);
        }
        finally
        {
            Environment.SetEnvironmentVariable(variableName, previousValue);
        }
    }
}
