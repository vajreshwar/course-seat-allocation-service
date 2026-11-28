# 08 · Delivery plan

| | |
|---|---|
| **Module** | the plan: tiers, work breakdown, layout, commands, deliverables, limitations register, definition of done |
| **Depends on** | [01](domain-state-and-rules.md) to [07](ai-assisted-development-process.md) (it schedules them) |
| **Owns (IDs)** | tier definitions, `WP-1` to `WP-8`, `L-1` to `L-13` |
| **Tier** | applies to all |

**Work package WP-8 (last):** write `SYSTEM_DESIGN.md`, `RUNBOOK.md`, `SeatAllocationRequests.http`, the final limitations summary and the rubric self-assessment from the finished system. Done when the final checklist in §7 is fully ticked.

---

## 1. Tiers

The assessment suggests **7 to 8 hours** and prioritizes the bounded enrollment workflow, focused tests, and evidence of review over extra infrastructure. The original assessment criteria are the required scope; additional hardening described here is optional implementation work, not a requirement imposed by the assessment.

> **Current verification:** the checked-in solution has 5 tests in `SeatAllocation.Verification` and 3 in `SeatAllocation.NetworkChecks`. The latest full test run passed all 8. A clean solution build also passed with 0 warnings and 0 errors. Many detailed cases in the matrix below refer to an earlier, larger test suite that is not present in this checkout; treat those cases and their retained evidence as historical, not as current verification.
> **Time log:** actual hours were not recorded. The estimates below are planning estimates only.

| Tier | Budget | What is in it (derived from the Tier columns in 01 to 06) |
|---|---|---|
| **0 Core** | about 5.5 to 6 h | Domain model and invariants (01). `SeatRegistrationWorkflow` with the `SerializedRequestGate` write gate, immutable state and CAS repository, lazy directory use (02, 03). In-memory repository and directory (03). Endpoints, status mapping, success and error bodies, global exception handler, 499 handling, correlation ID, `/health`, OpenAPI (04). Structured logging, null and exception strategy, clean-code tooling, options and startup validation, modularity (05). Tests D-1 to D-5, B-1 to B-33, H-1 to H-15. AI record (07). RUNBOOK, SYSTEM_DESIGN.md, `SeatAllocationRequests.http`. |
| **1 Requested hardening** | +about 2 h (about 8 h total) | Conflict retry loop and `ConcurrentUpdate` (02 §7, F-1 to F-8). Rate limit, single policy (04 §7, H-16, H-17, H-20). Body-size limit (H-18). `409 concurrent_update` mapping (H-19). Concurrency tests C-1 to C-8. Model-based and stress tests M-1 to M-9. Architecture tests X-1 to X-3. Reviewer-subagent re-run on real code (07). |
| **2 Optional hardening** | +about 2 h | `ResilientLearnerDirectory` with Polly, `DependencyUnavailableException` and 503 (03 §4, tests F-9 to F-15). Request timeout and 504 (H-21). Separate read and write rate-limit policies (H-22). |
| **3 Optional hardening** | +about 2 to 3 h | Metrics (05 NFR-18). Live/ready health split. Coverage report and vulnerability audit. `X-Content-Type-Options: nosniff`. Central package management (05 NFR-19). |

Scope note: the tiers describe design and implementation choices. The existence of code for a hardening item does not make that item part of the original assessment, and the detailed test rows below are not evidence that corresponding tests exist today. The current checked-in test counts and results above are authoritative.

---

## 2. Work breakdown (task decomposition)

Each work package (WP) is sized for one independent agent or person. Every WP names the one spec file to read first, and everything it needs is in that file plus the contracts it depends on.

| WP | Scope | Read | Inputs | Outputs | Depends on | Hours T0 / T1 | Definition of done |
|---|---|---|---|---|---|---|---|
| **WP-5** | Scaffolding and cross-cutting | [05](resilience-security-and-observability.md) | none | solution, 4 `src` projects and 2 test projects (unit and integration, and end-to-end), `Directory.Build.props`, `.editorconfig`, logging setup, options classes with startup validation, `InternalsVisibleTo` | none (**do first**) | 0.5 / 0 | `dotnet build` is clean with 0 warnings; the options-validation unit tests for the H-14 cases pass (H-14 itself is the HTTP test in WP-4) |
| **WP-1** | Domain | [01](domain-state-and-rules.md) | the A-* and INV-* rules | value objects, `OfferingState`, `CourseOffering`, outcomes, `DomainInvariantException` | WP-5 | 0.75 / 0 | D-1 to D-5 pass; the invariant checker passes after every operation |
| **WP-2** | Application | [02](seat-workflow-and-ports.md) | WP-1 types; the port and result definitions | `IEnrollmentService`, `EnrollmentService`, ports, results, `[LoggerMessage]` definitions; Tier 1: conflict retry loop | WP-1 | 1.25 / 0.5 | B-1 to B-33 pass (Tier 1: F-1 to F-5, F-8, C-1 to C-8) |
| **WP-3** | Infrastructure | [03](in-memory-storage-and-resilience.md) | the two port interfaces | `InMemoryOfferingRepository` (CAS), `InMemoryLearnerDirectory`, `AddInMemoryInfrastructure()` | the port interfaces from WP-2 | 0.25 / 0 | repository and directory tests pass; Tier 1: F-6, F-7 |
| **WP-4** | API | [04](http-contract.md) | the `IEnrollmentService` contract (a stub is enough) | endpoints, mapping, bodies, global handler, pipeline, `/health`; Tier 1: rate limit, body limit | the contract only | 1.25 / 0.5 | H-1 to H-15 pass; Tier 1: H-16 to H-20 |
| **WP-6** | Tests (tests first, in parallel) | [06](verification-strategy.md) | the contract of each module | focused behavior tests and the `WebApplicationFactory` host; further matrix cases are optional hardening | the contracts | 0.5 / 0.85 | Current focused suite passes; report unimplemented matrix cases as planned, not complete |
| **WP-7** | AI process and record (continuous) | [07](ai-assisted-development-process.md) | every AI interaction | `ENGINEERING_AI_RECORD.md`, `project-records/evidence/` | none (runs alongside all others) | 0.5 / 0.15 | every AI-assisted change has a prompt, a disposition and verification evidence |
| **WP-8** | Delivery docs | this file | the finished system | `SYSTEM_DESIGN.md`, `RUNBOOK.md`, `SeatAllocationRequests.http`, limitations summary, rubric self-assessment | WP-1 to WP-7 | 0.75 / 0 | §7 checklist ticked |
| | | | | | **Total** | **5.75 / 2.0** | |

Tier 1 hours: conflict retry and fault tests 0.5 (WP-2), rate limit and body limit with tests 0.5 (WP-4), concurrency tests 0.25, model-based and stress tests 0.5, architecture tests 0.1 (both assigned to WP-6, which is 0.85 in Tier 1), review re-run 0.15 (WP-7). Tier 2 (about 2 h) and Tier 3 (about 2 to 3 h) are added to the WP that owns each item as it is built.

**Dependency order**

```
WP-5 ─▶ WP-1 ─▶ WP-2 ─┬─▶ WP-3 ─┐
          │            └─▶ WP-4 ─┼─▶ WP-8
          └──────────▶ WP-6 ─────┘
WP-7 runs continuously alongside everything
```

- **Sequential:** WP-5 first. Then WP-1.
- **Parallel:** once the contracts exist (the ports, results and `IEnrollmentService`, about 0.15 h at the start of WP-2), WP-2, WP-3, WP-4 and WP-6 can run at the same time, because each codes against a contract or a stub.
- **Last:** WP-8.

**Time log (fill in as work proceeds; the suggested timebox is 7 to 8 hours)**

| Phase | Planned h | Actual h | Notes |
|---|---|---|---|
| Spec and reviews (done before the build) | 0 (not in the estimate) | | |
| WP-5 scaffolding | 0.5 | | |
| WP-1 domain | 0.75 | | |
| WP-2 application | 1.25 | | |
| WP-3 infrastructure | 0.25 | | |
| WP-4 API | 1.25 | | |
| WP-6 test infrastructure | 0.5 | | |
| WP-7 AI record | 0.5 | | |
| WP-8 docs | 0.75 | | |
| **Tier 0 total** | **5.75** | | |
| Tier 1 | 2.0 | | |
| Tier 2 | about 2.0 | | |
| Tier 3 | about 2.5 | | |
| **Total planned (all tiers)** | **about 12.25** (range 11.75 to 12.75) | | |

> **Actual hours: not recorded, and not required** (candidate decision). No timer was run during the build, so the Actual column is intentionally blank.

---

## 3. Project layout

```
Charles/
├── REQUIREMENTS_SPECIFICATION.md                         # index and traceability
├── requirements/                          # 01 to 09 working specs
├── ASSESSMENT_REQUIREMENTS.md                # requirements (transcribed from the PDF)
├── ENGINEERING_AI_RECORD.md                # prompts, responses, accept/edit/reject, verification (AC-7)
├── SYSTEM_DESIGN.md # the concise design specification deliverable (written last)
├── RUNBOOK.md                       # setup, run, test, API examples, limitations summary (<= 10 bullets)
├── SeatAllocationRequests.http                   # demo requests
├── project-records/
│   ├── evidence/                   # build, test, coverage and vulnerability outputs; mutation checks
│   └── self-assessment.md          # rubric self-assessment (see §5)
├── SeatAllocation.slnx
├── Directory.Build.props           # Nullable, TreatWarningsAsErrors, analyzers, net10.0
├── .editorconfig
├── source/
│   ├── SeatAllocation.Core/              # no references
│   │   ├── ValueObjects/                   #   LearnerId, CourseCode, Capacity, WaitlistLimit, Prerequisites
│   │   ├── Offerings/                      #   CourseOffering, OfferingState, outcomes
│   │   └── Exceptions/                     #   DomainInvariantException
│   ├── SeatAllocation.UseCases/         # references Domain only
│   │   ├── Enrollment/                     #   IEnrollmentService, EnrollmentService, results, snapshot
│   │   ├── Ports/                          #   IOfferingRepository, ILearnerDirectory, port exceptions
│   │   ├── Logging/                        #   EnrollmentLog ([LoggerMessage] definitions)
│   │   ├── Telemetry/                      #   OfferingMetrics                         (Tier 3)
│   │   └── DependencyInjection.cs          #   AddApplication()
│   ├── SeatAllocation.Storage/      # references Application + Domain
│   │   ├── InMemoryOfferingRepository.cs
│   │   ├── InMemoryLearnerDirectory.cs
│   │   ├── Resilience/                     #   ResilientLearnerDirectory, options, log (Tier 2)
│   │   └── DependencyInjection.cs          #   AddInMemoryInfrastructure()
│   └── SeatAllocation.WebApi/                 # composition root
│       ├── Endpoints/                      #   EnrollmentEndpoints (routes + DTO mapping)
│       ├── ExceptionHandling/              #   GlobalExceptionHandler, problem-details mapping
│       ├── Correlation/                    #   correlation-ID middleware
│       ├── Protection/                     #   rate limiter, body limit (Tier 1); request timeout (Tier 2); security headers (Tier 3)
│       ├── Health/                         #   /health (Tier 0); /health/live and /health/ready (Tier 3)
│       ├── Configuration/                  #   options classes + startup validation
│       ├── Program.cs                      #   composes modules only
│       └── appsettings.json / appsettings.Development.json
└── verification/
    ├── SeatAllocation.Tests/               # Domain/, Application/, Concurrency/, Stress/, Fault/, Resilience/, Configuration/, Api/, Architecture/, TestSupport/
    └── SeatAllocation.NetworkTests/           # starts the built API as a separate process and calls it over a real port
```

`Directory.Packages.props` (central package management) is Tier 3. There is no `global.json` ([05](resilience-security-and-observability.md) NFR-19).

---

## 4. Commands and environment

**Requirements:** .NET SDK **10 or newer**; the projects target **`net10.0`** (the LTS release). On the authoring machine the SDK is 11.0.100 and the installed runtimes are 10.0.15 and 11.0.0, so the `net10.0` target builds and runs.

```
dotnet build
dotnet test
dotnet test --filter "Category=Stress"           # stress and soak group
dotnet run --project source/SeatAllocation.WebApi     # starts the API in Development (seed learners loaded)
```

Larger stress sizes: set `STRESS_SCALE` first (PowerShell: `$env:STRESS_SCALE = 5`; bash: `STRESS_SCALE=5 dotnet test --filter "Category=Stress"`). The default is 1.

**Demo path.** `appsettings.Development.json` seeds a few learners (some with the prerequisite, some without) and a small capacity. `SeatAllocationRequests.http` (for the VS Code REST client or any HTTP tool) contains, in order:

| Request | Shows |
|---|---|
| `POST /api/v1/enrollments` for an eligible learner, repeated until the course is full | 201 `enrolled`, then 202 `waitlisted` with a position |
| `POST` for a learner without the prerequisite | 422 `not_eligible` with `missingPrerequisites` |
| `POST` for the same learner twice | 409 `already_enrolled` / `already_waitlisted` |
| `DELETE /api/v1/enrollments/{id}` for an enrolled learner | 200 `dropped` with `promotedLearnerId` |
| `DELETE` for the same learner again | 404 `not_registered` |
| `DELETE` for a waitlisted learner | 200 `removed_from_waitlist` |
| `GET /api/v1/enrollments` | the snapshot: enrolled, FIFO waitlist, `version` |
| `POST` with an invalid ID such as `a/b` | 400 `validation_failed` with `errors.learnerId` |

---

## 5. Deliverables map

| Assessment deliverable | Where it lives |
|---|---|
| Runnable code and focused automated tests | `source/`, `verification/` |
| Design specification (service boundary, data and API design, invariants, promotion rule, concurrency and persistence approach, assumptions and tradeoffs; proportionate) | **`SYSTEM_DESIGN.md`**: the concise deliverable, about 2 pages, written last from the specs. `requirements/` are the working development specs it summarizes. |
| AI prompt and use record, with verification evidence | `ENGINEERING_AI_RECORD.md` and `project-records/evidence/` ([07](ai-assisted-development-process.md)) |
| Brief setup and run instructions, including test commands | `RUNBOOK.md` |
| Concise summary of limitations and follow-up risks | `RUNBOOK.md` (at most 10 bullets), backed by the register in §6 |
| Assumptions (prerequisite and waitlist policy) | `SYSTEM_DESIGN.md` and [domain-state-and-rules.md](domain-state-and-rules.md) A-1 to A-12 |

**Facts to state in the RUNBOOK and SYSTEM_DESIGN.md**
- **No starter project was supplied** (the working folder contained only the assessment PDF). The **minimal service fallback** with an in-memory store is therefore used, and the clause "preserve the starter's transaction or locking pattern" is **not applicable**.
- **The rubric file `Course-Registration-Rubric-Score.md`, named in the assessment, was not supplied.** The candidate must provide it. Until then, `project-records/ACCEPTANCE_REVIEW.md` self-assesses against the seven acceptance criteria and records that the rubric file was unavailable.

---

## 6. Limitations register

This is the full register. The README summary lists at most **10 bullets** drawn from it.

| ID | Limitation |
|---|---|
| **L-1** | A learner whose eligibility is regained while a seat is already open is not promoted until a later drop, and a newcomer may take that open seat first. The known fix (a settle step that promotes eligible waiters before an enroll) is not built. The same gap appears when several seats open while every waiter has become ineligible since joining (only eligible learners can join, so their data must have changed): one drop promotes at most one learner (A-9), so a seat can stay open while an eligible waiter sits in the queue, and that waiter's own enroll request gets `already_waitlisted`. Pinned by test B-12b. |
| **L-2** | In-memory state is lost on restart. There is no audit trail or history, so logs are the only record, and "never registered" and "already dropped" are indistinguishable. |
| **L-3** | Waitlist slots are bounded and shared. Retained learners (skipped, or missing from the directory) hold slots until they drop, and one caller could fill the waitlist. Rate limiting reduces this but does not remove it. |
| **L-4** | **Closed.** Queue order was once documented as only approximately arrival order, because `SemaphoreSlim` does not document strict first-in, first-out release. The write gate is now `FifoGate`, a first-come-first-served lock (ADR-20), so the waitlist is strictly first-in, first-out in the order requests reach the gate (tests C-9 to C-15). Kept in the register so the history is visible. "Arrival" still means the order the server sees requests; two requests that race within microseconds have no meaningful absolute order. |
| **L-5** | Promotion fetches eligibility for the whole waitlist in one bulk call (bounded by `MaxWaitlistSize`). Chunked prefetch is not built. |
| **L-6** | The gate is held during the directory call. With a slow or failing remote directory the worst case is roughly attempts × per-attempt timeout (about 3 s with the Tier 2 defaults), and writes queue behind it. Prefetch outside the lock, a circuit breaker and a bulkhead are not built. It also means that dropping an **enrolled** learner while others are waiting returns 503 (nothing changed, retry later) if the directory is down, because the promotion needs eligibility data; the seat is not freed until the drop succeeds. The request timeout covers one directory call (04 §7), not time spent waiting for the gate or repeated conflict retries, so a request queued behind a slow call can return 504 with the state unchanged. |
| **L-7** | The retry, CAS and resilience paths are exercised only by fault-injection test doubles, not against a real remote store. CAS protects only writers that share the same store object. |
| **L-8** | There is no authentication or authorization. Any caller can enroll or drop any learner, and `promotedLearnerId` discloses another learner's ID. |
| **L-9** | Rate limiting is per client address and per process. Callers behind a shared address share a budget, forwarded headers are not trusted, and several instances would keep separate counters. IPv6 clients are keyed by their full address, so one host with a whole /64 can use many addresses; when the tracked-client cap is full of recently active addresses, new addresses are refused (fail closed), which a caller could use to lock out others. Pruning at the cap is O(tracked clients) under one lock. Keying IPv6 by /64 and an indexed eviction queue are not built. |
| **L-10** | An over-long URL or header is rejected by the server with 414 or 431 and is not customized. |
| **L-11** | The body-size limit is enforced by `Content-Length` in the pipeline. Chunked bodies rely on the server limit, which the in-memory test server does not enforce. |
| **L-12** | **Closed.** The transitive `Microsoft.OpenApi` 2.0.0 advisory (GHSA-v5pm-xwqc-g5wc) was first accepted as a risk, then fixed by pinning 2.7.6 (ADR-15). Kept in the register so the history is visible. If a later dependency update re-introduces an advisory, `dotnet build` stays green but `dotnet list package --vulnerable --include-transitive` will show it, so run that command before release. |
| **L-13** | Spec gaps recorded by the final review (R4, AI-035) and left open: path canonicalization (trailing slash, route case against case-sensitive IDs), `+json` request media types are accepted (04 §2), duplicate or invalid seed learners, upper bounds for `Capacity` and `MaxWaitlistSize`, `learner_not_found` reveals directory membership, a 504 can follow a request that had already committed, and no `Allow` header on 405. Also left open from the spec-versus-test review (AI-037): some tests assert less than 06 describes. H-11 checks log messages for newlines but not the JSON structure, IP or User-Agent absence; H-9 does not check the empty 499 body or the log level; H-12 asserts "not 500" and no state change rather than the exact status; H-19 reaches 409 through the exception handler, not the `ConcurrentUpdate` result mapping; B-17 covers a waiter dropping but not being promoted; B-30 uses pre-cancelled tokens only; C-3 has one waiter, so a double promotion would not show; M-2 and M-5 mostly re-run the M-1 differential runner with other seeds. The service behavior they relate to is covered by other tests. |

---

## 7. Definition of done

| Tier | Done when |
|---|---|
| **Assessment scope** | Clean build; all seven acceptance criteria addressed, with focused tests for the core behavior; runnable setup and test instructions; design, assumptions, limitations, and AI-use record supplied. |
| **Optional hardening tiers** | A tier is verified only when its listed tests are present and pass. The detailed suite below is not present in the current checkout; optional items not covered by the current 8 tests remain unverified. |

**Final checklist before submission**

- [x] Current solution build and tests pass: 0 warnings, 0 errors; 5 verification tests and 3 network tests. The latest run is recorded under `project-records/evidence/`.
- [ ] Optional stress suite: not present in the current checkout; historical stress results do not verify current code.
- [ ] Reviewer-round claims: historical rounds are recorded in the AI record, but are not a fresh review of the current restored test project.
- [x] AI prompts and prior use are recorded. Current documentation-reconciliation work is recorded as AI-039; later work should get its own entry.
- [x] Setup/run instructions, design, and limitations are provided. The HTTP demo was exercised in an earlier run; it was not re-run as part of this documentation pass.
- [ ] A new redaction scan was not run during this documentation pass. Historical scan claims apply to their recorded snapshot.
- [x] Actual time was not recorded; no hours are claimed.

---

## 8. Build order (spec-driven, tests first)

1. **Confirm the spec and the tiers** with the candidate. Policy changes are made in the specs first.
2. **WP-5:** scaffold the solution, projects, props and `.editorconfig`; confirm `net10.0` and a clean empty build.
3. **WP-6 then WP-1:** write D-1 to D-5 and the invariant checker first (red), then implement the domain until they pass (green).
4. **Contracts:** commit the ports, results and `IEnrollmentService` (about 0.15 h). From here WP-2, WP-3, WP-4 and WP-6 can proceed in parallel.
5. **WP-2 and WP-3:** write B-1 to B-33 first (red), then implement `EnrollmentService`, the in-memory adapters and the logging definitions (green).
6. **WP-4:** write H-1 to H-15 first, then implement the endpoints, mapping, global handler and pipeline.
7. **Tier 0 gate:** run the Tier 0 definition of done. This is a valid stopping point.
8. **Tier 1:** write C-, M-, F-, X- and H-16 to H-20 first, then add the conflict retry loop, rate limit and body limit. Re-run the reviewer subagents on the real code.
9. **Tier 2, then Tier 3**, after Tier 1 is green. Each is independent of the other.
10. **WP-7 throughout, WP-8 last:** keep the AI record current as you go, then write `SYSTEM_DESIGN.md`, `RUNBOOK.md`, `SeatAllocationRequests.http` and `project-records/ACCEPTANCE_REVIEW.md`, and tick the final checklist.
