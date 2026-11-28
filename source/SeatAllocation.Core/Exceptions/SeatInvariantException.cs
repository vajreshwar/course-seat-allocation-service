namespace CourseWaitlist.Domain.Exceptions;

/// <summary>
/// Thrown when an operation would break an offering invariant (INV-1 to INV-8). This signals a bug,
/// not a user error. The API maps it to 500, and the state is left unchanged.
/// </summary>
public sealed class DomainInvariantException : Exception
{
    /// <summary>Creates the exception with a message naming the broken invariant.</summary>
    /// <param name="message">The invariant that was violated.</param>
    public DomainInvariantException(string message)
        : base(message)
    {
    }
}
