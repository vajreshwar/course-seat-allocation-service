using CourseWaitlist.Domain.ValueObjects;

namespace CourseWaitlist.Application.Ports;

/// <summary>
/// Port for learner eligibility data (02-application §2). Stands in for an identity or transcript system.
/// </summary>
public interface ILearnerDirectory
{
    /// <summary>
    /// Returns the completed courses for each known learner. Unknown learners are absent from the result.
    /// </summary>
    /// <param name="learnerIds">The learners to look up; one bulk call.</param>
    /// <param name="ct">Cancels the lookup.</param>
    Task<IReadOnlyDictionary<LearnerId, IReadOnlySet<CourseCode>>> GetCompletedCoursesAsync(
        IReadOnlyCollection<LearnerId> learnerIds,
        CancellationToken ct);
}
