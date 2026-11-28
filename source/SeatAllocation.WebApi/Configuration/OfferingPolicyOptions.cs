namespace CourseWaitlist.Api.Configuration;

/// <summary>Settings of the one course offering, bound from the "Offering" section (05 NFR-11).</summary>
public sealed class OfferingOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "Offering";

    /// <summary>Course code, validated per A-11.</summary>
    public string CourseCode { get; set; } = string.Empty;

    /// <summary>Number of seats. Must be at least 1.</summary>
    public int Capacity { get; set; }

    /// <summary>Maximum waitlist length. 0 means no waitlist. Defaults to 100 when absent (A-6).</summary>
    public int MaxWaitlistSize { get; set; } = 100;

    /// <summary>Prerequisite course codes. Empty means everyone is eligible.</summary>
    public string[] Prerequisites { get; set; } = [];
}
