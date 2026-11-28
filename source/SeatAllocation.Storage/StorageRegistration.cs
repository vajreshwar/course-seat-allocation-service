using CourseWaitlist.Application.Ports;
using CourseWaitlist.Domain.Offerings;
using CourseWaitlist.Domain.ValueObjects;
using CourseWaitlist.Infrastructure.Resilience;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace CourseWaitlist.Infrastructure;

/// <summary>Registers the in-memory adapters (05-cross-cutting NFR-15). The only public member of this module.</summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers the in-memory repository and directory as singletons, seeded with the given learners.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="rules">The offering's rules, already validated by the host.</param>
    /// <param name="seed">Demo learners as (ID, completed course codes). Empty in production.</param>
    /// <returns>The same collection, for chaining.</returns>
    /// <exception cref="ArgumentException">A seed learner or course code is invalid (configuration error).</exception>
    public static IServiceCollection AddInMemoryInfrastructure(
        this IServiceCollection services,
        OfferingRules rules,
        IEnumerable<(string Id, IEnumerable<string> Completed)> seed)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(seed);

        var directory = new InMemoryLearnerDirectory();
        foreach (var (id, completed) in seed)
        {
            directory.AddLearner(LearnerId.Create(id), completed.Select(CourseCode.Create));
        }

        services.AddSingleton<IOfferingRepository>(new InMemoryOfferingRepository(rules));
        services.AddSingleton<ILearnerDirectory>(directory);
        return services;
    }

    /// <summary>
    /// Wraps the registered <see cref="ILearnerDirectory"/> in the retry and timeout decorator (Tier 2, 03 §4).
    /// Call after <see cref="AddInMemoryInfrastructure"/>. The original registration becomes the inner directory.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="options">Validated retry and timeout settings.</param>
    /// <returns>The same collection, for chaining.</returns>
    /// <exception cref="InvalidOperationException">No <see cref="ILearnerDirectory"/> is registered, or its registration is neither an instance nor a factory.</exception>
    public static IServiceCollection AddResilientLearnerDirectory(
        this IServiceCollection services,
        DirectoryResilienceOptions options)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(options);
        options.Validate();
        // Default clock for the retry delays and timeouts; tests may register a fake before this call.
        services.TryAddSingleton(TimeProvider.System);

        var original = services.LastOrDefault(d => d.ServiceType == typeof(ILearnerDirectory))
            ?? throw new InvalidOperationException("Register ILearnerDirectory before adding the resilience decorator.");
        services.Remove(original);

        services.AddSingleton<ILearnerDirectory>(sp => new ResilientLearnerDirectory(
            ResolveOriginal(sp, original),
            options,
            sp.GetRequiredService<TimeProvider>(),
            sp.GetRequiredService<ILogger<ResilientLearnerDirectory>>(),
            metrics: sp.GetService<CourseWaitlist.Application.Telemetry.OfferingMetrics>()));
        return services;
    }

    private static ILearnerDirectory ResolveOriginal(IServiceProvider sp, ServiceDescriptor original)
    {
        if (original.ImplementationInstance is ILearnerDirectory instance)
        {
            return instance;
        }

        if (original.ImplementationFactory is not null)
        {
            return (ILearnerDirectory)original.ImplementationFactory(sp);
        }

        throw new InvalidOperationException("The original ILearnerDirectory registration must be an instance or a factory.");
    }
}
