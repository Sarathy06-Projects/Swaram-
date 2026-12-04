using Svaram.Core;

namespace Svaram.Tests;

public class RecordingDurationPolicyTests
{
    [Fact]
    public void HasReachedLimit_StopsAtTheConfiguredBoundary()
    {
        var policy = new RecordingDurationPolicy(TimeSpan.FromMinutes(5));

        Assert.False(policy.HasReachedLimit(TimeSpan.FromMinutes(5) - TimeSpan.FromMilliseconds(1)));
        Assert.True(policy.HasReachedLimit(TimeSpan.FromMinutes(5)));
        Assert.True(policy.HasReachedLimit(TimeSpan.FromMinutes(6)));
    }

    [Fact]
    public void Constructor_RejectsNonPositiveLimit()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new RecordingDurationPolicy(TimeSpan.Zero));
    }

    [Fact]
    public void HasReachedLimit_RejectsNegativeElapsedTime()
    {
        var policy = new RecordingDurationPolicy(TimeSpan.FromMinutes(5));

        Assert.Throws<ArgumentOutOfRangeException>(
            () => policy.HasReachedLimit(TimeSpan.FromSeconds(-1)));
    }
}
