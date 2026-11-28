using System.Threading.RateLimiting;

namespace CourseWaitlist.Api.Protection;

/// <summary>
/// The framework lease for one token-bucket decision. A denied lease exposes <see cref="MetadataName.RetryAfter"/>
/// so the rejection handler can write the Retry-After header (04 §7).
/// </summary>
/// <param name="isAcquired">True when a token was consumed.</param>
/// <param name="retryAfter">Time until the next token, meaningful only when not acquired.</param>
internal sealed class TokenBucketLease(bool isAcquired, TimeSpan retryAfter) : RateLimitLease
{
    /// <inheritdoc />
    public override bool IsAcquired { get; } = isAcquired;

    /// <inheritdoc />
    public override IEnumerable<string> MetadataNames =>
        IsAcquired ? [] : [MetadataName.RetryAfter.Name];

    /// <inheritdoc />
    public override bool TryGetMetadata(string metadataName, out object? metadata)
    {
        if (!IsAcquired && metadataName == MetadataName.RetryAfter.Name)
        {
            metadata = retryAfter;
            return true;
        }

        metadata = null;
        return false;
    }
}
