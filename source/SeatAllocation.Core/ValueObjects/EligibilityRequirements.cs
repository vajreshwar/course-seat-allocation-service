using System.Collections.Immutable;

namespace CourseWaitlist.Domain.ValueObjects;

/// <summary>
/// The set of course codes a learner must have completed (A-2). Immutable.
/// An empty set means every learner is eligible.
/// </summary>
public sealed class Prerequisites
{
    private readonly ImmutableArray<CourseCode> _codes;

    private Prerequisites(ImmutableArray<CourseCode> codes) => _codes = codes;

    /// <summary>An empty prerequisite set: everyone is eligible.</summary>
    public static Prerequisites None { get; } = new(ImmutableArray<CourseCode>.Empty);

    /// <summary>The required course codes, in configuration order.</summary>
    public IReadOnlyList<CourseCode> Codes => _codes;

    /// <summary>
    /// Validates a list of raw prerequisite codes for an offering.
    /// Rejects invalid codes, duplicates, and a prerequisite equal to the offering's own code
    /// (which would make the course impossible to enroll in).
    /// </summary>
    /// <param name="owner">The offering's own course code.</param>
    /// <param name="rawCodes">Raw prerequisite codes; may be empty.</param>
    /// <param name="prerequisites">The validated set when the method returns <c>true</c>.</param>
    /// <param name="error">Reason for rejection when the method returns <c>false</c>.</param>
    public static bool TryCreate(
        CourseCode owner,
        IEnumerable<string> rawCodes,
        out Prerequisites prerequisites,
        out string error)
    {
        var builder = ImmutableArray.CreateBuilder<CourseCode>();
        var seen = new HashSet<CourseCode>();
        foreach (var raw in rawCodes)
        {
            if (!CourseCode.TryCreate(raw, out var code, out var codeError))
            {
                prerequisites = None;
                error = $"Prerequisite '{raw}' is not valid: {codeError}";
                return false;
            }

            if (code == owner)
            {
                prerequisites = None;
                error = $"A course cannot be its own prerequisite ({code}).";
                return false;
            }

            if (!seen.Add(code))
            {
                prerequisites = None;
                error = $"Prerequisite '{code}' is listed more than once.";
                return false;
            }

            builder.Add(code);
        }

        prerequisites = new Prerequisites(builder.ToImmutable());
        error = string.Empty;
        return true;
    }

    /// <summary>Returns the prerequisites the learner has not completed (empty means eligible).</summary>
    /// <param name="completed">Course codes the learner has completed; must not be null.</param>
    public IReadOnlyList<CourseCode> MissingFrom(IReadOnlySet<CourseCode> completed)
    {
        ArgumentNullException.ThrowIfNull(completed);

        var missing = new List<CourseCode>();
        foreach (var code in _codes)
        {
            if (!completed.Contains(code))
            {
                missing.Add(code);
            }
        }

        return missing;
    }
}
