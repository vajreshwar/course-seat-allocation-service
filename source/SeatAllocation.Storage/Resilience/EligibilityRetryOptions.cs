namespace CourseWaitlist.Infrastructure.Resilience;

/// <summary>
/// Retry and timeout settings for the directory decorator (03-infrastructure §4, bound from
/// <c>Resilience:Directory</c>). Defaults are the spec values; <see cref="Validate"/> fails fast on bad input.
/// </summary>
public sealed class DirectoryResilienceOptions
{
    /// <summary>Total attempts including the first call. 1 means no retry. Range 1 to 10.</summary>
    public int MaxAttempts { get; init; } = 3;

    /// <summary>Base of the exponential backoff, in milliseconds. Must be 0 or more.</summary>
    public int BaseDelayMs { get; init; } = 100;

    /// <summary>Upper bound of any single backoff, in milliseconds. Must be at least <see cref="BaseDelayMs"/>.</summary>
    public int MaxDelayMs { get; init; } = 1000;

    /// <summary>Time limit for one attempt, in milliseconds. Must be at least 1.</summary>
    public int PerAttemptTimeoutMs { get; init; } = 1000;

    /// <summary>
    /// The longest one directory call can take: every attempt runs to its timeout, and every backoff is at its ceiling
    /// (03 §4, L-6). The request timeout must exceed this, or a slow directory is reported as 504 instead of 503.
    /// </summary>
    public TimeSpan WorstCaseDuration
    {
        get
        {
            double totalMs = (double)MaxAttempts * PerAttemptTimeoutMs;
            for (var retry = 0; retry < MaxAttempts - 1; retry++)
            {
                totalMs += Math.Min(MaxDelayMs, BaseDelayMs * Math.Pow(2, retry));
            }

            return TimeSpan.FromMilliseconds(totalMs);
        }
    }

    /// <summary>Checks every bound.</summary>
    /// <exception cref="ArgumentOutOfRangeException">A setting is outside its allowed range; the message names it.</exception>
    public void Validate()
    {
        if (MaxAttempts is < 1 or > 10)
        {
            throw new ArgumentOutOfRangeException(nameof(MaxAttempts), MaxAttempts, "Resilience:Directory:MaxAttempts must be between 1 and 10.");
        }

        if (BaseDelayMs < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(BaseDelayMs), BaseDelayMs, "Resilience:Directory:BaseDelayMs must be 0 or more.");
        }

        if (MaxDelayMs < BaseDelayMs)
        {
            throw new ArgumentOutOfRangeException(nameof(MaxDelayMs), MaxDelayMs, "Resilience:Directory:MaxDelayMs must be at least BaseDelayMs.");
        }

        if (PerAttemptTimeoutMs < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(PerAttemptTimeoutMs), PerAttemptTimeoutMs, "Resilience:Directory:PerAttemptTimeoutMs must be at least 1.");
        }
    }
}
