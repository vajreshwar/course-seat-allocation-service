namespace CourseWaitlist.Api.Protection;

/// <summary>
/// Names the rate-limit bucket an endpoint is charged against. It is attached as endpoint metadata, so a
/// rejection knows exactly which bucket refused the request (04 §7) instead of guessing from the HTTP method.
/// </summary>
/// <param name="Name">Bucket name, for example <c>writes</c> or <c>reads</c>.</param>
internal sealed record RateLimitBucket(string Name);
