# 09 · Decision log

| | |
|---|---|
| **Module** | decisions a reviewer might question, with the reasoning |
| **Depends on** | [01](domain-state-and-rules.md) to [08](build-and-delivery-plan.md) (it records why they are the way they are) |
| **Owns (IDs)** | `ADR-1` to `ADR-20` |
| **Tier** | applies to all |

**Work package:** none (reference only). Add a row here whenever a design choice is made or changed, so no choice reads as an accident.

---

## 1. Decision table

| ID | Decision | Why | Where |
|---|---|---|---|
| **ADR-1** | Four source projects: Domain, Application, Infrastructure, Api | Compile-time dependency rule, swappable storage, host-free testing. Full justification in §2. | §2 below, [05](resilience-security-and-observability.md) NFR-15 |
| **ADR-2** | An HTTP API in front of the domain | The requested status codes, validation errors and global exception handler only make sense over HTTP. The assessment allows "a small service". | [04](http-contract.md) |
| **ADR-3** | Bounded waitlist, `Offering:MaxWaitlistSize` in `appsettings.json` (default 100, 0 = no waitlist) | An unbounded queue is not practical. The cap is configuration, not code, and `WaitlistFull` tells the caller exactly what happened. | [01](domain-state-and-rules.md) A-6, [05](resilience-security-and-observability.md) NFR-11 |
| **ADR-4** | 201 for `Enrolled`, 202 for `Waitlisted`, and the outcome is always stated in the body (`code`, `message`) | The two outcomes differ in a way callers care about (seat or no seat). The status code is never the only signal. | [04](http-contract.md) §3, §4.1 |
| **ADR-5** | 404 `not_registered` for a repeated drop | Standard REST semantics, clearer than a silent success, and the message says nothing was changed. | [04](http-contract.md) §3.2 |
| **ADR-6** | One status rule: 409 = the offering's state prevents the request, 422 = the learner's own data fails a rule. No idempotency-key header. | There is no standard code for "capacity reached", so consistency and a stable `code` matter most. Both operations are already idempotent in effect. | [04](http-contract.md) §3.1, §5 |
| **ADR-7** | A single write gate plus optimistic CAS on immutable state. The gate was first a `SemaphoreSlim` and is now `FifoGate` (ADR-20). | The gate alone is enough in one process. The CAS guards any other writer and is the seam for a real database. **Pure CAS was rejected:** 100 parallel requests on one hot aggregate would conflict constantly, exhaust bounded retries and make tests flaky. | [02](seat-workflow-and-ports.md) NFR-9, [03](in-memory-storage-and-resilience.md) §1 |
| **ADR-8** | Business outcomes are results, not exceptions | Duplicate, ineligible and full are expected answers, not faults. Exceptions are for bugs and infrastructure failure. | [05](resilience-security-and-observability.md) NFR-3, [02](seat-workflow-and-ports.md) §3 |
| **ADR-9** | Ineligible learners cannot join the waitlist. Skip-and-retain is only a defensive rule. | The queue never holds a learner who can never be promoted. The defensive rule still answers the assessment's "what if one reaches the front" question. | [01](domain-state-and-rules.md) A-4, A-5 |
| **ADR-10** | Learner IDs and course codes must match `^[A-Za-z0-9][A-Za-z0-9._-]{0,63}$` | Safe in a URL path, a log line, a header and a JSON message. It removes `.`/`..`/`/` routing problems, Unicode normalization and bidi or control characters in one rule. | [01](domain-state-and-rules.md) A-11 |
| **ADR-11** | State is an immutable `ImmutableSortedSet` (enrolled) plus `ImmutableList` (waitlist), with no hash index | O(1) load and save, O(log n) hot paths, no copying, no second source of truth. The linear paths are bounded by `MaxWaitlistSize`. | [01](domain-state-and-rules.md) §5, NFR-13 |
| **ADR-12** | Work is tiered (0 to 3) to fit the 7 to 8 hour timebox. **Confirmed by the candidate: all four tiers are committed and built.** | The spec as first written was estimated at about 28 to 35 hours, against 7 to 8. Tiers keep every requested item in the spec but make the build order and stopping points explicit. | [08](build-and-delivery-plan.md) §1 |
| **ADR-13** | Retries only for transient dependency failures and version conflicts. The Polly decorator is Tier 2, built and always registered. The backoff runs outside the gate. The commit is not cancellable. | Retrying business outcomes, validation errors or an ambiguous commit would be wrong. The in-memory directory cannot fail, so the decorator only pays off with a remote one. | [02](seat-workflow-and-ports.md) NFR-16, §5, [03](in-memory-storage-and-resilience.md) §4 |
| **ADR-14** | Built-in logging (not Serilog), no `global.json` pin, target `net10.0` | The built-in JSON formatter with `[LoggerMessage]` meets the structured-logging requirement with no extra dependency. Pinning the SDK to 11.x would stop reviewers on SDK 10 from building. `net10.0` is the LTS release and its runtime is installed. | [05](resilience-security-and-observability.md) NFR-1, NFR-7, NFR-19 |
| **ADR-15** | Pin `Microsoft.OpenApi` to a patched version through central transitive pinning; Swagger UI only in Development | `Microsoft.AspNetCore.OpenApi` 10.0.0 brings in `Microsoft.OpenApi` 2.0.0, which carries a High advisory (GHSA-v5pm-xwqc-g5wc). The first decision was to accept the risk (L-12). It was reversed once a patched 2.x release was found: `Directory.Packages.props` now pins `Microsoft.OpenApi` 2.7.6 with `CentralPackageTransitivePinningEnabled`, the `NU1903` suppression was removed, and `dotnet list package --vulnerable --include-transitive` is clean for every project (`project-records/evidence/vulnerability-check.txt`). Versions 2.3.0 to 2.7.0 were tried and still flagged; 2.7.6 was the first that cleared. Swagger is registered only in Development. | [08](build-and-delivery-plan.md) L-12, [04](http-contract.md) §9 |
| **ADR-16** | `AddInMemoryInfrastructure` takes the offering rules and seed data, not `IConfiguration`; the Api project reads configuration | Parsing configuration belongs in the composition root. The one-method public surface of Infrastructure stays small, and the module can be built and tested without a configuration system. This is a deliberate deviation from the earlier wording in 03 §3. | [03](in-memory-storage-and-resilience.md) §3, [05](resilience-security-and-observability.md) NFR-15 |
| **ADR-17** | Token-bucket rate limiting per client, with a bounded store and fail-closed admission | A token bucket allows a burst up to the limit and then a steady rate, and it does not have the fixed window's boundary problem, where a client can send twice the limit across a window edge. Its state is O(1) per client. Alternatives considered: a fixed window (boundary burst, rejected); a sliding-window log, which stores one timestamp per request and so grows with traffic (rejected); a sliding-window counter, which is approximate (rejected); GCRA, which is equivalent to a token bucket and is kept as a possible optimization (not built). Admission fails closed at the client cap, so rotating addresses cannot gain unlimited requests. | [04](http-contract.md) §7, [05](resilience-security-and-observability.md) NFR-11, L-9 |

---

## 2. ADR-1 expanded: why four source projects

**This is an intentional choice**, made at the candidate's request to justify it so reviewers do not read it as an auto-accepted template default. A single feature could be one project with folders. The four-project split is deliberate, and each project earns its place:

| Project | What the split gives us that a folder cannot |
|---|---|
| **Domain** | Has **no references**, so the compiler rejects any `using` of ASP.NET, logging or I/O. A folder inside a shared project cannot enforce that. The aggregate and its invariants are testable with no host. |
| **Application** | References Domain only. Use-case orchestration and the ports live here, so the whole behavior suite (B-1 to B-33) runs with no web stack. |
| **Infrastructure** | The only project that knows how data is stored. Replacing the in-memory store with a database means adding one project that implements two ports and changing one DI line. |
| **Api** | A composition root with no business logic. It owns HTTP concerns only: routes, status mapping, the global exception handler, the request-protection pipeline. |

**Alternatives considered**

| Option | Why not |
|---|---|
| 1 project, folders only | The dependency rule becomes a convention and can regress silently. This is the main reason for the split. |
| 2 projects (Core + Api) | Domain, Application and the in-memory adapters blur together, so ports versus adapters, and the "swap the store" story, cannot be shown. |
| 3 projects (Infrastructure folded into Api) | **The safe reduction.** It only changes namespaces and one DI call. Not chosen, because the composition root would then also contain adapters: swapping storage would touch the Api project, and the adapters could not be tested or reused on their own. |

**Cost:** four small `.csproj` files and four DI extension methods of about 10 lines each. There is no extra runtime code and no extra package (the packages table in [05](resilience-security-and-observability.md) is the same either way). Scaffolding is part of WP-5 (about 0.5 h in total).

**Guard against over-engineering:** every project holds real code (none is a placeholder), and the abstraction budget in [05](resilience-security-and-observability.md) NFR-7 still applies, so no interface exists without I/O to isolate.

**Recorded review finding.** The over-engineering reviewer subagent recommended **SIMPLIFY: fold Infrastructure into Api and keep Domain and Application as projects** (saving about 0.5 h). That recommendation was **not followed**, for these reasons: the candidate explicitly asked for modularity and a DDD structure and asked that the split be justified rather than removed; the swappable-storage property is a stated requirement ([05](resilience-security-and-observability.md) NFR-15); and the saving is small. The reduction stays available as the documented fallback if the timebox is at risk.

---

## ADR-18: Public surface wider than the spec's short list

**Decision.** Three modules expose a few more public types than requirements/05 NFR-15 allows. Each extra is needed by another module, and each is locked by architecture test X-3 (`verification/SeatAllocation.Verification/Architecture/ArchitectureTests.cs`), so a new public type fails the build until it is added to the allowlist deliberately.

| Module | Spec allows | Also public, and why |
|---|---|---|
| Application | service, ports, results | `ConcurrencyOptions` (bound by the Api), `OfferingMetrics` (registered by `AddApplication()`; the Api's rate-limit handler also records to it) |
| Infrastructure | DI extension only | `DirectoryResilienceOptions` (bound by the Api from `Resilience:Directory`) |
| Api | `Program` only | options classes `OfferingOptions`, `ProtectionOptions`, `RateLimitOptions`, `LearnerSeed` (configuration binding) |

**Why not make them internal.** Making them internal would need `InternalsVisibleTo` from each module into the Api, which couples the composition root to every module's internals. Binding configuration in the Api is the intended direction, so the types stay public.

**Consequence.** Public-surface changes are visible in review because they change the allowlist in X-3.

## ADR-19: Strictest analyzers for production code only

**Decision.** `Directory.Build.props` sets `AnalysisLevel=latest-recommended` for the four production projects. The two test projects keep the default analysis. The rule is `$(MSBuildProjectName.Contains('Tests'))`, so a test project never gets the stricter rules.

**Why.** The strict rules caught real issues in production code (missing ordinal comparison operators, an undisposed semaphore, a cancellation token not last, an explicit throw where a guard helper exists). Those are fixed, and the build is clean with 0 warnings.

**Why not for tests.** Under the strict rules, when the rules were tried, the test projects raised many errors (the count was not recorded), mostly naming and constant-array style (for example, underscores in test names, which xUnit convention relies on). Applying the strict rules to tests would change test names without changing behaviour, so the tests keep the default analysis.

**Deviation from requirements/05 NFR-7.** NFR-7 says `AnalysisLevel=latest-recommended` for the whole solution. The actual rule is production code only, as recorded here.

## ADR-20: A first-come-first-served write gate instead of `SemaphoreSlim`

**Decision.** `EnrollmentService` serializes writes with `FifoGate` (about 100 lines): an async lock that keeps waiters in a queue and passes ownership directly to the longest-waiting caller.

**Why.** The waitlist promises first-in, first-out (A-6). `SemaphoreSlim` serializes correctly, but its documentation does not promise that waiters are released in the order they asked, so that promise rested on an implementation detail and had to be hedged (it was limitation L-4). The queue order in the domain is only as strict as the order in which requests acquire the gate.

**How it stays correct.**
- A caller joins the queue before its first `await`, so call order is queue order.
- `Release` hands the lock to the next waiter without ever marking it free, so a late arrival cannot slip in.
- A cancelled waiter removes itself under the same lock. If `Release` had already handed it the lock, the waiter finishes normally and releases as usual, so a cancel never leaks the lock.

**Alternatives.** Keep `SemaphoreSlim` and document the caveat (the previous state): simplest, but no guarantee. A `Channel<T>` of work items drained by one reader: also FIFO, but it changes the shape of every use case. A hand-written lock is small, and tests C-9 to C-15 cover its order, cancellation and exclusion.

**Cost.** One more class to maintain. It adds no dependency, and reads are unchanged: they still take no gate.
