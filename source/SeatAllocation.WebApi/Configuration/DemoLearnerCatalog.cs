namespace CourseWaitlist.Api.Configuration;

/// <summary>A demo learner seeded from configuration (Development only, 05 NFR-11).</summary>
public sealed class LearnerSeed
{
    /// <summary>Learner ID.</summary>
    public string? Id { get; set; }

    /// <summary>Completed course codes.</summary>
    public string[]? Completed { get; set; }
}
