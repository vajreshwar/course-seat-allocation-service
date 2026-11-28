namespace CourseWaitlist.Application.Enrollment;

/// <summary>
/// Use cases for one course offering: enroll, drop and read the snapshot (02-application §1).
/// Every method is async and takes a cancellation token as its last parameter (NFR-2).
/// </summary>
public interface IEnrollmentService
{
    /// <summary>Enrolls the learner, or places them on the waitlist when the course is full.</summary>
    /// <param name="learnerId">Raw learner ID from the caller; validated here (A-11).</param>
    /// <param name="ct">Cancels the request while it waits or loads. Never cancels after the commit.</param>
    Task<EnrollResult> EnrollAsync(string? learnerId, CancellationToken ct);

    /// <summary>Drops an enrolled or waitlisted learner. Dropping an enrolled learner may promote the next eligible waiter.</summary>
    /// <param name="learnerId">Raw learner ID from the caller; validated here (A-11).</param>
    /// <param name="ct">Cancels the request while it waits or loads.</param>
    Task<DropResult> DropAsync(string? learnerId, CancellationToken ct);

    /// <summary>Returns a consistent snapshot. Does not wait behind writes.</summary>
    /// <param name="ct">Cancels the read.</param>
    Task<OfferingSnapshot> GetSnapshotAsync(CancellationToken ct);
}
