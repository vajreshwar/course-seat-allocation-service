# Course Waitlist: Specification Index

| | |
|---|---|
| **Status** | v4, modular. All tiers committed. |
| **Requirements source** | [ASSESSMENT_REQUIREMENTS.md](ASSESSMENT_REQUIREMENTS.md) (transcribed from the assessment PDF) |
| **Stack** | C# / .NET (`net10.0`), ASP.NET Core Minimal API, xUnit, in-memory store |
| **Starter project** | None supplied (folder inspected), so the assessment's minimal-service fallback applies |

A bounded service for **one course offering**: enroll, drop, and FIFO waitlist promotion. This page is the map. The detail lives in nine small modules so each can be reviewed, and built by an independent agent, on its own.

## 1. How to read and use these specs

- **Reviewers:** read this page, then [domain-state-and-rules.md](requirements/domain-state-and-rules.md) (the rules), then the module you care about. [architecture-decisions.md](requirements/architecture-decisions.md) explains choices that might look unusual.
- **Agents building a module:** read your module's header table and its **Work package** line, plus the modules it **Depends on**. Nothing else is needed.
- **Every requirement ID has exactly one owner file.** If two files ever seem to disagree, **the owner's text wins** and the other file is wrong. Fix it there.
- **Tiers:** every requirement is tagged with a tier by its heading or table column (§3). All four tiers, 0 to 3, are committed.

## 2. Module map

| File | Module and purpose | Owns | Work package |
|---|---|---|---|
| [domain-state-and-rules.md](requirements/domain-state-and-rules.md) | Domain: assumptions, value objects, aggregate, immutable state, behavior tables, invariants, data structures | `A-1`..`A-12`, `INV-1`..`INV-8`, `NFR-13` | WP-1 |
| [seat-workflow-and-ports.md](requirements/seat-workflow-and-ports.md) | Application: use cases, ports, results, execution flow, async, concurrency, conflict retry | `NFR-2`, `NFR-9`, `NFR-16` | WP-2 |
| [in-memory-storage-and-resilience.md](requirements/in-memory-storage-and-resilience.md) | Infrastructure: in-memory repository and directory, Tier 2 resilience decorator | persistence approach | WP-3 |
| [http-contract.md](requirements/http-contract.md) | HTTP API: endpoints, status codes, bodies, global exception handling, request protection, health | `NFR-4`, `NFR-5`, `NFR-6`, `NFR-14`, `NFR-17` | WP-4 |
| [resilience-security-and-observability.md](requirements/resilience-security-and-observability.md) | Logging, null and exception handling, clean code, comments, security, configuration, modularity, packages | `NFR-1`, `NFR-3`, `NFR-7`, `NFR-8`, `NFR-10`, `NFR-11`, `NFR-15`, `NFR-18`, `NFR-19` | WP-5 |
| [verification-strategy.md](requirements/verification-strategy.md) | Test strategy and every test case (behavior, concurrency, model-based and stress, fault injection, HTTP, architecture) | `NFR-12`, test IDs | WP-6 |
| [ai-assisted-development-process.md](requirements/ai-assisted-development-process.md) | How AI is used, recorded and verified; the four reviewer-subagent prompts | AC-7 plan | WP-7 |
| [build-and-delivery-plan.md](requirements/build-and-delivery-plan.md) | Tiers and plan, work breakdown, layout, commands, deliverables, limitations register, definition of done | `L-1`..`L-13` | WP-8 |
| [architecture-decisions.md](requirements/architecture-decisions.md) | Decision log (ADR-1 to ADR-20), including why four projects | `ADR-*` | n/a |

The running record of AI use is [ENGINEERING_AI_RECORD.md](ENGINEERING_AI_RECORD.md).

## 3. Dependencies and tiers

```
Api ──▶ Application ──▶ Domain          (arrows point at what is depended on)
  ╲          ▲
   ╲──▶ Infrastructure ──▶ Application, Domain   (implements the Application ports)
Tests ──▶ everything
```

Domain references nothing. Application references Domain only. Infrastructure implements the two Application ports. Api is the composition root. Dependencies only point inward, enforced by project references and by tests X-1 to X-3.

| Tier | Contents | Effort |
|---|---|---|
| **0 Core** | domain, application service, in-memory adapters, 3 endpoints, status mapping and bodies, validation, global exception handler, structured logging with correlation, options config, `/health`, behavior tests B-*, domain tests D-*, HTTP tests H-1..H-15 | about 5.5 to 6 h |
| **1 Requested hardening** | optimistic-concurrency conflict retry, rate limit, body-size limit, concurrency tests C-*, model-based and stress tests M-*, fault injection F-*, architecture tests X-*, reviewer-subagent rounds | about +2 h |
| **2 Committed** | directory resilience decorator (Polly), request timeout and 504, read/write rate-limit split | about +2 h |
| **3 Committed** | metrics, live/ready health split, coverage and vulnerability gates, `nosniff`, central package management | about +2 to 3 h |

The assessment suggests 7 to 8 hours. Tier 0 plus Tier 1 fits that. All four tiers are committed by the candidate, a total of about 11.75 to 12.75 hours (see [08](requirements/build-and-delivery-plan.md) §2). The earlier single-file spec was estimated at 28 to 35 hours by an independent reviewer, which is why the scope is tiered. Moving a row between tiers only means editing its Tier column.

## 4. Traceability: assessment to specs

The `AC-1` to `AC-7` IDs are owned by the assessment ([ASSESSMENT_REQUIREMENTS.md](ASSESSMENT_REQUIREMENTS.md)). The specs only reference them.

| Acceptance criterion | Specified in | Proved by |
|---|---|---|
| **AC-1** Enroll when capacity remains and the prerequisite is met | 01 §3.1 step 6, A-2 | B-1, B-2 |
| **AC-2** Waitlist once when full; duplicates create no duplicate records | 01 §3.1 steps 2, 3, 7, INV-2, INV-3 | B-3 to B-5, C-2 |
| **AC-3** Drop opens a seat and promotes the earliest eligible | 01 §3.2, §3.3, A-9, INV-4 | B-6, B-7, B-25, M-1 |
| **AC-4** Ineligible never enrolled or promoted; policy applied consistently | 01 A-3 to A-5, §3.1 step 5, §3.3, INV-5 | B-8 to B-14 |
| **AC-5** Invalid requests and duplicate drops return clear results without corruption | 01 §3, INV-6, 04 §2 to §4 | B-19 to B-26, H-1 to H-15 |
| **AC-6** Tests cover capacity, full, duplicates, FIFO, prerequisites, invalid or repeated drops, concurrency | 06 | B-*, C-*, M-* |
| **AC-7** AI use recorded with prompts, response, accept/edit/reject, verification | 07, [ENGINEERING_AI_RECORD.md](ENGINEERING_AI_RECORD.md) | the record itself and project-records/evidence/ |

| Assessment deliverable | File |
|---|---|
| Runnable code and focused tests | `source/`, `verification/` |
| Design specification (proportionate) | `SYSTEM_DESIGN.md` (about 2 pages, written at the end from these specs); the requirements are the working detail |
| AI prompt and use record with verification evidence | `ENGINEERING_AI_RECORD.md`, `project-records/evidence/` |
| Setup and run instructions | `RUNBOOK.md` |
| Concise limitations and follow-up risks | `RUNBOOK.md` summary, full register in [build-and-delivery-plan.md](requirements/build-and-delivery-plan.md) |

## 5. What the independent review found, and what was done

Four read-only reviewer subagents (edge cases, core implementation, over-engineering, adversarial tests) reviewed the single-file v3 spec. Their findings and the disposition of each are in [ENGINEERING_AI_RECORD.md](ENGINEERING_AI_RECORD.md). The changes that shaped this version:

- **Learner IDs** are limited to `^[A-Za-z0-9][A-Za-z0-9._-]{0,63}$` (A-11). This makes IDs safe in URLs, logs and headers, and removes Unicode-lookalike duplicates.
- **State is immutable** (`ImmutableSortedSet` + `ImmutableList`), loaded in O(1) and saved with a compare-and-swap. Reads take no lock.
- **Enroll checks local duplicates before calling the directory**, and the directory is called lazily, so a directory outage cannot break repeat enrolls, drops of waitlisted learners, drops with an empty waitlist or snapshots. Dropping an **enrolled** learner while others wait does need the directory (to choose a promotion) and returns 503 during an outage with nothing changed (L-6).
- **The commit is never cancelled mid-way**, and the exception-handling pipeline order is specified.
- **Scope is tiered** to set the build order and the stopping gates. The candidate committed to all four tiers, including the Polly decorator, request timeout, metrics and health split.
- **New deliverables were added:** `SYSTEM_DESIGN.md`, a time log, a demo path (`SeatAllocationRequests.http`), and a concrete AI-record template.

## 6. Open items for the candidate

| Item | Proposed | Why it needs a decision |
|---|---|---|
| Rubric file | candidate supplies `Course-Registration-Rubric-Score.md` | the assessment names it, but it is not in the folder |
| ID alphabet | ASCII whitelist (A-11) | stricter than an open alphabet; a visible behavior change |
| 201 for `Enrolled`, 202 for `Waitlisted` | as proposed | the body states the outcome either way |
| Four source projects | keep, with the justification in ADR-1 | one reviewer recommended folding to three |
| Target framework | `net10.0` | the installed SDK is 11.0.100; runtimes 10.0.15 and 11.0.0 are present |
