namespace CourseWaitlist.Api.Protection;

/// <summary>
/// Token-bucket limits per client address, with a hard cap on how many addresses are tracked (04 §7, L-9).
/// </summary>
/// <remarks>
/// Each client has a bucket of <c>capacity</c> tokens, refilled at <c>capacity</c> tokens per <c>refillPeriod</c>.
/// A client may burst up to <c>capacity</c> requests and then sustain the refill rate. Every request costs one token.
/// Memory is bounded: when <c>maxTracked</c> clients are tracked and a new address arrives, clients idle for a full
/// refill period are pruned. A bucket idle that long has refilled to full, so dropping it changes nothing for that
/// client. Pruning is O(tracked clients) and runs only at the cap. If every tracked client is still active, a new
/// address is refused with 429 and not tracked (fail closed), so rotating addresses cannot gain unlimited requests.
/// All state changes happen under one lock, and no awaits happen inside it.
/// </remarks>
internal sealed class ClientTokenBucketStore
{
    /// <summary>Tolerance for floating-point refill, so a full token is not lost to rounding.</summary>
    private const double Epsilon = 1e-9;

    private readonly Dictionary<string, Bucket> _buckets = new(StringComparer.Ordinal);
    private readonly object _gate = new();
    private readonly double _capacity;
    private readonly double _tokensPerSecond;
    private readonly TimeSpan _refillPeriod;
    private readonly int _maxTracked;
    private readonly TimeProvider _time;

    /// <summary>Creates a store for one bucket.</summary>
    /// <param name="capacity">Burst size in tokens, which is also the number of tokens refilled per refill period (at least 1).</param>
    /// <param name="refillPeriod">Time over which the capacity refills (positive).</param>
    /// <param name="maxTracked">Maximum number of distinct client addresses tracked at once (at least 1).</param>
    /// <param name="time">Clock used to refill buckets and to decide whether a client is idle.</param>
    public ClientTokenBucketStore(int capacity, TimeSpan refillPeriod, int maxTracked, TimeProvider time)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 1);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(refillPeriod, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxTracked, 1);
        _capacity = capacity;
        _refillPeriod = refillPeriod;
        _tokensPerSecond = capacity / refillPeriod.TotalSeconds;
        _maxTracked = maxTracked;
        _time = time ?? throw new ArgumentNullException(nameof(time));
    }

    /// <summary>Number of client addresses currently tracked.</summary>
    public int TrackedClients
    {
        get
        {
            lock (_gate)
            {
                return _buckets.Count;
            }
        }
    }

    /// <summary>Attempts to take one token for the given client address.</summary>
    /// <param name="address">Normalized client address. Never logged.</param>
    /// <returns>Whether the request may proceed and, if not, how long to wait (at least one second).</returns>
    public BucketDecision Acquire(string address)
    {
        ArgumentException.ThrowIfNullOrEmpty(address);
        lock (_gate)
        {
            var now = _time.GetUtcNow();
            if (!_buckets.TryGetValue(address, out var bucket))
            {
                if (_buckets.Count >= _maxTracked)
                {
                    PruneIdle(now);
                }

                // Fail closed: no room and no idle client to evict, so the new address is refused, not tracked.
                if (_buckets.Count >= _maxTracked)
                {
                    return BucketDecision.Denied(WaitForTokens(0));
                }

                bucket = new Bucket(_capacity, now);
                _buckets[address] = bucket;
            }

            Refill(bucket, now);
            if (bucket.Tokens + Epsilon >= 1)
            {
                bucket.Tokens -= 1;
                return BucketDecision.Allowed;
            }

            return BucketDecision.Denied(WaitForTokens(bucket.Tokens));
        }
    }

    /// <summary>Adds the tokens earned since the last touch, never above capacity. Caller holds the gate.</summary>
    private void Refill(Bucket bucket, DateTimeOffset now)
    {
        var elapsed = now - bucket.LastSeen;
        if (elapsed > TimeSpan.Zero)
        {
            bucket.Tokens = Math.Min(_capacity, bucket.Tokens + elapsed.TotalSeconds * _tokensPerSecond);
        }

        bucket.LastSeen = now;
    }

    /// <summary>Time until the bucket holds one whole token, rounded up to whole seconds and at least one second.</summary>
    private TimeSpan WaitForTokens(double tokensNow)
    {
        var seconds = Math.Max(0, 1 - tokensNow) / _tokensPerSecond;
        return TimeSpan.FromSeconds(Math.Max(1, Math.Ceiling(seconds)));
    }

    /// <summary>Removes clients idle for a full refill period, since they are full again. Caller holds the gate.</summary>
    private void PruneIdle(DateTimeOffset now)
    {
        var idle = _buckets
            .Where(pair => now - pair.Value.LastSeen >= _refillPeriod)
            .Select(pair => pair.Key)
            .ToList();
        foreach (var address in idle)
        {
            _buckets.Remove(address);
        }
    }

    /// <summary>One tracked client's bucket. Mutated only under the store's gate.</summary>
    private sealed class Bucket(double tokens, DateTimeOffset seen)
    {
        /// <summary>Tokens available at <see cref="LastSeen"/>.</summary>
        public double Tokens { get; set; } = tokens;

        /// <summary>When the bucket was last refilled, which is also the client's last request.</summary>
        public DateTimeOffset LastSeen { get; set; } = seen;
    }
}
