namespace CourseWaitlist.Application.Enrollment;

/// <summary>Result of a drop request.</summary>
/// <param name="Status">What happened.</param>
/// <param name="Message">A human-readable sentence.</param>
/// <param name="PromotedLearnerId">The learner promoted into the freed seat, or <c>null</c>.</param>
/// <param name="ValidationErrors">Field errors for <c>InvalidRequest</c>; otherwise <c>null</c>.</param>
public sealed record DropResult(
    DropStatus Status,
    string Message,
    string? PromotedLearnerId,
    IReadOnlyDictionary<string, string[]>? ValidationErrors);
