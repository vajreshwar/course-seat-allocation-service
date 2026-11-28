namespace CourseWaitlist.Domain.ValueObjects;

/// <summary>
/// Identity of a learner (A-11, A-12). Immutable; equality is ordinal and case-sensitive.
/// Create instances only through <see cref="TryCreate"/>, so every value is valid.
/// </summary>
public readonly record struct LearnerId : IComparable<LearnerId>
{
    /// <summary>The field error for an invalid learner ID (04 4.2). Fixed text, so clients can rely on it.</summary>
    public const string InvalidMessage = "Learner ID must match ^[A-Za-z0-9][A-Za-z0-9._-]{0,63}$.";

    private readonly string? _value;

    private LearnerId(string value) => _value = value;

    /// <summary>The validated identifier text. Throws for a <c>default</c> instance, which is not a valid ID.</summary>
    /// <exception cref="InvalidOperationException">The instance was created with <c>default</c>.</exception>
    public string Value => _value ?? throw new InvalidOperationException("A default LearnerId is not valid. Create it with TryCreate or Create.");

    /// <summary>Validates raw input and creates a learner ID, without throwing.</summary>
    /// <param name="raw">Untrusted input; may be null.</param>
    /// <param name="id">The created ID when the method returns <c>true</c>.</param>
    /// <param name="error">Reason for rejection when the method returns <c>false</c>.</param>
    public static bool TryCreate(string? raw, out LearnerId id, out string error)
    {
        if (Identifier.IsValid(raw, out _))
        {
            id = new LearnerId(raw!);
            error = string.Empty;
            return true;
        }

        id = default;
        error = InvalidMessage;
        return false;
    }

    /// <summary>Creates a learner ID for trusted input (configuration and tests). Throws on invalid input.</summary>
    /// <exception cref="ArgumentException">The value does not satisfy A-11.</exception>
    public static LearnerId Create(string raw) =>
        TryCreate(raw, out var id, out var error) ? id : throw new ArgumentException(error, nameof(raw));

    /// <inheritdoc />
    public int CompareTo(LearnerId other) => string.CompareOrdinal(Value, other.Value);

    /// <summary>Ordinal ordering, consistent with <see cref="CompareTo"/>.</summary>
    public static bool operator <(LearnerId left, LearnerId right) => left.CompareTo(right) < 0;

    /// <summary>Ordinal ordering, consistent with <see cref="CompareTo"/>.</summary>
    public static bool operator >(LearnerId left, LearnerId right) => left.CompareTo(right) > 0;

    /// <summary>Ordinal ordering, consistent with <see cref="CompareTo"/>.</summary>
    public static bool operator <=(LearnerId left, LearnerId right) => left.CompareTo(right) <= 0;

    /// <summary>Ordinal ordering, consistent with <see cref="CompareTo"/>.</summary>
    public static bool operator >=(LearnerId left, LearnerId right) => left.CompareTo(right) >= 0;

    /// <inheritdoc />
    public override string ToString() => Value;
}
