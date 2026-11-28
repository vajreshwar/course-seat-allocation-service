using System.Collections.Immutable;
using CourseWaitlist.Application.Logging;
using System.Diagnostics;
using CourseWaitlist.Application.Ports;
using CourseWaitlist.Application.Telemetry;
using CourseWaitlist.Domain.Offerings;
using CourseWaitlist.Domain.ValueObjects;
using Microsoft.Extensions.Logging;

namespace CourseWaitlist.Application.Enrollment;

/// <summary>
/// Orchestrates the enrollment use cases (02-application §4). Writes run one at a time inside a gate (NFR-9).
/// A write that loses an optimistic-concurrency race is retried from fresh state, outside the gate (§7).
/// Reads take no gate. The directory is called only when the decision needs it.
/// Must be registered as a singleton, because the gate must be shared (02 §6).
/// </summary>
internal sealed class EnrollmentService : IEnrollmentService
{
    // Names of EnrollOutcomeKind, indexed by value. The enum is contiguous from zero (see the enum definition),
    // so the log call needs no enum-to-string conversion on the request path.
    private static readonly string[] OutcomeNames = Enum.GetNames<EnrollOutcomeKind>();

    private readonly IOfferingRepository _repository;
    private readonly ILearnerDirectory _directory;
    private readonly ILogger<EnrollmentService> _logger;
    private readonly ConcurrencyOptions _options;
    private readonly TimeProvider _time;
    private readonly Func<double> _jitter;
    private readonly FifoGate _gate = new();
    private readonly OfferingMetrics? _metrics;

    /// <summary>Creates the service.</summary>
    /// <param name="repository">Storage port.</param>
    /// <param name="directory">Eligibility port.</param>
    /// <param name="logger">Structured logger.</param>
    /// <param name="options">Retry settings. Null uses the documented defaults.</param>
    /// <param name="time">Clock for backoff delays. Null uses <see cref="TimeProvider.System"/>.</param>
    /// <param name="jitter">Returns a value in [0, 1) that scales each backoff. Tests inject a fixed value.</param>
    /// <param name="metrics">Counters and histograms. Null records nothing.</param>
    /// <exception cref="ArgumentNullException">A required argument is null.</exception>
    public EnrollmentService(
        IOfferingRepository repository,
        ILearnerDirectory directory,
        ILogger<EnrollmentService> logger,
        ConcurrencyOptions? options = null,
        TimeProvider? time = null,
        Func<double>? jitter = null,
        OfferingMetrics? metrics = null)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _directory = directory ?? throw new ArgumentNullException(nameof(directory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _options = options ?? new ConcurrencyOptions();
        _options.Validate();
        _time = time ?? TimeProvider.System;
        _jitter = jitter ?? Random.Shared.NextDouble;
        _metrics = metrics;
    }

    /// <inheritdoc />
    public async Task<EnrollResult> EnrollAsync(string? learnerId, CancellationToken ct)
    {
        var started = Stopwatch.GetTimestamp();
        if (!LearnerId.TryCreate(learnerId, out var id, out var error))
        {
            var invalid = ResultMapper.Invalid(error);
            _metrics?.RecordOperation("enroll", invalid.Status.ToString(), started);
            return invalid;
        }

        var result = await RunWriteAsync(token => DecideEnrollAsync(id, token), ResultMapper.ConcurrentEnroll, ct);
        _metrics?.RecordOperation("enroll", result.Status.ToString(), started);
        return result;
    }

    /// <inheritdoc />
    public async Task<DropResult> DropAsync(string? learnerId, CancellationToken ct)
    {
        var started = Stopwatch.GetTimestamp();
        if (!LearnerId.TryCreate(learnerId, out var id, out var error))
        {
            var invalid = ResultMapper.InvalidDrop(error);
            _metrics?.RecordOperation("drop", invalid.Status.ToString(), started);
            return invalid;
        }

        var result = await RunWriteAsync(token => DecideDropAsync(id, token), ResultMapper.ConcurrentDrop, ct);
        if (result.PromotedLearnerId is not null)
        {
            _metrics?.RecordPromotion();
        }

        _metrics?.RecordOperation("drop", result.Status.ToString(), started);
        return result;
    }

    /// <inheritdoc />
    public async Task<OfferingSnapshot> GetSnapshotAsync(CancellationToken ct)
    {
        var offering = await _repository.GetAsync(ct);
        return ResultMapper.Snapshot(offering);
    }

    /// <summary>
    /// Runs one write up to <c>1 + MaxConflictRetries</c> times. Each attempt holds the gate only for its own
    /// decide-and-commit; the backoff between attempts runs outside the gate (02 §4).
    /// </summary>
    private async Task<T> RunWriteAsync<T>(Func<CancellationToken, Task<T>> decide, Func<T> onExhausted, CancellationToken ct)
        where T : class
    {
        var maxAttempts = 1 + _options.MaxConflictRetries;
        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            var value = await TryOnceUnderGateAsync(decide, ct);
            if (value is not null)
            {
                return value;
            }

            if (attempt == maxAttempts)
            {
                break;
            }

            _metrics?.RecordConflict();
            EnrollmentLog.ConflictRetry(_logger, attempt, maxAttempts);
            await Task.Delay(BackoffFor(attempt), _time, ct);
        }

        EnrollmentLog.ConflictRetriesExhausted(_logger, maxAttempts);
        return onExhausted();
    }

    /// <summary>Holds the gate for one attempt. Returns <c>null</c> when the commit lost a race (nothing was committed).</summary>
    private async Task<T?> TryOnceUnderGateAsync<T>(Func<CancellationToken, Task<T>> decide, CancellationToken ct)
        where T : class
    {
        // The wait is outside the try so Release runs only for a gate we actually hold.
        await _gate.WaitAsync(ct);
        try
        {
            var result = await decide(ct);

            // Still inside the gate, so gauge updates happen in commit order and a stale state cannot be published last.
            await PublishStateAsync();
            return result;
        }
        catch (ConcurrencyConflictException)
        {
            return null;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>Publishes the committed size and free seats to the gauges. Called inside the gate, so publishes follow commit order.
    /// Never observes the caller's token, because the commit is already final (02 §5).</summary>
    private async Task PublishStateAsync()
    {
        if (_metrics is null)
        {
            return;
        }

        var offering = await _repository.GetAsync(CancellationToken.None);
        var seatsRemaining = offering.Rules.Capacity.Value - offering.State.Enrolled.Count;
        _metrics.PublishState(offering.State.Waitlist.Count, seatsRemaining);
    }

    /// <summary>Full jitter: uniform in [0, min(cap, base * 2^(attempt-1))] (02 §7).</summary>
    private TimeSpan BackoffFor(int attempt)
    {
        var ceiling = Math.Min(_options.ConflictBackoffCapMs, _options.ConflictBackoffBaseMs * Math.Pow(2, attempt - 1));
        return TimeSpan.FromMilliseconds(ceiling * _jitter());
    }

    private async Task<EnrollResult> DecideEnrollAsync(LearnerId id, CancellationToken ct)
    {
        var offering = await _repository.GetAsync(ct);
        var courseCode = offering.Rules.Code.Value;

        // Already registered: decide locally, without touching the directory (01 §3.1 steps 2 and 3).
        if (offering.StatusOf(id).Kind != RegistrationKind.NotRegistered)
        {
            return await FinishEnrollAsync(offering, id, offering.Enroll(id, ImmutableHashSet<CourseCode>.Empty), courseCode);
        }

        var known = await _directory.GetCompletedCoursesAsync([id], ct);
        if (!known.TryGetValue(id, out var completed))
        {
            EnrollmentLog.Rejected(_logger, id.Value, courseCode, "UnknownLearner");
            return ResultMapper.Unknown(id.Value);
        }

        return await FinishEnrollAsync(offering, id, offering.Enroll(id, completed), courseCode);
    }

    private async Task<EnrollResult> FinishEnrollAsync(
        CourseOffering offering,
        LearnerId id,
        EnrollOutcome outcome,
        string courseCode)
    {
        // Commit uses None on purpose: once the decision is made the change must not be cancelled half way (02 §5).
        if (offering.HasPendingChanges)
        {
            await _repository.SaveAsync(offering, CancellationToken.None);
        }

        LogEnroll(id.Value, courseCode, outcome);
        return ResultMapper.Enroll(outcome, id.Value, courseCode);
    }

    private async Task<DropResult> DecideDropAsync(LearnerId id, CancellationToken ct)
    {
        var offering = await _repository.GetAsync(ct);
        var courseCode = offering.Rules.Code.Value;
        var kind = offering.StatusOf(id).Kind;

        // A directory call is needed only to choose a promotion: an enrolled learner leaves and someone waits (02 §4).
        var eligibility = await BuildEligibilityAsync(offering, kind, ct);
        var outcome = offering.Drop(id, eligibility);

        if (offering.HasPendingChanges)
        {
            await _repository.SaveAsync(offering, CancellationToken.None);
        }

        // Logged only after a successful commit, so a retried attempt does not log twice.
        foreach (var skipped in outcome.Skipped)
        {
            EnrollmentLog.SkippedAtPromotion(_logger, skipped.Value, courseCode);
        }

        return LogAndMapDrop(id.Value, courseCode, outcome);
    }

    private async Task<Func<LearnerId, bool>> BuildEligibilityAsync(
        CourseOffering offering,
        RegistrationKind kind,
        CancellationToken ct)
    {
        if (kind != RegistrationKind.Enrolled || offering.State.Waitlist.Count == 0)
        {
            return _ => false;
        }

        var data = await _directory.GetCompletedCoursesAsync(offering.State.Waitlist, ct);

        // A waiter missing from the directory counts as ineligible and is skipped (A-5).
        return waiter => data.TryGetValue(waiter, out var completed) && offering.IsEligible(completed);
    }

    private DropResult LogAndMapDrop(string learnerId, string courseCode, DropOutcome outcome)
    {
        switch (outcome.Kind)
        {
            case DropOutcomeKind.Dropped:
                EnrollmentLog.Dropped(_logger, learnerId, courseCode, outcome.Promoted?.Value);
                if (outcome.Promoted is { } promoted)
                {
                    EnrollmentLog.Promoted(_logger, promoted.Value, courseCode);
                }

                break;

            case DropOutcomeKind.RemovedFromWaitlist:
                EnrollmentLog.RemovedFromWaitlist(_logger, learnerId, courseCode);
                break;

            default:
                EnrollmentLog.Rejected(_logger, learnerId, courseCode, "NotRegistered");
                break;
        }

        return ResultMapper.Drop(outcome, learnerId);
    }

    private void LogEnroll(string learnerId, string courseCode, EnrollOutcome outcome)
    {
        switch (outcome.Kind)
        {
            case EnrollOutcomeKind.Enrolled:
                EnrollmentLog.Enrolled(_logger, learnerId, courseCode);
                break;

            case EnrollOutcomeKind.Waitlisted:
                EnrollmentLog.Waitlisted(_logger, learnerId, courseCode, outcome.WaitlistPosition ?? 0);
                break;

            default:
                EnrollmentLog.Rejected(_logger, learnerId, courseCode, OutcomeNames[(int)outcome.Kind]);
                break;
        }
    }
}
