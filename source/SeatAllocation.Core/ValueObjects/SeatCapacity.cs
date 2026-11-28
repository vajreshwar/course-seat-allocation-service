namespace CourseWaitlist.Domain.ValueObjects;

/// <summary>Number of seats in the offering. Must be at least 1 (A-1).</summary>
public readonly record struct Capacity
{
    private readonly int _value;

    private Capacity(int value) => _value = value;

    /// <summary>The number of seats. Throws for a <c>default</c> instance, which has no valid seat count.</summary>
    /// <exception cref="InvalidOperationException">The instance was created with <c>default</c>.</exception>
    public int Value => _value >= 1 ? _value : throw new InvalidOperationException("A default Capacity is not valid. Create it with TryCreate or Create.");

    /// <summary>Validates a seat count without throwing.</summary>
    /// <param name="value">Candidate seat count.</param>
    /// <param name="capacity">The created value when the method returns <c>true</c>.</param>
    /// <param name="error">Reason for rejection when the method returns <c>false</c>.</param>
    public static bool TryCreate(int value, out Capacity capacity, out string error)
    {
        if (value >= 1)
        {
            capacity = new Capacity(value);
            error = string.Empty;
            return true;
        }

        capacity = default;
        error = "Capacity must be at least 1.";
        return false;
    }

    /// <summary>Creates a capacity for trusted input. Throws on invalid input.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is below 1.</exception>
    public static Capacity Create(int value) =>
        TryCreate(value, out var capacity, out var error)
            ? capacity
            : throw new ArgumentOutOfRangeException(nameof(value), error);
}
