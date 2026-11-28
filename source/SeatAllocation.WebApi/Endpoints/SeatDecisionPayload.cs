namespace CourseWaitlist.Api.Endpoints;

/// <summary>Success body of an enroll request (04-api §4.1).</summary>
internal sealed record EnrollResponse(string LearnerId, string Code, string Message, int? WaitlistPosition);
