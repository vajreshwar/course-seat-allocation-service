using CourseWaitlist.Domain.ValueObjects;

namespace CourseWaitlist.Domain.Offerings;

/// <summary>
/// The fixed rules of one offering (A-1, A-2, A-6). They never change after construction,
/// so they are shared freely between aggregate instances.
/// </summary>
/// <param name="Code">The offering's course code.</param>
/// <param name="Capacity">Number of seats.</param>
/// <param name="WaitlistLimit">Maximum waitlist length.</param>
/// <param name="Prerequisites">Courses a learner must have completed to enroll.</param>
public sealed record OfferingRules(
    CourseCode Code,
    Capacity Capacity,
    WaitlistLimit WaitlistLimit,
    Prerequisites Prerequisites);
