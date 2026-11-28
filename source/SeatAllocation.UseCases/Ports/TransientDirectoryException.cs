namespace CourseWaitlist.Application.Ports;

/// <summary>
/// A dependency call failed in a way that may succeed if repeated (02-application §2). The resilience
/// decorator retries it; it is never a business outcome.
/// </summary>
public sealed class TransientDependencyException : Exception
{
    /// <summary>Creates the exception.</summary>
    /// <param name="message">What failed.</param>
    /// <param name="innerException">The underlying failure, if any.</param>
    public TransientDependencyException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
