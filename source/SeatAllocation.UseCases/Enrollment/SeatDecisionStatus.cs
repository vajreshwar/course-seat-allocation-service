namespace CourseWaitlist.Application.Enrollment;

/// <summary>Status of an enroll request (04-api §3 maps each to a status code).</summary>
public enum EnrollStatus
{
    /// <summary>A seat was taken.</summary>
    Enrolled,

    /// <summary>The learner joined the waitlist.</summary>
    Waitlisted,

    /// <summary>Already holds a seat. Nothing changed.</summary>
    AlreadyEnrolled,

    /// <summary>Already waiting. Nothing changed.</summary>
    AlreadyWaitlisted,

    /// <summary>Lacks a prerequisite. Nothing changed.</summary>
    NotEligible,

    /// <summary>Course and waitlist are full. Nothing changed.</summary>
    WaitlistFull,

    /// <summary>The learner is not in the directory. Nothing changed.</summary>
    UnknownLearner,

    /// <summary>The input failed validation. Nothing changed.</summary>
    InvalidRequest,

    /// <summary>Conflict retries ran out. Nothing changed; safe to retry (02 §7).</summary>
    ConcurrentUpdate,
}
