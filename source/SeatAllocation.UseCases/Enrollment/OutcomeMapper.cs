using CourseWaitlist.Domain.Offerings;

namespace CourseWaitlist.Application.Enrollment;

/// <summary>Maps domain outcomes to application results and their human-readable messages (04-api §4.3).</summary>
internal static class ResultMapper
{
    private const string LearnerField = "learnerId";

    /// <summary>Result for an enroll request that failed validation.</summary>
    public static EnrollResult Invalid(string error) =>
        new(EnrollStatus.InvalidRequest, "The learner ID is not valid.", null, [], Field(error));

    /// <summary>Result for a drop request that failed validation.</summary>
    public static DropResult InvalidDrop(string error) =>
        new(DropStatus.InvalidRequest, "The learner ID is not valid.", null, Field(error));

    /// <summary>Result when enroll conflict retries ran out. Nothing changed.</summary>
    public static EnrollResult ConcurrentEnroll() =>
        new(EnrollStatus.ConcurrentUpdate,
            "The request could not be completed because of concurrent activity. Nothing was changed. Please retry.",
            null, [], null);

    /// <summary>Result when drop conflict retries ran out. Nothing changed.</summary>
    public static DropResult ConcurrentDrop() =>
        new(DropStatus.ConcurrentUpdate,
            "The request could not be completed because of concurrent activity. Nothing was changed. Please retry.",
            null, null);

    /// <summary>Result for a learner missing from the directory.</summary>
    public static EnrollResult Unknown(string learnerId) =>
        new(EnrollStatus.UnknownLearner, $"Learner {learnerId} is not known.", null, [], null);

    /// <summary>Maps an enroll outcome to its result.</summary>
    public static EnrollResult Enroll(EnrollOutcome outcome, string learnerId, string courseCode) =>
        outcome.Kind switch
        {
            EnrollOutcomeKind.Enrolled => new EnrollResult(
                EnrollStatus.Enrolled, $"Learner {learnerId} is enrolled.", null, [], null),

            EnrollOutcomeKind.Waitlisted => new EnrollResult(
                EnrollStatus.Waitlisted,
                $"The course is full. Learner {learnerId} is number {outcome.WaitlistPosition} on the waitlist.",
                outcome.WaitlistPosition, [], null),

            EnrollOutcomeKind.AlreadyEnrolled => new EnrollResult(
                EnrollStatus.AlreadyEnrolled,
                $"Learner {learnerId} is already enrolled. Nothing was changed.", null, [], null),

            EnrollOutcomeKind.AlreadyWaitlisted => new EnrollResult(
                EnrollStatus.AlreadyWaitlisted,
                $"Learner {learnerId} is already on the waitlist at position {outcome.WaitlistPosition}. Nothing was changed.",
                outcome.WaitlistPosition, [], null),

            EnrollOutcomeKind.NotEligible => new EnrollResult(
                EnrollStatus.NotEligible,
                $"Learner {learnerId} has not completed all prerequisites for {courseCode}.",
                null, outcome.MissingPrerequisites.Select(c => c.Value).ToArray(), null),

            EnrollOutcomeKind.WaitlistFull => new EnrollResult(
                EnrollStatus.WaitlistFull,
                "The course and its waitlist are both full. Nothing was changed.", null, [], null),

            _ => throw new InvalidOperationException($"Unmapped enroll outcome: {outcome.Kind}."),
        };

    /// <summary>Maps a drop outcome to its result.</summary>
    public static DropResult Drop(DropOutcome outcome, string learnerId)
    {
        switch (outcome.Kind)
        {
            case DropOutcomeKind.Dropped when outcome.Promoted is { } promoted:
                return new DropResult(
                    DropStatus.Dropped,
                    $"Learner {learnerId} was dropped. Learner {promoted.Value} was promoted from the waitlist.",
                    promoted.Value, null);

            case DropOutcomeKind.Dropped:
                return new DropResult(DropStatus.Dropped, $"Learner {learnerId} was dropped. No one was promoted.", null, null);

            case DropOutcomeKind.RemovedFromWaitlist:
                return new DropResult(
                    DropStatus.RemovedFromWaitlist,
                    $"Learner {learnerId} was removed from the waitlist. No seat was freed.", null, null);

            default:
                return new DropResult(
                    DropStatus.NotRegistered,
                    $"Learner {learnerId} is not enrolled or waitlisted. Nothing was changed. If you are retrying a drop, it has already taken effect.",
                    null, null);
        }
    }

    /// <summary>Builds a read-only snapshot from a loaded aggregate.</summary>
    public static OfferingSnapshot Snapshot(CourseOffering offering)
    {
        var state = offering.State;
        var capacity = offering.Rules.Capacity.Value;
        return new OfferingSnapshot(
            offering.Rules.Code.Value,
            capacity,
            offering.Rules.WaitlistLimit.Value,
            state.Version,
            Math.Max(0, capacity - state.Enrolled.Count),
            state.Enrolled.Select(id => id.Value).ToArray(),
            state.Waitlist.Select(id => id.Value).ToArray());
    }

    private static Dictionary<string, string[]> Field(string error) =>
        new Dictionary<string, string[]> { [LearnerField] = [error] };
}
