# Course Waitlist

A bounded ASP.NET Core service for **one course offering**: enroll, drop, and FIFO waitlist promotion. Built as an AI-assisted engineering assessment. See [SYSTEM_SYSTEM_DESIGN.md](SYSTEM_SYSTEM_DESIGN.md) for the design, [REQUIREMENTS_SPECIFICATION.md](REQUIREMENTS_SPECIFICATION.md) and [requirements/](requirements/) for the full specification, and [ENGINEERING_AI_RECORD.md](ENGINEERING_AI_RECORD.md) for how AI was used and verified.

## Prerequisites

- **.NET SDK 10 or newer** (the project targets `net10.0`). Verified on SDK 11.0.100 with runtimes 10.0.15 and 11.0.0.

## Setup

From the project root (the folder that contains `SeatAllocation.slnx`):

```
dotnet restore
```

## Run

```
dotnet run --project source/SeatAllocation.WebApi
```

The API listens on the URL printed at startup (`http://localhost:5217` with the default launch profile). **Swagger UI** is served at `/swagger` only when `ASPNETCORE_ENVIRONMENT` is `Development`, which is the default for `dotnet run`. In any other environment it is not mapped.

## Test

The solution contains five focused unit/in-process integration tests in `SeatAllocation.Verification` and three real-network end-to-end tests in `SeatAllocation.NetworkChecks`. The focused suite covers prerequisite and duplicate checks, skip-and-retain promotion, HTTP enrollment/drop behavior, invalid and repeated requests, and concurrent enrollment preserving capacity.

```
dotnet build SeatAllocation.slnx --no-incremental
dotnet test SeatAllocation.slnx
dotnet test SeatAllocation.Verification/SeatAllocation.Tests.csproj
dotnet test SeatAllocation.NetworkChecks/SeatAllocation.NetworkTests.csproj
```

Latest verification: `dotnet build SeatAllocation.slnx --no-incremental` succeeded with 0 warnings and 0 errors; `dotnet test SeatAllocation.slnx` passed all 5 focused tests and all 3 end-to-end tests. Files under `project-records/evidence/` record an earlier, larger test suite and are historical; their counts and coverage are not results for the current checked-in test projects.

## API

Base path `/api/v1`. Bodies are JSON. Errors are `application/problem+json` with a stable `code`.

| Method and path | Purpose |
|---|---|
| `POST /api/v1/enrollments` `{ "learnerId": "L-1" }` | Enroll, or join the waitlist when full (201 enrolled, 202 waitlisted) |
| `DELETE /api/v1/enrollments/{learnerId}` | Drop an enrolled learner (promotes the next eligible) or remove a waitlisted one (200) |
| `GET /api/v1/enrollments` | Snapshot: enrolled (sorted), waitlist (FIFO), seats remaining, version |
| `GET /health/live` | Liveness |
| `GET /health/ready` | Readiness (503 if the repository cannot be read) |
| `GET /health` | Alias of `/health/ready` |

The waitlist is strictly first-in, first-out: all writes pass through one first-come-first-served gate, so learners are queued and promoted in the order their requests reach it (tests C-9 to C-15).

Sample requests are in [SeatAllocationRequests.http](SeatAllocationRequests.http).

## Configuration

Settings are in `source/SeatAllocation.WebApi/appsettings.json`. Invalid values fail at startup and the error names the setting.
`appsettings.json` defines the `Offering` section only. Every other key below uses the code default when it is absent.

| Key | Meaning | Default |
|---|---|---|
| `Offering:CourseCode` | course code (required; A-11 format) | `MATH-201` (in `appsettings.json`) |
| `Offering:Capacity` | number of seats (≥ 1) | 30 (`appsettings.json`) |
| `Offering:MaxWaitlistSize` | waitlist limit (≥ 0; 0 = no waitlist) | 100 (`appsettings.json`) |
| `Offering:Prerequisites` | course codes a learner must have completed | `["MATH-101"]` (`appsettings.json`) |
| `Concurrency:MaxConflictRetries` | retries on an optimistic-concurrency conflict (0 to 10) | 3 |
| `Concurrency:ConflictBackoffBaseMs` | base of the jittered backoff | 20 |
| `Concurrency:ConflictBackoffCapMs` | cap of the jittered backoff (≥ base) | 1000 |
| `Api:MaxRequestBodyBytes` | request body limit | 4096 |
| `Api:RequestTimeoutSeconds` | request timeout (504 when exceeded); must exceed the worst-case directory retry budget (3.3 s with the defaults), or startup fails | 10 |
| `Api:RateLimit:PermitsPerWindow` | write-policy burst size per client address (POST, DELETE) | 60 |
| `Api:RateLimit:ReadPermitsPerWindow` | read-policy burst size per client address (GET) | 120 |
| `Api:RateLimit:WindowSeconds` | refill period: tokens refill to the burst size over this window | 60 |
| `Api:RateLimit:MaxTrackedClients` | bound on tracked client addresses (fails closed when full) | 10000 |
| `Resilience:Directory:MaxAttempts` | attempts per directory call (1 = no retry) | 3 |
| `Resilience:Directory:BaseDelayMs` / `MaxDelayMs` | backoff bounds | 100 / 1000 |
| `Resilience:Directory:PerAttemptTimeoutMs` | timeout for one directory attempt | 1000 |
| `Learners` | seeded learners (`Id`, `Completed`) | Development only |

`appsettings.Development.json` overrides `Offering:Capacity` to **1**, so the demo in `SeatAllocationRequests.http` can show the waitlist and promotion. Production keeps the capacity from `appsettings.json`.

## Demo learners

`appsettings.Development.json` seeds three learners: `L-1` (completed MATH-101, eligible), `L-2` (no prerequisites, ineligible), `L-3` (completed MATH-101, eligible). Production configuration has no seeded learners.

## Limitations

- **Queue fairness gap (L-1):** promotion happens only when an enrolled learner drops. Only eligible learners can join the queue, but a waiter can lose eligibility afterwards if their completed-course data changes. If a seat opens while every waiter is in that state, it stays open, and a newcomer's enroll request can take it ahead of a waiter who has since regained eligibility. This is rare.
- No authentication or authorization; any caller can enroll or drop any learner (L-8).
- In-memory state only: restart clears everything, and there is no audit history (L-2).
- Waitlist slots are shared, and retained learners hold slots until they drop (L-3).
- The directory call is made while the service lock is held. Dropping an enrolled learner while others wait returns 503 if the directory is down; nothing is changed, so retry later (L-6).
- The retry, concurrency and resilience paths are exercised with fault-injection test doubles only (L-7).
- Rate limits are per client address and per process; forwarded headers are not trusted (L-9).
- The full register, including open spec gaps from the final review (L-13), is in [requirements/build-and-delivery-plan.md](requirements/build-and-delivery-plan.md).
