namespace CourseWaitlist.Application.Enrollment;

/// <summary>Status of a drop request.</summary>
public enum DropStatus
{
    /// <summary>An enrolled learner left. A waiter may have been promoted.</summary>
    Dropped,

    /// <summary>A waitlisted learner left. No seat was freed.</summary>
    RemovedFromWaitlist,

    /// <summary>The learner is in neither state. Nothing changed.</summary>
    NotRegistered,

    /// <summary>The input failed validation. Nothing changed.</summary>
    InvalidRequest,

    /// <summary>Conflict retries ran out. Nothing changed; safe to retry (02 §7).</summary>
    ConcurrentUpdate,
}
