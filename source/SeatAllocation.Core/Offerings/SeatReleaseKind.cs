namespace CourseWaitlist.Domain.Offerings;

/// <summary>The domain outcome of a drop request (01 §3.2).</summary>
public enum DropOutcomeKind
{
    /// <summary>An enrolled learner left and a seat was freed (and possibly promoted into).</summary>
    Dropped,

    /// <summary>A waitlisted learner left the queue. No seat was freed.</summary>
    RemovedFromWaitlist,

    /// <summary>The learner was in neither state. Nothing changed.</summary>
    NotRegistered,
}
