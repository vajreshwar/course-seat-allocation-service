namespace CourseWaitlist.Api.Configuration;

/// <summary>
/// Token-bucket rate limits for writes (POST, DELETE) and reads (GET) (04 §7). Each limit is a burst size
/// (the bucket capacity) that refills at the same number of tokens per <see cref="WindowSeconds"/>, so a client
/// may burst up to the limit and then sustain it on average.
/// </summary>
public sealed class RateLimitOptions
{
    /// <summary>Write burst size, and tokens refilled per <see cref="WindowSeconds"/>, for write endpoints.</summary>
    public int PermitsPerWindow { get; set; } = 60;

    /// <summary>Read burst size, and tokens refilled per <see cref="WindowSeconds"/>, for read endpoints.</summary>
    public int ReadPermitsPerWindow { get; set; } = 120;

    /// <summary>Refill period in seconds: the time over which a full bucket refills from empty.</summary>
    public int WindowSeconds { get; set; } = 60;

    /// <summary>Most distinct client addresses tracked at once. Idle clients are pruned at the cap (04 §7, L-9).</summary>
    public int MaxTrackedClients { get; set; } = 10000;
}
