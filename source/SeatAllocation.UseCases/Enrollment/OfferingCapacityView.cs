namespace CourseWaitlist.Application.Enrollment;

/// <summary>A consistent read of the offering. Immutable and safe to hand to callers.</summary>
/// <param name="CourseCode">The offering's course code.</param>
/// <param name="Capacity">Number of seats.</param>
/// <param name="WaitlistLimit">Maximum waitlist length.</param>
/// <param name="Version">The committed state version the snapshot was read at.</param>
/// <param name="SeatsRemaining">Free seats.</param>
/// <param name="Enrolled">Enrolled learner IDs, sorted ordinally.</param>
/// <param name="Waitlist">Waiting learner IDs in FIFO order.</param>
public sealed record OfferingSnapshot(
    string CourseCode,
    int Capacity,
    int WaitlistLimit,
    long Version,
    int SeatsRemaining,
    IReadOnlyList<string> Enrolled,
    IReadOnlyList<string> Waitlist);
