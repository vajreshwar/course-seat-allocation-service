using Microsoft.Extensions.Logging;

namespace CourseWaitlist.Infrastructure.Resilience;

/// <summary>Structured log events for directory retries (05-cross-cutting NFR-1, EventIds 1060 and 1061).</summary>
internal static partial class ResilienceLog
{
    [LoggerMessage(EventId = 1060, Level = LogLevel.Warning,
        Message = "Directory call failed ({Reason}). Retry {Attempt} of {Maximum}.")]
    public static partial void DirectoryRetry(ILogger logger, string reason, int attempt, int maximum);

    [LoggerMessage(EventId = 1061, Level = LogLevel.Error,
        Message = "Directory unavailable after {Attempts} attempts. Last failure: {Reason}.")]
    public static partial void DirectoryUnavailable(ILogger logger, int attempts, string reason);
}
