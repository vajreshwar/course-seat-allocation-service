using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace CourseWaitlist.Api.Health;

/// <summary>Writes the health body with a stable <c>code</c>, so every response carries one (04-api §3).</summary>
internal static class HealthResponse
{
    /// <summary>Response writer for <c>/health</c>. The status code is set by the framework.</summary>
    public static Task WriteAsync(HttpContext context, HealthReport report)
    {
        ArgumentNullException.ThrowIfNull(context);
        var healthy = report.Status == HealthStatus.Healthy;
        return context.Response.WriteAsJsonAsync(new
        {
            status = report.Status.ToString(),
            code = healthy ? "healthy" : "health_unavailable",
        }, context.RequestAborted);
    }
}
