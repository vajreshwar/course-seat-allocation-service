# 03 · Infrastructure

| | |
|---|---|
| **Module** | `SeatAllocation.Storage` (references Application and Domain) |
| **Depends on** | [domain-state-and-rules.md](domain-state-and-rules.md), [seat-workflow-and-ports.md](seat-workflow-and-ports.md) (the two ports) |
| **Owns (IDs)** | the in-memory persistence approach (part of `NFR-9`); the Tier 2 directory resilience decorator (part of `NFR-16`) |
| **Tiers** | Tier 0: in-memory repository and directory. Tier 1: CAS fault tests F-6 and F-7 ([06](verification-strategy.md) §6). Tier 2: `ResilientLearnerDirectory`, with tests F-9 to F-15 ([06](verification-strategy.md) §6.1). |
| **Out of scope here** | any real database or remote directory |

**Work package WP-3 (independent given the port interfaces in 02):** implement `InMemoryOfferingRepository`, `InMemoryLearnerDirectory`, `AddInMemoryInfrastructure()` and, for Tier 2, `ResilientLearnerDirectory` with `AddResilientLearnerDirectory()`. Done when the Tier 1 repository tests F-6 and F-7 ([06](verification-strategy.md) §6) pass. Directory behavior is covered by the B-* tests that use it; the Tier 2 directory-resilience tests are F-9 to F-15.

---

## 1. `InMemoryOfferingRepository`

- Holds **one** field, `OfferingState _state`, read with `Volatile.Read` and written only with `Interlocked.CompareExchange`, created from configuration (empty enrolled set, empty waitlist, `Version = 0`).
- `GetAsync`: returns `CourseOffering.Rehydrate(rules, _state)`. O(1), no copy. The returned aggregate cannot change stored state, because the state is immutable.
- `SaveAsync(offering)`: `Interlocked.CompareExchange(ref _state, offering.State, offering.LoadedFrom)`. If the value returned is not `offering.LoadedFrom` (reference identity), throw `ConcurrencyConflictException`. No lock is needed.
- A failed save changes nothing, because the new state was only ever held by the caller.
- Registered as a **singleton**. Methods return completed tasks (`Task.FromResult`) and observe the token only at entry.

**Persistence approach (assessment deliverable):** in-memory only. State lives for the process lifetime (L-2). `SaveAsync` is the seam where a real store would use a transaction or a row-version column instead of reference identity.

## 2. `InMemoryLearnerDirectory`

- A thread-safe dictionary `LearnerId → IReadOnlySet<CourseCode>` (a `ConcurrentDictionary` of immutable sets).
- `GetCompletedCoursesAsync(ids)` returns a dictionary with an entry for every **known** id, and no entry for unknown ones.
- Also exposes `AddLearner(id, completed)` and `SetCompletedCourses(id, completed)` so tests can change eligibility mid-wait, and `RemoveLearner(id)` so tests can simulate directory drift. These are used by tests through `InternalsVisibleTo`; the public surface of the module stays limited to its DI extensions and `DirectoryResilienceOptions` ([05](resilience-security-and-observability.md) NFR-15).
- **Demo seed:** `Learners` configuration (see [05](resilience-security-and-observability.md) NFR-11) is loaded at startup. Only `appsettings.Development.json` contains learners.

## 3. Dependency injection

`AddInMemoryInfrastructure(OfferingRules rules, IEnumerable<(string Id, IEnumerable<string> Completed)> seed)` registers the repository and the directory as singletons, seeded from the rules and learner data. It takes plain values rather than `IConfiguration`, a deliberate deviation recorded as ADR-16: parsing configuration belongs in the Api composition root, and this keeps the module's public surface small: two DI extension methods (`AddInMemoryInfrastructure`, `AddResilientLearnerDirectory`) and `DirectoryResilienceOptions`. The Api project reads the `Offering` and `Learners` sections and passes the results in.

---

## 4. Tier 2: `ResilientLearnerDirectory`

A decorator over any `ILearnerDirectory`. It is only worthwhile when the directory is remote; the in-memory directory cannot fail (L-7). It is **built, tested (F-9 to F-15) and always registered** by the Api composition root, which wraps the in-memory directory with it so the production wiring is the one the tests exercise. It is part of the committed Tier 2 scope.

| Aspect | Decision |
|---|---|
| What is retried | Only `TransientDependencyException` and a per-attempt timeout. The directory call is a pure read, so repeating it is safe. |
| What is not retried | Any other exception (it surfaces as 500), cancellation, and business outcomes. |
| Attempts | `Resilience:Directory:MaxAttempts` (default 3, 1 = no retry). |
| Backoff | Exponential with full jitter: uniform in `[0, min(MaxDelayMs, BaseDelayMs × 2^(attempt−1))]` (defaults 100 ms and 1000 ms). Implemented with a Polly `DelayGenerator` so the stated bounds are exactly honored (Polly's attempt number is 0-based, so the code's ceiling `min(MaxDelayMs, BaseDelayMs × 2^n)` equals the formula here). |
| Per-attempt timeout | `Resilience:Directory:PerAttemptTimeoutMs` (default 1000). It only works if the directory honors the token it is given. |
| On exhaustion | **Catch the last failure and throw `DependencyUnavailableException`.** Polly rethrows the last exception, so the decorator must wrap it. The API returns 503 with `Retry-After` ([04](http-contract.md)). |
| Implementation | `Polly.Core` pipeline (`ResiliencePipelineBuilder`) with an **explicit** `ShouldHandle` predicate for the two retryable cases (Polly's default handles every exception). `Microsoft.Extensions.Resilience` is an optional layer for DI registration and telemetry. Polly is a third-party library even when brought in through the Microsoft package. |
| Time source | Use the injected `TimeProvider`; tests use `FakeTimeProvider`. Advancing a fake clock before the pipeline has started its timer can hang a test, so tests drive delays through the zero-delay configuration or `AutoAdvanceAmount`. |
| Logging | Each retry is logged at Warning (attempt, maximum, reason). |
| Not included | circuit breaker, bulkhead (nothing to trip with an in-memory dependency). |

The retry budget interacts with the request timeout: with defaults, one failing directory call can consume about 3 s while the gate is held (L-6). Startup validation checks that the retry budget fits inside the request timeout, using `DirectoryResilienceOptions.WorstCaseDuration` ([05](resilience-security-and-observability.md) NFR-11, validated in `ProtectionOptionsValidator`); a timeout that is too short fails startup.
