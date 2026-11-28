using System.Collections.Immutable;
using CourseWaitlist.Domain.ValueObjects;

namespace CourseWaitlist.Domain.Offerings;

/// <summary>
/// The complete mutable state of an offering, held as an immutable value.
/// Every change produces a new value; nothing is ever edited in place (see 01-domain §2.3).
/// </summary>
/// <param name="Version">Starts at 0 and rises by exactly 1 per committed state change (INV-8).</param>
/// <param name="Enrolled">Learners holding a seat, in ordinal order so snapshots are deterministic.</param>
/// <param name="Waitlist">Waiting learners in FIFO order; index 0 is the front of the queue.</param>
public sealed record OfferingState(
    long Version,
    ImmutableSortedSet<LearnerId> Enrolled,
    ImmutableList<LearnerId> Waitlist);
