using CourseWaitlist.Domain.ValueObjects;

namespace CourseWaitlist.Domain.Offerings;

/// <summary>Result of <see cref="CourseOffering.Drop"/>.</summary>
/// <param name="Kind">What happened.</param>
/// <param name="Promoted">The learner promoted into the freed seat, if any.</param>
/// <param name="Skipped">Ineligible learners passed over during promotion (A-5). They keep their place.</param>
public sealed record DropOutcome(
    DropOutcomeKind Kind,
    LearnerId? Promoted,
    IReadOnlyList<LearnerId> Skipped);
