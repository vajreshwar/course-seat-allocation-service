using CourseWaitlist.Application.Enrollment;
using CourseWaitlist.Application.Ports;
using CourseWaitlist.Application.Telemetry;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CourseWaitlist.Application;

/// <summary>Registers the application module (05-cross-cutting NFR-15).</summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers <see cref="IEnrollmentService"/> as a singleton, so that every request shares one write gate.
    /// Retry settings come from <see cref="IOptions{TOptions}"/> of <see cref="ConcurrencyOptions"/>, which the
    /// host binds and validates at startup.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same collection, for chaining.</returns>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddSingleton<OfferingMetrics>();
        services.AddSingleton<IEnrollmentService>(sp => new EnrollmentService(
            sp.GetRequiredService<IOfferingRepository>(),
            sp.GetRequiredService<ILearnerDirectory>(),
            sp.GetRequiredService<ILogger<EnrollmentService>>(),
            sp.GetRequiredService<IOptions<ConcurrencyOptions>>().Value,
            sp.GetService<TimeProvider>() ?? TimeProvider.System,
            metrics: sp.GetRequiredService<OfferingMetrics>()));
        return services;
    }
}
