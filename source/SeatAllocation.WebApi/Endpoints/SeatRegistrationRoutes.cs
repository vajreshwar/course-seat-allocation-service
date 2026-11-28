using CourseWaitlist.Api.Protection;
using CourseWaitlist.Application.Enrollment;

namespace CourseWaitlist.Api.Endpoints;

/// <summary>Routes for the enrollment use cases (04-api §1). Handlers stay thin: they bind, call the service and map.</summary>
internal static class EnrollmentEndpoints
{
    /// <summary>Maps <c>/api/v1/enrollments</c>.</summary>
    public static IEndpointRouteBuilder MapEnrollmentEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var group = app.MapGroup("/api/v1/enrollments");
        group.WithRequestTimeout(ProtectionComposition.TimeoutPolicy);

        // Writes and reads are limited separately (04 §7); health endpoints are outside this group and never limited.
        // Produces and ProducesProblem declare every status the endpoint can return, so the OpenAPI document
        // matches the status-code table in 04 section 3.
        group.MapPost("", EnrollAsync).WithName("Enroll")
            .WithMetadata(new RateLimitBucket(ProtectionComposition.WritesPolicy))
            .Produces<EnrollResponse>(StatusCodes.Status201Created)
            .Produces<EnrollResponse>(StatusCodes.Status202Accepted)
            .ProducesCommonErrors(
                StatusCodes.Status400BadRequest,
                StatusCodes.Status404NotFound,
                StatusCodes.Status409Conflict,
                StatusCodes.Status413PayloadTooLarge,
                StatusCodes.Status415UnsupportedMediaType,
                StatusCodes.Status422UnprocessableEntity);
        group.MapDelete("/{learnerId}", DropAsync).WithName("Drop")
            .WithMetadata(new RateLimitBucket(ProtectionComposition.WritesPolicy))
            .Produces<DropResponse>(StatusCodes.Status200OK)
            .ProducesCommonErrors(
                StatusCodes.Status400BadRequest,
                StatusCodes.Status404NotFound,
                StatusCodes.Status409Conflict);
        group.MapGet("", SnapshotAsync).WithName("GetSnapshot")
            .WithMetadata(new RateLimitBucket(ProtectionComposition.ReadsPolicy))
            .Produces<OfferingSnapshot>(StatusCodes.Status200OK)
            .ProducesCommonErrors();
        return app;
    }

    /// <summary>Adds the given error statuses plus the ones every API route can return (429, 500, 503, 504) as problem responses.</summary>
    private static RouteHandlerBuilder ProducesCommonErrors(this RouteHandlerBuilder builder, params int[] statuses)
    {
        foreach (var status in statuses.Concat(
            [StatusCodes.Status429TooManyRequests, StatusCodes.Status500InternalServerError,
             StatusCodes.Status503ServiceUnavailable, StatusCodes.Status504GatewayTimeout]))
        {
            builder.ProducesProblem(status);
        }

        return builder;
    }

    private static async Task<IResult> EnrollAsync(
        EnrollRequest? body, HttpContext http, IEnrollmentService service, CancellationToken ct)
    {
        // An empty body, or a JSON value that is not an object, is malformed (04 section 2).
        // An object without a valid learnerId is a validation error, handled by the service.
        if (body is null)
        {
            return ApiResults.Problem(http, 400, "malformed_request", "Malformed request", "A JSON body is required.");
        }

        var learnerId = body.LearnerId;
        var result = await service.EnrollAsync(learnerId, ct);
        return ApiResults.ForEnroll(http, result, learnerId);
    }

    private static async Task<IResult> DropAsync(
        string learnerId, HttpContext http, IEnrollmentService service, CancellationToken ct)
    {
        var result = await service.DropAsync(learnerId, ct);
        return ApiResults.ForDrop(http, result, learnerId);
    }

    private static async Task<IResult> SnapshotAsync(IEnrollmentService service, CancellationToken ct)
    {
        var snapshot = await service.GetSnapshotAsync(ct);
        return Results.Json(snapshot, ApiResults.Json, null, 200);
    }
}
