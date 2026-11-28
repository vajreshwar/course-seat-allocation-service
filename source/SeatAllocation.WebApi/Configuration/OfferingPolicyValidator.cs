using Microsoft.Extensions.Options;

namespace CourseWaitlist.Api.Configuration;

/// <summary>Validates <see cref="OfferingOptions"/> at startup (ValidateOnStart). Errors name the setting.</summary>
internal sealed class OfferingOptionsValidator : IValidateOptions<OfferingOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, OfferingOptions options) =>
        OfferingRulesFactory.TryBuild(options, out _, out var error)
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(error);
}
