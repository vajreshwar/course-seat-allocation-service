namespace CourseWaitlist.Domain.ValueObjects;

/// <summary>Maximum number of waitlisted learners (A-6). Zero means the offering has no waitlist.</summary>
public readonly record struct WaitlistLimit
{
    private WaitlistLimit(int value) => Value = value;

    /// <summary>The maximum waitlist length.</summary>
    public int Value { get; }

    /// <summary>Validates a waitlist limit without throwing.</summary>
    /// <param name="value">Candidate limit.</param>
    /// <param name="limit">The created value when the method returns <c>true</c>.</param>
    /// <param name="error">Reason for rejection when the method returns <c>false</c>.</param>
    public static bool TryCreate(int value, out WaitlistLimit limit, out string error)
    {
        if (value >= 0)
        {
            limit = new WaitlistLimit(value);
            error = string.Empty;
            return true;
        }

        limit = default;
        error = "The waitlist limit must be 0 or more.";
        return false;
    }

    /// <summary>Creates a waitlist limit for trusted input. Throws on invalid input.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is negative.</exception>
    public static WaitlistLimit Create(int value) =>
        TryCreate(value, out var limit, out var error)
            ? limit
            : throw new ArgumentOutOfRangeException(nameof(value), error);
}
