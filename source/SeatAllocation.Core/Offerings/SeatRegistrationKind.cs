namespace CourseWaitlist.Domain.Offerings;

/// <summary>Where a learner stands in the offering.</summary>
public enum RegistrationKind
{
    /// <summary>Neither enrolled nor waitlisted.</summary>
    NotRegistered,

    /// <summary>Holds a seat.</summary>
    Enrolled,

    /// <summary>Waiting in the queue.</summary>
    Waitlisted,
}
