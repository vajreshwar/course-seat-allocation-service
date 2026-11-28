namespace CourseWaitlist.Api.Protection;

/// <summary>The outcome of one token-bucket attempt.</summary>
/// <param name="IsAllowed">True when a token was consumed and the request may proceed.</param>
/// <param name="RetryAfter">When denied, the time until the next token is available (at least one second).</param>
internal readonly record struct BucketDecision(bool IsAllowed, TimeSpan RetryAfter)
{
    /// <summary>An allowed attempt. It carries no retry delay.</summary>
    public static readonly BucketDecision Allowed = new(true, TimeSpan.Zero);

    /// <summary>A denied attempt with the time to wait before retrying.</summary>
    /// <param name="retryAfter">Time until one token is available.</param>
    public static BucketDecision Denied(TimeSpan retryAfter) => new(false, retryAfter);
}
