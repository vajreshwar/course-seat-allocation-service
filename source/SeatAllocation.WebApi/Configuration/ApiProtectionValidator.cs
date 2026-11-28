using CourseWaitlist.Infrastructure.Resilience;
using Microsoft.Extensions.Options;

namespace CourseWaitlist.Api.Configuration;

/// <summary>Fails startup with a message naming the setting when a protection value is out of range (05 NFR-11).</summary>
internal sealed class ProtectionOptionsValidator(DirectoryResilienceOptions resilience) : IValidateOptions<ProtectionOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, ProtectionOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var failures = new List<string>();
        if (options.MaxRequestBodyBytes < 1)
        {
            failures.Add("Api:MaxRequestBodyBytes must be at least 1.");
        }

        if (options.RequestTimeoutSeconds < 1)
        {
            failures.Add("Api:RequestTimeoutSeconds must be at least 1.");
        }
        else if (TimeSpan.FromSeconds(options.RequestTimeoutSeconds) <= resilience.WorstCaseDuration)
        {
            // 04 §7: otherwise a failing directory would surface as 504 (timeout) instead of 503 (dependency unavailable).
            failures.Add(
                $"Api:RequestTimeoutSeconds ({options.RequestTimeoutSeconds}) must exceed the worst-case directory retry budget " +
                $"of {resilience.WorstCaseDuration.TotalSeconds:0.###} s (Resilience:Directory settings).");
        }

        if (options.RateLimit.PermitsPerWindow < 1)
        {
            failures.Add("Api:RateLimit:PermitsPerWindow must be at least 1.");
        }

        if (options.RateLimit.ReadPermitsPerWindow < 1)
        {
            failures.Add("Api:RateLimit:ReadPermitsPerWindow must be at least 1.");
        }

        if (options.RateLimit.WindowSeconds < 1)
        {
            failures.Add("Api:RateLimit:WindowSeconds must be at least 1.");
        }

        if (options.RateLimit.MaxTrackedClients < 1 || options.RateLimit.MaxTrackedClients > 1000000)
        {
            failures.Add("Api:RateLimit:MaxTrackedClients must be between 1 and 1000000.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
