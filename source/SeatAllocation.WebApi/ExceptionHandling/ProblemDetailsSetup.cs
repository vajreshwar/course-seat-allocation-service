using System.Diagnostics;
using CourseWaitlist.Api.Endpoints;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.WebUtilities;

namespace CourseWaitlist.Api.ExceptionHandling;

/// <summary>Registers problem details and the single global exception handler (04 §4.2, §6).</summary>
internal static class ErrorHandlingComposition
{
    /// <summary>
    /// Adds RFC 9457 problem details with a stable <c>code</c> and the trace ID on every framework-generated error
    /// (404, 405, 413, 415, 429, 503, 504), and registers <see cref="GlobalExceptionHandler"/>.
    /// </summary>
    public static IServiceCollection AddErrorHandling(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
        {
            context.ProblemDetails.Extensions["code"] = CodeFor(context.ProblemDetails.Status);
            context.ProblemDetails.Extensions["traceId"] = Activity.Current?.TraceId.ToString()
                ?? context.HttpContext.TraceIdentifier;
        });
        services.AddExceptionHandler<GlobalExceptionHandler>();
        return services;
    }

    /// <summary>
    /// Writes <c>application/problem+json</c> for a bare 4xx or 5xx response (404, 405, 415, ...) whatever the client's
    /// Accept header says. The framework's default writer declines when Accept excludes JSON and falls back to plain text,
    /// which would break "all errors are problem+json" (04 section 1).
    /// </summary>
    public static Task WriteStatusProblemAsync(StatusCodeContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var http = context.HttpContext;
        var status = http.Response.StatusCode;
        return ApiResults.Problem(http, status, CodeFor(status), ReasonPhrases.GetReasonPhrase(status)).ExecuteAsync(http);
    }

    /// <summary>The stable <c>code</c> for a framework-generated status.</summary>
    internal static string CodeFor(int? status) => status switch
    {
        404 => "not_found",
        405 => "method_not_allowed",
        413 => "payload_too_large",
        415 => "unsupported_media_type",
        429 => "rate_limited",
        503 => "dependency_unavailable",
        504 => "request_timeout",
        _ => "http_error",
    };
}
