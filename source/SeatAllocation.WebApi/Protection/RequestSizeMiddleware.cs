using CourseWaitlist.Api.Configuration;
using CourseWaitlist.Api.Endpoints;
using Microsoft.Extensions.Options;

namespace CourseWaitlist.Api.Protection;

/// <summary>
/// Rejects a request whose declared Content-Length exceeds the limit, before the body is read (04 §7, NFR-17).
/// Chunked bodies have no declared length; they are bounded by the server's own limit (L-11).
/// </summary>
internal sealed class RequestBodyLimitMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IOptions<ProtectionOptions> _options;

    public RequestBodyLimitMiddleware(RequestDelegate next, IOptions<ProtectionOptions> options)
    {
        ArgumentNullException.ThrowIfNull(next);
        ArgumentNullException.ThrowIfNull(options);
        _next = next;
        _options = options;
    }

    /// <summary>Checks the declared length and either answers 413 or passes the request on.</summary>
    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var limit = _options.Value.MaxRequestBodyBytes;
        if (context.Request.ContentLength is { } declared && declared > limit)
        {
            await ApiResults.Problem(context, StatusCodes.Status413PayloadTooLarge, "payload_too_large",
                "Request body is too large.", $"The request body may not exceed {limit} bytes.")
                .ExecuteAsync(context);
            return;
        }

        await _next(context);
    }
}
