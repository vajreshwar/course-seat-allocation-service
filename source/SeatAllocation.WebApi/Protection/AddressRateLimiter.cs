using System.Threading.RateLimiting;

namespace CourseWaitlist.Api.Protection;

/// <summary>
/// Charges each request to the bucket named by its endpoint's <see cref="RateLimitBucket"/> metadata (04 §7).
/// Every request under <c>/api/v1</c> counts (04 §7), including unknown routes and wrong methods, which have no
/// endpoint metadata: those are charged to the reads bucket for GET, HEAD and OPTIONS and to the writes bucket
/// otherwise. Health and OpenAPI requests are not limited.
/// </summary>
internal sealed class ClientRateLimiter : PartitionedRateLimiter<HttpContext>
{
    private const string ApiBasePath = "/api/v1";

    private readonly IReadOnlyDictionary<string, ClientTokenBucketStore> _buckets;

    /// <summary>Creates the limiter over the named buckets.</summary>
    /// <param name="buckets">Bucket name to its per-client token-bucket store.</param>
    public ClientRateLimiter(IReadOnlyDictionary<string, ClientTokenBucketStore> buckets)
    {
        _buckets = buckets ?? throw new ArgumentNullException(nameof(buckets));
    }

    /// <inheritdoc />
    protected override RateLimitLease AttemptAcquireCore(HttpContext resource, int permitCount)
    {
        var name = BucketNameFor(resource);
        if (name is null || !_buckets.TryGetValue(name, out var store))
        {
            return UnlimitedLease.Instance;
        }

        var decision = store.Acquire(ClientAddress(resource));
        return new TokenBucketLease(decision.IsAllowed, decision.RetryAfter);
    }

    /// <inheritdoc />
    protected override ValueTask<RateLimitLease> AcquireAsyncCore(HttpContext resource, int permitCount, CancellationToken cancellationToken)
    {
        // Decisions are immediate (there is no queue), so there is nothing to await.
        return ValueTask.FromResult(AttemptAcquireCore(resource, permitCount));
    }

    /// <inheritdoc />
    public override RateLimiterStatistics? GetStatistics(HttpContext resource) => null;

    /// <summary>The bucket a request is charged to: its endpoint's bucket, else the method-based fallback; null when not limited.</summary>
    public static string? BucketNameFor(HttpContext context) =>
        context.GetEndpoint()?.Metadata.GetMetadata<RateLimitBucket>()?.Name ?? FallbackBucket(context.Request);

    /// <summary>The bucket for a request that matched no limited endpoint: null outside <c>/api/v1</c>.</summary>
    private static string? FallbackBucket(HttpRequest request)
    {
        if (!request.Path.StartsWithSegments(ApiBasePath, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method) || HttpMethods.IsOptions(request.Method)
            ? ProtectionComposition.ReadsPolicy
            : ProtectionComposition.WritesPolicy;
    }

    /// <summary>The client's address, normalized to IPv4 where mapped. Forwarded headers are never trusted (L-9).</summary>
    private static string ClientAddress(HttpContext context)
    {
        var address = context.Connection.RemoteIpAddress;
        if (address is null)
        {
            return "unknown";
        }

        // MapToIPv4 keeps only the low 32 bits of ANY IPv6 address, so it must be limited to the IPv4-mapped form
        // (::ffff:a.b.c.d). Otherwise unrelated IPv6 clients that share their low bits would share one bucket.
        return address.IsIPv4MappedToIPv6 ? address.MapToIPv4().ToString() : address.ToString();
    }

    /// <summary>A lease for requests that are not rate limited.</summary>
    private sealed class UnlimitedLease : RateLimitLease
    {
        /// <summary>The shared instance; it holds no state.</summary>
        public static readonly UnlimitedLease Instance = new();

        /// <inheritdoc />
        public override bool IsAcquired => true;

        /// <inheritdoc />
        public override IEnumerable<string> MetadataNames => [];

        /// <inheritdoc />
        public override bool TryGetMetadata(string metadataName, out object? metadata)
        {
            metadata = null;
            return false;
        }
    }
}
