
namespace CourseWaitlist.Api.Protection;

/// <summary>Adds <c>X-Content-Type-Options: nosniff</c> to every response, including errors (05 NFR-19, 04 §7).</summary>
internal sealed class SecurityHeadersMiddleware
{
    private const string NoSniffHeader = "X-Content-Type-Options";

    private readonly RequestDelegate _next;

    public SecurityHeadersMiddleware(RequestDelegate next)
    {
        ArgumentNullException.ThrowIfNull(next);
        _next = next;
    }

    /// <summary>Sets the header just before the response starts, so it survives the exception handler clearing the response.</summary>
    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        context.Response.OnStarting(static state =>
        {
            var response = (HttpResponse)state;
            response.Headers[NoSniffHeader] = "nosniff";
            return Task.CompletedTask;
        }, context.Response);

        await _next(context);
    }
}
