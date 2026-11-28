using CourseWaitlist.Domain.Offerings;

namespace CourseWaitlist.Application.Ports;

/// <summary>
/// Port for loading and saving the offering (02-application §2). Implemented in Infrastructure.
/// </summary>
public interface IOfferingRepository
{
    /// <summary>Returns an aggregate rehydrated from the current committed state. Never a copy of mutable data.</summary>
    /// <param name="ct">Observed at entry only; loading is quick.</param>
    Task<CourseOffering> GetAsync(CancellationToken ct);

    /// <summary>
    /// Compare-and-swap commit. Stores <see cref="CourseOffering.State"/> only if the stored state is still
    /// <see cref="CourseOffering.LoadedFrom"/> (reference identity). Otherwise commits nothing.
    /// </summary>
    /// <param name="offering">The aggregate holding the new state.</param>
    /// <param name="ct">Observed at entry only. Callers pass <see cref="CancellationToken.None"/> once a decision is made.</param>
    /// <exception cref="ConcurrencyConflictException">The stored state changed since it was loaded. Nothing was committed.</exception>
    Task SaveAsync(CourseOffering offering, CancellationToken ct);
}
