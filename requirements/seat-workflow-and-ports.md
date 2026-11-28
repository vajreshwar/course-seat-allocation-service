# 02 · Application

| | |
|---|---|
| **Module** | `SeatAllocation.UseCases` (references Domain only) |
| **Depends on** | [domain-state-and-rules.md](domain-state-and-rules.md) |
| **Owns (IDs)** | `NFR-2` (async and cancellation), `NFR-9` (concurrency and data integrity), `NFR-16` (retries; conflict retry here, directory retry in [03](in-memory-storage-and-resilience.md)) |
| **Tiers** | Tier 0: use cases, ports, results, the `FifoGate` write gate, CAS handling. Tier 1: conflict retry loop and `ConcurrentUpdate`. |
| **Out of scope here** | HTTP mapping ([04](http-contract.md)), storage details ([03](in-memory-storage-and-resilience.md)) |

**Work package WP-2 (independent given 01):** implement `EnrollmentService`, the ports, the results and the logging definitions, using hand-written in-memory fakes of the two ports in tests. Done when tests B-1 to B-33 (Tier 0) in [verification-strategy.md](verification-strategy.md) pass. The Tier 1 conflict retry (F-1 to F-5 and F-8) is a separate follow-up.

---

## 1. Use-case service

```csharp
public interface IEnrollmentService
{
    Task<EnrollResult>     EnrollAsync(string? learnerId, CancellationToken ct);
    Task<DropResult>       DropAsync(string? learnerId, CancellationToken ct);
    Task<OfferingSnapshot> GetSnapshotAsync(CancellationToken ct);
}
```

The service accepts raw `string?` and validates it itself (A-11), so every rule is testable without HTTP. Invalid input comes back as an `InvalidRequest` result with field-level errors, never as an exception.

## 2. Ports (implemented in Infrastructure)

```csharp
public interface IOfferingRepository
{
    // Returns a CourseOffering rehydrated from the current immutable state. O(1), no copy.
    Task<CourseOffering> GetAsync(CancellationToken ct);

    // Compare-and-swap. Commits offering.State only if the stored state is still offering.LoadedFrom
    // (reference identity). Otherwise commits nothing and throws ConcurrencyConflictException.
    Task SaveAsync(CourseOffering offering, CancellationToken ct);
}

public interface ILearnerDirectory
{
    // One bulk call. A learner missing from the result is unknown.
    Task<IReadOnlyDictionary<LearnerId, IReadOnlySet<CourseCode>>> GetCompletedCoursesAsync(
        IReadOnlyCollection<LearnerId> learnerIds, CancellationToken ct);
}
```

**Port exceptions** (defined here so any adapter can throw them):

| Exception | Thrown when | Retried? | Tier |
|---|---|---|---|
| `ConcurrencyConflictException` | `SaveAsync` finds the stored state is no longer the one that was loaded. **Nothing was committed.** | Yes, whole use case (§4) | 1 |
| `TransientDependencyException` | a directory call failed in a way that may succeed if repeated | Yes, by the decorator in [03](in-memory-storage-and-resilience.md) | 2 |
| `DependencyUnavailableException` | transient retries were exhausted | No. Maps to 503 | 2 |

## 3. Results

Business outcomes are **results**, never exceptions.

```csharp
enum EnrollStatus { Enrolled, Waitlisted, AlreadyEnrolled, AlreadyWaitlisted, NotEligible,
                    WaitlistFull, UnknownLearner, InvalidRequest, ConcurrentUpdate /* Tier 1 */ }
enum DropStatus   { Dropped, RemovedFromWaitlist, NotRegistered, InvalidRequest, ConcurrentUpdate /* Tier 1 */ }

record EnrollResult(EnrollStatus Status, string Message, int? WaitlistPosition,
                    IReadOnlyList<string> MissingPrerequisites,
                    IReadOnlyDictionary<string, string[]>? ValidationErrors);
record DropResult  (DropStatus Status, string Message, string? PromotedLearnerId,
                    IReadOnlyDictionary<string, string[]>? ValidationErrors);

record OfferingSnapshot(string CourseCode, int Capacity, int WaitlistLimit, long Version,
                        int SeatsRemaining, IReadOnlyList<string> Enrolled /* sorted ordinal */,
                        IReadOnlyList<string> Waitlist /* FIFO */);
```

`WaitlistPosition` is 1-based and set for `Waitlisted` and `AlreadyWaitlisted`. `MissingPrerequisites` is set for `NotEligible`. `Message` is a human-readable sentence stating the outcome. It names the learner when the outcome is about that learner; the `WaitlistFull`, `InvalidRequest` and `ConcurrentUpdate` messages do not, because nothing learner-specific needs saying. Tests assert `Status` and the data fields, not exact message text, except where [http-contract.md](http-contract.md) fixes it.

---

## 4. Execution flow

Both write use cases follow this flow. Reads (`GetSnapshotAsync`) do **not** take the gate (NFR-9).

```
EnrollAsync(raw, ct):
  1. Validate raw (A-11)                                                  -> InvalidRequest
  2. for attempt = 1 .. 1 + MaxConflictRetries:            // Tier 1; Tier 0 has exactly one attempt
       await gate.WaitAsync(ct)                            // OUTSIDE the try, so Release only runs if acquired
       try
         offering = await repository.GetAsync(ct)
         status   = offering.StatusOf(id)                  // local checks first
         if Enrolled or Waitlisted -> return AlreadyEnrolled / AlreadyWaitlisted    // no directory call, no save
         data = await directory.GetCompletedCoursesAsync([id], ct)
         if id not in data -> return UnknownLearner
         outcome = offering.Enroll(id, data[id])                                    // pure domain decision
         if the outcome changed state: await repository.SaveAsync(offering, CancellationToken.None)
         return the mapped result                          // NO awaits on ct after the commit
       catch ConcurrencyConflictException                  // Tier 1: nothing was committed
         (fall through to retry)
       finally gate.Release()
     log a Warning, then await a jittered backoff            // outside the gate; observes ct
  3. All attempts conflicted                                                -> ConcurrentUpdate

DropAsync(raw, ct): same loop. Inside the gate:
  offering = GetAsync; status = StatusOf(id)
  NotRegistered -> return NotRegistered (no directory call, no save)
  Waitlisted    -> offering.Drop(id, _ => false); save; return RemovedFromWaitlist
  Enrolled      -> if the waitlist is empty: lookup = _ => false
                   else: data = await directory.GetCompletedCoursesAsync(waitlist ids, ct); lookup from data
                   offering.Drop(id, lookup); save; return Dropped (+ promoted)

GetSnapshotAsync(ct): offering = await repository.GetAsync(ct); return a snapshot of offering.State   // no gate
```

**Metrics publish (Tier 3):** after each attempt, still inside the gate, the service reads the committed state once more (`GetAsync(CancellationToken.None)`) and publishes the waitlist length and free seats to the metrics gauges. Doing it inside the gate keeps gauge updates in commit order, so a stale state can never be published last. It is skipped when no `OfferingMetrics` is registered.

**Guarantees**
- **The directory is touched lazily:** `Enroll` calls it only after the local duplicate checks. `Drop` calls it only for an enrolled learner with a non-empty waitlist. Duplicates, `NotRegistered`, waitlist removals and snapshots never call it.
- **A failed or conflicted attempt leaves nothing behind.** The aggregate works on an immutable state value, so a discarded attempt is simply garbage.
- **Each retry starts from fresh state.** The decision is recomputed after a conflict, never replayed. If a competing writer took the last seat, the retried `Enroll` correctly returns `Waitlisted`.
- **No-op outcomes never call `SaveAsync`** and never advance the version (INV-6, INV-8).
- **The directory call happens while the gate is held** (bounded by the in-memory adapter; see L-6 for a remote one).

---

## 5. NFR-2 Async and cancellation

- Every public use-case and port method is `async Task<T>` and takes `CancellationToken ct` as its **last** parameter. The token flows from `HttpContext.RequestAborted` through every layer.
- No `.Result`, `.Wait()` or `async void`.
- The gate is a **`FifoGate`** (a first-come-first-served async lock, section 6) acquired with `WaitAsync(ct)` **outside** the `try`, and released in `finally`. (A plain `lock` cannot be held across `await`.)
- **Cancellation is honored** while waiting for the gate, while loading, while fetching directory data and during retry backoff. A cancelled call throws `OperationCanceledException` and the state is unchanged.
- **Once the domain has decided, the commit is final.** `SaveAsync` is called with `CancellationToken.None`, and there are **no awaits on `ct` after the commit**. A request that reaches its commit therefore returns its real result, even if the client disconnected a moment earlier. (A real remote store would need a bounded linked token here instead of `None`; see [03](in-memory-storage-and-resilience.md).)
- The gate is **strictly first-come-first-served** (A-6): `WaitAsync` queues the caller before its first `await`, and `Release` passes ownership straight to the longest waiter, so a late arrival cannot overtake. A cancelled waiter leaves the queue; a waiter whose wait was already granted owns the lock and releases it normally, so cancelling never leaks the lock.

## 6. NFR-9 Concurrency and data integrity

Two layers work together.

**Layer 1: in-process serialization.** One `FifoGate` serializes all **writes** (`Enroll`, `Drop`). The load → decide → save sequence is one critical section, so no other request in this process can take a freed seat between a drop and its promotion. It also makes request order deterministic, so tests are stable.

**Layer 2: optimistic concurrency.** The repository's `SaveAsync` is a compare-and-swap on the immutable state: it commits only if the stored state is still the one the aggregate was loaded from. Otherwise it commits nothing and throws `ConcurrencyConflictException`.
- **Why both layers:** inside one process the gate already prevents conflicts, so the CAS guards any *other* writer (a second component sharing the store, a real database, or a future bug that bypasses the gate) and is the seam where a real store would use a row version. In this build it is exercised only by fault-injection tests (L-7).
- **Why not CAS alone:** with 100 parallel requests on one hot aggregate, almost every attempt would conflict, and bounded retries would reject valid requests, making tests flaky (ADR-7).

**Reads are lock-free.** `GetSnapshotAsync` and health checks read the current immutable state without taking the gate, so they always see a consistent committed state and never queue behind a slow directory call.

**Lifetimes.** Everything that holds state is a **singleton**: `EnrollmentService` (and with it the gate), the in-memory repository and directory, the logging definitions, `TimeProvider`. A scoped service would get a separate gate per request and provide no mutual exclusion.

---

## 7. NFR-16 Retries: optimistic-concurrency conflicts (Tier 1)

| Failure | Retried? | How |
|---|---|---|
| `ConcurrencyConflictException` on save | **Yes, the whole use case** | At most `1 + Concurrency:MaxConflictRetries` attempts (default 3 retries). Backoff is **full jitter**: uniform in `[0, base × 2^(attempt−1)]`, with `base = Concurrency:ConflictBackoffBaseMs` (default 20) and a cap of `Concurrency:ConflictBackoffCapMs` (default 1000). The delay runs **outside** the gate and uses `Task.Delay(delay, timeProvider, ct)`. |
| Business outcomes (duplicate, ineligible, full, not registered) | **Never** | They are answers, not failures. |
| Validation errors, programmer errors, invariant violations | **Never** | They would fail the same way. |
| Cancellation | **Never** | It stops immediately. Backoff observes the token. |
| Any save failure other than a conflict | **Never** | The commit may have succeeded; blindly re-running could confuse the caller. |

- **Safety rule:** only a conflict triggers a retry, because a conflict proves nothing was committed.
- **Exhaustion:** the caller gets `ConcurrentUpdate` (HTTP 409 `concurrent_update`), and nothing was changed.
- **Observability:** every retry is logged at Warning with attempt number and maximum ([05](resilience-security-and-observability.md) NFR-1).
- **Directory retries** (transient failures of a remote dependency) are a Tier 2 decorator in [03](in-memory-storage-and-resilience.md).
- **Client-side retry guidance** is in [04](http-contract.md) §5.
