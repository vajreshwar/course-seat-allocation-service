using System.Diagnostics;
using System.Text.RegularExpressions;

namespace CourseWaitlist.Api.Correlation;

/// <summary>
/// Outermost middleware (04 §6 step 1). Accepts an incoming X-Correlation-ID only when it matches
/// a safe charset and length; otherwise generates one. The ID is opened as a logging scope and is
/// written to the response in OnStarting, so error responses carry it too (the exception handler
/// clears the response body and headers).
/// </summary>
internal sealed partial class CorrelationMiddleware
{
    /// <summary>Header name that carries the correlation ID.</summary>
    public const string HeaderName = "X-Correlation-ID";

    [GeneratedRegex(@"^[A-Za-z0-9._-]{1,64}\z")]
    private static partial Regex ValidIdPattern();

    private readonly RequestDelegate _next;
    private readonly ILogger<CorrelationMiddleware> _logger;

    public CorrelationMiddleware(RequestDelegate next, ILogger<CorrelationMiddleware> logger)
    {
        ArgumentNullException.ThrowIfNull(next);
        ArgumentNullException.ThrowIfNull(logger);
        _next = next;
        _logger = logger;
    }

    /// <summary>Runs the rest of the pipeline inside a scope holding CorrelationId and TraceId.</summary>
    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var correlationId = ResolveCorrelationId(context.Request.Headers[HeaderName].ToString());
        var traceId = Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier;

        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = correlationId;
            return Task.CompletedTask;
        });

        using (_logger.BeginScope(new Dictionary<string, object>
        {
            ["CorrelationId"] = correlationId,
            ["TraceId"] = traceId,
        }))
        {
            await _next(context);
        }
    }

    /// <summary>Returns the incoming value when it is safe to log and echo, otherwise a new 32-hex ID.</summary>
    internal static string ResolveCorrelationId(string? incoming) =>
        !string.IsNullOrEmpty(incoming) && ValidIdPattern().IsMatch(incoming)
            ? incoming
            : Guid.NewGuid().ToString("N");
}
