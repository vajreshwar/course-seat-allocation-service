# 04 · HTTP API

| | |
|---|---|
| **Module** | `SeatAllocation.WebApi` (ASP.NET Core Minimal API, the composition root) |
| **Depends on** | [seat-workflow-and-ports.md](seat-workflow-and-ports.md) (`IEnrollmentService` and its results); [03](in-memory-storage-and-resilience.md) only to register the adapters |
| **Owns (IDs)** | `NFR-4` (API contract), `NFR-5` (global exception handling), `NFR-6` (input validation at the HTTP edge), `NFR-14` (health), `NFR-17` (request protection) |
| **Tiers** | Tier 0: endpoints, mapping, bodies, global handler, `/health`. Tier 1: rate limit, body-size limit, `409 concurrent_update`. Tier 2: request timeout, read/write limit split, 503. Tier 3: live/ready health split, `nosniff` header. |
| **Out of scope here** | business rules (01), concurrency (02), storage (03) |

**Work package WP-4 (independent given the `IEnrollmentService` contract):** implement the endpoints, mapping, global handler and pipeline against a **stub** `IEnrollmentService` that returns canned results. Done when tests H-1 to H-15 (Tier 0) in [verification-strategy.md](verification-strategy.md) pass. Tier 1 adds H-16 to H-20.

---

## 1. Endpoints

Base path `/api/v1`. Bodies are JSON. All errors are `application/problem+json` (RFC 9457).

| Method and path | Purpose | Tier |
|---|---|---|
| `POST /api/v1/enrollments` body `{ "learnerId": "..." }` | Enroll, or join the waitlist if full | 0 |
| `DELETE /api/v1/enrollments/{learnerId}` | Drop (enrolled or waitlisted) | 0 |
| `GET /api/v1/enrollments` | Snapshot: enrolled (sorted), waitlist (FIFO), seats remaining, version | 0 |
| `GET /health` | Alias of `/health/ready`: 200 when the offering can be read, else 503 | 0 |
| `GET /health/live` | Liveness: 200 whenever the process is up; checks no dependency | 3 |
| `GET /health/ready` | Readiness: 200 when the offering can be read, else 503 `health_unavailable` | 3 |
| `GET /openapi/v1.json` | OpenAPI document (Development only) | 0 |
| `GET /swagger` | Swagger UI over the OpenAPI document (Development only) | 3 |

`{learnerId}` is always a valid A-11 identifier, so it is safe in a path segment. Anything that is not one returns 400 `validation_failed` (or a route miss, §3).

## 2. HTTP input rules (NFR-6)

| Case | Result |
|---|---|
| `Content-Type` is not a JSON media type (a `charset` parameter is fine), **including a request that has a body but no `Content-Type`** | 415 `unsupported_media_type`. The framework also accepts `+json` types such as `application/merge-patch+json` and treats them as JSON; that is tolerated, not an error (L-13). |
| Body is empty, is not valid JSON, is not a JSON object, or `learnerId` has the wrong type (number, object, array, bool) | 400 `malformed_request` |
| `learnerId` is missing, `null`, blank, or fails A-11 | 400 `validation_failed` with `errors.learnerId` |
| Duplicate keys in the object | the **last** value wins (the `System.Text.Json` default). At most one learner is ever affected. |
| Property names | matched case-insensitively. Unknown properties are ignored. |
| Body larger than `Api:MaxRequestBodyBytes` | 413 `payload_too_large` (Tier 1) |
| A byte-order mark, UTF-16 or NUL bytes | implementation-defined, but **never 500** and never a state change |

Implementation notes: bind the body as a **nullable** DTO (`EnrollRequest?`), so a missing body reaches our code instead of a framework 400. Set `RouteHandlerOptions.ThrowOnBadRequest = true` explicitly, so malformed JSON takes the same path in Production as in Development. Rejected input is **never echoed** in a response or a log line.

## 3. Status-code mapping

| Outcome | HTTP | `code` | Tier |
|---|---|---|---|
| `Enrolled` | **201 Created** | `enrolled` | 0 |
| `Waitlisted` | **202 Accepted** | `waitlisted` | 0 |
| `RemovedFromWaitlist` | **200 OK** | `removed_from_waitlist` | 0 |
| `Dropped` | **200 OK** | `dropped` | 0 |
| `InvalidRequest` | 400 | `validation_failed` | 0 |
| malformed JSON or body | 400 | `malformed_request` | 0 |
| `UnknownLearner` | 404 | `learner_not_found` | 0 |
| `NotRegistered` | 404 | `not_registered` | 0 |
| `AlreadyEnrolled` | 409 | `already_enrolled` | 0 |
| `AlreadyWaitlisted` | 409 | `already_waitlisted` | 0 |
| `WaitlistFull` | 409 | `waitlist_full` | 0 |
| `NotEligible` | **422** | `not_eligible` | 0 |
| unsupported media type | 415 | `unsupported_media_type` | 0 |
| unknown route / wrong method | 404 / 405 | `not_found` / `method_not_allowed` | 0 |
| client cancelled the request | 499 (no body; `request_cancelled` is only the log meaning, since there is no body to carry it) | n/a | 0 |
| any unhandled exception | 500 | `internal_error` | 0 |
| `ConcurrentUpdate` | 409 | `concurrent_update` | 1 |
| request body too large | 413 | `payload_too_large` | 1 |
| rate limit exceeded | 429 + `Retry-After` | `rate_limited` | 1 |
| dependency unavailable after retries | 503 + `Retry-After` | `dependency_unavailable` | 2 |
| request exceeded the timeout | 504 | `request_timeout` | 2 |
| health check fails (repository read fails) | 503 | `health_unavailable` | 0 |

An over-long URL or header is rejected by the server (414 or 431) before our code runs and is not customized (L-10).

### 3.1 Why 409 for `waitlist_full`, and the one rule used

There is **no official status code for "capacity reached"**. RFC 9110 defines 409 as a conflict with the *current state* of the resource, which fits. Real APIs split between 409 and 422 for business-rule rejections, so consistency and a stable `code` matter more than the exact number. This API follows one rule:

| Status | Meaning here | Codes |
|---|---|---|
| 400 | the request is malformed or fails input validation | `validation_failed`, `malformed_request` |
| 404 | the thing addressed does not exist | `learner_not_found`, `not_registered`, `not_found` |
| **409** | the request is valid, but the **offering's current state** prevents it | `waitlist_full`, `concurrent_update` |
| **409** (the learner's own registration) | the request is valid, but the learner is already in the requested state | `already_enrolled`, `already_waitlisted` |
| **422** | the request is valid, but the **learner's own data** fails a rule | `not_eligible` |

If reviewers prefer 422 for `waitlist_full`, it is a one-line change in the table above.

### 3.2 Why 404 `not_registered` for a repeated drop

`DELETE /enrollments/{learnerId}` addresses the learner's registration. After a successful drop it no longer exists, so a repeat returns **404**, with nothing changed and no second promotion (INV-6).

| Option | Verdict |
|---|---|
| **404 `not_registered`** | **Chosen.** Standard REST semantics, unambiguous for a client, and the message states that nothing was changed. |
| 409 Conflict | Rejected: the request does not conflict with the offering's state; the learner is simply not there. |
| 200 or 204 on every repeat | Rejected: it hides client bugs (such as dropping the wrong ID), and the assessment asks for a *clear result*. |

The service keeps no history (L-2), so "never registered" and "already dropped" look the same. The `code` distinguishes `not_registered` (drop) from `learner_not_found` (enroll with an unknown learner).

---

## 4. Response bodies

**The body always states the outcome explicitly**, so a client never has to infer it from the status code. Success and error bodies share the `code` field, and clients branch on `code`.

### 4.1 Success

`POST` (201 or 202), same shape:

```json
{ "learnerId": "L-42", "code": "waitlisted",
  "message": "The course is full. Learner L-42 is number 3 on the waitlist.",
  "waitlistPosition": 3 }
```

When enrolled: `"code": "enrolled"` and `"waitlistPosition": null`.

`DELETE` (200):

```json
{ "learnerId": "L-7", "code": "dropped",
  "message": "Learner L-7 was dropped. Learner L-42 was promoted from the waitlist.",
  "promotedLearnerId": "L-42" }
```

`promotedLearnerId` is `null` when nobody was promoted, and always `null` for `removed_from_waitlist`.

`GET /api/v1/enrollments` (200): `{ courseCode, capacity, waitlistLimit, version, seatsRemaining, enrolled: [...sorted], waitlist: [...FIFO] }`.

| Field | Present on | Meaning |
|---|---|---|
| `learnerId` | POST, DELETE | the learner the request was about |
| `code` | POST, DELETE | machine-readable outcome, stable across releases |
| `message` | POST, DELETE | human-readable sentence |
| `waitlistPosition` | POST | 1-based position, or `null` if enrolled |
| `promotedLearnerId` | DELETE | who took the freed seat, or `null` |

### 4.2 Error

```json
{ "type": "https://tools.ietf.org/html/rfc9110#section-15.5.21",
  "title": "Learner is not eligible", "status": 422,
  "detail": "Learner L-42 has not completed all prerequisites for MATH-201.",
  "instance": "/api/v1/enrollments",
  "code": "not_eligible", "traceId": "4bf92f3577b34da6a3ce929d0e0e4736",
  "missingPrerequisites": ["MATH-101"] }
```

- `type` uses the framework's default RFC 9110 URIs. `instance` is the request path, **except for `validation_failed`, where it is omitted**: for a DELETE the path is exactly the rejected input, and 04 §2 says rejected input is never echoed. `traceId` is the W3C trace id, and **the same value appears in the log scope**.
- Validation errors add `"errors": { "learnerId": ["Learner ID must match ^[A-Za-z0-9][A-Za-z0-9._-]{0,63}$."] }`. The offending input is not echoed.
- A `code` for every status is added through `CustomizeProblemDetails`, so framework-generated errors (404, 405, 415) also carry one.
- **Every** response carries `X-Correlation-ID` (see §6). These headers are set in `Response.OnStarting` by the outermost middleware, because `UseExceptionHandler` clears the response.

### 4.3 Message templates

| `code` | Message |
|---|---|
| `enrolled` | `Learner {id} is enrolled.` |
| `waitlisted` | `The course is full. Learner {id} is number {n} on the waitlist.` |
| `already_enrolled` | `Learner {id} is already enrolled. Nothing was changed.` |
| `already_waitlisted` | `Learner {id} is already on the waitlist at position {n}. Nothing was changed.` |
| `waitlist_full` | `The course and its waitlist are both full. Nothing was changed.` |
| `not_eligible` | `Learner {id} has not completed all prerequisites for {course}.` |
| `learner_not_found` | `Learner {id} is not known.` |
| `dropped` | `Learner {id} was dropped.` plus ` Learner {x} was promoted from the waitlist.` or ` No one was promoted.` |
| `removed_from_waitlist` | `Learner {id} was removed from the waitlist. No seat was freed.` |
| `not_registered` | `Learner {id} is not enrolled or waitlisted. Nothing was changed. If you are retrying a drop, it has already taken effect.` |
| `concurrent_update` | `The request could not be completed because of concurrent activity. Nothing was changed. Please retry.` |

## 5. Client retry guidance

Both operations are **idempotent in effect**: repeating one never changes state a second time. Blind retries are safe, but a repeat may report that the first call already worked (`already_enrolled`, `already_waitlisted`, `not_registered`).

Two honest caveats: a retried `DELETE` has lost the original `promotedLearnerId`, and if the learner **re-enrolled** between the first drop and the retry, the retry drops them again. Clients that re-enroll must not retry old drops.

| Response | Retry? | Guidance |
|---|---|---|
| 200 / 201 / 202 | no | done |
| 400, 404, 422 | no | fix the request. A retried drop that gets `not_registered` has already taken effect. |
| 409 `already_*` | no | the request is already satisfied |
| 409 `waitlist_full` | later | only changes when a learner leaves |
| 409 `concurrent_update` | **yes** | nothing was committed; retry with a short backoff |
| 429 | **yes** | wait for `Retry-After` |
| 500, network timeout, no response | **yes** | the outcome is unknown, but retrying is safe (see above) |
| 503 (Tier 2) / 504 (Tier 2) | **yes** | wait for `Retry-After` where present |

---

## 6. NFR-5 Global exception handling and pipeline

**The pipeline, in this order** (the order matters):

1. **Correlation middleware:** accept an incoming `X-Correlation-ID` only if it matches `^[A-Za-z0-9._-]{1,64}$`. Otherwise generate a new one. Open a logging scope with `CorrelationId` and `TraceId`, and set the response headers through `OnStarting`.
2. **Security-headers middleware** (Tier 3): adds `X-Content-Type-Options: nosniff` through `OnStarting`, so the header survives the exception handler clearing the response.
3. **Exception handler** (`IExceptionHandler` + `AddProblemDetails`): the **single** place unhandled exceptions are caught.
4. **Status-code pages:** bare 404, 405 and 415 responses become `problem+json`.
5. **Body-size check** (Tier 1): rejects a `Content-Length` above the limit with 413.
6. **Routing**, then the **rate limiter** (Tier 1), then the **request timeout** (Tier 2), then the endpoints.

**Exception mapping**

| Exception | Response |
|---|---|
| `OperationCanceledException` while `RequestAborted` is set | 499 with no body; logged at Information |
| `BadHttpRequestException` with status 413 | 413 `payload_too_large` |
| `BadHttpRequestException` otherwise | 400 `malformed_request` |
| `ConcurrencyConflictException` (only if one escapes the service's own retry loop) | 409 `concurrent_update` |
| `DependencyUnavailableException` (Tier 2) | 503 `dependency_unavailable` + `Retry-After: 5` (a fixed 5 seconds); logged once at Error |
| anything else, including `DomainInvariantException` | 500 `internal_error` |

- The 500 body is **generic** ("An unexpected error occurred.") with `traceId` and `code`. It never contains the exception message, stack trace or type name outside Development.
- The exception is logged **once**, at Error, by our own handler with our own `EventId`. Tests assert on that event, because the framework may also log the exception.
- When the Tier 2 timeout is built, the handler must check the timeout feature **before** treating an `OperationCanceledException` as a client abort, otherwise a timeout would be misreported as 499.
- Nothing is thrown for business outcomes; they flow through the mapping table in §3.

## 7. NFR-17 Request protection

| Item | Decision | Tier |
|---|---|---|
| **Rate limit** | **Token bucket** per client address (ADR-17). Two buckets: `writes` (POST, DELETE) with burst `Api:RateLimit:PermitsPerWindow` (default 60) and `reads` (GET) with burst `Api:RateLimit:ReadPermitsPerWindow` (default 120). Each bucket refills at its burst size per `Api:RateLimit:WindowSeconds` (default 60), so a client may burst up to the limit and then sustain it. Each request costs one token. **Denied:** 429 `rate_limited` with `Retry-After` set to the seconds until the next token (at least 1). **Fail closed:** when `Api:RateLimit:MaxTrackedClients` addresses are tracked and none is idle for a full refill period, a new address is refused with 429 and not tracked. **Bounded memory:** clients idle for a full refill period are pruned at the cap; idle buckets are full again, so pruning changes nothing for them. | 1 |
| Partition key | The client address from `RemoteIpAddress`, normalized with `MapToIPv4()` **only** when it is an IPv4-mapped IPv6 address (`IsIPv4MappedToIPv6`); any other IPv6 address is kept whole, because `MapToIPv4()` would keep just its low 32 bits and make unrelated clients share a bucket. A missing address uses one shared `unknown` partition. **Forwarded headers (`X-Forwarded-For`) are ignored**, because trusting them would let a caller dodge the limit by spoofing; behind a proxy the operator must configure trusted forwarding (L-9). | 1 |
| What counts | **Every** request to `/api/v1/*` that reaches the limiter, including ones that end in 4xx (a request rejected earlier in the pipeline, an oversize `Content-Length` answered 413 before routing, is not charged), and including unknown routes and wrong methods, which match no endpoint: those are charged to `reads` for GET, HEAD and OPTIONS and to `writes` otherwise. Health and OpenAPI endpoints, and any path outside `/api/v1`, are excluded. | 1 |
| Rejection | 429 `rate_limited` as `problem+json`, with a `Retry-After` header **written by our own `OnRejected` handler** from the lease metadata. State is unchanged. Logged at Information with no IP address (A-12). | 1 |
| **Body-size limit** | `Api:MaxRequestBodyBytes` (default 4096). A `Content-Length` above it returns 413 before the body is read. Kestrel's own limit is set to the same value for chunked bodies in a real host; the in-memory test server does not enforce it (L-11). | 1 |
| **Request timeout** | `Api:RequestTimeoutSeconds` (default 10). Built-in request-timeouts middleware placed after routing; 504 `request_timeout`. The outcome is unknown if the commit had begun (the commit itself is not cancellable, 02 §5). Startup validation requires the timeout to exceed the worst-case directory retry budget (`DirectoryResilienceOptions.WorstCaseDuration`: every attempt at its timeout plus every backoff at its ceiling, 3.3 s with the defaults); otherwise startup fails and names `Api:RequestTimeoutSeconds`. | 2 |
| **Read/write split** | Separate `writes` (POST, DELETE) and `reads` (GET) policies. | 2 |
| `X-Content-Type-Options: nosniff` | Added to every response. | 3 |

Rate limiting reduces the chance of one caller filling the waitlist (L-3), but it is not a substitute for authentication (L-8).

## 8. NFR-14 Health

`GET /health/live` returns 200 whenever the process is up and checks nothing else. `GET /health/ready` returns 200 when `IOfferingRepository.GetAsync` succeeds, else 503 with `code` `health_unavailable`. `GET /health` is an alias of `/health/ready`. All three are **lock-free** (they never take the gate), so a slow directory cannot make them flap, and they are outside the rate limiter. The live/ready split is Tier 3.

## 9. Composition and OpenAPI

- `Program.cs` only composes modules: `AddApplication()`, `AddInMemoryInfrastructure()` (through `AddOfferingConfiguration`), the options, the exception handler and the pipeline above. It stays small (about 50 lines including comments). It declares `public partial class Program` so tests can host it.
- All services that hold state are **singletons** (02 §6). The `GlobalExceptionHandler` is a singleton by construction.
- The OpenAPI document describes every endpoint, request and response type, and every error status in the table above that an endpoint can return (declared with `Produces` and `ProducesProblem` metadata on each route; Development only). Swagger UI is served at `/swagger` in Development only.
