# 01 · Domain

| | |
|---|---|
| **Module** | `SeatAllocation.Core` (pure C#, **no references**: no I/O, logging or framework types) |
| **Depends on** | nothing |
| **Owns (IDs)** | `A-1` to `A-12`, `INV-1` to `INV-8`, `NFR-13` |
| **Tier** | 0 (core) |
| **Out of scope here** | HTTP, logging, directory lookups, locking, retries (see 02-04) |

**Work package WP-1 (independent):** implement the value objects, the `CourseOffering` aggregate and its immutable state, plus the domain tests D-1 to D-5 in [verification-strategy.md](verification-strategy.md). It needs no other module. Done when D-1 to D-5 pass and the invariant checker passes after every operation.

---

## 1. Assumptions and policy decisions

The assessment requires these to be stated explicitly.

| ID | Decision |
|---|---|
| **A-1** | One offering with an integer seat `Capacity` ≥ 1 and a `WaitlistLimit` ≥ 0, both set from configuration ([resilience-security-and-observability.md](resilience-security-and-observability.md) NFR-11). |
| **A-2** | **Prerequisite rule:** the offering lists zero or more prerequisite course codes. A learner is *eligible* iff they have completed **all** of them. An empty list means everyone is eligible. Codes are case-sensitive. |
| **A-3** | Eligibility is checked at two points: **at enroll time** and again **at promotion time**, because a learner's completed courses can change while they wait. |
| **A-4** | **Only eligible learners can enroll or join the waitlist.** An ineligible learner is rejected with `NotEligible`, even when the course is full, and is never added to the waitlist. |
| **A-5** | An ineligible learner cannot **join** the waitlist (A-4). A learner who joined while eligible may later be found ineligible at promotion time if their completed-course data changed. That learner is **skipped and retained**: they keep their position, are re-checked at every later seat opening, and the next eligible learner behind them is promoted instead. A learner who is **missing from the directory** at promotion time is treated the same way (skipped and retained). |
| **A-6** | **The waitlist is bounded** by `WaitlistLimit` (default 100; 0 means no waitlist). The config key is `Offering:MaxWaitlistSize` (05 NFR-11); `WaitlistLimit` is the domain name for the same value. When the course is full **and** the waitlist is at its limit, an eligible newcomer gets `WaitlistFull` and nothing changes. A slot frees when a waitlisted learner drops or is promoted. Skipped-and-retained learners still occupy slots until they drop (L-3). Queue order is the order in which requests are **committed**. In one process that is the order in which they acquire the service lock, and that lock (`FifoGate`) hands itself to callers strictly in the order they asked for it, so the waitlist is first-in, first-out in the order requests reach the gate (tests C-9 to C-15). |
| **A-7** | A learner is in **at most one** of {enrolled, waitlisted}. |
| **A-8** | A learner who dropped may enroll again. They are a new request, so if the course is full they join the **back** of the waitlist. |
| **A-9** | **Promotion happens only when an enrolled learner drops**, in the same atomic operation, and promotes **at most one** learner (one seat was freed). A learner whose eligibility is regained while a seat is already open is not promoted until a later drop (L-1). |
| **A-10** | `Drop` works for **both enrolled and waitlisted** learners. Dropping an *enrolled* learner frees a seat and triggers promotion. Dropping a *waitlisted* learner removes them from the queue; no seat is freed, nothing is promoted, and everyone behind them moves up one place. Dropping someone in neither state returns `NotRegistered` and changes nothing. |
| **A-11** | **Identifiers.** A learner ID and a course code must match `^[A-Za-z0-9][A-Za-z0-9._-]{0,63}$`: 1 to 64 ASCII letters, digits, `.`, `_` or `-`, starting with a letter or digit. The pattern is written with `$` for readability; in .NET `$` also matches before a trailing newline, so the implementation checks characters directly and any regex equivalent must use `\z`. Comparison is ordinal and **case-sensitive** (`L-1` and `l-1` are different learners). No normalization or trimming is applied, because the alphabet has nothing to normalize. This rejects `.`, `..`, `/`, whitespace, control, bidi and other Unicode characters, so every ID is safe to put in a URL path, a log line, a header and a JSON message. |
| **A-12** | Learner IDs are opaque and pseudonymous. The system stores and logs **no other personal data** (no names, emails or IP addresses). |

---

## 2. Domain model

### 2.1 Ubiquitous language

| Term | Meaning |
|---|---|
| **Offering** | The single course being enrolled into (aggregate root). |
| **Seat** | One unit of capacity. An offering has `Capacity` seats. |
| **Enrollment** | A learner holding a seat. |
| **Waitlist** | Ordered queue of eligible learners waiting for a seat. Position 1 is the front. |
| **Promotion** | Moving the first *eligible* waitlisted learner into a freed seat. |
| **Eligible** | The learner has completed all of the offering's prerequisites. |

### 2.2 Value objects (immutable, validated on creation, equality by value)

```
LearnerId       readonly record struct, ordinal, case-sensitive; TryCreate(string?, out LearnerId, out string error)
CourseCode      same rule as LearnerId (A-11)
Capacity        int >= 1
WaitlistLimit   int >= 0
Prerequisites   immutable, ordered, duplicate-free list of CourseCode (exposed as IReadOnlyList); built only by
                TryCreate(owner, rawCodes, out, out error), which also rejects the offering's own code;
                MissingFrom(completed) returns the exact missing codes (empty = eligible)
```

`TryCreate` returns an error message for user input instead of throwing. The throwing `Create` (on `LearnerId`, `CourseCode`, `Capacity`, `WaitlistLimit`) is for configuration and test code only; `Prerequisites` has no throwing form, so the Api composition root turns a failed `TryCreate` into a startup error. `LearnerId.TryCreate` always reports the single A-11 format message, so an error never echoes the rejected input; `CourseCode.TryCreate` reports a specific reason, because course codes come from configuration, not from callers.

### 2.3 The aggregate and its immutable state

```csharp
// All collections are System.Collections.Immutable types (part of the .NET base libraries).
sealed record OfferingState(
    long Version,                                  // starts at 0; +1 per committed state-changing operation (INV-8)
    ImmutableSortedSet<LearnerId> Enrolled,        // ordinal order; deterministic snapshots
    ImmutableList<LearnerId>      Waitlist);       // FIFO, index 0 = front

sealed class CourseOffering                        // aggregate root
{
    OfferingRules Rules { get; }                   // record(Code, Capacity, WaitlistLimit, Prerequisites): fixed, shared between instances
    OfferingState State { get; }                   // the current state value
    OfferingState LoadedFrom { get; }              // the state this instance was rehydrated from (used by the repository's CAS)
    bool          HasPendingChanges { get; }       // State is not LoadedFrom: the application saves only when true

    Registration  StatusOf(LearnerId id);          // pure read: NotRegistered | Enrolled | Waitlisted(position)
    EnrollOutcome Enroll(LearnerId id, IReadOnlySet<CourseCode> completed);
    DropOutcome   Drop(LearnerId id, Func<LearnerId, bool> isEligible);
    bool          IsEligible(IReadOnlySet<CourseCode> completed);   // A-2: used by the application to build the lookup for Drop

    static CourseOffering Rehydrate(OfferingRules rules, OfferingState state);   // O(1): shares the immutable state
    static OfferingState  EmptyState();                                          // version 0, nobody enrolled or waiting
}
```

**Why immutable state.** An operation computes a complete new `OfferingState` and swaps it in with **one assignment**. So an operation either applies fully or not at all, and a thrown exception can never leave a half-changed queue. Loading is O(1) (the same immutable value is shared, nobody can mutate it), and a failed save simply discards the new value. This is also what makes optimistic concurrency cheap and safe ([seat-workflow-and-ports.md](seat-workflow-and-ports.md) NFR-9).

**The aggregate performs no I/O.** `Drop` takes an eligibility lookup (`Func<LearnerId, bool>`) built by the application layer from data it already fetched, so promotion is synchronous, pure and easy to test.

### 2.4 Outcomes

```csharp
enum EnrollOutcomeKind { Enrolled, Waitlisted, AlreadyEnrolled, AlreadyWaitlisted, NotEligible, WaitlistFull }
record EnrollOutcome(EnrollOutcomeKind Kind, int? WaitlistPosition, IReadOnlyList<CourseCode> MissingPrerequisites);

enum DropOutcomeKind { Dropped, RemovedFromWaitlist, NotRegistered }
record DropOutcome(DropOutcomeKind Kind, LearnerId? Promoted, IReadOnlyList<LearnerId> Skipped);   // Skipped feeds the Warning log (A-5)
```

`Enroll` also reports `AlreadyEnrolled` and `AlreadyWaitlisted` so the aggregate stays the single place that knows the rules. The application layer may check `StatusOf` first to avoid a directory call (§3).

---

## 3. Behavior

### 3.1 Enroll: evaluated in this order, first match wins

| Step | Owner | Condition | Result | State change |
|---|---|---|---|---|
| 1 | application | null or invalid ID (A-11) | `InvalidRequest` | none |
| 2 | domain | already enrolled | `AlreadyEnrolled` | none |
| 3 | domain | already on the waitlist | `AlreadyWaitlisted` (with position) | none |
| 4 | application | learner not in the directory | `UnknownLearner` | none |
| 5 | domain | not eligible (A-2) | `NotEligible` (+ missing prerequisites) | none |
| 6 | domain | `Enrolled.Count < Capacity` | `Enrolled` | add to enrolled |
| 7 | domain | course full and `Waitlist.Count < WaitlistLimit` | `Waitlisted` (position = new count) | append to waitlist |
| 8 | domain | course full and `Waitlist.Count = WaitlistLimit` | `WaitlistFull` | none |

**Ordering rationale.**
- The local checks (2, 3) come **before** the directory lookup (4). So an already-registered learner gets a stable answer even if the directory has since lost them or is down, and repeated requests are idempotent.
- Eligibility (5) comes before the waitlist-size check (8), so an ineligible learner always hears `NotEligible` rather than `WaitlistFull`.
- The directory is called **only** when step 4 is reached.

### 3.2 Drop: evaluated in this order

| Step | Condition | Result | State change |
|---|---|---|---|
| 1 | null or invalid ID | `InvalidRequest` | none |
| 2 | on the waitlist | `RemovedFromWaitlist` | remove from the waitlist; learners behind move up; **no promotion** |
| 3 | enrolled | `Dropped` | remove from enrolled, **then** promote (§3.3) in the same atomic operation |
| 4 | neither (never seen, or already dropped) | `NotRegistered` | none |

Repeating a drop is safe: the second call finds the learner in neither state and returns `NotRegistered`, with no second promotion. A drop **never calls the directory** unless step 3 runs with a non-empty waitlist.

### 3.3 Promotion (inside `Drop`, step 3)

1. Scan the waitlist from the front.
2. Take the **first** learner who is currently eligible (A-3, A-5). Learners who are not eligible are skipped and **keep their place**.
3. Remove them from the waitlist, add them to enrolled, and report them as `Promoted`.
4. If nobody is eligible, or the waitlist is empty, the seat stays open and `Promoted` is `null`.
5. Promote **at most one** learner per drop (A-9).

A waitlisted learner missing from the lookup is treated as ineligible (A-5). Promotion never throws for that reason.

---

## 4. Invariants (must hold after **every** operation, including failed ones)

| ID | Invariant |
|---|---|
| **INV-1** | `Enrolled.Count ≤ Capacity` |
| **INV-2** | `Enrolled ∩ Waitlist = ∅` (A-7) |
| **INV-3** | The waitlist has no duplicates |
| **INV-4** | Waitlist order is stable: a learner's position only improves (when someone ahead leaves or is promoted). It never worsens. |
| **INV-5** | Every enrolled learner was eligible at the moment they were enrolled or promoted. |
| **INV-6** | Failed or no-op requests (invalid, duplicate, unknown, ineligible, waitlist full, not registered) change **no** state and do not advance `Version`. |
| **INV-7** | `Waitlist.Count ≤ WaitlistLimit` |
| **INV-8** | `Version` increases by exactly 1 for each committed operation that changed state, and never otherwise. |

The aggregate enforces these itself. If an operation would violate one (which means a bug), it throws `DomainInvariantException` instead of continuing in a corrupt state.

---

## 5. Data structures and complexity (NFR-13)

Let **E** = enrolled count (≤ Capacity), **W** = waitlist length (≤ WaitlistLimit, default 100), **p** = prerequisite count (small).

| Operation | Structure used | Cost |
|---|---|---|
| Repository load / save | immutable `OfferingState` shared by reference | **O(1)** (no copy) |
| Is enrolled? | `ImmutableSortedSet.Contains` | O(log E) |
| Is waitlisted, and at what position | `ImmutableList.IndexOf` | O(W) |
| Join waitlist | `ImmutableList.Add` | O(log W) |
| Promote the first eligible (usual case: the front) | scan from the front, then `RemoveAt` | O(k · p + log W), k = learners skipped (normally 0) |
| Drop a waitlisted learner | `IndexOf` + `RemoveAt` | O(W) |
| Enroll / drop an enrolled learner | `ImmutableSortedSet.Add` / `Remove` | O(log E) |
| Snapshot | the immutable value is already a consistent snapshot | O(1) to take, O(E + W) to render |
| Eligibility check | `Prerequisites.MissingFrom` | O(p) |

**Why this choice.** The hot paths (enroll, promote the front, load, save, snapshot) are O(1) or O(log n). The only linear operations are position lookup and drop-from-the-middle, and they are bounded by `WaitlistLimit`. At W ≤ 100 a linear scan over the list costs well under a microsecond. Nothing is copied per request, so there is no second source of truth to keep in sync.

**Alternatives considered**

| Option | Why not |
|---|---|
| Mutable `List` + `HashSet`, copied on every load and save | O(E + W) copying per request, `RemoveAt(0)` shifts the list, and the duplicate-tracking set is a second source of truth that INV-3 would have to police. |
| `LinkedList` + `Dictionary<LearnerId, Node>` | O(1) removal, but position lookup is still O(W), and the structure is mutable, so safe copies are O(W) node allocations. |
| `ImmutableList` + an extra `ImmutableDictionary` index | Makes membership O(log W), at the price of a second structure to keep consistent. Not worth it at W ≤ 100. |
| Sequence-number keyed sorted map (rank by tombstones) | Needs an order-statistics tree to answer "position" quickly. Over-engineered for this size. |

**Known deviation: the invariant check.** After each state change `CourseOffering` re-checks INV-1, INV-2, INV-3 and INV-7 with an O(E + W) pass (`ToHashSet`, `Any(Contains)`), so a commit costs O(W) rather than the O(log W) in the table above. This is deliberate: it is the defensive guard that turns a bug into `DomainInvariantException` instead of corrupt state (D-4), W is bounded by `WaitlistLimit` (default 100), and an incremental check would be a second implementation of the rules to keep in sync. Revisit with the scale-up path below.

**Scale-up path (not built).** If `WaitlistLimit` were raised past about 10,000, add an `ImmutableDictionary<LearnerId, long>` join-sequence index for O(log W) membership and removal. The domain API would not change.

**Directory cost.** Promotion needs eligibility data for the waitlist. The application fetches it in **one bulk call, only when an enrolled learner drops and the waitlist is non-empty**, so it is O(W) ids per such drop, bounded by `WaitlistLimit`. Fetching in small front-of-queue chunks would cut this further, but is not built (L-5).

---

## 6. Domain errors

- Business outcomes are returned as outcomes (§2.4), never thrown.
- `DomainInvariantException` signals a bug (an operation that would break an invariant). It maps to HTTP 500.
- Value-object creation from user input returns an error message (`TryCreate`). Constructors and factories used with configuration throw `ArgumentException`.
- No method returns `null` for a collection.
