using System.Threading.RateLimiting;

namespace CourseWaitlist.Api.Protection;

/// <summary>
/// The global limiter registered with ASP.NET Core. It forwards each request to the singleton
/// <see cref="ClientRateLimiter"/>, resolved from the request's own services, so the limiter takes the injected
/// <see cref="TimeProvider"/> rather than capturing the system clock at startup, and tests can move a fake clock.
/// </summary>
internal sealed class ServiceResolvingRateLimiter : PartitionedRateLimiter<HttpContext>
{
    /// <inheritdoc />
    protected override RateLimitLease AttemptAcquireCore(HttpContext resource, int permitCount) =>
        Resolve(resource).AttemptAcquire(resource, permitCount);

    /// <inheritdoc />
    protected override ValueTask<RateLimitLease> AcquireAsyncCore(HttpContext resource, int permitCount, CancellationToken cancellationToken) =>
        Resolve(resource).AcquireAsync(resource, permitCount, cancellationToken);

    /// <inheritdoc />
    public override RateLimiterStatistics? GetStatistics(HttpContext resource) => null;

    private static ClientRateLimiter Resolve(HttpContext context) =>
        context.RequestServices.GetRequiredService<ClientRateLimiter>();
}
