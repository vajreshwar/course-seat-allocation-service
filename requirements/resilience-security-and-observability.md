# 05 · Cross-cutting requirements

| | |
|---|---|
| **Applies to** | every module |
| **Depends on** | nothing (it constrains the others) |
| **Owns (IDs)** | `NFR-1` logging, `NFR-3` null and exception handling, `NFR-7` design and clean code, `NFR-8` comments, `NFR-10` security and privacy, `NFR-11` configuration, `NFR-15` modularity, `NFR-18` metrics, `NFR-19` build reproducibility |
| **Tiers** | Tier 0 unless a section says otherwise |

**Work package WP-5 (scaffolding, do first):** create the solution, the five projects (four `src`, one `tests`), `Directory.Build.props`, `.editorconfig`, the logging setup and the options classes with startup validation. Done when `dotnet build` is clean (0 warnings) and the configuration tests (H-14) pass.

---

## NFR-1 Structured logging

- Use `Microsoft.Extensions.Logging` with **message templates** (never string interpolation), so every value is a queryable property.
- Use **`[LoggerMessage]` source-generated** methods with stable `EventId`s, defined in the project that logs: `EnrollmentLog` in Application (`Logging/`, events 1001 to 1031), `RateLimitLog` and the global exception handler in Api (1040, 1050, 1099), and `ResilienceLog` in Infrastructure (1060, 1061). The Domain project never logs.
- Console output uses the **JSON formatter** with `IncludeScopes = true` (otherwise the correlation scope never prints), one JSON object per line.
- Business-event properties: `CourseCode`, `LearnerId`, `Outcome`, `WaitlistPosition`, `PromotedLearnerId`. Elapsed time is not a log property: it is recorded as the operation-duration histogram in NFR-18, which avoids a second clock read on the log path.
- **Correlation:** every request runs inside a scope holding `CorrelationId` and `TraceId`; the same `TraceId` value is returned as `traceId` in error bodies ([04](http-contract.md) §4.2).
- **Privacy (A-12):** log learner IDs only. Never log request bodies, headers, IP addresses or exception details sent to clients. IDs are whitelisted (A-11), so they cannot forge log lines.
- No `Console.WriteLine`.

| EventId | Event | Level | Tier |
|---|---|---|---|
| 1001 | Enrolled | Information | 0 |
| 1002 | Waitlisted | Information | 0 |
| 1003 | Dropped | Information | 0 |
| 1004 | RemovedFromWaitlist | Information | 0 |
| 1005 | Promoted | Information | 0 |
| 1010 | Rejected (duplicate, ineligible, unknown, full, not registered): expected outcomes, not faults | Information | 0 |
| 1020 | SkippedAtPromotion (A-5), including a learner missing from the directory | Warning | 0 |
| 1050 | RequestCancelled by the client | Information | 0 |
| 1099 | UnhandledException (logged **once**, in the global handler, with the exception) | Error | 0 |
| 1030 | ConflictRetry (attempt, maximum) | Warning | 1 |
| 1031 | ConflictRetriesExhausted | Warning | 1 |
| 1040 | RateLimited (policy name and HTTP method only, no IP address) | Information | 1 |
| 1060 | DirectoryRetry (attempt, maximum, reason) | Warning | 2 |
| 1061 | DirectoryUnavailable | Error | 2 |

## NFR-3 Null handling and exception handling

- **Nullable reference types enabled**; nullability is part of every signature (`string?` where null is legal). `TreatWarningsAsErrors`.
- **Guard clauses** at public boundaries (`ArgumentNullException.ThrowIfNull`) for programmer errors (constructor and DI arguments).
- **Exceptions versus results:**
  - Expected business outcomes and bad user input → **results**, never exceptions.
  - Programmer errors and impossible states → exceptions (`ArgumentException`, `DomainInvariantException`). They indicate bugs and surface as 500.
  - Infrastructure failures → propagate (Tier 2 retries transient ones). Adapters never swallow exceptions.
- No empty `catch`. Only catch **specific** exception types (`ConcurrencyConflictException`, the Polly-wrapped transient ones). `catch (Exception)` appears only in the global handler. Rethrow with `throw;`, never `throw ex;`.
- Nothing returns `null` for a collection; use an empty one.

## NFR-7 Design and clean code

- **DDD:** aggregate root with invariants, value objects, ubiquitous language ([01](domain-state-and-rules.md)), a repository port, an application service for orchestration. The domain contains no I/O.
- **Clean code:** intention-revealing names, small single-purpose methods (about ≤ 20 lines), guard clauses over deep nesting, immutable records and `readonly` fields, no magic strings or numbers (enums and constants), no static mutable state, no boolean-flag parameters.
- **SOLID:** single responsibility per class, depend on abstractions at layer edges, constructor injection only.
- **Abstraction budget:** an interface exists only if it isolates I/O (the two ports) or has a second implementation. No one-implementation "manager" or "helper" interfaces.
- **Tooling:** `.editorconfig`, `Nullable=enable`, `TreatWarningsAsErrors=true`, `AnalysisLevel=latest-recommended` for the production projects only (test projects keep default analysis; ADR-19), `EnforceCodeStyleInBuild=true`, shared settings in `Directory.Build.props`. Target framework **`net10.0`** (the LTS release; the installed SDK builds it and the 10.0 runtime is present). The `tests` project gets `InternalsVisibleTo` access to the modules.

## NFR-8 Comments and documentation

- **XML doc comments** (`///`) on every public type and member: what it does and its contract (nulls, exceptions, thread-safety).
- **Inline comments explain *why*, not *what***: invariants, policy decisions, concurrency reasoning. Cite spec IDs where a rule comes from, for example `// A-5: skip and retain, keep position, try the next learner`.
- No commented-out code. No TODO without an `L-` reference.
- `RUNBOOK.md`: setup, run and test commands, API examples, limitations summary (at most 10 bullets).

## NFR-10 Security and privacy (within scope)

- No secrets in code or configuration. No sensitive data in logs (A-12). No secrets or personal data in prompts or in the AI record ([07](ai-assisted-development-process.md)).
- Internal errors are never leaked to clients ([04](http-contract.md) §6). All input is validated at the edge (A-11, NFR-6). Untrusted header values (`X-Correlation-ID`) are validated before use.
- **Authentication and authorization are out of scope** (identity integration is excluded by the assessment). The API assumes a trusted caller (L-8).
- Runtime packages are kept to the minimum in the table below.

## NFR-11 Configuration

All settings come from `appsettings.json` via the **Options pattern**, validated at startup (`ValidateOnStart`). An invalid value **fails fast** with a message naming the setting. Nothing tunable is hard-coded. Defaults are set with property initializers on the options classes (the binder otherwise yields 0).

```json
{
  "Offering": { "CourseCode": "MATH-201", "Capacity": 30, "MaxWaitlistSize": 100, "Prerequisites": [ "MATH-101" ] },
  "Concurrency": { "MaxConflictRetries": 3, "ConflictBackoffBaseMs": 20, "ConflictBackoffCapMs": 1000 },
  "Api": { "MaxRequestBodyBytes": 4096, "RequestTimeoutSeconds": 10, "RateLimit": { "PermitsPerWindow": 60, "WindowSeconds": 60 } }
}
```

The shipped `appsettings.json` defines only the `Offering` section. The other sections above show the **code defaults** that apply when a key is absent, and any of them can be overridden in configuration.

| Setting | Rule | Default | Tier |
|---|---|---|---|
| `Offering:CourseCode` | valid per A-11 | required | 0 |
| `Offering:Capacity` | integer ≥ 1. **This is the number of seats.** | required | 0 |
| `Offering:MaxWaitlistSize` | integer ≥ 0 (0 = no waitlist) | 100 | 0 |
| `Offering:Prerequisites` | valid course codes, no duplicates, **must not contain the offering's own code** | empty | 0 |
| `Concurrency:MaxConflictRetries` | integer 0 to 10 | 3 | 1 |
| `Concurrency:ConflictBackoffBaseMs` | integer ≥ 0 | 20 | 1 |
| `Concurrency:ConflictBackoffCapMs` | integer ≥ `ConflictBackoffBaseMs` | 1000 | 1 |
| `Api:MaxRequestBodyBytes` | integer ≥ 1 | 4096 | 1 |
| `Api:RateLimit:PermitsPerWindow` / `ReadPermitsPerWindow` (token-bucket burst sizes) and `WindowSeconds` (refill period) | integers ≥ 1 | 60 / 120 / 60 | 1 |
| `Api:RateLimit:MaxTrackedClients` | integer 1 to 1000000: most client addresses tracked at once; idle clients are pruned at the cap (04 §7) | 10000 | 1 |
| `Api:RequestTimeoutSeconds` | integer ≥ 1, and **greater than the worst-case directory retry budget** (3.3 s with the `Resilience:Directory` defaults; 04 §7) | 10 | 2 |
| `Resilience:Directory:MaxAttempts` / `BaseDelayMs` / `MaxDelayMs` / `PerAttemptTimeoutMs` | 1 to 10 / ≥ 0 / ≥ `BaseDelayMs` / ≥ 1 | 3 / 100 / 1000 / 1000 | 2 |

- **Demo data:** `appsettings.Development.json` holds a `Learners` array (`{ "Id": "L-1", "Completed": ["MATH-101"] }`). Production configuration has none.
- **Array caveat:** configuration arrays merge **by index** across layered files, so `Prerequisites` is defined only in the base `appsettings.json`, never overridden.

## NFR-15 Modularity

- **Separate modules with narrow public surfaces.** Each layer is its own project and its types are `internal` by default. Public: the Domain aggregate, value objects and outcomes; the Application service interface, ports, results and `OfferingMetrics`; the Infrastructure DI extensions and `DirectoryResilienceOptions`; the Api `Program` only, **plus** the few extra public types listed and locked by test X-3 in ADR-18 (the Api options classes, `ConcurrencyOptions`).
- **One DI extension per module** (`AddApplication()`, `AddInMemoryInfrastructure()`, plus `AddResilientLearnerDirectory()` for the Tier 2 decorator), so `Program.cs` only composes modules.
- **Endpoints, exception handling, correlation, protection and health are separate folders and classes** in the Api project. Any of them can be removed or replaced without touching the others.
- **Swappable adapters:** replacing the in-memory store means adding one project that implements the two ports and changing one DI line.
- **No cycles, no shortcuts:** dependencies follow the diagram in [REQUIREMENTS_SPECIFICATION.md](../REQUIREMENTS_SPECIFICATION.md). Application never references Infrastructure or Api.
- **File discipline:** one public type per file, named after the type, grouped by feature or concern. Tests mirror the source structure.
- **Verified, not just promised:** architecture tests X-1 to X-3 ([06](verification-strategy.md)) check the references (Tier 1).
- **Why four source projects** is justified in [architecture-decisions.md](architecture-decisions.md) (ADR-1).

## Packages

| Project | Packages | Tier |
|---|---|---|
| Domain | none | 0 |
| Application | `Microsoft.Extensions.Logging.Abstractions`, `Microsoft.Extensions.DependencyInjection.Abstractions`, `Microsoft.Extensions.Options` | 0 |
| Infrastructure | `Microsoft.Extensions.DependencyInjection.Abstractions`, `Microsoft.Extensions.Logging.Abstractions`, `Microsoft.Extensions.Options` | 0 |
| Infrastructure | `Polly.Core` (`Microsoft.Extensions.Resilience` is not used) | 2 |
| Api | the ASP.NET Core shared framework, `Microsoft.AspNetCore.OpenApi`; `Swashbuckle.AspNetCore.SwaggerUI` (Development only UI) | 0 |
| Tests | `xunit` and its runner, `Microsoft.NET.Test.Sdk`, `Microsoft.AspNetCore.Mvc.Testing`. Log assertions use small hand-written capturing loggers (`CapturingLoggerProvider`, `CapturingLogger<T>`), so `Microsoft.Extensions.Diagnostics.Testing` is not needed. | 0 |
| Tests | `Microsoft.Extensions.TimeProvider.Testing` (`FakeTimeProvider`) | 1 |
| Tests | `coverlet.collector` | 3 |

Versions are pinned exactly in `Directory.Packages.props` (Tier 3). It also pins two packages no project references directly: `Microsoft.OpenApi` (to 2.7.6, replacing the vulnerable 2.0.0 that `Microsoft.AspNetCore.OpenApi` brings in, ADR-15) and `System.Collections.Immutable`. The concrete versions are the ones in that file (no floating range is used). The target is `net10.0`, so every package must support it.

## NFR-18 Metrics (Tier 3, built)

Instruments only, using `System.Diagnostics.Metrics`, with the meter created through `IMeterFactory` (a static meter leaks across parallel test hosts). Counters for operations by `outcome`, promotions, conflicts, retries and rate-limit rejections, plus gauges that read the last published immutable state without taking the gate. No exporter. Tags use only enum values, never learner IDs. Not required by the assessment; built after Tiers 0 to 2 (`Application/Telemetry/OfferingMetrics.cs`, registered by `AddApplication()`).

## NFR-19 Build reproducibility (Tier 3, built)

Central package management (`Directory.Packages.props`), `dotnet list package --vulnerable --include-transitive` clean, a coverage report from `coverlet`, `X-Content-Type-Options: nosniff`, and a `/health` live/ready split. A `global.json` is **not** used, because pinning the SDK to 11.x would stop reviewers with SDK 10 from building. Document "requires .NET SDK 10 or newer" in the README instead.
