using CourseWaitlist.Api.Endpoints;
using CourseWaitlist.Application.Ports;
using Microsoft.Net.Http.Headers;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http.Timeouts;
using Microsoft.AspNetCore.Mvc;

namespace CourseWaitlist.Api.ExceptionHandling;

/// <summary>
/// The single place where unhandled exceptions are caught (NFR-5). Registered as a singleton.
/// Responses are generic: exception text, stack traces and type names are never sent to the client.
/// The exception is logged exactly once here, with this class's own EventId (NFR-1, 1099).
/// </summary>
internal sealed partial class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
    }

    /// <inheritdoc />
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        ArgumentNullException.ThrowIfNull(exception);

        // 04 section 6: check the timeout feature first. With request timeouts, RequestAborted is also cancelled when the
        // timeout fires, so without this check a timeout would be misreported as a client abort (499).
        var timedOut = httpContext.Features.Get<IHttpRequestTimeoutFeature>()?.RequestTimeoutToken.IsCancellationRequested == true;
        if (exception is OperationCanceledException && !timedOut && httpContext.RequestAborted.IsCancellationRequested)
        {
            // The client went away. Nothing useful can be sent (NFR-5: 499, Information level).
            LogClientCancelled(_logger, exception);
            httpContext.Response.StatusCode = ClientClosedRequest;
            return true;
        }

        var (status, code, title) = Classify(exception, httpContext.Request, timedOut);
        if (status == StatusCodes.Status500InternalServerError)
        {
            LogUnhandled(_logger, exception);
        }

        if (status == StatusCodes.Status503ServiceUnavailable)
        {
            httpContext.Response.Headers[HeaderNames.RetryAfter] = RetryAfterSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        httpContext.Response.StatusCode = status;
        var problem = new ProblemDetails
        {
            Type = ApiResults.TypeFor(status),
            Status = status,
            Title = title,
            Detail = status == StatusCodes.Status500InternalServerError
                ? "An unexpected error occurred."
                : title,
            Instance = httpContext.Request.Path,
        };
        problem.Extensions["code"] = code;
        problem.Extensions["traceId"] = System.Diagnostics.Activity.Current?.TraceId.ToString()
            ?? httpContext.TraceIdentifier;

        await httpContext.Response.WriteAsJsonAsync(
            problem, options: null, contentType: "application/problem+json", cancellationToken: cancellationToken);
        return true;
    }

    /// <summary>HTTP 499 is not in the standard set; ASP.NET Core and nginx use it for client aborts.</summary>
    private const int ClientClosedRequest = 499;

    /// <summary>Seconds a client should wait before retrying a 503 (04 §7).</summary>
    private const int RetryAfterSeconds = 5;

    private static (int Status, string Code, string Title) Classify(Exception exception, HttpRequest request, bool timedOut) => exception switch
    {
        OperationCanceledException when timedOut
            => (StatusCodes.Status504GatewayTimeout, "request_timeout", "The request timed out."),
        BadHttpRequestException { StatusCode: StatusCodes.Status413PayloadTooLarge }
            => (StatusCodes.Status413PayloadTooLarge, "payload_too_large", "Request body is too large."),
        // The framework rejects a body with no Content-Type as a bad request; 04 §2 says anything that is not
        // application/json is 415. A request with no body at all stays a 400 (empty body, malformed_request).
        BadHttpRequestException when HasBodyWithoutContentType(request)
            => (StatusCodes.Status415UnsupportedMediaType, "unsupported_media_type", "Content-Type must be application/json."),
        BadHttpRequestException
            => (StatusCodes.Status400BadRequest, "malformed_request", "Request body is malformed."),
        // A lost optimistic-concurrency race: nothing was committed, so the client may retry (04 §3, 02 §7).
        ConcurrencyConflictException
            => (StatusCodes.Status409Conflict, "concurrent_update", "The request could not be completed because of concurrent activity. Nothing was changed. Please retry."),
        // Transient retries were exhausted; nothing was changed. The client should wait and retry (04 §3, 02 §7).
        DependencyUnavailableException
            => (StatusCodes.Status503ServiceUnavailable, "dependency_unavailable", "A dependency is temporarily unavailable. Nothing was changed. Please retry later."),
        _ => (StatusCodes.Status500InternalServerError, "internal_error", "Internal server error."),
    };

    private static bool HasBodyWithoutContentType(HttpRequest request) =>
        request.ContentType is null
        && (request.ContentLength > 0 || request.Headers.ContainsKey(HeaderNames.TransferEncoding));

    [LoggerMessage(EventId = 1050, Level = LogLevel.Information, Message = "Request was cancelled by the client.")]
    private static partial void LogClientCancelled(ILogger logger, Exception exception);

    [LoggerMessage(EventId = 1099, Level = LogLevel.Error, Message = "Unhandled exception while processing the request.")]
    private static partial void LogUnhandled(ILogger logger, Exception exception);
}
