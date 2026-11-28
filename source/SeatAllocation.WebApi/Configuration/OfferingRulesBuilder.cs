using CourseWaitlist.Domain.Offerings;
using CourseWaitlist.Domain.ValueObjects;

namespace CourseWaitlist.Api.Configuration;

/// <summary>Turns validated configuration into the domain's fixed offering rules.</summary>
internal static class OfferingRulesFactory
{
    /// <summary>Tries to build the rules. On failure, <paramref name="error"/> names the setting that is wrong.</summary>
    public static bool TryBuild(OfferingOptions options, out OfferingRules? rules, out string error)
    {
        ArgumentNullException.ThrowIfNull(options);
        rules = null;

        if (!CourseCode.TryCreate(options.CourseCode, out var code, out var codeError))
        {
            error = $"Offering:CourseCode is invalid: {codeError}";
            return false;
        }

        if (!Capacity.TryCreate(options.Capacity, out var capacity, out var capacityError))
        {
            error = $"Offering:Capacity is invalid: {capacityError}";
            return false;
        }

        if (!WaitlistLimit.TryCreate(options.MaxWaitlistSize, out var limit, out var limitError))
        {
            error = $"Offering:MaxWaitlistSize is invalid: {limitError}";
            return false;
        }

        if (!Prerequisites.TryCreate(code, options.Prerequisites, out var prerequisites, out var prerequisiteError))
        {
            error = $"Offering:Prerequisites is invalid: {prerequisiteError}";
            return false;
        }

        rules = new OfferingRules(code, capacity, limit, prerequisites);
        error = string.Empty;
        return true;
    }

    /// <summary>Builds the rules or throws, so the host fails at startup with the setting named.</summary>
    public static OfferingRules Build(OfferingOptions options)
    {
        if (!TryBuild(options, out var rules, out var error) || rules is null)
        {
            throw new InvalidOperationException(error);
        }

        return rules;
    }
}
