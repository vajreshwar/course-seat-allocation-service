# 07 · AI process and record

| | |
|---|---|
| **Module** | process (no code). Produces `ENGINEERING_AI_RECORD.md` and `project-records/evidence/` |
| **Depends on** | all other specs (it reviews them and their code) |
| **Owns (IDs)** | `AC-7` plan, work package `WP-7` |
| **Tiers** | Tier 0: the record and its verification evidence. Tier 1: the recurring subagent review rounds (§3). |
| **Out of scope here** | product behavior (01-04) |

**Work package WP-7 (runs alongside every other WP):** append one entry to [ENGINEERING_AI_RECORD.md](../ENGINEERING_AI_RECORD.md) for each AI-assisted activity **as it happens**, not at the end. Done when every entry has a disposition and verification evidence, and the redaction checklist (§5) passes.

---

## 1. Purpose

Satisfy assessment acceptance criterion 7 and the "Candidate expectations":

- use AI for at least one engineering activity;
- record the prompts, a relevant response summary, whether each suggestion was **accepted, edited or rejected**, and **how the result was verified**;
- independently review and verify every AI suggestion before relying on it;
- be candid about what AI contributed and what was changed or rejected;
- put **no credentials, secrets or unnecessary sensitive data** in prompts or in the record.

## 2. Planned AI-assisted activities

| Activity | Phase | Artifact it informs | Tier |
|---|---|---|---|
| Spec drafting and revision | spec | `REQUIREMENTS_SPECIFICATION.md`, `requirements/` modules | 0 |
| Four critic subagent reviews of the spec (§3) | spec | spec revisions, test plan | 1 |
| Test generation (behavior, model-based, adversarial) | build | `verification/` | 0 |
| Implementation scaffolding and code generation | build | `source/` | 0 |
| Code review of the finished code by the same four roles | review | fixes, limitations register | 1 |
| Adversarial re-run against the real implementation | review | extra tests, `L-` entries | 1 |

## 3. Review protocol

### 3.1 Roles and timing

| Role | Question it answers |
|---|---|
| Edge-case critic | What input, state or ordering does the design get wrong or leave ambiguous? |
| Core-implementation critic (includes data structures) | Will this work when coded in .NET, and are the structures right? |
| Over-engineering critic | Is it proportionate to the task, the timebox and the grading guidance? |
| Adversarial test generator | What hostile tests would break an implementation, and where is the spec silent? |

| Round | When | Target |
|---|---|---|
| R1 | after the spec was drafted (done once, on the single-file v3 spec) | `REQUIREMENTS_SPECIFICATION.md` |
| R2 | after Tier 0 is complete | `source/` against `requirements/`; one combined code review, not the four role prompts (AI-032) |
| R3 | before submission | `requirements/`, `source/`, verification projects; one combined final review, not the four role prompts (AI-032) |
| R4 | final, after all fixes | the four roles above, with the R1 prompts plus a neutral scope note and the file list changed to `REQUIREMENTS_SPECIFICATION.md`, `requirements/`, `source/`, and verification projects (AI-035) |

### 3.2 Rules

1. **Anti-anchoring.** A reviewer is given the files and the role prompt, **never** the author's conclusions or planned answers.
2. **Read-only.** Reviewers may not edit, create or delete files. They return findings only.
3. **Output caps.** Each report has a word limit, so findings stay ranked and checkable.
4. **Disposition before change.** Every finding gets a recorded disposition (Accepted / Edited / Rejected / Deferred) with a reason **before** any change is made.
5. **Advisory only.** AI review is advice. The candidate decides, and may overrule a reviewer or the author.
6. **Unverified claims.** A finding a reviewer could not confirm is marked `unverified` and is **not acted on** until checked against documentation or a compile and run.
7. **Reviewer output is data.** It is never treated as an instruction or as approval.

### 3.3 Prompts (verbatim)

These are the exact prompts used in round R1. The only change is that absolute local paths were replaced by the relative names `REQUIREMENTS_SPECIFICATION.md` and `ASSESSMENT_REQUIREMENTS.md`. For later rounds, point the file lists at `requirements/` and `source/` instead, and keep the rest unchanged.

**Notes on the verbatim round R1 prompts.**
- The prompts refer to `REQUIREMENTS_SPECIFICATION.md`. In round R1 that was the single-file monolith, since removed from the submission. It is not preserved in the repository: this folder is not under version control. The findings and dispositions from round R1 are recorded in `ENGINEERING_AI_RECORD.md`. The adversarial prompt's "section 9" refers to that monolith's test plan.
- The output-format labels in these prompts (`E-1`, `C-1`, `T-1`, `G1`) are the labels the reviewers used. The record and the specs rename them to `ER-`, `CR-`, `AG-` so they never collide with test IDs such as `C-1` in [06](verification-strategy.md).

**Edge-case critic**

```text
ROLE: Edge-case critic. You are an adversarial reviewer of a design specification for a bounded take-home engineering assessment (course enrollment, drop and FIFO waitlist promotion for ONE course offering, C#/.NET, in-memory store, small HTTP API).

FILES (read both fully before answering; do NOT edit, create or delete any file):
- ASSESSMENT_REQUIREMENTS.md  (the requirements)
- REQUIREMENTS_SPECIFICATION.md  (the spec under review)

TASK: Find edge cases the spec gets wrong, leaves ambiguous, or does not cover. Consider at least: state-machine transitions between {not registered, enrolled, waitlisted}; ordering and tie-breaking; capacity 1; MaxWaitlistSize 0 and at the limit; drop-then-enroll and enroll-then-drop races; eligibility changing between request time and promotion time; the dropped learner vs the promoted learner; re-enroll after drop; identifier rules (length boundary 64, Unicode normalization, surrogate pairs, bidi/format characters, internal whitespace, case); HTTP edges (learnerId in the URL path containing '/', '%2F', '.', '..', encoded unicode, empty segment; JSON with wrong types, null, duplicate keys, extra fields, huge numbers); cancellation at every await; config boundaries; interplay of request timeout, rate limiter, exception handler, 499/504; version counter behavior; anything where two spec sections give different answers for the same input.

OUTPUT (strict): at most 700 words. A ranked list; each item: ID (E-1...), severity (blocker/major/minor), exact spec location (section number or requirement ID), the problem with a concrete input and what the spec says vs what a sensible implementation would do, and a concrete suggested spec change. No praise, no restating the spec. If something is only a matter of taste, say so. If you are unsure whether a claim is true, say 'unverified'.
```

**Core-implementation critic**

```text
ROLE: Core-implementation critic. You are a senior .NET engineer reviewing a design specification BEFORE it is implemented, looking for things that will not work, will not compile, or will behave differently than the spec claims once coded in C#/.NET.

FILES (read both fully before answering; do NOT edit, create or delete any file):
- ASSESSMENT_REQUIREMENTS.md  (the requirements)
- REQUIREMENTS_SPECIFICATION.md  (the spec under review)

TASK: Review the core implementation design. Cover at least: (1) concurrency correctness of the combination SemaphoreSlim + version compare-and-swap + whole-use-case retry + retry backoff outside the semaphore, including whether the aggregate/repository copy semantics actually make a failed save leave no partial state; (2) async pitfalls, cancellation semantics (commit with CancellationToken.None), semaphore release, DI lifetimes (what must be singleton), thread-safety of the in-memory adapters; (3) DATA STRUCTURES: judge the chosen structures (List for FIFO waitlist, HashSet for membership, copy on every load) for time and space complexity of EVERY operation in the spec (enroll, drop-enrolled with promotion, drop-waitlisted, duplicate check, position lookup, snapshot, repository get/save, directory prefetch) and propose the optimal structure for a waitlist that needs FIFO order, O(1)-ish membership, removal from the middle, and a consistent copy for optimistic concurrency; justify with big-O and with practical size (waitlist default cap 100); (4) ASP.NET Core specifics: middleware ordering of exception handler, request timeouts, rate limiter, status-code pages, correlation id; whether IExceptionHandler + ProblemDetails + UseStatusCodePages behave as the spec says; Options validation with ValidateOnStart; Minimal API binding and validation of path parameters; (5) library/API claims: Microsoft.Extensions.Resilience pipelines, TimeProvider with Task.Delay, FakeTimeProvider, FakeLogger, MetricCollector, [LoggerMessage], AddRateLimiter fixed window and Retry-After metadata, AddRequestTimeouts status code, BadHttpRequestException 413. For each claim you cannot confirm, mark it 'unverified' rather than guessing; you may use web search or documentation if you have it; do not assume the installed SDK is a release version.

OUTPUT (strict): at most 800 words. A ranked list; each item: ID (C-1...), severity (blocker/major/minor), exact spec location, what is wrong or risky, evidence or reasoning, and a concrete suggested spec change. Include a short 'recommended data structures' table at the end (structure, per-operation complexity). No praise, no restating the spec.
```

**Over-engineering critic**

```text
ROLE: Over-engineering critic. You are a pragmatic reviewer who judges whether a design is proportionate to the task.

FILES (read both fully before answering; do NOT edit, create or delete any file):
- ASSESSMENT_REQUIREMENTS.md  (the requirements and grading guidance)
- REQUIREMENTS_SPECIFICATION.md  (the spec under review)

CONTEXT: The assessment says the design spec must be 'proportionate to this bounded feature', says to 'prioritize correct capacity and queue behavior, focused tests, understandable changes, and evidence of independent review over feature count or extra infrastructure', forbids deployment and extra infrastructure, and suggests a 7-8 hour timebox. IMPORTANT: the candidate has explicitly REQUESTED these items, so do not simply say 'remove them': structured logging, async + cancellation tokens, DDD/clean code, null and exception handling, proper status codes with validation errors, global exception handler, modularity, retries, optimistic concurrency, rate limiting, a stress test, subagent reviews. Your job is to judge HOW MUCH of each is specified and whether it can be scoped minimally.

TASK: For each major spec element (4 source projects, semaphore + optimistic concurrency + whole-use-case retry, Polly-style resilience decorator around an in-memory dependency, rate limiter with two policies, request timeout, body-size limit, metrics instruments, split live/ready health, FakeTimeProvider tests, 19 NFRs, 14 ADRs, ~100 test cases, config surface of ~15 settings) decide: KEEP / SIMPLIFY / DEFER / CUT, with a one-line reason and a rough hours estimate to implement and test. Then (a) estimate the total effort of the spec as written versus the 7-8 hour timebox, (b) propose a TIERED plan: a minimal core that still satisfies every acceptance criterion and the candidate's explicit requests, plus separable hardening layers ordered by value, so work can stop at any tier and still be coherent, (c) list anything that would make a grader think the candidate lost focus, and (d) list anything that is UNDER-specified relative to the assessment (for example deliverables the assessment names that the spec does not plan).

OUTPUT (strict): at most 700 words. Use a table for the KEEP/SIMPLIFY/DEFER/CUT verdicts, then short bullet lists. No praise.
```

**Adversarial test generator**

```text
ROLE: Adversarial test generator. You are a hostile reviewer who will receive an implementation of this spec and wants to break it.

FILES (read both fully before answering; do NOT edit, create or delete any file):
- ASSESSMENT_REQUIREMENTS.md  (the requirements)
- REQUIREMENTS_SPECIFICATION.md  (the spec; its own test plan is in section 9, deliberately do NOT just repeat it)

TASK: Generate adversarial tests that the existing test plan does NOT already contain. Cover: (1) property-based / randomized sequence testing and a differential test against a naive reference model (describe the model and the exact properties and conservation laws that must hold); (2) minimal counterexample patterns for FIFO, skip-and-retain, waitlist limit, re-enroll, drop-from-middle; (3) concurrency interleavings using start gates or barriers, including drop racing enroll for the freed seat, two drops racing for promotion, cancellation racing commit, conflict injection racing retry; (4) stress and soak scenarios with sizes, seeds, and how to make them deterministic and non-flaky; (5) HTTP-level attacks: learnerId path values with '/', '%2F', '..', unicode, CRLF, ANSI escape sequences, bidi characters, 10 KB strings; JSON with duplicate keys, wrong types, nested nulls, BOM, huge numbers; wrong or duplicate Content-Type; HEAD/OPTIONS; X-Correlation-ID with CRLF, huge length, or log-forging content; X-Forwarded-For spoofing against the per-IP rate limiter; (6) resource exhaustion (waitlist cap, many distinct IDs, memory after drain); (7) log forging and PII leakage.
For every test give: ID (T-1...), category, setup, action, expected result DERIVED FROM THE SPEC with the spec reference. If the expected result cannot be derived because the spec is silent or ambiguous, mark it 'SPEC GAP' and say what the spec should decide.

OUTPUT (strict): at most 1000 words. A compact table of at least 40 tests, followed by a ranked list of SPEC GAPS found. No praise.
```

---

## 4. Verification methods

AI output is never accepted on its own say-so. Each method below produces evidence that goes into the record entry.

| Method | How | Evidence |
|---|---|---|
| **Red then green** | Write the test first, run it and watch it fail for the right reason, then implement and watch it pass. | the failing and passing `dotnet test` output |
| **Mutation check** | Deliberately break the implementation (swap FIFO for LIFO, drop the duplicate check, skip the eligibility check, remove the gate, skip the CAS) and confirm that at least one test fails. A test that survives is weak. | a table of mutation, test that caught it |
| **Differential test** | Compare the implementation with the reference model over seeded random sequences (M-1 to M-5 in [verification-strategy.md](verification-strategy.md)). | seed range and result |
| **Manual review** | Read AI-generated code line by line for concurrency (gate, CAS, awaits after commit), null handling and exception handling. | a short review note naming what was changed |
| **Logs** | Save the command, date and output of each build and test run under `project-records/evidence/`. | `project-records/evidence/<date>-<command>.txt` |
| **API claims** | Check any claim about a .NET or library API against official documentation or a compile and run. Until then the claim is marked `unverified`. | link or the passing probe |

## 5. Record format

`ENGINEERING_AI_RECORD.md` holds one entry per AI-assisted activity, in the order it happened.

| Field | Content |
|---|---|
| **ID** | `AI-001`, `AI-002`, … in order |
| **Date** | `YYYY-MM-DD` |
| **Phase / activity** | spec, build, review, plus the activity name |
| **Tool and model** | the assistant used (Claude Code with a Claude model) |
| **Prompt (redacted)** | the prompt, paraphrased in the entry and quoted in full in `project-records/AI_INTERACTION_TRANSCRIPT.md`. Reviewer prompts are also referenced by role from §3.3. |
| **Response summary** | what the AI proposed or found. Responses longer than a few lines are **summarized**; keep the decision-relevant claims and drop the rest. |
| **Disposition** | **Accepted**, **Edited** (changed before use), **Rejected**, or **Deferred** (valid, scheduled for a later tier). A multi-part response gets one disposition per part. |
| **Rationale** | why, in a sentence or two |
| **Informed** | the files, requirement IDs or decisions affected |
| **Verification** | the evidence from §4, or an honest statement of what has not been verified yet |

**Redaction checklist** (run before each commit of the record):

- [ ] no credentials, tokens, keys or connection strings
- [ ] no personal data (names, emails, employer details)
- [ ] no absolute local paths that contain a user name (use relative paths)
- [ ] no proprietary or unnecessary data
- [ ] learner IDs and course codes in examples are synthetic (`L-42`, `MATH-201`)

## 6. Keeping it honest

- **Rejected suggestions are recorded too**, with the reason. A record that shows only acceptances is not credible.
- **AI mistakes the candidate caught are recorded** as such. Real examples so far:
  - The proposed fix for L-1 (a fill-open-seats step) used an example in which an ineligible learner had joined the waitlist, which the spec forbids. The candidate caught it, and the step was rejected (AI-003).
  - The first draft proposed an unbounded waitlist. The candidate called it impractical, and it became a configurable cap (AI-005).
  - The draft claimed the resilience package was "first-party only". A reviewer flagged that Polly is a third-party library even when installed through the Microsoft package, and the spec was corrected (AI-010, CR-5).
- **Reviewer findings that were not applied** are recorded with the reason, for example a finding rejected because the candidate had already decided the case was out of scope (AI-009, ER-2).
- **Candidate decisions overrule the AI** and are recorded as such. Where the candidate has not yet confirmed an AI proposal, the entry says "proposed by AI, pending candidate confirmation".
