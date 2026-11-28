# 06 · Testing

| | |
|---|---|
| **Module** | verification suites (xUnit; domain, application, concurrency, stress, API, architecture, resilience, and fault groups) |
| **Depends on** | all modules |
| **Owns (IDs)** | `NFR-12`, test IDs `D-`, `B-`, `C-`, `M-`, `F-`, `H-`, `X-` |
| **Tiers** | the test matrix proposes cases by tier (0 to 3); see the status note below for what exists in this checkout. |

**Work package WP-6 (parallel with WP-1 to WP-4):** each test group can be written against its module's contract before the implementation exists. Write the tests first and watch them fail (red), then implement (green). Record the red-to-green evidence in the AI record ([07](ai-assisted-development-process.md)).

**Status and scope note:** the tables below are the detailed planned test matrix, not a claim that every listed case exists in the current checkout. The current solution contains 5 tests in `SeatAllocation.Verification` and 3 in `SeatAllocation.NetworkChecks`; the latest `dotnet test SeatAllocation.slnx` run passed all 8. The matrix includes additional hardening and verification cases beyond the original assessment's focused test requirement. Do not cite an unimplemented case or historical evidence as a current test result.

## 1. Strategy and rules (NFR-12)

- **Behavior is tested through the application service with the real in-memory adapters.** No mocks for our own code. Faults are injected with small hand-written decorators (a repository that injects a competing write, a directory that throws or stalls).
- **An invariant checker** (INV-1 to INV-8) runs after **every** scenario in groups B, C and M.
- `dotnet build` has 0 warnings. `dotnet test` is deterministic: **no real sleeps and no timing assertions**. Retry delays use zero-delay options or `FakeTimeProvider`. Throughput is printed as information and never asserted. There are no exceptions: the rate-limit window reset in H-17 advances a fake clock (`FakeTimeProvider`) that the token bucket reads, so the test never waits. (The end-to-end project polls the real process for readiness; that is process start-up, not a timing assertion.)
- Concurrency tests use start gates (`Barrier` or a `TaskCompletionSource`) and assert **invariants and counts**, never a specific interleaving.
- **Seeded randomness:** every random test prints its seed in the failure message and can be replayed with it.
- **Sizes:** the default run uses small, fast sizes. Tests tagged `[Trait("Category","Stress")]` read `STRESS_SCALE` (default 1) to multiply their sizes, so a longer soak is one environment variable away.
- AI-generated tests must be **mutation-checked** ([07](ai-assisted-development-process.md) §4): break the implementation on purpose and confirm that a test fails.

## 2. Domain: pure unit tests (Tier 0)

| ID | Test case | Covers |
|---|---|---|
| D-1 | `LearnerId` and `CourseCode` accept boundary values (1 and 64 characters) and reject 0 and 65 characters, `.`, `..`, `a/b`, `a b`, leading `-`, control characters, bidi and zero-width characters, emoji, `null`. Equality is ordinal and case-sensitive. | A-11 |
| D-2 | `Capacity` rejects 0 and negatives. `WaitlistLimit` accepts 0 and rejects negatives. `Prerequisites.MissingFrom` returns the exact missing codes. | A-1, A-2 |
| D-3 | Persistent state: after any operation the **previous** `OfferingState` value is unchanged (the aggregate never mutates shared state). | §2.3 of 01 |
| D-4 | An operation that would break an invariant throws `DomainInvariantException` and leaves the state untouched. | INV-1 to INV-7 |
| D-5 | `Version` rises by exactly 1 per state-changing operation and never on no-ops. | INV-6, INV-8 |

## 3. Behavior (application service + in-memory adapters, Tier 0)

| ID | Test case | Covers |
|---|---|---|
| B-1 | enroll up to capacity: each returns `Enrolled`, seats remaining decrease | AC-1 |
| B-2 | an empty prerequisite list makes everyone eligible | AC-1, A-2 |
| B-3 | learner N+1 returns `Waitlisted` at position 1, the next at position 2 | AC-2 |
| B-4 | enrolling the same learner twice returns `AlreadyEnrolled`; count stays 1 | AC-2, AC-5 |
| B-5 | a waitlisted learner asking again returns `AlreadyWaitlisted` with the same position; no second entry | AC-2, AC-5 |
| B-6 | a drop promotes the earliest waitlisted learner; learners behind move up | AC-3 |
| B-7 | two consecutive drops promote learners 1 then 2, in order | AC-3 |
| B-8 | an ineligible learner with free seats returns `NotEligible` with the missing codes; not enrolled | AC-4 |
| B-9 | an ineligible learner when full returns `NotEligible` and is **not** waitlisted | AC-4, A-4 |
| B-10 | having 1 of 2 prerequisites is `NotEligible` | A-2 |
| B-11 | **skip-and-retain:** a waiter loses eligibility after joining; a drop promotes the next eligible learner and the skipped one stays at the front | AC-4, A-5 |
| B-12 | the skipped learner regains eligibility; a later drop promotes them (they kept their place) | A-5 |
| B-13 | every waiter is ineligible: the seat stays open, `PromotedLearnerId` is `null`, waitlist unchanged | A-5, 01 §3.3 |
| B-14 | a waiter missing from the directory is skipped and retained, not an error | A-5 |
| B-15 | waitlist at `MaxWaitlistSize`: the next eligible learner gets `WaitlistFull` and is not added | A-6, INV-7 |
| B-16 | `MaxWaitlistSize = 0` and the course is full: `WaitlistFull` at once; a free seat still enrolls | A-6 |
| B-17 | a slot frees when a waitlisted learner drops or is promoted; the next newcomer can join | A-6 |
| B-18 | **precedence:** with a full waitlist, a duplicate gets `AlreadyWaitlisted`, an ineligible learner gets `NotEligible`, and neither gets `WaitlistFull` | 01 §3.1 |
| B-19 | invalid IDs (`null`, empty, blank, 65 characters, `.`, `a/b`, control character, bidi) return `InvalidRequest` with a field error, for both Enroll and Drop; state and version unchanged | AC-5, A-11 |
| B-20 | an unknown learner returns `UnknownLearner` | AC-5 |
| B-21 | **directory drift:** an enrolled or waitlisted learner later removed from the directory still gets `AlreadyEnrolled` / `AlreadyWaitlisted` on repeat, and can still drop | 01 §3.1 |
| B-22 | dropping a never-registered learner returns `NotRegistered` | AC-5 |
| B-23 | dropping the same enrolled learner twice: `Dropped`, then `NotRegistered`, with **no second promotion** | AC-5 |
| B-24 | dropping a waitlisted learner returns `RemovedFromWaitlist`; nobody promoted; enrolled set unchanged | A-10 |
| B-25 | dropping from the middle of the queue keeps the order of the rest and moves later learners up | A-10, INV-4 |
| B-26 | dropping a waitlisted learner twice: the second is `NotRegistered` | AC-5 |
| B-27 | re-enroll after a drop, and re-join after leaving the waitlist, both go to the back of the queue | A-8 |
| B-28 | a token already cancelled throws `OperationCanceledException`; state and version unchanged | NFR-2 |
| B-29 | cancelled while waiting for the gate: throws, state unchanged, and later calls still work | NFR-2 |
| B-30 | 100 waiters with random cancellation: no leaked gate (a later call succeeds, and an unmatched `Release` would throw `InvalidOperationException`) | NFR-2 |
| B-31 | **lazy directory use** (a spy): duplicates, `NotRegistered`, `RemovedFromWaitlist`, a drop with an empty waitlist, and snapshots make **zero** directory calls | 02 §4 |
| B-32 | the snapshot is served while a stalled directory call holds the gate; enrolled is sorted ordinally; waitlist is FIFO; it carries `Version` | 02 §6 |
| B-33 | the invariant checker passes after every scenario above | INV-1 to INV-8 |

## 4. Concurrency (Tier 1)

| ID | Test case | Covers |
|---|---|---|
| C-1 | 100 parallel enrolls of distinct eligible learners, capacity 10, `MaxWaitlistSize` 50: exactly 10 `Enrolled`, 50 `Waitlisted` with unique positions 1 to 50, and 40 `WaitlistFull` | INV-1, INV-3, INV-7 |
| C-2 | 50 parallel enrolls of the **same** learner: exactly one success, the rest `AlreadyEnrolled`, no duplicates | AC-2 |
| C-3 | parallel drops of the same enrolled learner: exactly one `Dropped`, exactly one promotion | AC-5 |
| C-4 | `Drop(A)` races `Enroll(C)` for the freed seat, 1000 repetitions, waitlist `[B]`: B is always promoted and C is always waitlisted | A-9 |
| C-5 | the same race with an empty waitlist: C ends enrolled in either order | A-9 |
| C-6 | two drops race for two promotions with waitlist `[C, D, E]`: C and D are enrolled, E is at position 1, exactly 2 distinct promotions | AC-3 |
| C-7 | `Enroll(B)` races `Drop(B)` for a waitlisted B: either order is valid, no duplicate, invariants hold | INV-2 |
| C-8 | with CAS enabled, all parallel runs above produce **zero** `ConcurrentUpdate`, and the final `Version` equals the number of state-changing operations | NFR-9 |
| C-9 | the gate releases 50 queued waiters in exactly the order they queued | A-6 |
| C-10 | a caller arriving just after a handoff cannot overtake the waiter who now owns the lock | A-6 |
| C-11 | a cancelled waiter leaves the queue; the others keep their order and the lock is free afterwards | NFR-2, A-6 |
| C-12 | cancelling after the lock was handed over does not leak the lock | NFR-2 |
| C-13 | an already-cancelled token throws and does not queue or take the lock | NFR-2 |
| C-14 | under 16 parallel workers only one is ever inside the gate; releasing a free gate is an error | NFR-9 |
| C-15 | 20 requests queued behind a stalled writer are committed, and positioned on the waitlist, in the order they arrived | A-6 |

## 5. Model-based and stress tests (Tier 1)

These are the high-value tests: they check the implementation against an independent, obviously-correct reference.

**Reference model.** Plain lists `enrolled[]`, `waitlist[]` and a `completed{}` map. The rules of [01 §3](domain-state-and-rules.md) are transcribed as literal if-chains: no sets, no versions, no locks, no immutability.

| ID | Test case | Covers |
|---|---|---|
| M-1 | **Differential test.** Seeds 1 to 500 plus one logged random seed. Capacity 1 to 5, `WaitlistLimit` 0 to 6, 12 learners plus invalid and unknown IDs, 300 operations per seed, including eligibility flips. After **every** operation the status, position, promoted ID and snapshot equal the model's. | §3 of 01 |
| M-2 | **Properties** on the same runs: the invariants hold at each step; a no-op leaves the snapshot and `Version` unchanged; `Version` equals the count of state-changing operations. | INV-1 to INV-8 |
| M-3 | **Conservation laws** (also checked in the concurrent soak): `enrolled now = #Enrolled + #promotions − #Dropped`, and `waitlist now = #Waitlisted − #RemovedFromWaitlist − #promotions`. Promotions never exceed enrolled-drops. | A-9, A-10 |
| M-4 | **Metamorphic:** apply an operation twice in a row. After a successful enroll, the repeat gives `AlreadyEnrolled` or `AlreadyWaitlisted`. After a successful drop, the repeat gives `NotRegistered`. After a rejected request, the repeat gives the same rejection. In every case the state and `Version` are identical after the second call. The waitlist is always a subsequence of arrival order. | AC-5, INV-4 |
| M-5 | **After each enrolled drop:** either the course is full, or no eligible learner is waiting. | A-9 |
| M-6 | **Concurrent soak:** 8 workers × 5,000 operations, per-worker `Random(seed + worker)`, start barrier, a watchdog `CancellationTokenSource` instead of sleeps. Invariants and M-3 hold, and there are zero `ConcurrentUpdate` results. | NFR-9 |
| M-7 | **Burst:** 10,000 parallel enrolls, capacity 1,000, `MaxWaitlistSize` 5,000: exact counts. | INV-1, INV-7 |
| M-8 | **Drain and memory:** enroll and drop 10,000 distinct IDs in rounds, then drain everything; after a forced GC the state is empty and memory in round N is within ±10% of round 2 (no per-learner history is retained). | L-2 |
| M-9 | **Cancellation storm** under load: random cancellations during a soak leave no corrupted state and no leaked gate. | NFR-2 |

## 6. Fault injection (Tier 1)

The in-memory adapters never fail on their own (L-7), so these tests use decorators.

| ID | Test case | Covers |
|---|---|---|
| F-1 | a competing write lands between load and save: the use case retries once and returns the correct result; the conflict is logged at Warning | 02 §7 |
| F-2 | the competing writer took the last seat: the retried `Enroll` returns `Waitlisted`, not `Enrolled` (the decision is recomputed from fresh state) | 02 §4 |
| F-3 | every save conflicts: `ConcurrentUpdate` after exactly `1 + MaxConflictRetries` attempts, state unchanged; the API returns 409 `concurrent_update` | 02 §7 |
| F-4 | cancelling during the conflict backoff throws `OperationCanceledException` and commits nothing | NFR-2 |
| F-5 | while one request waits in conflict backoff, another request completes (the gate is not held; uses `FakeTimeProvider`) | 02 §4 |
| F-6 | two aggregates loaded from the same state: the first save succeeds, the second throws `ConcurrencyConflictException`, and the stored state is the first writer's | 03 §1 |
| F-7 | a discarded attempt leaves the stored state untouched, and the stored state is never mutated by a caller | 03 §1, D-3 |
| F-8 | cancelling after the decision but before the commit still commits, and the caller gets the real result | 02 §5 |

### 6.1 Tier 2: directory resilience (for [03](in-memory-storage-and-resilience.md) §4)

| ID | Test case | Covers |
|---|---|---|
| F-9 | transient failure twice, then success: 3 calls, 2 Warnings, the result is correct | 03 §4, NFR-16 |
| F-10 | always failing: `DependencyUnavailableException` after `MaxAttempts`, and a 503 with `Retry-After` as in [04](http-contract.md) §3 | 03 §4 |
| F-11 | a non-transient exception is not retried (called once) and surfaces as 500 | 03 §4 |
| F-12 | business outcomes never call the directory again (`NotEligible` is one call) | 03 §4 |
| F-13 | a call slower than `PerAttemptTimeoutMs` counts as transient and is retried (zero-delay options) | 03 §4 |
| F-14 | backoff stays within `MaxDelayMs` and within the jitter bounds | 03 §4 |
| F-15 | cancellation during a retry delay stops promptly with no further attempts | 03 §4, NFR-2 |

## 7. HTTP and cross-cutting (via `WebApplicationFactory`)

| ID | Test case | Covers | Tier |
|---|---|---|---|
| H-1 | each outcome returns the status and `code` in [04](http-contract.md) §3 | NFR-4 | 0 |
| H-2 | success bodies carry `learnerId`, `code`, `message` and `waitlistPosition` or `promotedLearnerId` as in §4.1 | NFR-4 | 0 |
| H-3 | a repeated `DELETE` returns 404 `not_registered`, the message says nothing was changed, no second promotion | 04 §3.2 | 0 |
| H-4 | validation failure returns `problem+json` with `errors.learnerId`; the offending input is **not** echoed | NFR-6 | 0 |
| H-5 | one expected code per body, exactly as [04](http-contract.md) §2: `123`, `true`, `["A"]`, `{"learnerId":42}`, `{"learnerId":{"a":null}}`, a literal `null` body, an empty body and invalid JSON → 400 `malformed_request`; `{}`, `{"learnerId":null}` → 400 `validation_failed` with `errors.learnerId`. State unchanged; never 500 | NFR-6 | 0 |
| H-6 | content types `text/plain`, none, `application/json; charset=utf-16`, two headers → 415 or accepted per §2; state unchanged | NFR-6 | 0 |
| H-7 | an unknown route returns 404 and a wrong method (or `HEAD`/`OPTIONS`) returns 405, both as `problem+json` | NFR-5 | 0 |
| H-8 | **global handler:** a forced exception whose message contains a secret returns 500 `internal_error` with a generic body and a `traceId`, **no** stack trace or secret text, and exactly one Error log (our own EventId) | NFR-5, NFR-10 | 0 |
| H-9 | a client-aborted request returns 499 with no body and logs at Information, not Error (uses a hand-built `HttpContext`, because the test server cannot observe 499) | NFR-2, NFR-5 | 0 |
| H-10 | `X-Correlation-ID`: a valid value is echoed; an absent, over-long (> 64), or illegal-character value (including JSON-forging text) is replaced by a generated one; the header is present on **error** responses too | NFR-1 | 0 |
| H-11 | **log safety:** every log line is valid single-line JSON, the line count matches the event count, and no line contains a request body, an IP address, or a User-Agent | NFR-1, A-12 | 0 |
| H-12 | **path IDs:** `DELETE` with `..`, `%2e%2e`, `a%2Fb`, `%0D%0A`, `%00`, `%1B[31m`, a 10 KB value, Unicode, bidi, an invalid percent-encoding → 400 `validation_failed`, or 404 (route miss), 414 or 431 (over-long URL or header rejected by the server); never 500; no state change | A-11 | 0 |
| H-13 | `GET /health/ready` and `GET /health/live` return 200 (`GET /health` is an alias of ready); `GET /api/v1/enrollments` returns the snapshot in order with `version` | NFR-14 | 0 |
| H-13b | `GET /health/ready` (and the `/health` alias) returns 503 with `code` `health_unavailable` when the repository read fails (fault-injected) | NFR-14 | 0 |
| H-14 | configuration: capacity 0, negative `MaxWaitlistSize`, duplicate or invalid prerequisites, a prerequisite equal to the offering's own code → startup fails with a message naming the setting; an absent `MaxWaitlistSize` defaults to 100. The same cases also run as options unit tests in WP-5 (no HTTP). | NFR-11 | 0 |
| H-15 | `{"learnerId":"A","learnerId":"B"}` affects at most one learner (last wins) | §2 of 04 | 0 |
| H-16 | with `PermitsPerWindow = N`, request N+1 from one address returns 429 `rate_limited` as `problem+json` with `Retry-After`; **state unchanged**; a 4xx response also consumed a permit | NFR-17 | 1 |
| H-17 | limits are per address (a test middleware sets `RemoteIpAddress`); `X-Forwarded-For` is ignored; IPv4 and IPv4-mapped IPv6 of the same client share a partition; `/health`, `/health/live` and `/health/ready` are never limited; after the window resets (one token per second; the test advances the fake clock, so it never sleeps) the limit resets | NFR-17 | 1 |
| H-18 | a `Content-Length` above `MaxRequestBodyBytes` returns 413 `payload_too_large` before the body is read | NFR-17 | 1 |
| H-19 | a `ConcurrentUpdate` result maps to 409 `concurrent_update` | 04 §3 | 1 |
| H-20 | `Retry-After` is present on 429 | NFR-17 | 1 |
| H-21 | request exceeding `RequestTimeoutSeconds` returns 504 and a timeout is not reported as 499 | NFR-17 | 2 |
| H-22 | separate `writes` and `reads` limits are independent | NFR-17 | 2 |

## 8. Architecture and quality gates (Tier 1)

| ID | Test case | Covers |
|---|---|---|
| X-1 | Domain's referenced assemblies include no project assembly and no `Microsoft.*` assembly (checked with `Assembly.GetReferencedAssemblies()`) | NFR-15 |
| X-2 | Application references Domain but **not** Infrastructure or Api | NFR-15 |
| X-3 | only the intended types are public in each module (Infrastructure exposes only its DI extension) | NFR-15 |

Quality gates: `dotnet build` has 0 warnings and 0 errors; `dotnet test` passes with nothing skipped. Tier 3 adds the vulnerability audit and a coverage report ([05](resilience-security-and-observability.md) NFR-19).

## 9. Adversarial review feed

The reviewer subagents ([07](ai-assisted-development-process.md) §3) produced the hostile cases now folded into B-19, B-21, C-4 to C-8, M-1 to M-9, F-1 to F-8 and H-5 to H-18. They are re-run against the finished implementation as part of delivery ([08](build-and-delivery-plan.md)).
