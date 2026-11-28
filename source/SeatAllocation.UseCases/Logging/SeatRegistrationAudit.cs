using Microsoft.Extensions.Logging;

namespace CourseWaitlist.Application.Logging;

/// <summary>
/// Source-generated, structured log events for enrollment (05-cross-cutting NFR-1).
/// Message templates keep values as queryable properties; learner IDs are the only personal reference (A-12).
/// </summary>
internal static partial class EnrollmentLog
{
    [LoggerMessage(EventId = 1001, Level = LogLevel.Information,
        Message = "Learner {LearnerId} enrolled in {CourseCode}.")]
    public static partial void Enrolled(ILogger logger, string learnerId, string courseCode);

    [LoggerMessage(EventId = 1002, Level = LogLevel.Information,
        Message = "Learner {LearnerId} joined the waitlist for {CourseCode} at position {WaitlistPosition}.")]
    public static partial void Waitlisted(ILogger logger, string learnerId, string courseCode, int waitlistPosition);

    [LoggerMessage(EventId = 1003, Level = LogLevel.Information,
        Message = "Learner {LearnerId} dropped from {CourseCode}. Promoted: {PromotedLearnerId}.")]
    public static partial void Dropped(ILogger logger, string learnerId, string courseCode, string? promotedLearnerId);

    [LoggerMessage(EventId = 1004, Level = LogLevel.Information,
        Message = "Learner {LearnerId} removed from the waitlist for {CourseCode}.")]
    public static partial void RemovedFromWaitlist(ILogger logger, string learnerId, string courseCode);

    [LoggerMessage(EventId = 1005, Level = LogLevel.Information,
        Message = "Learner {LearnerId} promoted from the waitlist into {CourseCode}.")]
    public static partial void Promoted(ILogger logger, string learnerId, string courseCode);

    [LoggerMessage(EventId = 1010, Level = LogLevel.Information,
        Message = "Request rejected for learner {LearnerId} in {CourseCode}: {Outcome}.")]
    public static partial void Rejected(ILogger logger, string learnerId, string courseCode, string outcome);

    [LoggerMessage(EventId = 1020, Level = LogLevel.Warning,
        Message = "Waitlisted learner {LearnerId} skipped at promotion in {CourseCode}; kept their place (A-5).")]
    public static partial void SkippedAtPromotion(ILogger logger, string learnerId, string courseCode);

    [LoggerMessage(EventId = 1030, Level = LogLevel.Warning,
        Message = "Write conflict detected; attempt {Attempt} of {MaxAttempts} failed and will be retried from fresh state.")]
    public static partial void ConflictRetry(ILogger logger, int attempt, int maxAttempts);

    [LoggerMessage(EventId = 1031, Level = LogLevel.Warning,
        Message = "Write conflict retries exhausted after {MaxAttempts} attempts; nothing was changed.")]
    public static partial void ConflictRetriesExhausted(ILogger logger, int maxAttempts);
}
