namespace CourseWaitlist.Domain.ValueObjects;

/// <summary>
/// Single source of the identifier alphabet (A-11), shared by learner IDs and course codes.
/// The rule rejects '.', '..', '/', whitespace, control and Unicode characters, so every valid
/// identifier is safe in a URL path segment, a log line and a header.
/// </summary>
internal static class Identifier
{
    /// <summary>Maximum number of characters in an identifier.</summary>
    public const int MaxLength = 64;

    /// <summary>Checks an identifier against A-11. Thread-safe and allocation-free.</summary>
    /// <param name="value">Candidate text; may be null.</param>
    /// <param name="error">Empty when valid; otherwise a short reason suitable for a field error.</param>
    /// <returns><c>true</c> when the value satisfies A-11.</returns>
    public static bool IsValid(string? value, out string error)
    {
        if (string.IsNullOrEmpty(value) || value.Length > MaxLength)
        {
            error = $"Must be 1 to {MaxLength} characters.";
            return false;
        }

        if (!IsAsciiLetterOrDigit(value[0]))
        {
            error = "Must start with a letter or digit.";
            return false;
        }

        foreach (var c in value)
        {
            if (!IsAsciiLetterOrDigit(c) && c is not ('.' or '_' or '-'))
            {
                error = "May contain only letters, digits, '.', '_' and '-'.";
                return false;
            }
        }

        error = string.Empty;
        return true;
    }

    private static bool IsAsciiLetterOrDigit(char c) =>
        c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9';
}
