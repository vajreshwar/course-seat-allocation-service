using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace CourseWaitlist.Api.Health;

/// <summary>Registers and maps the health endpoints (04 §8).</summary>
internal static class HealthComposition
{
    /// <summary>Tag that marks the checks which make up readiness.</summary>
    private const string ReadyTag = "ready";

    /// <summary>Registers the readiness check: the offering can be read.</summary>
    public static IServiceCollection AddOfferingHealth(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddHealthChecks().AddCheck<OfferingHealthCheck>("offering", tags: [ReadyTag]);
        return services;
    }

    /// <summary>Maps <c>/health/live</c>, <c>/health/ready</c> and the <c>/health</c> alias.</summary>
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        // Liveness: the process is up. No dependency is checked.
        app.MapHealthChecks("/health/live", Options(_ => false));
        // Readiness: the offering can be read. Lock-free, so it never waits behind writes.
        app.MapHealthChecks("/health/ready", Options(check => check.Tags.Contains(ReadyTag)));
        // Alias for clients that expect a single endpoint (04 §1).
        app.MapHealthChecks("/health", Options(check => check.Tags.Contains(ReadyTag)));
        return app;
    }

    private static HealthCheckOptions Options(Func<HealthCheckRegistration, bool> predicate) =>
        new() { Predicate = predicate, ResponseWriter = HealthResponse.WriteAsync };
}
