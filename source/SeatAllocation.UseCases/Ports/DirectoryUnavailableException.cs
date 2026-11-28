namespace CourseWaitlist.Application.Ports;

/// <summary>
/// Transient retries against a dependency were exhausted (02-application §2). Not retried further.
/// Maps to HTTP 503 (04-api §3). Nothing was changed.
/// </summary>
public sealed class DependencyUnavailableException : Exception
{
    /// <summary>Creates the exception.</summary>
    /// <param name="message">What was exhausted.</param>
    /// <param name="innerException">The last transient failure.</param>
    public DependencyUnavailableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
