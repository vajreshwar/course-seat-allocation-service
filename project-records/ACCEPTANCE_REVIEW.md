# Self-assessment

**Basis.** The assessment names a scorecard file, `Course-Registration-Rubric-Score.md`, but it was **not supplied** (see [build-and-delivery-plan.md](../requirements/build-and-delivery-plan.md) §5). No rubric score is claimed. This page instead rates the work against the seven acceptance criteria in [ASSESSMENT_REQUIREMENTS.md](../ASSESSMENT_REQUIREMENTS.md), with current test evidence and the gaps that remain. The evidence files contain historical results from an earlier, larger test suite and must not be read as current test counts.

**Fallback used.** No starter project was supplied, so the assessment's minimal-service fallback applies: an ASP.NET Core Minimal API with an in-memory store. The clause "preserve the starter's transaction or locking pattern" is therefore not applicable.

## Acceptance criteria

| AC | Criterion | Rating | Evidence |
|---|---|---|---|
| AC-1 | Enroll when capacity remains and the prerequisite is met | Met | `Domain_enrolls_once_and_rejects_missing_prerequisites` and `Http_lifecycle_handles_enroll_duplicates_fifo_promotion_and_repeat_drop` |
| AC-2 | Waitlist once when full; duplicates create no duplicate records | Met | HTTP lifecycle test verifies duplicate waiter rejection and a single waitlist record; concurrent test verifies a single seat is allocated |
| AC-3 | Drop opens a seat and promotes the earliest eligible | Met | `Domain_drop_promotes_first_eligible_waiter_and_retains_skipped_waiter` and HTTP lifecycle test verify promotion order |
| AC-4 | Ineligible learners are not enrolled or promoted; skip policy applied consistently | Met | Domain promotion test verifies **skip and retain**; HTTP invalid-request test verifies an ineligible learner is not enrolled |
| AC-5 | Invalid requests and duplicate drops return clear results without corrupting state | Met | HTTP invalid-request test checks malformed IDs, ineligible learners, missing drops, and unchanged snapshots; HTTP lifecycle test checks repeated drops |
| AC-6 | Tests cover capacity, full, duplicates, FIFO, prerequisites, invalid or repeated drops, concurrency | Met | The current verification project has 5 unit/in-process integration tests for domain eligibility and duplicates, skip-and-retain promotion, HTTP lifecycle and invalid requests, and concurrent enrollment; the network project has 3 end-to-end tests. Latest `dotnet test SeatAllocation.slnx` passed all 8. |
| AC-7 | AI use recorded with prompts, response, accept/edit/reject, verification | Met | [ENGINEERING_AI_RECORD.md](../ENGINEERING_AI_RECORD.md) records AI activities, dispositions and verification. Historical candidate and reviewer prompts are preserved in [AI_INTERACTION_TRANSCRIPT.md](AI_INTERACTION_TRANSCRIPT.md); the latest documentation reconciliation is recorded as AI-039. |

## Verification beyond the tests passing

- **Current build:** `dotnet build SeatAllocation.slnx --no-incremental` completed with 0 warnings and 0 errors.
- **Current tests:** `dotnet test SeatAllocation.slnx` passed 5 verification tests and 3 network tests.
- **Historical evidence:** files under [evidence/](evidence/) document a larger prior test suite and its mutation, coverage, and dependency checks. That prior test source is not present in the current checkout; those reports are retained as historical records and are not evidence for the current 8-test run.
- **Independent review:** the AI record documents historical code review rounds R2-R4 (AI-032, AI-034, AI-035) and their dispositions. Those reviews predate the current restored 5-test verification project; they are not represented as a fresh review of that project. The current documentation pass was checked against the assessment, followed by a clean build and full current test run (AI-039).

## Known gaps and honest caveats

| Item | State |
|---|---|
| Rubric file | Not supplied, so no rubric score. |
| Time log | Not required (candidate decision). No timer was run, so actual hours are not known; the delivery plan holds planning estimates only. |
| Prompt transcript | Historical prompts are in [AI_INTERACTION_TRANSCRIPT.md](AI_INTERACTION_TRANSCRIPT.md). Later activities are summarized in their dated AI-record entries. |
| Four reviewer roles on the final code | Done in R4 (AI-035): edge-case, core-implementation, over-engineering and adversarial-test roles, run read-only on the finished code. |
| Limitations | L-1 to L-3, L-5 to L-11 and L-13 in [build-and-delivery-plan.md](../requirements/build-and-delivery-plan.md) §6 stand (L-1 now also covers the multi-seat case): in-memory state, no authentication, per-process rate limits, the directory call made while the gate is held, and the others. L-12 is closed. |
| Invariant check cost | Each commit re-checks four invariants in O(waitlist length), against the O(log W) in the complexity table. Deliberate and bounded by `MaxWaitlistSize`; recorded in [domain-state-and-rules.md](../requirements/domain-state-and-rules.md) §5. |
