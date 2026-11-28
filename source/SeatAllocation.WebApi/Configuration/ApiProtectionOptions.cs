namespace CourseWaitlist.Api.Configuration;

/// <summary>HTTP protection settings, bound from the "Api" section (04 §7, 05 NFR-11).</summary>
public sealed class ProtectionOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "Api";

    /// <summary>Largest request body accepted, in bytes. Checked against Content-Length before the body is read.</summary>
    public long MaxRequestBodyBytes { get; set; } = 4096;

    /// <summary>Per-request timeout in seconds. Exceeding it returns 504 request_timeout.</summary>
    public int RequestTimeoutSeconds { get; set; } = 10;

    /// <summary>Rate limits per client address.</summary>
    public RateLimitOptions RateLimit { get; set; } = new();
}
