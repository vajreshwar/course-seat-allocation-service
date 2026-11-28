using CourseWaitlist.Application.Ports;
using CourseWaitlist.Domain.Offerings;

namespace CourseWaitlist.Infrastructure;

/// <summary>
/// In-memory <see cref="IOfferingRepository"/> (03-infrastructure §1). It holds one immutable state value.
/// Loads share that value; saves use a reference compare-and-swap, so no lock is needed here.
/// A failed save leaves no trace, because the discarded state was only ever held by the caller.
/// </summary>
internal sealed class InMemoryOfferingRepository : IOfferingRepository
{
    private readonly OfferingRules _rules;

    // Written only through Interlocked.CompareExchange; read through Volatile.Read.
    private OfferingState _state;

    /// <summary>Creates an empty offering: nobody enrolled or waiting, version 0.</summary>
    /// <param name="rules">The offering's fixed rules.</param>
    public InMemoryOfferingRepository(OfferingRules rules)
    {
        _rules = rules ?? throw new ArgumentNullException(nameof(rules));
        _state = CourseOffering.EmptyState();
    }

    /// <inheritdoc />
    public Task<CourseOffering> GetAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(CourseOffering.Rehydrate(_rules, Volatile.Read(ref _state)));
    }

    /// <inheritdoc />
    /// <exception cref="ConcurrencyConflictException">The stored state is no longer the loaded one.</exception>
    public Task SaveAsync(CourseOffering offering, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(offering);
        ct.ThrowIfCancellationRequested();

        var previous = Interlocked.CompareExchange(ref _state, offering.State, offering.LoadedFrom);
        if (!ReferenceEquals(previous, offering.LoadedFrom))
        {
            throw new ConcurrencyConflictException();
        }

        return Task.CompletedTask;
    }
}
