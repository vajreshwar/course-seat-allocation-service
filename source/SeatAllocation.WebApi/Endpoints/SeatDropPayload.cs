namespace CourseWaitlist.Api.Endpoints;

/// <summary>Success body of a drop request (04-api §4.1).</summary>
internal sealed record DropResponse(string LearnerId, string Code, string Message, string? PromotedLearnerId);
