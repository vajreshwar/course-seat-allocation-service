namespace CourseWaitlist.Application.Enrollment;

/// <summary>
/// Settings for optimistic-concurrency retries (02-application §7, 05 NFR-11). Bound from configuration by the host.
/// </summary>
public sealed class ConcurrencyOptions
{
    /// <summary>Retries after the first attempt when a write conflicts. Valid range 0 to 10.</summary>
    public int MaxConflictRetries { get; init; } = 3;

    /// <summary>Base of the exponential backoff in milliseconds. Valid range 0 or more.</summary>
    public int ConflictBackoffBaseMs { get; init; } = 20;

    /// <summary>Upper bound of any single backoff in milliseconds. Valid range 0 or more.</summary>
    public int ConflictBackoffCapMs { get; init; } = 1000;

    /// <summary>Checks the documented ranges.</summary>
    /// <exception cref="ArgumentOutOfRangeException">A value is outside its documented range.</exception>
    public void Validate()
    {
        if (MaxConflictRetries is < 0 or > 10)
        {
            throw new ArgumentOutOfRangeException(nameof(MaxConflictRetries), "Concurrency:MaxConflictRetries must be 0 to 10.");
        }

        if (ConflictBackoffBaseMs < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ConflictBackoffBaseMs), "Concurrency:ConflictBackoffBaseMs must be 0 or more.");
        }

        if (ConflictBackoffCapMs < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ConflictBackoffCapMs), "Concurrency:ConflictBackoffCapMs must be 0 or more.");
        }

        if (ConflictBackoffCapMs < ConflictBackoffBaseMs)
        {
            throw new ArgumentOutOfRangeException(nameof(ConflictBackoffCapMs),
                "Concurrency:ConflictBackoffCapMs must be at least Concurrency:ConflictBackoffBaseMs.");
        }
    }
}
