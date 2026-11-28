using System.Collections.Immutable;
using CourseWaitlist.Domain.Exceptions;
using CourseWaitlist.Domain.ValueObjects;

namespace CourseWaitlist.Domain.Offerings;

/// <summary>
/// Aggregate root for one course offering (01-domain §2.3). It owns the enrollment and waitlist rules
/// and performs no I/O. It works on an immutable <see cref="OfferingState"/>: each decision computes
/// a complete new state and swaps it in with one assignment, so a change applies fully or not at all.
/// Not thread-safe; callers serialize access (the application layer uses a gate).
/// </summary>
public sealed class CourseOffering
{
    private CourseOffering(OfferingRules rules, OfferingState loadedFrom)
    {
        Rules = rules;
        LoadedFrom = loadedFrom;
        State = loadedFrom;
    }

    /// <summary>The fixed rules of this offering.</summary>
    public OfferingRules Rules { get; }

    /// <summary>The state this instance was loaded from. Persistence uses it for compare-and-swap.</summary>
    public OfferingState LoadedFrom { get; }

    /// <summary>The current state, which includes any changes made by this instance.</summary>
    public OfferingState State { get; private set; }

    /// <summary>True when this instance has changed state and the change still has to be saved.</summary>
    public bool HasPendingChanges => !ReferenceEquals(State, LoadedFrom);

    /// <summary>Rebuilds an aggregate from a stored state. O(1): the immutable state is shared, not copied.</summary>
    /// <param name="rules">The offering's rules.</param>
    /// <param name="state">A previously committed state.</param>
    /// <exception cref="ArgumentNullException">Either argument is null.</exception>
    public static CourseOffering Rehydrate(OfferingRules rules, OfferingState state)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(state);
        return new CourseOffering(rules, state);
    }

    /// <summary>The state of an offering with nobody enrolled or waiting, at version 0.</summary>
    public static OfferingState EmptyState() =>
        new(0, ImmutableSortedSet<LearnerId>.Empty, ImmutableList<LearnerId>.Empty);

    /// <summary>Reports where a learner stands. Pure read; never changes state.</summary>
    /// <param name="id">The learner to look up.</param>
    public Registration StatusOf(LearnerId id)
    {
        if (State.Enrolled.Contains(id))
        {
            return new Registration(RegistrationKind.Enrolled, null);
        }

        var index = State.Waitlist.IndexOf(id);
        return index >= 0
            ? new Registration(RegistrationKind.Waitlisted, index + 1)
            : new Registration(RegistrationKind.NotRegistered, null);
    }

    /// <summary>
    /// Decides an enroll request (01 §3.1, steps 2, 3, 5, 6, 7, 8). Duplicate checks come first, so a
    /// repeated request gets a stable answer and never needs the completed-courses data.
    /// </summary>
    /// <param name="id">The learner asking to enroll.</param>
    /// <param name="completed">Courses the learner has completed. Pass an empty set when already registered.</param>
    public EnrollOutcome Enroll(LearnerId id, IReadOnlySet<CourseCode> completed)
    {
        ArgumentNullException.ThrowIfNull(completed);

        var status = StatusOf(id);
        if (status.Kind == RegistrationKind.Enrolled)
        {
            return new EnrollOutcome(EnrollOutcomeKind.AlreadyEnrolled, null, []);
        }

        if (status.Kind == RegistrationKind.Waitlisted)
        {
            return new EnrollOutcome(EnrollOutcomeKind.AlreadyWaitlisted, status.WaitlistPosition, []);
        }

        var missing = Rules.Prerequisites.MissingFrom(completed);
        if (missing.Count > 0)
        {
            return new EnrollOutcome(EnrollOutcomeKind.NotEligible, null, missing);
        }

        if (State.Enrolled.Count < Rules.Capacity.Value)
        {
            Commit(Next(State.Enrolled.Add(id), State.Waitlist));
            return new EnrollOutcome(EnrollOutcomeKind.Enrolled, null, []);
        }

        if (State.Waitlist.Count >= Rules.WaitlistLimit.Value)
        {
            return new EnrollOutcome(EnrollOutcomeKind.WaitlistFull, null, []);
        }

        var waitlist = State.Waitlist.Add(id);
        Commit(Next(State.Enrolled, waitlist));
        return new EnrollOutcome(EnrollOutcomeKind.Waitlisted, waitlist.Count, []);
    }

    /// <summary>
    /// Decides a drop request (01 §3.2, §3.3). Dropping an enrolled learner frees a seat and promotes
    /// at most one eligible waiter, in the same atomic change.
    /// </summary>
    /// <param name="id">The learner leaving.</param>
    /// <param name="isEligible">
    /// Eligibility lookup for waiting learners, built by the application layer from data it fetched.
    /// Learners it reports as ineligible are skipped and keep their place (A-5).
    /// </param>
    public DropOutcome Drop(LearnerId id, Func<LearnerId, bool> isEligible)
    {
        ArgumentNullException.ThrowIfNull(isEligible);

        var status = StatusOf(id);
        switch (status.Kind)
        {
            case RegistrationKind.NotRegistered:
                return new DropOutcome(DropOutcomeKind.NotRegistered, null, []);

            case RegistrationKind.Waitlisted:
                Commit(Next(State.Enrolled, State.Waitlist.RemoveAt(status.WaitlistPosition!.Value - 1)));
                return new DropOutcome(DropOutcomeKind.RemovedFromWaitlist, null, []);

            default:
                return DropEnrolled(id, isEligible);
        }
    }

    /// <summary>True when the completed courses satisfy every prerequisite (A-2).</summary>
    public bool IsEligible(IReadOnlySet<CourseCode> completed) =>
        Rules.Prerequisites.MissingFrom(completed).Count == 0;

    private DropOutcome DropEnrolled(LearnerId id, Func<LearnerId, bool> isEligible)
    {
        var enrolled = State.Enrolled.Remove(id);
        var waitlist = State.Waitlist;
        var skipped = new List<LearnerId>();
        LearnerId? promoted = null;

        for (var i = 0; i < waitlist.Count; i++)
        {
            if (isEligible(waitlist[i]))
            {
                promoted = waitlist[i];
                waitlist = waitlist.RemoveAt(i);
                enrolled = enrolled.Add(promoted.Value);
                break;
            }

            skipped.Add(waitlist[i]);
        }

        Commit(Next(enrolled, waitlist));
        return new DropOutcome(DropOutcomeKind.Dropped, promoted, skipped);
    }

    private OfferingState Next(
        ImmutableSortedSet<LearnerId> enrolled,
        ImmutableList<LearnerId> waitlist) =>
        new(State.Version + 1, enrolled, waitlist);

    private void Commit(OfferingState next)
    {
        CheckInvariants(next);
        State = next;
    }

    private void CheckInvariants(OfferingState next)
    {
        if (next.Enrolled.Count > Rules.Capacity.Value)
        {
            throw new DomainInvariantException("INV-1: enrolled learners exceed capacity.");
        }

        if (next.Waitlist.Count > Rules.WaitlistLimit.Value)
        {
            throw new DomainInvariantException("INV-7: waitlist exceeds its limit.");
        }

        var distinct = next.Waitlist.ToHashSet();
        if (distinct.Count != next.Waitlist.Count)
        {
            throw new DomainInvariantException("INV-3: waitlist contains a duplicate.");
        }

        if (next.Waitlist.Any(next.Enrolled.Contains))
        {
            throw new DomainInvariantException("INV-2: a learner is both enrolled and waitlisted.");
        }
    }
}
