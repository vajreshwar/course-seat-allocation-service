using CourseWaitlist.Application.Ports;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace CourseWaitlist.Api.Health;

/// <summary>Readiness: the offering can be read from the repository (04-api §8). Lock-free, so it never waits behind writes.</summary>
internal sealed class OfferingHealthCheck(IOfferingRepository repository) : IHealthCheck
{
    /// <inheritdoc />
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken)
    {
        await repository.GetAsync(cancellationToken);
        return HealthCheckResult.Healthy("The offering can be read.");
    }
}
