using CourseWaitlist.Application.Ports;
using CourseWaitlist.Domain.ValueObjects;
using CourseWaitlist.Application.Telemetry;
using Microsoft.Extensions.Logging;
using Polly;
using Polly.Retry;

using Completed = System.Collections.Generic.IReadOnlyDictionary<
    CourseWaitlist.Domain.ValueObjects.LearnerId,
    System.Collections.Generic.IReadOnlySet<CourseWaitlist.Domain.ValueObjects.CourseCode>>;

namespace CourseWaitlist.Infrastructure.Resilience;

/// <summary>
/// Retries transient failures of an inner <see cref="ILearnerDirectory"/> (03-infrastructure §4, NFR-16).
/// Only <see cref="TransientDependencyException"/> and a per-attempt timeout are retried. Business outcomes,
/// cancellation and any other exception pass straight through. Exhausting the attempts throws
/// <see cref="DependencyUnavailableException"/>. The directory call is a pure read, so repeating it is safe.
/// </summary>
/// <remarks>
/// Thread-safe: the pipeline and the random source are shared, and the decorator holds no per-call state.
/// The random source is injectable so the jitter bounds can be tested deterministically.
/// </remarks>
internal sealed class ResilientLearnerDirectory : ILearnerDirectory
{
    private readonly ILearnerDirectory _inner;
    private readonly DirectoryResilienceOptions _options;
    private readonly ILogger<ResilientLearnerDirectory> _logger;
    private readonly TimeProvider _timeProvider;
    private readonly OfferingMetrics? _metrics;
    private readonly ResiliencePipeline<Completed> _pipeline;

    /// <summary>Creates the decorator.</summary>
    /// <param name="inner">The directory being protected.</param>
    /// <param name="options">Validated retry and timeout settings.</param>
    /// <param name="timeProvider">The clock for delays and timeouts. Tests pass a fake clock.</param>
    /// <param name="logger">Receives one Warning per retry and one Error when attempts are exhausted.</param>
    /// <param name="random">Jitter source. Defaults to <see cref="Random.Shared"/>.</param>
    /// <param name="metrics">Counters for directory retries. Null records nothing.</param>
    /// <exception cref="ArgumentNullException">A required argument is <c>null</c>.</exception>
    public ResilientLearnerDirectory(
        ILearnerDirectory inner,
        DirectoryResilienceOptions options,
        TimeProvider timeProvider,
        ILogger<ResilientLearnerDirectory> logger,
        Random? random = null,
        OfferingMetrics? metrics = null)
    {
        ArgumentNullException.ThrowIfNull(inner);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(logger);

        options.Validate();
        _inner = inner;
        _options = options;
        _logger = logger;
        _metrics = metrics;
        _timeProvider = timeProvider;
        _pipeline = BuildPipeline(options, timeProvider, random ?? Random.Shared);
    }

    /// <inheritdoc />
    /// <exception cref="DependencyUnavailableException">Every attempt failed transiently.</exception>
    public async Task<IReadOnlyDictionary<LearnerId, IReadOnlySet<CourseCode>>> GetCompletedCoursesAsync(
        IReadOnlyCollection<LearnerId> learnerIds,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(learnerIds);

        try
        {
            return await _pipeline.ExecuteAsync(
                token => AttemptAsync(learnerIds, _timeProvider, _options.PerAttemptTimeoutMs, token),
                ct);
        }
        // Per-attempt timeouts also surface as TransientDependencyException, so this one type covers exhaustion.
        catch (TransientDependencyException ex)
        {
            ResilienceLog.DirectoryUnavailable(_logger, _options.MaxAttempts, Describe(ex));
            throw new DependencyUnavailableException(
                $"The learner directory was unavailable after {_options.MaxAttempts} attempts.", ex);
        }
    }

    /// <summary>
    /// Full-jitter backoff: a uniform delay in [0, min(MaxDelayMs, BaseDelayMs × 2^attempt)].
    /// <paramref name="attempt"/> is the zero-based retry number, so the first retry uses the base delay.
    /// </summary>
    /// <returns>The delay before the next attempt. Never exceeds <see cref="DirectoryResilienceOptions.MaxDelayMs"/>.</returns>
    internal static TimeSpan ComputeBackoff(DirectoryResilienceOptions options, int attempt, Random random)
    {
        var ceilingMs = Math.Min(options.MaxDelayMs, options.BaseDelayMs * Math.Pow(2, attempt));
        return TimeSpan.FromMilliseconds(random.NextDouble() * ceilingMs);
    }

    /// <summary>
    /// One attempt with its own deadline. The deadline is a timer on the injected clock, so tests can drive it
    /// deterministically. When it fires, the call is cancelled and reported as a transient failure, so it is retried.
    /// </summary>
    private async ValueTask<Completed> AttemptAsync(
        IReadOnlyCollection<LearnerId> learnerIds,
        TimeProvider timeProvider,
        int timeoutMs,
        CancellationToken callerToken)
    {
        // The deadline source owns its timer, so there is no callback that could run after disposal and throw on a pool thread.
        using var deadlineCts = new CancellationTokenSource(TimeSpan.FromMilliseconds(timeoutMs), timeProvider);
        using var attemptCts = CancellationTokenSource.CreateLinkedTokenSource(callerToken, deadlineCts.Token);

        try
        {
            return await _inner.GetCompletedCoursesAsync(learnerIds, attemptCts.Token);
        }
        catch (OperationCanceledException) when (deadlineCts.IsCancellationRequested && !callerToken.IsCancellationRequested)
        {
            throw new TransientDependencyException("attempt timed out");
        }
    }

    private static bool IsRetryable(Exception? ex) =>
        ex is TransientDependencyException;

    private static string Describe(Exception ex) => ex switch
    {
        TransientDependencyException transient => transient.Message,
        _ => ex.GetType().Name,
    };

    private ResiliencePipeline<Completed> BuildPipeline(
        DirectoryResilienceOptions options,
        TimeProvider timeProvider,
        Random random)
    {
        var builder = new ResiliencePipelineBuilder<Completed> { TimeProvider = timeProvider };

        // MaxAttempts = 1 means no retry. Polly rejects a retry strategy with zero retries, so it is left out.
        if (options.MaxAttempts > 1)
        {
        builder.AddRetry(new RetryStrategyOptions<Completed>
        {
            MaxRetryAttempts = options.MaxAttempts - 1,
            BackoffType = DelayBackoffType.Constant,
            UseJitter = false,
            ShouldHandle = args => ValueTask.FromResult(IsRetryable(args.Outcome.Exception)),
            DelayGenerator = args => ValueTask.FromResult<TimeSpan?>(ComputeBackoff(options, args.AttemptNumber, random)),
            OnRetry = args =>
            {
                _metrics?.RecordDependencyRetry("learner_directory");
                ResilienceLog.DirectoryRetry(
                    _logger,
                    Describe(args.Outcome.Exception!),
                    args.AttemptNumber + 1,
                    options.MaxAttempts - 1);
                return default;
            },
        });
        }

        return builder.Build();
    }
}
