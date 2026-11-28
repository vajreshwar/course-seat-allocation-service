namespace CourseWaitlist.Domain.ValueObjects;

/// <summary>
/// Code of a course, such as <c>MATH-201</c> (A-11). Immutable; equality is ordinal and case-sensitive.
/// </summary>
public readonly record struct CourseCode : IComparable<CourseCode>
{
    private readonly string? _value;

    private CourseCode(string value) => _value = value;

    /// <summary>The validated course code text. Throws for a <c>default</c> instance, which is not a valid code.</summary>
    /// <exception cref="InvalidOperationException">The instance was created with <c>default</c>.</exception>
    public string Value => _value ?? throw new InvalidOperationException("A default CourseCode is not valid. Create it with TryCreate or Create.");

    /// <summary>Validates raw input and creates a course code, without throwing.</summary>
    /// <param name="raw">Untrusted input; may be null.</param>
    /// <param name="code">The created code when the method returns <c>true</c>.</param>
    /// <param name="error">Reason for rejection when the method returns <c>false</c>.</param>
    public static bool TryCreate(string? raw, out CourseCode code, out string error)
    {
        if (Identifier.IsValid(raw, out error))
        {
            code = new CourseCode(raw!);
            return true;
        }

        code = default;
        return false;
    }

    /// <summary>Creates a course code for trusted input (configuration and tests). Throws on invalid input.</summary>
    /// <exception cref="ArgumentException">The value does not satisfy A-11.</exception>
    public static CourseCode Create(string raw) =>
        TryCreate(raw, out var code, out var error) ? code : throw new ArgumentException(error, nameof(raw));

    /// <inheritdoc />
    public int CompareTo(CourseCode other) => string.CompareOrdinal(Value, other.Value);

    /// <summary>Ordinal ordering, consistent with <see cref="CompareTo"/>.</summary>
    public static bool operator <(CourseCode left, CourseCode right) => left.CompareTo(right) < 0;

    /// <summary>Ordinal ordering, consistent with <see cref="CompareTo"/>.</summary>
    public static bool operator >(CourseCode left, CourseCode right) => left.CompareTo(right) > 0;

    /// <summary>Ordinal ordering, consistent with <see cref="CompareTo"/>.</summary>
    public static bool operator <=(CourseCode left, CourseCode right) => left.CompareTo(right) <= 0;

    /// <summary>Ordinal ordering, consistent with <see cref="CompareTo"/>.</summary>
    public static bool operator >=(CourseCode left, CourseCode right) => left.CompareTo(right) >= 0;

    /// <inheritdoc />
    public override string ToString() => Value;
}
