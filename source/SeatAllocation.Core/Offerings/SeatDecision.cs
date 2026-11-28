using CourseWaitlist.Domain.ValueObjects;

namespace CourseWaitlist.Domain.Offerings;

/// <summary>Result of <see cref="CourseOffering.Enroll"/>.</summary>
/// <param name="Kind">What happened.</param>
/// <param name="WaitlistPosition">1-based position for <c>Waitlisted</c> and <c>AlreadyWaitlisted</c>.</param>
/// <param name="MissingPrerequisites">The unmet prerequisites for <c>NotEligible</c>.</param>
public sealed record EnrollOutcome(
    EnrollOutcomeKind Kind,
    int? WaitlistPosition,
    IReadOnlyList<CourseCode> MissingPrerequisites);
