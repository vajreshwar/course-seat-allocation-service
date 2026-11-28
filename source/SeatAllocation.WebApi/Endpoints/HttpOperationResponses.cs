using System.Diagnostics;
using System.Text.Json;
using CourseWaitlist.Application.Enrollment;
using Microsoft.AspNetCore.Mvc;

namespace CourseWaitlist.Api.Endpoints;

/// <summary>Builds the HTTP responses shared by all endpoints (04-api §3 to §4).</summary>
internal static class ApiResults
{
    private const string ProblemContentType = "application/problem+json";
    private const string ValidationCode = "validation_failed";

    /// <summary>Web defaults: camelCase properties, as clients expect.</summary>
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>Writes an RFC 9457 problem with a stable <c>code</c> and the trace ID.</summary>
    public static IResult Problem(HttpContext http, int status, string code, string title, string? detail = null,
        IEnumerable<KeyValuePair<string, object?>>? extensions = null)
    {
        var problem = new ProblemDetails
        {
            Type = TypeFor(status),
            Title = title,
            Status = status,
            Detail = detail,
            // A validation error's path can contain the rejected input, so it is never echoed back (04 §2).
            Instance = code == ValidationCode ? null : http.Request.Path,
        };
        problem.Extensions["code"] = code;
        problem.Extensions["traceId"] = TraceId(http);
        if (extensions is not null)
        {
            foreach (var (key, value) in extensions)
            {
                problem.Extensions[key] = value;
            }
        }

        return Results.Json(problem, Json, ProblemContentType, status);
    }

    /// <summary>Maps an application enroll result to its HTTP response.</summary>
    public static IResult ForEnroll(HttpContext http, EnrollResult result, string? learnerId)
    {
        var id = learnerId ?? string.Empty;
        switch (result.Status)
        {
            case EnrollStatus.Enrolled:
                return Results.Json(new EnrollResponse(id, "enrolled", result.Message, null), Json, null,
                    StatusCodes.Status201Created);
            case EnrollStatus.Waitlisted:
                return Results.Json(new EnrollResponse(id, "waitlisted", result.Message, result.WaitlistPosition), Json, null,
                    StatusCodes.Status202Accepted);
            case EnrollStatus.AlreadyEnrolled:
                return Problem(http, StatusCodes.Status409Conflict, "already_enrolled", "Already enrolled", result.Message);
            case EnrollStatus.AlreadyWaitlisted:
                return Problem(http, StatusCodes.Status409Conflict, "already_waitlisted", "Already on the waitlist", result.Message,
                    [new KeyValuePair<string, object?>("waitlistPosition", result.WaitlistPosition)]);
            case EnrollStatus.NotEligible:
                return Problem(http, StatusCodes.Status422UnprocessableEntity, "not_eligible", "Learner is not eligible", result.Message,
                    [new KeyValuePair<string, object?>("missingPrerequisites", result.MissingPrerequisites)]);
            case EnrollStatus.WaitlistFull:
                return Problem(http, StatusCodes.Status409Conflict, "waitlist_full", "The course and waitlist are full", result.Message);
            case EnrollStatus.UnknownLearner:
                return Problem(http, StatusCodes.Status404NotFound, "learner_not_found", "Learner not found", result.Message);
            case EnrollStatus.ConcurrentUpdate:
                return Problem(http, StatusCodes.Status409Conflict, "concurrent_update", "Concurrent update", result.Message);
            default:
                return Problem(http, StatusCodes.Status400BadRequest, ValidationCode, "Validation failed", result.Message,
                    [new KeyValuePair<string, object?>("errors", result.ValidationErrors)]);
        }
    }

    /// <summary>Maps an application drop result to its HTTP response.</summary>
    public static IResult ForDrop(HttpContext http, DropResult result, string learnerId)
    {
        switch (result.Status)
        {
            case DropStatus.Dropped:
                return Results.Json(new DropResponse(learnerId, "dropped", result.Message, result.PromotedLearnerId), Json, null,
                    StatusCodes.Status200OK);
            case DropStatus.RemovedFromWaitlist:
                return Results.Json(new DropResponse(learnerId, "removed_from_waitlist", result.Message, null), Json, null,
                    StatusCodes.Status200OK);
            case DropStatus.NotRegistered:
                return Problem(http, StatusCodes.Status404NotFound, "not_registered", "Not registered", result.Message);
            case DropStatus.ConcurrentUpdate:
                return Problem(http, StatusCodes.Status409Conflict, "concurrent_update", "Concurrent update", result.Message);
            default:
                return Problem(http, StatusCodes.Status400BadRequest, ValidationCode, "Validation failed", result.Message,
                    [new KeyValuePair<string, object?>("errors", result.ValidationErrors)]);
        }
    }

    /// <summary>The W3C trace ID for the current request, falling back to the framework identifier.</summary>
    public static string TraceId(HttpContext http) =>
        Activity.Current?.TraceId.ToString() ?? http.TraceIdentifier;

    /// <summary>RFC documentation URI for a status code.</summary>
    public static string TypeFor(int status) => status switch
    {
        StatusCodes.Status400BadRequest => "https://tools.ietf.org/html/rfc9110#section-15.5.1",
        StatusCodes.Status404NotFound => "https://tools.ietf.org/html/rfc9110#section-15.5.5",
        StatusCodes.Status405MethodNotAllowed => "https://tools.ietf.org/html/rfc9110#section-15.5.6",
        StatusCodes.Status409Conflict => "https://tools.ietf.org/html/rfc9110#section-15.5.10",
        StatusCodes.Status413PayloadTooLarge => "https://tools.ietf.org/html/rfc9110#section-15.5.14",
        StatusCodes.Status415UnsupportedMediaType => "https://tools.ietf.org/html/rfc9110#section-15.5.16",
        StatusCodes.Status422UnprocessableEntity => "https://tools.ietf.org/html/rfc9110#section-15.5.21",
        StatusCodes.Status429TooManyRequests => "https://www.rfc-editor.org/rfc/rfc6585#section-4",
        StatusCodes.Status500InternalServerError => "https://tools.ietf.org/html/rfc9110#section-15.6.1",
        StatusCodes.Status503ServiceUnavailable => "https://tools.ietf.org/html/rfc9110#section-15.6.4",
        StatusCodes.Status504GatewayTimeout => "https://tools.ietf.org/html/rfc9110#section-15.6.5",
        _ => "about:blank",
    };
}
