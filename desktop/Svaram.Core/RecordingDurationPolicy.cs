namespace Svaram.Core;

public sealed class RecordingDurationPolicy
{
    public RecordingDurationPolicy(TimeSpan maximumDuration)
    {
        if (maximumDuration <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maximumDuration),
                "The maximum recording duration must be greater than zero.");
        }

        MaximumDuration = maximumDuration;
    }

    public TimeSpan MaximumDuration { get; }

    public bool HasReachedLimit(TimeSpan elapsed)
    {
        if (elapsed < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(elapsed),
                "Elapsed recording time cannot be negative.");
        }

        return elapsed >= MaximumDuration;
    }
}
