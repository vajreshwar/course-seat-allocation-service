namespace CourseWaitlist.Application.Ports;

/// <summary>
/// Thrown by <see cref="IOfferingRepository.SaveAsync"/> when the stored state changed after it was loaded.
/// Nothing was committed. The use case may retry from fresh state (02 §7, Tier 1).
/// </summary>
public sealed class ConcurrencyConflictException : Exception
{
    /// <summary>Creates the exception.</summary>
    public ConcurrencyConflictException()
        : base("The offering was changed by another writer. Nothing was committed.")
    {
    }
}
