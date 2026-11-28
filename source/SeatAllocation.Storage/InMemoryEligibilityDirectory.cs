using System.Collections.Concurrent;
using System.Collections.Immutable;
using CourseWaitlist.Application.Ports;
using CourseWaitlist.Domain.ValueObjects;

namespace CourseWaitlist.Infrastructure;

/// <summary>
/// In-memory <see cref="ILearnerDirectory"/> (03-infrastructure §2). It stands in for an identity or
/// transcript system. The mutators exist for tests, which change eligibility mid-wait and simulate directory drift.
/// </summary>
internal sealed class InMemoryLearnerDirectory : ILearnerDirectory
{
    private readonly ConcurrentDictionary<LearnerId, IReadOnlySet<CourseCode>> _learners = new();

    /// <inheritdoc />
    public Task<IReadOnlyDictionary<LearnerId, IReadOnlySet<CourseCode>>> GetCompletedCoursesAsync(
        IReadOnlyCollection<LearnerId> learnerIds,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(learnerIds);
        ct.ThrowIfCancellationRequested();

        var found = new Dictionary<LearnerId, IReadOnlySet<CourseCode>>();
        foreach (var id in learnerIds)
        {
            if (_learners.TryGetValue(id, out var completed))
            {
                found[id] = completed;
            }
        }

        return Task.FromResult<IReadOnlyDictionary<LearnerId, IReadOnlySet<CourseCode>>>(found);
    }

    /// <summary>Adds or replaces a learner with the given completed courses.</summary>
    internal void AddLearner(LearnerId id, IEnumerable<CourseCode> completed) => SetCompletedCourses(id, completed);

    /// <summary>Changes a learner's completed courses. Used to flip eligibility while a learner waits.</summary>
    internal void SetCompletedCourses(LearnerId id, IEnumerable<CourseCode> completed) =>
        _learners[id] = ImmutableHashSet.CreateRange(completed);

    /// <summary>Removes a learner from the directory, simulating directory drift.</summary>
    /// <returns><c>true</c> when the learner was present.</returns>
    internal bool RemoveLearner(LearnerId id) => _learners.TryRemove(id, out _);
}
