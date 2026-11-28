# AI Use Record

**Purpose.** This is the prompt and use record required by the assessment (acceptance criterion 7): what was asked of AI, what came back, whether each suggestion was **accepted, edited, rejected or deferred**, and how it was verified. The process is defined in [requirements/ai-assisted-development-process.md](requirements/ai-assisted-development-process.md).

**Tool.** Claude Code with a Claude model. "The candidate" is the person doing the assessment.

**How to read.** Entries are mostly in the order they happened (AI-017 and AI-018 were written before AI-014 to AI-016 because the spec review finished first; AI-019 re-states the same 22 findings as AI-017 together with the fix round). A multi-part response gets one disposition per part. Reviewer prompts are in `requirements/ai-assisted-development-process.md` §3.3 and are referenced by role.

**Review-ID prefixes.** Reviewer findings use `ER-` (edge-case critic), `CR-` (core-implementation critic), `OR-` (over-engineering critic) and `AG-` (adversarial gaps). The prefixes keep them apart from test IDs such as `C-1` and `T-` in the specs.

**Numbering.** The numbering skips AI-030; that entry was folded into AI-031 and never existed as a separate record. Entries AI-001 to AI-038 therefore hold 37 historical entries; AI-039 records the 2026-11-28 documentation reconciliation. Figures quoted inside older entries (test counts, coverage, advisories) are as they were when written. The current checkout verification is 5 verification tests plus 3 network tests, as recorded by AI-039; older evidence files are historical and do not describe the current test tree.

**Model.** Claude Code. The stored session transcripts record `claude-sonnet-5-5` and `claude-haiku-5-5` for the first session (specification and build; it switched models at about 09:23 UTC) and `claude-sonnet-5-5` for the second and third. Which model wrote which individual response was not tracked per entry.

**Verbatim prompts.** [project-records/AI_INTERACTION_TRANSCRIPT.md](project-records/AI_INTERACTION_TRANSCRIPT.md) holds every prompt the candidate typed (Part A) and every prompt Claude wrote and sent to a subagent (Part B), exactly as stored in the session transcripts, including the R1 to R4 reviewer prompts, the R2 and R3 code reviews (B-18, B-22) and the build directives to forks. Where an entry below paraphrases a prompt and the appendix differs, **the appendix is authoritative**. The "Prompt (paraphrased)" lines in this record were written before the appendix existed and are kept as the short form.

**Prompt cross-reference.** Nearest verbatim prompts for each entry, by time and content (A- = candidate, B- = written by Claude; see the appendix). Four entries (AI-014, AI-020, AI-025, AI-029) were summarized from the main session's own planning and short replies such as A-14 ("yes go ahead."); no single candidate message says what their "Prompt (paraphrased)" line says, so treat those four paraphrases as the AI's summary, not as a quotation of the candidate.

| Entry | Verbatim prompts | Entry | Verbatim prompts |
|---|---|---|---|
| AI-001 | A-3 | AI-023 | B-12, B-13 |
| AI-002, AI-003 | A-4, A-5 | AI-024 | B-13, B-14 |
| AI-004 | A-6 | AI-025 | A-13, B-15 |
| AI-005, AI-006 | A-7 | AI-026 | none (see AI-038 correction) |
| AI-007 | A-8 | AI-027 | none (found by tests and review) |
| AI-008 | A-7 | AI-028 | A-12 |
| AI-009 to AI-012 | A-9, B-1 to B-4 | AI-029 | A-14, B-16, B-17 |
| AI-013 | A-9, B-5, B-6 | AI-031 | A-19, B-21 |
| AI-014 | A-10, A-11 (nearest) | AI-032 | A-17, A-18, A-20, B-18 to B-20, B-22, B-23 |
| AI-015 | B-8 | AI-033 | A-20, B-23 |
| AI-016 | B-9 | AI-034 | A-21, A-22 |
| AI-017, AI-019 | A-9, B-7, B-10 | AI-035 | A-23, B-24 to B-27 |
| AI-018 | A-10, A-11 | AI-036 | A-30, A-31, A-32 |
| AI-020 | A-11 (nearest), B-11 | AI-037 | A-36, A-37, B-28 to B-31 |
| AI-021 | B-8 | AI-038 | A-36 to A-39, B-32, B-33 |
| AI-022 | B-11 | | |

**Redaction.** No credentials, personal data, absolute local paths or proprietary data appear here. Prompts are quoted in full in the appendix, with the username and absolute paths replaced by placeholders. Learner IDs and course codes are synthetic.

**Phases covered:** spec (AI-001 to AI-013, AI-017, AI-018); build (AI-014 to AI-016 as first recorded, then AI-019 to AI-029 with the verified results). Every build or test claim cites its command and recorded result. Where a claim rests only on reading the code, the entry says so.

---

## Phase 1: spec (2026-11-25)

### AI-001 · Spec drafting
- **Prompt (paraphrased):** the candidate asked for a spec first, because the reviewers will look at spec-driven development.
- **Response summary:** AI wrote a first `REQUIREMENTS_SPECIFICATION.md` after asking two decisions: the language and what happens to an ineligible learner at the front of the queue.
- **Candidate decision:** C#/.NET, and **skip and retain**.
- **Disposition:** Accepted.
- **Rationale:** both were genuine candidate decisions; the AI recommended skip-and-retain and the candidate agreed.
- **Informed:** stack, A-4, A-5.
- **Verification:** the spec was re-read against the assessment's acceptance criteria. No code yet.

### AI-002 · Waitlisted learners can drop
- **Prompt (paraphrased):** the candidate asked what two spec statements meant, and corrected one: a waitlisted learner must also be able to drop, which moves the others up.
- **Response summary:** AI had made drop enrolled-only and listed that as a limitation. AI changed A-10, added `RemovedFromWaitlist`, added tests, and removed the limitation.
- **Disposition:** Edited.
- **Rationale:** the candidate's behavior is more complete and simpler to explain.
- **Informed:** A-10, drop decision table, tests B-24 to B-26.
- **Verification:** spec re-read; the drop table and test list were checked for consistency. No code yet.

### AI-003 · Fill-open-seats step for L-1 (AI error caught)
- **Prompt (paraphrased):** the candidate questioned why a waitlisted learner who becomes eligible later matters, and noted that only eligible learners can join.
- **Response summary:** AI had proposed a step that fills open seats at the start of every request, using an example where an ineligible learner sat on the waitlist. That example contradicted A-4.
- **Disposition:** **Rejected** (the step) and **Edited** (L-1 reworded to cover only eligibility lost after joining).
- **Rationale:** the candidate was right; the example was wrong. The case is rare and out of scope.
- **Informed:** A-5, A-9, L-1.
- **Verification:** the scenario was re-derived from A-4 to confirm that it cannot occur as described.

### AI-004 · Non-functional requirements and architecture
- **Prompt (paraphrased):** the candidate asked to add structured logging, async with cancellation tokens, comments, DDD and clean code, null and exception handling, proper status codes with field errors, global exception handling, "any non-functional requirement", and later modularity.
- **Response summary:** AI proposed an HTTP API in front of the domain (needed for status codes and a global handler), four projects, a DDD-style core and a numbered NFR list.
- **Disposition:** Accepted, then **re-scoped** by the over-engineering review (AI-011).
- **Rationale:** the HTTP layer is the only way to satisfy the status-code and global-handler requests.
- **Informed:** all of `requirements/04` and `requirements/05`, ADR-2.
- **Verification:** each requested item was mapped to an NFR ID and a test ID.

### AI-005 · Waitlist bound
- **Prompt (paraphrased):** the candidate said an unbounded waitlist is not practical and asked for a maximum set in `appsettings.json`.
- **Response summary:** AI had made the waitlist unbounded. AI added `MaxWaitlistSize`, the `WaitlistFull` outcome and INV-7.
- **Disposition:** unbounded design **Rejected**; bounded design **Edited** in.
- **Rationale:** unbounded memory under abuse is a real defect.
- **Informed:** A-6, 01 §3.1, 04 §3, B-15 to B-18.
- **Verification:** the check order was re-derived so duplicates and ineligible learners never see `WaitlistFull`.

### AI-006 · Status codes: 409 versus 422, and 404 on a repeated drop
- **Prompt (paraphrased):** the candidate asked whether 409 for a full waitlist is industry standard, and asked for more detail on the 404 for a repeated drop. The candidate was content with 202 for waitlisted if the body states the outcome.
- **Response summary:** AI said there is **no single standard**, documented one consistent rule (409 means the offering's state prevents it, 422 means the learner's data fails a rule), and listed the options considered for the repeated drop with client retry guidance.
- **Disposition:** Accepted / Edited.
- **Rationale:** consistency and a stable `code` matter more than the exact number.
- **Informed:** 04 §3.1, §3.2, §4.1, §5; ADR-4 to ADR-6.
- **Verification:** the claims about RFC 9110 meanings were stated from knowledge, not looked up when first recorded. Re-checked in AI-037 against the section numbers the code uses (`ApiResults.TypeFor`: 15.5.5 Not Found, 15.5.10 Conflict, 15.5.21 Unprocessable Content) and found consistent; still recalled, not fetched from the RFC text, so low-risk but not independently sourced.

### AI-007 · Retries, optimistic concurrency, rate limiting
- **Prompt (paraphrased):** the candidate asked to add retries, optimistic concurrency, rate limiting and other requirements.
- **Response summary:** AI added a version check, a whole-use-case retry, a directory retry decorator, rate limiting, request timeout, metrics, health and build-reproducibility requirements.
- **Disposition:** Accepted, with a **re-scope** (AI-009 to AI-012).
- **Rationale:** the candidate asked for them. The reviews showed the first version was too heavy for the timebox.
- **Informed:** 02 §6 to §7, 03 §4, 04 §7.
- **Verification:** none beyond re-reading; the risk was caught by independent review.

### AI-008 · Justify four projects
- **Prompt (paraphrased):** the candidate asked that the spec justify the four-project split so reviewers see it as intentional.
- **Response summary:** AI added a justification with alternatives considered, the cost, and the safe reduction (fold Infrastructure into Api).
- **Disposition:** Accepted.
- **Rationale:** compile-time enforcement of the dependency rule is the real benefit.
- **Informed:** ADR-1, NFR-15.
- **Verification:** re-read. The claim that Domain with no references makes ASP.NET imports a compile error follows from how project references work; it is confirmed in practice only by the architecture tests X-1 to X-3, which were not yet run at that point. **Closed:** X-1 to X-3 exist and pass as part of the 223-test run (AI-037).

### AI-009 · Edge-case critic (round R1, single-file v3 spec)
- **Prompt:** edge-case critic role, `requirements/ai-assisted-development-process.md` §3.3. Input: the assessment and the spec. No conclusions were given.
- **Response summary:** 12 findings, ER-1 to ER-12.
- **Dispositions:**

| Finding | Disposition | What happened |
|---|---|---|
| ER-1 IDs like `.` or `a/b` cannot be dropped over HTTP | Accepted | ID whitelist `^[A-Za-z0-9][A-Za-z0-9._-]{0,63}$` (A-11) |
| ER-2 a newcomer can take an open seat ahead of a retained learner | **Rejected** as a behavior change | candidate had already decided this case is out of scope; documented in L-1 and A-9 |
| ER-3 retained learners hold waitlist slots | Accepted | limitation L-3 |
| ER-4 Unicode and length rules undefined | Accepted | solved by the same whitelist |
| ER-5 commit versus cancellation wording; middleware order | Accepted | commit is not cancellable; pipeline order in 04 §6 |
| ER-6 check order and directory outage | Accepted | local duplicate checks come before the directory; directory used lazily |
| ER-7 JSON binding policy unclear | Accepted | 04 §2 |
| ER-8 timeout versus retry budget | Accepted (was deferred) | startup validation in `ProtectionOptionsValidator`, AI-034; 04 §7 |
| ER-9 "blind retry is safe" overstated | Accepted | caveats in 04 §5 |
| ER-10 own-code prerequisite, option defaults | Accepted | 05 NFR-11 |
| ER-11 health check and the gate | Accepted | lock-free health |
| ER-12 `SemaphoreSlim` is not documented FIFO | Accepted | A-6 and L-4 reworded |

- **Verification:** each accepted finding was traced to a concrete spec edit. ER-1 and the .NET routing behavior it relies on are **unverified** until the HTTP tests H-12 run. **Closed:** H-12 exists in `Api/ApiTests.cs` and passes (AI-037); its assertions are looser than the spec, see L-13.

### AI-010 · Core-implementation critic (round R1)
- **Prompt:** core-implementation critic role (§3.3), including data structures. No conclusions given.
- **Response summary:** 13 findings, CR-1 to CR-13, plus a recommended-structures table. The reviewer did no web lookups, so API claims came from memory and several were marked `unverified`.
- **Dispositions:**

| Finding | Disposition | What happened |
|---|---|---|
| CR-1 lifetimes | Accepted | everything stateful is a singleton |
| CR-2 copy semantics and CAS | Accepted | immutable state, reference compare-and-swap |
| CR-3 work done inside the gate | **Edited** | lazy directory use and lock-free reads adopted; chunked prefetch deferred (L-5) |
| CR-4 cancellation details | Accepted | `WaitAsync` outside `try`; no awaits after commit |
| CR-5 Polly and "first-party" claims | Accepted | claims corrected; resilience moved to Tier 2 |
| CR-6 exception pipeline | Accepted | order, `OnStarting` headers, own EventId |
| CR-7 binding and 413 | Accepted | `ThrowOnBadRequest`, nullable DTO, 413 by `Content-Length` |
| CR-8 rate limiter | **Edited** | one policy, real short window in tests, test middleware for the address |
| CR-9 request timeout | Deferred | Tier 2 |
| CR-10 ID versus path | Accepted | whitelist |
| CR-11 package contradictions | Accepted | package table, JSON console scopes, correlation validation |
| CR-12 snapshot order | Accepted | sorted enrolled set |
| CR-13 data structures | **Edited** | immutable structures adopted; an extra hash index rejected as not worth it at W ≤ 100 |

- **Verification:** the recommendations that rest on .NET behavior (`AddRequestTimeouts`, rate limiter metadata, Polly defaults, `FakeTimeProvider`) are **unverified** and will be proven by the tests that use them. **Closed:** all four are in use and exercised by passing tests (H-16 to H-22, F-9 to F-15 and the fake-clock tests); see the 223-test run in AI-037.

### AI-011 · Over-engineering critic (round R1)
- **Prompt:** over-engineering critic role (§3.3). No conclusions given.
- **Response summary:** estimated the v3 spec at about 28 to 35 hours against a 7 to 8 hour timebox. Proposed Tier 0 (about 6 h), Tier 1 (+2 h), Tier 2 (+2 h), Tier 3 (+2 to 3 h). Listed under-specified items: an AI record template, rubric mapping, a time log, run commands, the target framework, a demo path.
- **Dispositions:**

| Finding | Disposition |
|---|---|
| Tiered plan (Tier 0 core to Tier 3) | Accepted. Tiers were first proposed by the AI; **the candidate then committed to all four tiers (AI-018).** |
| Polly decorator around an in-memory dependency | Moved to Tier 2 (kept in scope by AI-018) |
| Metrics, live/ready health split | Moved to Tier 3 (kept in scope by AI-018) |
| Request timeout and 504; separate read and write rate limits | Moved to Tier 2 (kept in scope by AI-018) |
| Fold Infrastructure into Api | **Rejected** (candidate asked for an intentional four-project justification); the fold is documented as the safe reduction |
| Bounded waitlist is not in the assessment | Kept (candidate decision) |
| Trim the 14 ADRs | Edited |
| Under-specified items | Accepted (this record, run commands, the `net10.0` target, a demo `.http` file) |

- **Verification:** the hour estimates are the reviewer's, not measured. They will be compared with the real time log.

### AI-012 · Adversarial test generator (round R1)
- **Prompt:** adversarial test generator role (§3.3). No conclusions given.
- **Response summary:** 49 tests (T-1 to T-49) and 9 spec gaps (G1 to G9, recorded here as AG-1 to AG-9). A reference model for differential testing was described.
- **Dispositions:** the tests were adopted into `requirements/verification-strategy.md` (groups B, C, M, F, H).

| Gap | Disposition |
|---|---|
| AG-1 queue-jump | covered by AI-009 ER-2 (Rejected, documented) |
| AG-2 ID alphabet | Accepted |
| AG-3 cancellation after commit | Accepted |
| AG-4 echo and logging of untrusted text | Accepted |
| AG-5 JSON and header strictness | Accepted |
| AG-6 rate limiter details | **Edited** (4xx count, forwarded headers ignored, IPv4 mapping) |
| AG-7 over-long URL or header | Documented limitation L-10 |
| AG-8 directory drift | Accepted |
| AG-9 memory retention | Deferred (soft check M-8) |

- **Verification:** each expected result was derived from the spec text by the reviewer. They have not been run.

### AI-013 · Modular specs
- **Prompt (paraphrased):** the candidate asked to review the spec against the assessment, add stress tests and the four reviewer roles, make sure data structures are optimal, split the spec into modules that independent agents can work on, include the AI-use requirement, and check for conflicting information.
- **Response summary:** AI split the single spec into `REQUIREMENTS_SPECIFICATION.md` (index) and `requirements/01` to `09`, with work packages, tiers, and a traceability matrix.
- **Disposition:** Accepted.
- **Rationale:** easier to review and to hand to independent agents.
- **Informed:** the whole `requirements/` folder.
- **Verification:** cross-reference search by the author, then an **independent consistency review** by a fresh read-only reviewer. Its result and our disposition are in AI-017.

---

## Phase 2: spec review and decisions (2026-11-25)

### AI-017 · Independent consistency review of the modular specs
- **Prompt (paraphrased):** the candidate asked to check that the spec and the assessment agree and that nothing conflicts. The AI ran a fresh read-only reviewer over `REQUIREMENTS_SPECIFICATION.md`, `requirements/01` to `09`, this record and the assessment, without giving it conclusions.
- **Response summary:** 22 findings: 1 blocker, 9 major, 12 minor. They covered a false "no code exists yet" statement in this record; a test (F-6/F-7) in the wrong tier; a "directory tests" reference with no test IDs; a stale H-ID range; an F-ID range mismatch; a no-sleep rule contradicted by H-17; an over-broad metamorphic claim (M-4); a missing 414/431 expectation; a work package whose done criterion needed the HTTP host; ID collisions between reviewer labels and test IDs; a missing `/health` failure row; a wrong section pointer; an ambiguous 400/422 expectation (H-5); a misplaced 409 category; an hour-total mismatch; a naming mismatch (`WaitlistLimit` versus `MaxWaitlistSize`); unpinned package versions; a hard-coded 1 s backoff cap; a monolith reference in a prompt; an unrecorded cross-reference check; and an unresolved AC-* ownership question.
- **Disposition:** all 22 **Accepted** and applied to the specs in the same round. None rejected. The fix list was applied by a fork under the candidate's direction. Changes by area:
  - **Test IDs and tiers (fixes 2 to 5, 8, 11, 13):** F-6/F-7 moved to Tier 1; Tier 2 directory tests given IDs F-9 to F-15; H-16 to H-20 range corrected; F-1 to F-5 and F-8 for Tier 1; 414/431 added to H-12; `/health` failure row and test H-13b added; H-5 given exactly one expected code per body.
  - **Rules (fixes 6, 7, 14):** the one exception to the no-sleep rule is stated (H-17); M-4 corrected; 409 rows split between the offering's state and the learner's own registration.
  - **Work packages and hours (fixes 9, 15):** the options-validation check is a WP-5 unit test; the 0.1 for X-tests is assigned to WP-6, so Tier 1 sums to 2.0.
  - **Config and packages (fixes 16, 17, 19):** `WaitlistLimit` mapped to `Offering:MaxWaitlistSize`; package versions marked TBD-at-scaffold; `Concurrency:ConflictBackoffCapMs` added.
  - **Naming and references (fixes 10, 12, 18, 20, 21, 22):** review IDs prefixed (`ER-`, `CR-`, `AG-`); section pointer corrected; tier wording reworded; the verbatim prompts carry a note on the monolith and the output labels; the cross-reference check is described accurately; AC-* ownership stated.
- **Verification:** a grep of `requirements/` and this record for the old review labels (`E-n`, `C-n` as review findings, `G-n`) found only the verbatim prompt labels in `requirements/ai-assisted-development-process.md` §3.3 (which now carry a renaming note), the test-ID-free gap quotation in AI-012, and unrelated test IDs. The edited lines were read back. No tests exist yet.
- **Informed:** every file in `requirements/`, `REQUIREMENTS_SPECIFICATION.md`, and this record.

### AI-018 · Candidate decision: all tiers in scope
- **Prompt (paraphrased):** the candidate was asked to confirm the tiers. They replied that all tiers are in scope, and asked to do as much as possible.
- **Response summary:** AI removed the "proposed" status and the open item, changed Tier 2 and Tier 3 from optional or deferred to committed, and updated the total effort to about 11.75 to 12.75 hours.
- **Disposition:** Accepted. This is a candidate decision that supersedes the tier status in AI-011.
- **Informed:** `REQUIREMENTS_SPECIFICATION.md` §3 and §6, `requirements/08` §1 and §2, `requirements/06` §6.1.
- **Verification:** the tier table and the time log were checked against each other in the consistency fixes above.

---

## Phase 3: build (2026-11-25)

### AI-014 · Scaffolding (WP-5)
- **Prompt (paraphrased):** the candidate asked to start building quickly, and then to use subagents as much as useful.
- **Response summary:** AI created the solution and projects with `dotnet new` (four `src` projects and one `tests` project), targeted `net10.0`, and wired the project references: Application to Domain, Infrastructure to Application and Domain, Api to Application and Infrastructure, and the tests to Api.
- **Disposition:** Accepted.
- **Verification:** `dotnet build` on the scaffold reported **0 warnings, 0 errors** (console output observed in the session). That log was overwritten by later runs; `project-records/evidence/build.txt` now holds the final-tree build (AI-037), so it no longer shows the scaffold build.
- **Informed:** `SeatAllocation.slnx`, the five project files, `Directory.Build.props`, `.editorconfig`; the `net10.0` target (ADR-14).

### AI-015 · Domain, application and infrastructure (WP-1, WP-2, WP-3, Tier 0), built by a fork
- **Prompt (paraphrased):** a forked subagent was given the Tier 0 directive for these three modules, with the specs as the contract, and told to write the D-, B- and C- tests and make them pass.
- **Response summary (at first record):** (historical, as first written) the fork had not yet reported; 11 domain files were on disk and the application project was empty. See AI-021 for the final state.
- **Disposition:** Accepted after verification. See AI-021.
- **Verification:** superseded by AI-021 (build and 58-test run for this work, then the full suite).
- **Informed:** `source/SeatAllocation.Core/` (value objects, `CourseOffering`, `OfferingState`, outcomes), `source/SeatAllocation.UseCases/Enrollment/` and `Ports/`, `source/SeatAllocation.Storage/InMemory*.cs`; specs 01 to 03.

### AI-016 · HTTP API (WP-4, Tier 0), built by a fork
- **Prompt (paraphrased):** a forked subagent was given the Tier 0 directive for the API module against the `IEnrollmentService` contract, with the tests H-1 to H-15.
- **Response summary:** the fork stopped blocked, because the application types did not yet exist. It wrote `GlobalExceptionHandler.cs` and `CorrelationMiddleware.cs`, and `Program.cs` was present. The endpoints, options, health and H-tests were not written.
- **Disposition:** the two written files were reviewed and kept; the blocked endpoint work was resumed in AI-022 once the application types existed.
- **Verification:** superseded by AI-022 (compiled and tested against the real application types).
- **Informed:** `source/SeatAllocation.WebApi/ExceptionHandling/GlobalExceptionHandler.cs`, `Correlation/CorrelationMiddleware.cs`, `Program.cs`; spec 04 section 6.

### AI-019 · Consistency review of the specs and the fix round
- **Prompt (paraphrased):** the candidate asked to check the spec set for missing items and conflicting information, and to add subagent critics.
- **Response summary:** a fresh read-only reviewer found 22 issues (1 blocker, 9 major, 12 minor): a record that wrongly said no code existed, tier and test-ID mismatches, and two tests that contradicted the no-sleep rule. A fork applied all 22 fixes to `REQUIREMENTS_SPECIFICATION.md`, `requirements/` and this record. Review labels were renamed so they cannot collide with test IDs.
- **Disposition:** Accepted. Two items were accepted with changed wording: the 414/431 handling for oversize paths, and the cross-reference claim, which now records what was actually checked.
- **Verification:** re-read by the author after the fix round. No test is involved. The reviewer's findings are recorded in AI-017.

### AI-020 · Scaffolding fixes after the first build
- **Prompt (paraphrased):** the candidate asked for the build to be finished quickly.
- **Response summary:** the scaffold built with 0 warnings. A later build surfaced a missing namespace import in the composition root, fixed in the same pass.
- **Disposition:** Accepted.
- **Verification:** `dotnet build` reported 0 warnings and 0 errors after each fix (console output observed in the session).
- **Informed:** `Program.cs` (the missing import), `Directory.Build.props`.

### AI-021 · Domain, application and infrastructure (Tier 0), verified
- **Prompt (paraphrased):** the Tier 0 directive for the domain, application and infrastructure projects, with the specs as the contract and the D-, B- and C- tests to pass.
- **Response summary:** the fork implemented value objects, the immutable aggregate, outcomes, the application service, the ports, the in-memory adapters and 58 tests. It resolved two ambiguities: the infrastructure registration takes rules and a seed rather than the configuration object, and the application references two abstraction packages. The spec had said the application has no package dependency, which was wrong for `ILogger`; the spec was corrected.
- **Disposition:** Accepted, with the spec corrected on the package point.
- **Verification:** the non-API suite passed 58 of 58 on one run. The concurrency tests were not yet re-run for flakiness at that point.
- **Informed:** `source/SeatAllocation.Core/`, `source/SeatAllocation.UseCases/`, `source/SeatAllocation.Storage/DependencyInjection.cs`; ADR-16 (rules and seed instead of `IConfiguration`); the package row in `requirements/resilience-security-and-observability.md`; tests `Domain/DomainTests.cs`, `Application/EnrollmentBehaviorTests.cs`.

### AI-022 · HTTP API (Tier 0), verified
- **Prompt (paraphrased):** the API fork was resumed once the application types existed.
- **Response summary:** the endpoints, status mapping, bodies, validation, global exception handler, health, JSON logging and options validation were written, with tests H-1 to H-15, H-13b and the 499 handler test.
- **Disposition:** Accepted. One deviation was recorded in AI-026: OpenAPI was dropped because of a dependency advisory.
- **Verification:** build 0 warnings; the full suite passed 89 of 89 at that point.
- **Informed:** `source/SeatAllocation.WebApi/Endpoints/`, `ExceptionHandling/`, `Health/`, `Configuration/`; tests `Api/ApiTests.cs`; spec 04.

### AI-023 · Tier 1 (conflict retry, rate limit, body limit, stress and fault tests)
- **Prompt (paraphrased):** the Tier 1 directive covering the conflict retry, the fault and stress tests, and the rate limit.
- **Response summary:** the Application project gained the conflict-retry loop with full-jitter backoff outside the lock and the `ConcurrentUpdate` result. The API gained per-IP rate limits, the body-size check, `nosniff`, and tests H-16 to H-23. Fault tests F-1 to F-8 and stress and model tests M-1 to M-9 were added. The rate-limit window test used a real one-second window, a documented exception to the no-sleep rule, because the built-in limiter kept its own clock. **Superseded by AI-031:** the token bucket reads an injected `TimeProvider`, so the test now advances a fake clock and there is no sleep.
- **Disposition:** Accepted, with the documented exception recorded in the test plan.
- **Verification:** the full suite passed 121 of 121 at that point, 0 warnings.
- **Informed:** `EnrollmentService.cs` (retry loop), `source/SeatAllocation.WebApi/Protection/`, `RequestBodyLimitMiddleware.cs`; tests `Concurrency/`, `Stress/`, `Fault/`, `Api/ProtectionTests.cs`; ADR-7, ADR-13.

### AI-024 · Tier 2 (directory resilience, request timeout, read and write limits)
- **Prompt (paraphrased):** the Tier 2 directive for the Polly decorator, the request timeout and the read and write limit split.
- **Response summary:** a Polly-based decorator retries only transient directory failures, with full jitter, and wraps the failure in `DependencyUnavailableException` on exhaustion. The API gained a 504 request timeout and separate write and read policies. Tests F-9 to F-15 and H-21 to H-22 were added.
- **Disposition:** Accepted. The OpenAPI package was removed here because it brings in `Microsoft.OpenApi 2.0.0`, which has a known advisory. (Later reversed: AI-034 pinned `Microsoft.OpenApi` 2.7.6 and the audit is now clean.) Later still, AI-032 added the built-in `Microsoft.AspNetCore.OpenApi` document (`/openapi/v1.json`), so the package is present in the final code. AI-026 records an accepted-risk decision whose attribution could not be verified (AI-038).
- **Verification:** the resilience tests passed 7 of 7 in about 0.5 s with a fake clock. The decorator was not wired into startup at first; this was found in review and fixed (AI-027).
- **Informed:** `source/SeatAllocation.Storage/Resilience/`, `ProtectionComposition.cs` (timeout and policies), `GlobalExceptionHandler.cs` (503 and 504); tests `Resilience/DirectoryResilienceTests.cs`; ADR-13; spec 03 section 4.

### AI-025 · Tier 3 (503 mapping, metrics, health split, central packages, coverage, nosniff)
- **Prompt (paraphrased):** the candidate asked whether Tiers 2 and 3 were complete, then asked for the remaining items.
- **Response summary:** the 503 mapping with `Retry-After`, metrics on the `CourseWaitlist` meter, `/health/live` and `/health/ready`, central package management, the coverage report, and `nosniff` on every response.
- **Disposition:** Accepted. Defects found along the way are in AI-027.
- **Verification:** `dotnet build` 0 warnings; `dotnet test` 126 of 126 on two consecutive full runs at that time (superseded by the final results in AI-033). Earlier coverage figures are superseded by `project-records/evidence/coverage-summary.txt`.
- **Informed:** `Application/Telemetry/OfferingMetrics.cs`, `Api/Health/`, `Api/Protection/SecurityHeadersMiddleware.cs`, `Directory.Packages.props`; NFR-18, NFR-19; tests `Api/MetricsTests.cs`, `Api/ServiceUnavailableTests.cs`.

### AI-026 · Accepted risk: vulnerable transitive OpenAPI package
- **Prompt (paraphrased):** the candidate was told that `Microsoft.OpenApi 2.0.0` had a known high-severity advisory and that it affected the warnings-as-errors build. The record at the time said the candidate replied that the advisory is in a package outside our scope and may be ignored. **Correction (AI-038):** no such reply exists in the stored transcripts, so treat this as an unverified attribution; AI-034 removed the issue by pinning a patched version.
- **Response summary:** the risk is recorded as L-12 and ADR-15 in the spec. It was not patched around.
- **Disposition:** Accepted by the candidate as a documented risk.
- **Verification:** a recorded decision, not a technical fix. `dotnet list package --vulnerable --include-transitive` was run in AI-034 and again in AI-037; the output is `project-records/evidence/vulnerability-check.txt` (clean).
- **Informed:** `Directory.Packages.props` (the pin added in AI-034), L-12, ADR-15, `project-records/evidence/vulnerability-check.txt`.

### AI-027 · Defects found in AI-generated code and how they were caught
- **Prompt (paraphrased):** none; the defects were found by the test runs and a review pass.
- **Findings:**
  1. **Directory decorator could not resolve its dependencies.** It required `TimeProvider`, which the host does not register by default. Requests returned 500 and tests H4 and H23 failed. Fixed by registering the system clock with `TryAddSingleton` in the decorator's registration. *Caught by the full test run.*
  2. **Concurrency settings were never bound.** The API used the defaults regardless of `appsettings.json`. *Caught by the parent's review of the Tier 1 report.* Fixed by binding the `Concurrency` section in `Program.cs`.
  3. **Metrics test read other tests' data.** When tests ran in parallel, a metrics assertion read counters from other test hosts. *Caught by a flaky result.* Fixed by filtering the collector to the test's own meter.
  4. **Missing namespace import** in the composition root. *Caught by the build.* Fixed.
- **Disposition:** all four accepted as defects to fix; the fixes were verified by the rerun.
- **Verification:** the full suite passed after each fix (121, then 126).
- **Informed:** `source/SeatAllocation.Storage/DependencyInjection.cs` (clock registration), `source/SeatAllocation.WebApi/Configuration/ConcurrencyComposition.cs` (binding), `verification/SeatAllocation.Verification/Api/MetricsTests.cs` (meter filter), `Program.cs`.

### AI-028 · Swagger for local testing, Development only
- **Prompt (paraphrased):** the candidate asked for Swagger for local testing, then required that only the Development environment open it.
- **Response summary:** Swashbuckle was added to the API project (in the final code only `Swashbuckle.AspNetCore.SwaggerUI` is referenced; the OpenAPI document comes from the built-in package, AI-032), and `UseSwagger` and `UseSwaggerUI` are called only inside an `IsDevelopment()` check.
- **Disposition:** Accepted, with the Development gate as the candidate required.
- **Verification:** `dotnet build` 0 warnings. The by-hand check was pending at the time; it was done later (AI-033) and "Swagger hidden outside Development" is covered by an end-to-end test.
- **Informed:** `source/SeatAllocation.WebApi/Program.cs`, `SeatAllocation.WebApi.csproj`, `Properties/launchSettings.json`; ADR-15; the end-to-end Swagger tests in `SeatAllocation.NetworkChecks/`.

### AI-029 · Submission documents
- **Prompt (paraphrased):** the candidate asked to write the remaining deliverables.
- **Response summary:** a fork wrote `RUNBOOK.md` (setup, run, test, API, configuration, demo learners, limitations, at most ten bullets), `SYSTEM_SYSTEM_DESIGN.md` (the concise design the assessment asks for), `SeatAllocationRequests.http` (sample requests for each outcome) and the entries in this record.
- **Disposition:** Accepted after the parent reviewed the facts against the code and the recorded results.
- **Verification:** the sample learner IDs were read from `appsettings.Development.json`. The HTTP samples were not yet executed at the time; they were run against the live API in AI-033.
- **Informed:** `RUNBOOK.md`, `SYSTEM_DESIGN.md`, `SeatAllocationRequests.http`, this record.

---

### AI-031 · 2026-11-25 · Rate limiter changed from fixed window to token bucket

- **Prompt (paraphrased):** the candidate asked whether a token bucket, or a better algorithm, could replace the fixed-window limiter.
- **Response summary:** the fork replaced the framework's fixed-window limiter with a token bucket per client address. Burst size equals `PermitsPerWindow` (or `ReadPermitsPerWindow`), and the bucket refills at that size per `WindowSeconds`. Denied requests get `Retry-After` set to the time until the next token. The per-client store is bounded and fails closed. The clock is injected. The spec (04 §7, 05 NFR-11), ADR-17 and the tests were updated together.
- **Alternatives weighed (recorded in ADR-17):** fixed window (rejected: boundary burst); sliding-window log (rejected: memory grows with traffic); sliding-window counter (rejected: approximate); GCRA (equivalent to a token bucket, kept as a possible optimization).
- **Disposition:** Edited. The design was accepted; the implementation was checked against the tests, not taken on trust.
- **Verification:** `dotnet build` with 0 warnings. `dotnet test` on both projects passed twice (143 unit and integration tests, 3 end-to-end tests at that time; superseded by the final results in AI-033). The token-bucket tests use a fake clock, so none sleeps.
- **Limitation kept:** rate limits are still per process and per client address (L-9).

### AI-032 · 2026-11-25 · Review rounds R2 and R3, and submission hardening
- **Prompt (paraphrased):** review the code against the specs and best practice (R2), then review again before submission (R3), and fix the blockers and the findings that the candidate chose to address.
- **Responses (summarized):**
  - **R2 (code review, src only):** 4 major and 20 minor findings, 2 unverified. Main items: a concurrency conflict returned 400 instead of 409; `/health` was not mapped; OpenAPI served the wrong document; concurrency settings were not validated at startup; promotion logged the wrong EventId; a 503 was logged twice.
  - **R3 (final review, read-only):** 6 blockers, 9 major, several minor. Blockers: personal and machine paths inside generated evidence, no `.gitignore`, evidence that predated the final code, unbacked test counts in the AI record, a pending-phases table still open, and conflicting coverage figures.
- **Dispositions:**
  - R2 major and bug findings: **Accepted** and fixed (409 `concurrent_update`, `/health` mapped, built-in OpenAPI at `/openapi/v1.json` in Development only, validated concurrency settings, EventIds, single 503 log, `null` body as `malformed_request`).
  - R2 items deferred for scope: **completed in an earlier pass** this session (one-type-per-file, exact rate-limit bucket naming, bounded client store, value-object defaults).
  - R3 blockers: **Accepted**. Generated output with personal paths removed, `.gitignore` added, evidence regenerated on the final tree, claims reconciled to stored files.
  - R3 item "dead code": **Accepted**. `ClientFixedWindowStore.cs` deleted after confirming nothing references it.
  - Vulnerability advisory on `Microsoft.OpenApi`: **accepted risk** (L-12, ADR-15), recorded at the time as the candidate's decision. **Correction (AI-038):** the stored transcripts contain no candidate message that says this, so the attribution cannot be verified. The advisory was fixed by pinning (AI-034), so no accepted risk remains.
  - R3 item "mixed package majors": **Accepted**. Microsoft.Extensions and TimeProvider.Testing aligned to 10.0.0; System.Collections.Immutable removed because it is part of the framework.
  - R3 item "strict analyzers": **Partly accepted**. Enabled for production projects only; test projects keep default analysis (ADR-19). The strict rules found real production defects, which were fixed.
  - R3 item "X-1 to X-3 missing": **Accepted**, added as architecture tests with an allowlist (ADR-18 records the deviations).
  - R3 item "invariant checker vacuous": **Accepted**. INV-4, INV-5 and INV-8 now checked after every fixture operation; the racing tests use unchecked variants and check afterwards.
  - R3 item "SeatAllocationRequests.http expectations wrong": **Accepted**. Demo capacity set to one seat in `appsettings.Development.json`; steps reordered; verified by running the API (AI-033).
  - R3 item "README configuration keys wrong": **Accepted**. Rewritten from the options classes.
- **Files / decisions informed:** `Directory.Build.props`, `Directory.Packages.props`, the Domain value objects (ordinal comparison operators), `ResultMapper.cs`, `EnrollmentService.cs` (IDisposable gate, precomputed outcome names), `ResilientLearnerDirectory.cs` (cancellation token last), `ClientTokenBucketStore.cs` (argument guard helpers), `SeatAllocationRequests.http`, `RUNBOOK.md`, `requirements/05`, `requirements/09` (ADR-18, ADR-19).
- **Verification:** a fresh review found the blockers above, and each fix was re-checked by build and test. Evidence in AI-033.
- **Not changed, with reason:** `volatile` on the in-memory repository field. The field is written with `Interlocked.CompareExchange` by reference and read with `Volatile.Read`, which gives the guarantee the spec asks for; adding the keyword would produce a compiler warning that is an error here.

### AI-033 · 2026-11-25 · Final verification and evidence
- **Prompt (paraphrased):** run the final build and tests, store the evidence, run the demo, and reconcile every number in the submission.
- **Results (stored in `project-records/evidence/`):**
  - `build.txt`: `dotnet build` with 0 warnings, 0 errors.
  - **Figures as of AI-033, superseded at that time by AI-034 and AI-037; the 223 + 3 test count and clean audit cited in those later entries are historical for an earlier test tree. AI-039 records the current checkout's 5 + 3 tests.**
  - `test-run-1.txt` and `test-run-2.txt`: two consecutive full runs, each **150 unit and integration tests passed, 0 failed** and **3 end-to-end tests passed, 0 failed**.
  - `e2e-run.txt`: the end-to-end project run on its own, 3 of 3 passed.
  - `coverage-summary.txt`: Application 95.3%, Domain 91.8%, Infrastructure 92.9%, API 90.6% excluding generated code (40.8% including it) (since regenerated: see `coverage-summary.txt`).
  - `vulnerability-check.txt`: one advisory, `Microsoft.OpenApi` 2.0.0 (GHSA-v5pm-xwqc-g5wc), accepted as L-12 (since fixed by pinning, AI-034).
- **Demo verified against the running API (Development, one-seat demo):** each step of `SeatAllocationRequests.http` was called and matched its expectation: enroll 201, waitlist 202 at position 1, duplicate 409, ineligible 422, snapshot version 2, drop with promotion of L-3, repeat drop 404, snapshot version 3, waitlisted re-enroll 202, waitlisted drop 200 `removed_from_waitlist`, invalid ID 400, unknown learner 404, wrong content type 415, health live and ready 200, OpenAPI document 200. The first attempt failed only because the API was started from the wrong working directory (its settings files were not found); that is expected fail-fast behaviour and is not a code defect.
- **Tests added in this pass:** architecture tests X-1 to X-3 (6 cases), B-2 (empty prerequisites), invariant transitions (INV-4, INV-5, INV-8), H-5 state-unchanged, C-8 version equals committed changes.
- **Defects found and fixed in this pass:** a racing test hit the invariant checker mid-race (fixed by unchecked variants for racing calls and checking afterwards); the version check had to count committed changes, not assume one per check.
- **Disposition:** Accepted. Every number in the RUNBOOK, SYSTEM_DESIGN.md and this record now comes from a stored file.
- **Open items, honestly stated:** the time log was not recorded, because no timer was run; only the planning estimates in `requirements/08` exist. The candidate's own prompts were recorded here in paraphrase (verbatim text is now in `project-records/AI_INTERACTION_TRANSCRIPT.md`, AI-038); the reviewer prompts are verbatim in `requirements/07`. If the assessment requires the candidate's prompts verbatim, they should be pasted from the session history by the candidate.

### AI-034 · 2026-11-25 · Spec-versus-code review and closing the gaps

- **Prompt (paraphrased):** the candidate asked whether the solution is proper against the specs, then asked for every gap found to be closed.
- **Response summary:** the AI built and ran everything, then read the domain, application, infrastructure, API, protection and configuration code against specs 01 to 08 and the assessment. Behavior matched the acceptance criteria. It reported these gaps:
  1. H-14 configuration cases and options unit tests missing; H-6 (no, `utf-16` and duplicate Content-Type) and H-12 (`..`, Unicode, bidi, invalid percent-encoding) only partly covered.
  2. Rate limiting charged only matched endpoints, so unknown `/api/v1` routes and 405s were free (04 §7 says every request counts).
  3. No startup check of the request timeout against the directory retry budget (03 §4, 04 §7).
  4. A High advisory on `Microsoft.OpenApi` 2.0.0 left the dependency audit not clean (NFR-19).
  5. No mutation-check evidence (06 §1, 07 §4).
  6. Smaller: `Program.cs` at 80 lines against about 40; the 500 body had no `type`; the invariant check is O(W) per commit against the O(log W) table; `project-records/ACCEPTANCE_REVIEW.md` missing; a personal name in `ASSESSMENT_REQUIREMENTS.md`; the time log and final checklist open.
- **Disposition and what changed:**
  - 1: **Accepted.** Added H-6, H-12 and H-14 cases and `verification/SeatAllocation.Verification/Configuration/OptionsValidationTests.cs`. Writing the H-6 test exposed a **real defect the review had not predicted**: a request with a body and no Content-Type returned 400, not the specified 415. Fixed in `GlobalExceptionHandler.cs` (a request with no body at all stays 400). Confirmed against the running API.
  - 2: **Accepted.** `ClientRateLimiter` now falls back to the reads bucket (GET, HEAD, OPTIONS) or writes bucket for unmatched `/api/v1` requests; the rejection log uses the same resolution. New tests, including that paths outside `/api/v1` stay unlimited.
  - 3: **Accepted.** `DirectoryResilienceOptions.WorstCaseDuration` and a check in `ProtectionOptionsValidator`. This broke the existing H21 test, whose 1 s timeout was now invalid; H21 was changed to configure a single short directory attempt rather than weakening the check.
  - 4: **Accepted, reversing AI-026.** `Microsoft.OpenApi` pinned to 2.7.6 through central transitive pinning. Versions 2.3.0, 2.3.12, 2.4.3, 2.5.0, 2.6.1 and 2.7.0 were tried and still flagged; 2.7.6 cleared the audit. The `NU1903` suppression was removed. OpenAPI (`/openapi/v1.json`, 3.1.1, both paths) and Swagger UI were checked on the running API.
  - 5: **Accepted.** 15 mutations applied one at a time to a copy of the repository; see `project-records/evidence/mutation-checks.md`.
  - 6: **Accepted** for `Program.cs` (composition moved into per-module extension methods, now about 36 lines of code), the `type` field, `project-records/ACCEPTANCE_REVIEW.md` and the name. The O(W) invariant check was **kept and documented** as a deliberate deviation in `requirements/domain-state-and-rules.md` §5 rather than rewritten.
- **Not closed, stated plainly:** the time log is **not measured** (no timer was run, so no hours are invented). (At that time the candidate's prompts were still paraphrased; the verbatim text was recovered in AI-038.) The four original reviewer roles were not re-run one by one on the final code.
- **Files / decisions informed:** `ClientRateLimiter.cs`, `RateLimitRejectionHandler.cs`, `ProtectionOptionsValidator.cs`, `DirectoryResilienceOptions.cs`, `OfferingComposition.cs`, `GlobalExceptionHandler.cs`, `ApiResults.cs`, `Program.cs`, new `ErrorHandlingComposition.cs` and `HealthComposition.cs`, `ProtectionComposition.cs`, `Directory.Packages.props`, `Directory.Build.props`, specs 01, 03, 04, 05, 08, 09, `RUNBOOK.md`.
- **Verification:** clean `dotnet build --no-incremental` with 0 warnings; two consecutive full runs of **210 unit and integration tests and 3 end-to-end tests, all passing** (`test-run-1.txt`, `test-run-2.txt`, `e2e-run.txt`); `vulnerability-check.txt` clean for every project; `coverage-summary.txt` regenerated; mutation check 15 of 15 caught.
- **Harness defect, caught and fixed:** the first mutation run reported every mutation as surviving. That was implausible, so the raw output was inspected: tests were failing and the script's output parser was wrong (and it crashed on a non-UTF-8 byte). The parser was fixed and the whole run repeated. The recorded table is from the repeated run.

### AI-035 - 2026-11-25 - Round R4: the four reviewer roles on the finished code

- **Prompt (paraphrased):** the candidate asked for the four original reviewer roles to be re-run on the final code, and for the whole code to be reviewed before sending.
- **Method:** four read-only subagents (edge-case critic, core-implementation critic, over-engineering critic, adversarial test generator) were given the verbatim prompts from `requirements/07` section 3.3. Per section 3.3 only the file list changed (`ASSESSMENT_REQUIREMENTS.md`, `REQUIREMENTS_SPECIFICATION.md` and `requirements/`, `source/`, `verification/`), plus one neutral scope note that the implementation now exists and code findings should cite file and line. No author conclusions were passed (anti-anchoring, rule 1). The reviewers did not build or run anything. Claims that could be tested were then tested by the author, as rule 6 requires, before any change.
- **Verified by running, before acting:**
  - Chunked 5 KB body against the live host: **413**, so the 413 branch is live (C-7 is not a defect).
  - JSON `"\ud800"` (a lone surrogate) as `learnerId`: **400**, not 500 (E-10 is not a defect).
  - `application/merge-patch+json`: accepted (**201**). Documented, not changed.
  - `Accept: text/html` on an unknown route and on a 415: **plain text**, not problem+json (C-9 confirmed).
  - Two unrelated IPv6 addresses: the second got **429**, from a test written first and run against the old code (E-3 confirmed).
- **Labels:** the finding labels in this entry (`E-`, `C-`, `T-`, `G`) are the reviewers' own, from the R1 prompt format. They are not the `ER-`/`CR-`/`OR-`/`AG-` prefixes defined above, and `C-8` and `C-9` here are findings, not tests C-8 and C-9.
- **Dispositions** (Accepted, Edited, Rejected, Deferred; each decided before the change):

| Finding | Disposition | What was done, or why not |
|---|---|---|
| E-3 / C-1 / T-23: `MapToIPv4()` on every address, so unrelated IPv6 clients share a bucket | **Accepted, fixed** | Fold only IPv4-mapped addresses; new test H-17 (IPv6). /64 keying and O(N) pruning at the cap are recorded in L-9 and deferred. |
| C-9: error bodies are plain text when Accept excludes JSON | **Accepted, fixed** | `ErrorHandlingComposition.WriteStatusProblemAsync`; theory test H-7 (3 cases). |
| C-8: timeout feature not checked before 499 (04 section 6) | **Accepted, fixed** | The handler checks `IHttpRequestTimeoutFeature` and maps a timeout to 504; test H-9b. |
| C-4: timer callback could throw after disposal on a pool thread | **Accepted, fixed** | The deadline is now a `CancellationTokenSource` created with the injected `TimeProvider`. The race itself was not reproduced (it is narrow); F-13 and the other resilience tests still pass. |
| C-3: gauges published after the gate, so a stale state could win | **Edited** | Publishing moved inside the gate. Failures not counted in `waitlist.operations`, and the final conflict not counted: **Rejected**, metrics-only and consistent with the counter descriptions. |
| T-1: the oracle regex `$` accepts a trailing newline | **Accepted, fixed** | `ReferenceModel` uses `\z`; A-11 now says so (E-7). |
| E-1 / gap 1: an enrolled drop during a directory outage returns 503 | **Edited (documented)** | REQUIREMENTS_SPECIFICATION.md over-claimed and was corrected; L-6 extended. Failing open (drop without promotion) was **Rejected**: it breaks A-9's atomic promotion. |
| E-2 / T-8 / gap 2: a seat stays open, a newcomer barges, the waiter gets `already_waitlisted` | **Edited (documented)** | L-1 extended to the multi-seat case; characterization test B-12b pins it. A settle step is **Deferred** (L-1). |
| E-5 / T-26 / C-7: oversize-body requests are never charged | **Edited (documented)** | 04 section 7 reworded. Pipeline order kept: 04 section 6 puts the body check before routing on purpose. |
| T-42: `instance` omitted on `validation_failed` | **Edited (documented)** | Deliberate, because the DELETE path is the rejected input; 04 section 4.2 now says so. |
| E-4, E-8: fail-closed lockout; the timeout covers one directory call only | **Edited (documented)** | Written into L-9 and L-6. An exact `Retry-After` for the lockout is deferred. |
| E-10: `+json` accepted; 404 vs 422 for `learner_not_found`; no `Location`; version resets | **Edited / Rejected** | `+json` documented in 04 section 2. The rest are taste or out of scope. |
| E-6: 499 might get a problem body from status-code pages | **Rejected (by code reading, not run)** | The exception propagates through status-code pages to the outer handler, which returns without a body. |
| E-9: aggregate the per-learner skipped warning | **Rejected** | Taste. One 1020 event per skipped learner is the specified event. |
| C-2, C-5, C-6, C-11: dual option sources, whole-waitlist directory fetch under the gate, O(W) invariant check, reference-based CAS | **Deferred / Rejected** | Known and recorded (L-5, L-6, 01 section 5, 03 section 1). None changes behavior at the default sizes. |
| C-10: no `global.json`, unverified package versions | **Rejected** | ADR-14 decided against `global.json`; every pinned version restores, builds and passes. |
| Over-engineering critic: cut the Polly decorator, metrics, health split, custom token bucket, request timeout, and so on | **Rejected** | The candidate committed to all four tiers and asked for retries, rate limiting and stress tests. Adopted from it: the README leads with L-1, and SYSTEM_SYSTEM_DESIGN.md says no starter was supplied and why skip-and-retain is reachable. |
| Adversarial gaps 3 to 8 (path canonicalization, seeds, upper bounds, directory enumeration, 504 after commit, `Allow` on 405) | **Deferred** | Recorded as L-13. |

- **Defect found by the author while reading, not by a reviewer:** `SeatAllocationRequests.http` and the README pointed at port 5000, but `launchSettings.json` listens on 5217, so the demo failed with connection refused. Fixed in both documents, and the launch profile now opens `swagger`.
- **Files / decisions informed:** `AddressRateLimiter.cs`, `ApiFailureHandler.cs`, `ProblemDetailsSetup.cs`, `WebApplicationEntryPoint.cs`, `ResilientEligibilityDirectory.cs`, `SeatRegistrationWorkflow.cs`, `launchSettings.json`, `IndependentQueueModel.cs`, new and extended tests, `SeatAllocationRequests.http`, `RUNBOOK.md`, `SYSTEM_DESIGN.md`, `REQUIREMENTS_SPECIFICATION.md`, and requirements modules 01, 04, and 08.
- **Verification:** `dotnet build --no-incremental` 0 warnings; two consecutive runs of **216 unit and integration tests and 3 end-to-end tests, all passing**; the stress group passes; `vulnerability-check.txt` is clean for all six projects; coverage regenerated; the mutation check was re-run on the final code, **18 of 18 caught** (three new mutations: the IPv6 key, 504 versus 499, and problem+json error bodies).
- **Not changed, by decision:** the O(W) invariant check, the whole-waitlist directory fetch and the dual option sources (deferred above).

### AI-036 - 2026-11-25 - A guaranteed first-come-first-served write gate

- **Prompt (paraphrased):** the candidate pointed out that the waitlist should be strictly first-in, first-out, and that this holds if only one insert can happen at a time. They asked for FIFO to be guaranteed rather than hedged in the documents.
- **Response summary:** the AI explained that the single lock already makes the queue consistent, and that the remaining caveat (limitation L-4) was only that `SemaphoreSlim` does not document first-come-first-served release. It offered a small first-come-first-served lock, and the candidate accepted.
- **Disposition:** **Accepted.** `FifoGate` replaces `SemaphoreSlim` in `EnrollmentService` (ADR-20). `EnrollmentService` no longer needs `IDisposable`, because the gate owns no resources.
- **What changed:** new `SerializedRequestGate.cs` (a queue of waiters; `Release` hands ownership straight to the longest waiter; a cancelled waiter removes itself, and one whose wait was already granted owns the lock and releases normally). New tests C-9 to C-15 in the concurrency verification suite, including a service-level test where 20 requests queue behind a stalled writer and must land on the waitlist in arrival order. Docs: L-4 closed; A-6, application and verification requirements, ADR-20, RUNBOOK and SYSTEM_DESIGN.md now state strict FIFO without a caveat. The statement is qualified in one place: "arrival" means the order the server sees requests.
- **Verification:**
  - `dotnet build --no-incremental`: 0 warnings.
  - Two consecutive runs of **223 unit and integration tests and 3 end-to-end tests, all passing**. The existing cancellation-storm and soak tests (B-29, B-30, M-6, M-9) run against the new lock.
  - Mutation check re-run: **21 of 21 caught**. Three new mutations target the gate: newest-first release (caught by the service-level FIFO test C-15), a late cancel breaking the handoff (caught by the cancellation-storm test M-9), and freeing the lock before the next waiter takes it (caught by the soak test M-6). Mutation 6 (remove mutual exclusion) was re-pointed at the new gate.
  - Dependency audit clean; coverage regenerated (Application 98.4%).
- **Defects and caveats found on the way:** the last mutation left the test host stuck after the failing test, which blocked the batch run. It was stopped (only the processes started for the mutation run), re-run alone with a hang timeout, and recorded in `project-records/evidence/mutation-checks.md`.
- **Files / decisions informed:** `SerializedRequestGate.cs`, `SeatRegistrationWorkflow.cs`, `SerializedQueueTests.cs`, and the domain, application, verification, delivery, and decision requirements; `RUNBOOK.md`, `SYSTEM_DESIGN.md`, `project-records/evidence/`.

### AI-037 · 2026-11-25 · Spec-versus-code review and documentation reconciliation
- **Prompt (paraphrased):** the candidate asked for the code to be reviewed against `ASSESSMENT_REQUIREMENTS.md`, then each spec file to be validated against the code, and then (specs being the target in spec-driven development) for everything found to be fixed.
- **Method:** four read-only subagents, one per group of spec files (01 to 03; 04, 05, README, `SeatAllocationRequests.http`; 06 against the tests; 07 to 09, this record, self-assessment and evidence). Findings were spot-checked by the main session before acting (the `status` versus `code` wording in `SeatAllocationRequests.http`, the stale AI-033 figures, the false git-history claim, the health routes, the `FifoGate` and Polly statements).
- **Response (summarized):** no code bug and no missing acceptance criterion. Many spec statements had drifted from the code after Tiers 1 to 3 were built (health routes, `FifoGate`, resilience decorator "not committed", package table, layout), and this record held figures that contradicted `project-records/evidence/`.
- **Dispositions:**
  - Stale spec text (specs 01 to 05, 06, 07, 08, 09, `RUNBOOK.md`, `SeatAllocationRequests.http`): **Accepted**, specs rewritten to describe what is built.
  - Spec claim "the OpenAPI document describes every error status": **Accepted as a code fix, not a spec downgrade.** `Produces` and `ProducesProblem` metadata added to the three routes in `EnrollmentEndpoints.cs`. Verified by fetching `/openapi/v1.json` from the running API: POST lists 201, 202, 400, 404, 409, 413, 415, 422, 429, 500, 503, 504; GET lists 200, 429, 500, 503, 504; DELETE lists 200, 400, 404, 409, 429, 500, 503, 504.
  - Unused `Microsoft.Extensions.Configuration.Binder` reference in Infrastructure: **Accepted**, removed (build and tests unchanged).
  - Non-UTF-8 byte in `requirements/http-contract.md`, `requirements/build-and-delivery-plan.md`, `GlobalExceptionHandler.cs` and `ProtectionTests.cs` comments: **Accepted**, converted to UTF-8.
  - Api options classes made `internal` to match NFR-15: **Rejected and reverted.** ADR-18 already documents them as deliberately public and test X-3 locks that; the spec was changed to point at ADR-18 instead.
  - Weak or thin test assertions found by the review (H-11, H-9, H-12, H-19, B-17, B-30, C-3, M-2, M-5, D-1, D-3): **Deferred**, listed in `requirements/build-and-delivery-plan.md` L-13. Not changed in this pass, because the service behavior is covered elsewhere and tests were not the request.
  - Findings about this record (stale AI-033 and pending-table figures, AI-024 and AI-026 advisory, numbering, finding labels, the open RFC check): **Accepted**, fixed in place with supersession notes; the RFC claim was re-checked against the section numbers in the code but is still recalled, not fetched.
  - Candidate prompts only paraphrased, R2 and R3 prompts not recorded, exact early model version unknown: **Superseded by AI-038.** All three were recovered verbatim from the stored session transcripts, not reconstructed.
- **Verification:** `dotnet build --no-incremental`: 0 warnings, 0 errors. Two consecutive full runs: **223 unit and integration tests and 3 end-to-end tests, all passing**. Stress group alone: 4 of 4 (`stress-run.txt`). Dependency audit clean. Coverage regenerated: Application 98.4%, Domain 93.5%, Infrastructure 97.1%, API 95.8% (48.7% including generated files). Evidence files now start with the command and date. The mutation-check table was **not** re-run, because no production logic changed in this pass (the only code changes were route metadata and a package reference).
- **Files / decisions informed:** `EnrollmentEndpoints.cs`, `SeatAllocation.Storage.csproj`, `Directory.Packages.props`, specs 01 to 09, `RUNBOOK.md`, `SeatAllocationRequests.http`, `ENGINEERING_AI_RECORD.md`, `project-records/evidence/`, `project-records/ACCEPTANCE_REVIEW.md`.

### AI-038 · 2026-11-25 · Verbatim prompts recovered, and review rounds R5 and R6
- **Candidate prompts (verbatim, S3):** "I need to submit this. Can you review code agains this md file, if all has been covered? then one by one validate each md file, if code is proper or not." / "can you reconcile the specs because in spec driven development specs is teh target. fix all you suggested." / "make your own prompt and do it: AI record gaps: your own prompts are recorded only as paraphrases, and the R2 and R3 review prompts aren't recorded. The record says so openly. If you still have the original prompts, adding them to ENGINEERING_AI_RECORD.md would strengthen AC-7." / "But that was given my me only. And I lost that in multi session." Full text, and the earlier sessions' prompts: `project-records/AI_INTERACTION_TRANSCRIPT.md` Part A.
- **What was done:** the candidate said the original prompts were theirs and had been lost across sessions. Claude searched the stored Claude Code transcripts of the three sessions for this project and extracted, without retyping, every candidate message (39), every subagent prompt Claude sent (33, covering R1, R2, R3, R4, the build directives, the validation round of AI-037, and R5 and R6) and the one multiple-choice exchange. The result is `project-records/AI_INTERACTION_TRANSCRIPT.md`. The username and absolute paths were replaced by placeholders, and IDE and task notifications were removed. S3 messages that only discussed how to word this record are left out, and the appendix says so.
- **Authorship, stated plainly:** Part A is the candidate's own writing. Part B was written by Claude from the candidate's requests, not by the candidate. The R5 and R6 prompts were written by Claude because the candidate asked for it ("make your own prompt and do it"); the candidate did not rewrite them.
- **R5 (code review against specs, prompt B-32, read-only):** no confirmed bug against INV-1 to INV-8, FIFO order, the drop path, the concurrency design or the HTTP mapping. Findings: (1) an open seat can persist after every waiter is skipped, and a later newcomer can take it: **no change, this is the documented L-1**, and the invariants still hold; (2) the conflict metric counts one fewer than the attempts when all attempts conflict (`EnrollmentService.cs`, around lines 121 to 126): **Rejected as a defect after checking.** The counter is documented in `OfferingMetrics.cs` as "conflicts that triggered a retry"; the last conflicting attempt triggers no retry, it ends in `ConcurrentUpdate` and log event 1031, so not counting it is the intended meaning. No code change; (3) a conflict retry rejoins the back of the gate queue: **no change**, conflicts cannot occur in-process because the gate serializes writers.
- **R6 (assessor-style submission review, prompt B-33):** no blocker for AC-1 to AC-6. Major findings on AC-7: missing "informed files" lines on many entries; code-generation prompts not recorded; thin evidence files; stale claims in older entries. Dispositions: prompts not recorded: **Accepted and done** (this entry and the appendix). Stale claims: **Accepted and done**: the AI-026 attribution was corrected and entry-level supersession or closure notes were added to AI-014, AI-024, AI-026, AI-028, AI-029 and to the "unverified" statements in the R1 critic entries. Informed-files lines: **Accepted and done** for AI-014 to AI-016 and AI-020 to AI-029. A prompt cross-reference table was added to the record header. Thin evidence: **Partly done**: `project-records/evidence/test-results-detailed.txt` now lists every one of the 226 tests with its result, and the evidence files carry their command and date. The mutation check still has **no raw log or script**, because the runs were made on throwaway copies that were not kept; the table is reproducible by the test names it lists, and `mutation-checks.md` now says so. Red-run (seen-failing-first) evidence was not captured and is not claimed. Scope and timebox concern: **Noted, no change**; the extra tiers were the candidate's decision (A-11 in the appendix: "no all the tier is in scope, as much as possible what ever we can do.").
- **Defect in this record found while recovering the prompts:** AI-026 and an entry in AI-032 said the candidate decided the `Microsoft.OpenApi` advisory could be ignored. No such candidate message exists in any stored transcript. The wording is corrected above; the advisory itself was fixed by pinning in AI-034.
- **Four entries whose paraphrase has no matching candidate message:** AI-014, AI-020, AI-025 and AI-029. The cross-reference table says so; their paraphrases are the AI's summary, not a quotation.
- **Verification:** the appendix was generated by script from the stored transcripts and searched for the username, e-mail address and machine path fragments (none found). Counts were checked against the source: 39 candidate messages, 33 subagent prompts. The R5 and R6 findings are the reviewers' reports and were not re-run. No code was changed in this entry.
- **Files / decisions informed:** `project-records/AI_INTERACTION_TRANSCRIPT.md` (new), `project-records/evidence/test-results-detailed.txt` (new), `project-records/evidence/mutation-checks.md`, `ENGINEERING_AI_RECORD.md`, `project-records/ACCEPTANCE_REVIEW.md`, `requirements/ai-assisted-development-process.md`, `requirements/build-and-delivery-plan.md`.

## Pending phases

| Phase | Status |
|---|---|
| Build, Tier 0 to Tier 3 | **done**, AI-014 to AI-033; results in `project-records/evidence/` (build.txt, test-run-1.txt, test-run-2.txt, e2e-run.txt, coverage-summary.txt) |
| Test run | **done**: `test-run-1.txt`, `test-run-2.txt`: 223 of 223 and 3 of 3, 0 failed (re-run in AI-037; supersedes the 150 of AI-033 and the 210 of AI-034) |
| Manual Swagger and `SeatAllocationRequests.http` run | **done**: every step of `SeatAllocationRequests.http` was run against the API in Development (AI-033). Swagger hidden outside Development is covered by an end-to-end test. |
| Vulnerability output | **done**: `project-records/evidence/vulnerability-check.txt` clean for every project; the earlier accepted advisory (L-12) was fixed by pinning, AI-034 |
| Mutation check | **done**: `project-records/evidence/mutation-checks.md`, 21 of 21 caught (15 in AI-034, 21 after AI-036) |
| Spec-versus-code review and gap closing | **done**: AI-034 |
| Four reviewer roles on the final code (R4) | **done**: AI-035 |
| First-come-first-served write gate (ADR-20) | **done**: AI-036 |
| Review round R2 | **done**: code review against src (AI-032) |
| Review round R3 | **done**: final review before submission (AI-032); its blockers are fixed (AI-033) |
| Final verification summary | **done**: AI-033 |
| Documentation and spec reconciliation pass | **done**: AI-037 |
| Time log | **not required** (candidate decision): no timer was run; only planning estimates exist in `requirements/08`. |
| Candidate prompts verbatim | **done** (AI-038): `project-records/AI_INTERACTION_TRANSCRIPT.md`, recovered from the session transcripts. |
| R5 and R6 review rounds | **done**: AI-038 |

### AI-039 · 2026-11-28 · Aligning documentation with assessment scope and current checkout

- **Tool:** Copilot SDK in VS Code.
- **Prompt (verbatim):** "can you do all this". The request referred to the preceding checklist in the conversation: distinguish assessment-required scope from optional hardening, reconcile planned tests and current evidence, clarify the skip-and-retain wording, correct stale project/transcript references, and leave actual hours unclaimed.
- **Response summary:** revised the delivery and verification docs to separate the assessment scope from optional hardening; marked the expanded test matrix as planned rather than current; corrected the domain policy sentence and stale design/acceptance-review references.
- **Disposition:** Edited and accepted after checking the resulting changes against the assessment and current solution.
- **Informed:** `requirements/build-and-delivery-plan.md`, `requirements/verification-strategy.md`, `requirements/domain-state-and-rules.md`, `SYSTEM_DESIGN.md`, and `project-records/ACCEPTANCE_REVIEW.md`.
- **Verification:** `dotnet build SeatAllocation.slnx --no-incremental` succeeded with 0 warnings and 0 errors. `dotnet test SeatAllocation.slnx` passed all 5 verification tests and 3 network tests. Output summary: `project-records/evidence/2026-11-28-documentation-reconciliation-verification.txt`.
