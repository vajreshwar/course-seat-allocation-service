namespace CourseWaitlist.Api.Endpoints;

/// <summary>Body of <c>POST /api/v1/enrollments</c>.</summary>
/// <param name="LearnerId">The learner to enroll. Validated by the application layer (A-11).</param>
internal sealed record EnrollRequest(string? LearnerId);
