namespace CourseWaitlist.Application.Enrollment;

/// <summary>Result of an enroll request. Business outcomes are results, never exceptions (NFR-3).</summary>
/// <param name="Status">What happened.</param>
/// <param name="Message">A human-readable sentence naming the learner and the outcome.</param>
/// <param name="WaitlistPosition">1-based position for waitlist outcomes; otherwise <c>null</c>.</param>
/// <param name="MissingPrerequisites">Unmet prerequisite codes for <c>NotEligible</c>; otherwise empty.</param>
/// <param name="ValidationErrors">Field errors for <c>InvalidRequest</c>; otherwise <c>null</c>.</param>
public sealed record EnrollResult(
    EnrollStatus Status,
    string Message,
    int? WaitlistPosition,
    IReadOnlyList<string> MissingPrerequisites,
    IReadOnlyDictionary<string, string[]>? ValidationErrors);
