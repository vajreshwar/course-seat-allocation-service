using System.Threading.RateLimiting;
using CourseWaitlist.Api.Endpoints;
using CourseWaitlist.Application.Telemetry;
using Microsoft.AspNetCore.RateLimiting;

namespace CourseWaitlist.Api.Protection;

/// <summary>Writes the 429 response for a rejected request and records the rejection (04 §7, A-12).</summary>
/// <remarks>Registered as a singleton, so its logger is created once rather than per rejection.</remarks>
internal sealed class RateLimitRejectionHandler(ILogger<RateLimitRejectionHandler> logger, OfferingMetrics metrics)
{
    /// <summary>Bucket name used when the rejected request resolves to no bucket (should not happen).</summary>
    private const string UnknownBucket = "unknown";

    /// <summary>Writes Retry-After from the lease, logs the rejected bucket without the address, and writes the problem.</summary>
    public async ValueTask HandleAsync(OnRejectedContext context, CancellationToken token)
    {
        var http = context.HttpContext;
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            var seconds = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds));
            http.Response.Headers.RetryAfter = seconds.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        // Same resolution as the limiter itself, so the logged bucket is exactly the one that was charged.
        var bucket = ClientRateLimiter.BucketNameFor(http) ?? UnknownBucket;
        RateLimitLog.Rejected(logger, bucket, http.Request.Method);
        metrics.RecordRateLimitRejection(bucket);

        await ApiResults.Problem(http, StatusCodes.Status429TooManyRequests, "rate_limited", "Too many requests",
            "Rate limit exceeded. Wait for the Retry-After period and try again.").ExecuteAsync(http);
    }
}
