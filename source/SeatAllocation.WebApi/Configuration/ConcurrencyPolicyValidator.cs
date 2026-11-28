using CourseWaitlist.Application.Enrollment;
using Microsoft.Extensions.Options;

namespace CourseWaitlist.Api.Configuration;

/// <summary>Reports a configuration error as a startup failure, using the domain's own range checks.</summary>
internal sealed class ConcurrencyOptionsValidator : IValidateOptions<ConcurrencyOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, ConcurrencyOptions options)
    {
        try
        {
            options.Validate();
            return ValidateOptionsResult.Success;
        }
        catch (ArgumentOutOfRangeException ex)
        {
            return ValidateOptionsResult.Fail(ex.Message);
        }
    }
}
