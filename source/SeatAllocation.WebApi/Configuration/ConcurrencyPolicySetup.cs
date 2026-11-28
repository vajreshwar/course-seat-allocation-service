using CourseWaitlist.Application.Enrollment;
using Microsoft.Extensions.Options;

namespace CourseWaitlist.Api.Configuration;

/// <summary>Binds the "Concurrency" section and validates it at startup, so a bad value fails fast (05 NFR-11).</summary>
internal static class ConcurrencyComposition
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "Concurrency";

    /// <summary>Registers the concurrency options, their startup validation and the validator.</summary>
    public static IServiceCollection AddConcurrencyConfiguration(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<ConcurrencyOptions>()
            .Bind(configuration.GetSection(SectionName))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<ConcurrencyOptions>, ConcurrencyOptionsValidator>();
        return services;
    }
}
