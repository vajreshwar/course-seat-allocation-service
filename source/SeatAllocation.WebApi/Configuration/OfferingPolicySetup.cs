using CourseWaitlist.Infrastructure;
using CourseWaitlist.Infrastructure.Resilience;
using Microsoft.Extensions.Options;

namespace CourseWaitlist.Api.Configuration;

/// <summary>Registers the offering settings, their startup validation and the in-memory seed data.</summary>
internal static class OfferingComposition
{
    /// <summary>Binds and validates the "Offering" section and registers the in-memory adapters seeded from "Learners".</summary>
    public static IServiceCollection AddOfferingConfiguration(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<OfferingOptions>()
            .Bind(configuration.GetSection(OfferingOptions.SectionName))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<OfferingOptions>, OfferingOptionsValidator>();

        var offering = configuration.GetSection(OfferingOptions.SectionName).Get<OfferingOptions>() ?? new OfferingOptions();
        var rules = OfferingRulesFactory.Build(offering);

        var learners = configuration.GetSection("Learners").Get<List<LearnerSeed>>() ?? [];
        var seed = learners.Select(learner => (
            Id: learner.Id ?? string.Empty,
            Completed: (IEnumerable<string>)(learner.Completed ?? [])));

        var resilience = configuration.GetSection("Resilience:Directory").Get<DirectoryResilienceOptions>()
            ?? new DirectoryResilienceOptions();
        // Registered as a value so the protection validator can check the request timeout against the retry budget (04 §7).
        services.AddSingleton(resilience);
        return services
            .AddInMemoryInfrastructure(rules, seed)
            .AddResilientLearnerDirectory(resilience);
    }
}
