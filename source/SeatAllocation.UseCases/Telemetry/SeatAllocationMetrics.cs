using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace CourseWaitlist.Application.Telemetry;

/// <summary>
/// Metric instruments for the offering (05 NFR-18). One meter named <c>CourseWaitlist</c>, created through
/// <see cref="IMeterFactory"/> so parallel hosts do not share it. Tags use fixed names and enum values only,
/// never learner IDs (A-12). The gauges read the last committed state through a volatile reference, so a
/// metrics scrape never takes the write gate.
/// </summary>
public sealed class OfferingMetrics : IDisposable
{
    /// <summary>Name of the meter, as registered with the metrics pipeline.</summary>
    public const string MeterName = "CourseWaitlist";

    private readonly Meter _meter;
    private readonly Counter<long> _operations;
    private readonly Counter<long> _promotions;
    private readonly Counter<long> _conflicts;
    private readonly Counter<long> _dependencyRetries;
    private readonly Counter<long> _rateLimitRejections;
    private readonly Histogram<double> _operationDuration;

    /// <summary>The meter this instance owns. Exposed to tests so they can ignore meters from other hosts.</summary>
    internal Meter Meter => _meter;

    private volatile Snapshot _latest = new(0, 0);

    /// <summary>Creates the instruments on a meter from the factory.</summary>
    /// <param name="meterFactory">The host's meter factory.</param>
    /// <exception cref="ArgumentNullException"><paramref name="meterFactory"/> is null.</exception>
    public OfferingMetrics(IMeterFactory meterFactory)
    {
        ArgumentNullException.ThrowIfNull(meterFactory);
        _meter = meterFactory.Create(MeterName);
        _operations = _meter.CreateCounter<long>("waitlist.operations", description: "Write operations by kind and outcome.");
        _promotions = _meter.CreateCounter<long>("waitlist.promotions", description: "Waitlisted learners promoted into a freed seat.");
        _conflicts = _meter.CreateCounter<long>("waitlist.concurrency.conflicts", description: "Optimistic-concurrency conflicts that triggered a retry.");
        _dependencyRetries = _meter.CreateCounter<long>("waitlist.dependency.retries", description: "Retries of a transient dependency call.");
        _rateLimitRejections = _meter.CreateCounter<long>("waitlist.ratelimit.rejections", description: "Requests rejected by the rate limiter.");
        _operationDuration = _meter.CreateHistogram<double>("waitlist.operation.duration", unit: "ms", description: "Write operation duration.");
        _meter.CreateObservableGauge("waitlist.size", () => _latest.WaitlistSize, description: "Learners waiting in the queue.");
        _meter.CreateObservableGauge("waitlist.seats.remaining", () => _latest.SeatsRemaining, description: "Free seats in the offering.");
    }

    /// <summary>Records one write operation and its duration.</summary>
    /// <param name="operation">Fixed name: <c>enroll</c> or <c>drop</c>.</param>
    /// <param name="outcome">The result status name.</param>
    /// <param name="startTimestamp">A value from <see cref="Stopwatch.GetTimestamp()"/> taken at the start.</param>
    public void RecordOperation(string operation, string outcome, long startTimestamp)
    {
        _operations.Add(1, new KeyValuePair<string, object?>("operation", operation), new KeyValuePair<string, object?>("outcome", outcome));
        _operationDuration.Record(Stopwatch.GetElapsedTime(startTimestamp).TotalMilliseconds, new KeyValuePair<string, object?>("operation", operation));
    }

    /// <summary>Records one promotion.</summary>
    public void RecordPromotion() => _promotions.Add(1);

    /// <summary>Records one optimistic-concurrency conflict.</summary>
    public void RecordConflict() => _conflicts.Add(1);

    /// <summary>Records one retry of a dependency call.</summary>
    /// <param name="dependency">Fixed name of the dependency, for example <c>learner_directory</c>.</param>
    public void RecordDependencyRetry(string dependency) => _dependencyRetries.Add(1, new KeyValuePair<string, object?>("dependency", dependency));

    /// <summary>Records one rate-limit rejection.</summary>
    /// <param name="policy">The policy name, for example <c>writes</c>.</param>
    public void RecordRateLimitRejection(string policy) => _rateLimitRejections.Add(1, new KeyValuePair<string, object?>("policy", policy));

    /// <summary>Publishes the state that the gauges report. Called after each successful commit.</summary>
    /// <param name="waitlistSize">Learners now waiting.</param>
    /// <param name="seatsRemaining">Free seats now.</param>
    public void PublishState(int waitlistSize, int seatsRemaining)
    {
        _latest = new Snapshot(waitlistSize, seatsRemaining);
    }

    /// <inheritdoc />
    public void Dispose() => _meter.Dispose();

    private sealed record Snapshot(int WaitlistSize, int SeatsRemaining);
}
