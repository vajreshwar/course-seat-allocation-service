# Design: Course Waitlist

Working detail lives in [REQUIREMENTS_SPECIFICATION.md](REQUIREMENTS_SPECIFICATION.md) and [requirements/](requirements/). This document is the concise design the assessment asks for.

## 1. Service boundary

The service owns **one course offering** and its seats, prerequisite rule and FIFO waitlist. It does not own learners, the catalogue, payments, identity or multiple terms. It depends on one external read: the learner directory, which reports completed courses. Everything else is internal.

The boundary is an HTTP API over an application service, which in turn uses a domain aggregate. Dependencies point inward: the domain references nothing, the application references only the domain, and the infrastructure and API layers depend on the application.

## 2. Data and API design

**State.** One immutable value, `OfferingState`: a version number, an ordinal sorted set of enrolled learners, and an ordered list for the waitlist. A new state is built for each change and swapped in as a whole.

**Identifiers.** Learner IDs and course codes match `^[A-Za-z0-9][A-Za-z0-9._-]{0,63}$`. They are case-sensitive and not normalized, so they are safe in URL paths, logs and headers.

**API.** Three resources under `/api/v1/enrollments`: enroll (POST), drop (DELETE by learner ID) and snapshot (GET). Every outcome returns a stable `code` in the body as well as an HTTP status. Business rejections use 409 when the offering's state prevents the request and 422 when the learner's own data fails a rule. A repeated drop returns 404 `not_registered`, because the registration no longer exists.

## 3. Enrollment and capacity invariants

| ID | Invariant |
|---|---|
| INV-1 | enrolled count never exceeds capacity |
| INV-2 | a learner is enrolled or waitlisted, never both |
| INV-3 | the waitlist has no duplicates |
| INV-4 | a waiting learner's position only improves |
| INV-5 | every enrolled learner was eligible when enrolled or promoted |
| INV-6 | failed or no-op requests change nothing and do not advance the version |
| INV-7 | the waitlist never exceeds its configured limit |
| INV-8 | the version rises by exactly one per committed state change |

The domain throws `DomainInvariantException` if an operation would break one of these, which signals a bug rather than a business outcome.

## 4. Waitlist-promotion rule

- An enroll is checked in this order: invalid ID, already enrolled, already waitlisted, unknown learner, not eligible, seat free, waitlist has room, waitlist full. Duplicates and rejections are answered locally before the directory is consulted.
- An **ineligible learner cannot join the waitlist** (A-4). The waitlist therefore only holds learners who were eligible when they joined.
- When an enrolled learner drops, the seat is given to the **first eligible learner on the waitlist**, and only one learner is promoted per drop (A-9).
- A waiting learner who is found ineligible at promotion time, or missing from the directory, is **skipped and keeps their place** (A-5). This is the answer to "what happens when an ineligible learner reaches the front". It can only fire because eligibility is checked twice: a learner joins only if eligible (A-4), but completed courses can change while they wait, so promotion re-checks (A-3). Tests B-11 to B-14 exercise it.
- Dropping a waitlisted learner removes them and frees no seat, so nobody is promoted (A-10).

## 5. Concurrency and persistence

**In-process serialization.** One first-come-first-served gate (`FifoGate`) serializes all writes. The load, decide and save sequence is a single critical section, so a freed seat cannot be taken by another request before its promotion. Reads take no lock: they read the current immutable state, so a slow directory call never blocks a snapshot or the health check.

**Optimistic concurrency.** Saving is a compare-and-swap on the state reference. It succeeds only if the stored state is still the one the decision was made from. A conflict commits nothing and triggers a bounded retry from fresh state, with jittered backoff outside the lock.

**Why both.** Inside one process the lock already prevents conflicts, so the compare-and-swap is the guard for any other writer and the seam where a real database would use a version column. Using it alone would make many parallel requests on one offering conflict constantly, so the lock stays.

**Persistence.** In-memory only, as the assessment allows. State lives for the life of the process.

**Commit.** Once a decision is made, the save is not cancelled, so a request either commits fully or not at all and reports its real result.

## 6. Key assumptions and trade-offs

- **No starter project was supplied**, so the assessment's minimal-service fallback with an in-memory store is used; the clause about preserving a starter's locking pattern does not apply.
- **One offering, fixed capacity and prerequisites** from configuration (A-1, A-2). Eligibility is checked at enroll and again at promotion (A-3).
- **Bounded waitlist** (A-6), because an unbounded queue is not practical. Slots are shared, so retained learners hold them until they drop (L-3).
- **Known fairness gap (L-1).** Promotion happens only on a drop, so a seat that opens while every waiter has lost eligibility since joining (their completed-course data changed) can be taken by a newcomer ahead of a waiter who regains eligibility. Rare, because only eligible learners can join. It is documented and pinned by a test rather than fixed.
- **The queue is strictly first-in, first-out.** The write gate hands the lock to callers in the order they asked for it, so the waitlist order is the order requests reach the gate (A-6, tests C-9 to C-15, ADR-20). "Arrival" means the order the server sees requests; requests that race within microseconds have no meaningful absolute order.
- **Trust in the directory.** The service trusts what the directory reports (L-5). The lock is held during the directory call, which is acceptable in memory and a known limit for a remote directory (L-6).
- **No authentication** (L-8). Rate limiting is per address and reduces, but does not remove, the risk of one caller filling the waitlist (L-9).
- **Scope in tiers.** Tier 0 is the core. Tiers 1 to 3 add conflict retry, rate limiting, body limits, a directory retry decorator, request timeouts, metrics and health splits. All tiers are built. The assessment's 7 to 8 hour timebox was the reason for the tiering; see [requirements/build-and-delivery-plan.md](requirements/build-and-delivery-plan.md).

## 7. Structure

Four source projects (Domain, Application, Infrastructure, Api), a focused verification project, and a real-network end-to-end project. The source split is deliberate: it makes the dependency rule a compile-time fact, lets the storage be swapped without touching the rules, and lets the domain be tested without a web host. The alternatives and their costs are in [requirements/architecture-decisions.md](requirements/architecture-decisions.md) (ADR-1). The current solution has 5 verification tests and 3 network tests; the larger historical suite described in retained evidence is not present in this checkout.

## 8. Where to read more

- [REQUIREMENTS_SPECIFICATION.md](REQUIREMENTS_SPECIFICATION.md): index and traceability to the assessment's acceptance criteria.
- [requirements/domain-state-and-rules.md](requirements/domain-state-and-rules.md) to [requirements/verification-strategy.md](requirements/verification-strategy.md): the detailed rules, API, cross-cutting requirements and tests.
- [requirements/architecture-decisions.md](requirements/architecture-decisions.md): decision log.
