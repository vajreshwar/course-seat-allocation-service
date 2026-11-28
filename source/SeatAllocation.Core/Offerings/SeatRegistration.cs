namespace CourseWaitlist.Domain.Offerings;

/// <summary>A learner's current registration.</summary>
/// <param name="Kind">The registration state.</param>
/// <param name="WaitlistPosition">1-based queue position when waitlisted; <c>null</c> otherwise.</param>
public readonly record struct Registration(RegistrationKind Kind, int? WaitlistPosition);
