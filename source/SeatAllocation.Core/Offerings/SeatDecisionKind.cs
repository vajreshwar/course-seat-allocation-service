namespace CourseWaitlist.Domain.Offerings;

/// <summary>The domain outcome of an enroll request (01 §3.1).</summary>
public enum EnrollOutcomeKind
{
    /// <summary>A seat was taken.</summary>
    Enrolled,

    /// <summary>The learner joined the waitlist.</summary>
    Waitlisted,

    /// <summary>The learner already holds a seat. Nothing changed.</summary>
    AlreadyEnrolled,

    /// <summary>The learner is already waiting. Nothing changed.</summary>
    AlreadyWaitlisted,

    /// <summary>The learner lacks a prerequisite. Nothing changed.</summary>
    NotEligible,

    /// <summary>The course and its waitlist are full. Nothing changed.</summary>
    WaitlistFull,
}
