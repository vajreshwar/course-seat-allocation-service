
namespace CourseWaitlist.Api.Protection;

/// <summary>Structured log events for the rate limiter (05 NFR-1, 1040).</summary>
internal static partial class RateLimitLog
{
    /// <summary>Records a rejected request. The address is never logged (A-12).</summary>
    [LoggerMessage(EventId = 1040, Level = LogLevel.Information, Message = "Rate limit exceeded for policy {Policy} on {Method}.")]
    public static partial void Rejected(ILogger logger, string policy, string method);
}
