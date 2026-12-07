# Implementation Plan: Issue a Policy (R02)

**Branch**: `feat/003-issue-policy` | **Date**: 2026-12-06 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `especificacion/003-issue-policy/spec.md`

## Summary

An agent issues a policy from a valid quote. The policy copies the quote's cover, term and
premium, and the issue is recorded as the first premium movement with who, when and why. The
agent can also find a saved quote by its reference.

- **Shape**: a new **Policy** module (Contracts, Domain, Application, Infrastructure), the
  second module of Principle IX. It reads quotes only through one new Quoting contract
  operation, `FindQuoteAsync` (research P-01, P-02).
- **Rules**: one clock reading per request. Field errors (agent name, missing reference) are
  reported together with at most one quote error, in the order not found → already issued →
  expired → start date passed (P-07).
- **Data**: three append-only tables owned by Policy (`Policies`, `PolicyVersions`,
  `PremiumMovements`) in the same SQLite file, with their own migration history. A unique index
  on the quote reference gives "at most one policy per quote", even for concurrent requests
  (P-04, P-05).
- **API**: `GET /api/policy-options`, `GET /api/quotes/{reference}` and `POST /api/policies`,
  with new error codes and statuses 400/409/422/404 (P-08, P-09).
- **UI**: the agent's name in the header, remembered by the browser. An "Issue policy" action on
  the quote result and on a new "Find quote" page (P-14).

Details and alternatives are in [research.md](research.md).

## Technical Context

**Language/Version**: C# 14 / .NET 10 (SDK 10.0.401); TypeScript / Angular 20+, as R01

**Primary Dependencies**: as 002. The Policy module's projects get the same packages as
Quoting's:
- Policy.Application: DI abstractions.
- Policy.Infrastructure: EF Core Sqlite and options binding.

Each arrives in its own `deps` increment. No new frontend packages.

**Storage**: the existing SQLite file. Three new tables owned by Policy, with history table
`__EFMigrationsHistory_Policy`; `Quotes` is unchanged ([data-model.md](data-model.md)).

**Testing**:
- Backend, as 002: xUnit v3 on Microsoft.Testing.Platform, `WebApplicationFactory`, SQLite
  in-memory, `FakeTimeProvider`.
- A temporary SQLite file for the concurrency test (P-15).
- Frontend: the Angular unit tests, as R01.

**Target Platform**: as R01

**Project Type**: web application (Angular SPA + .NET Web API)

**Performance Goals**: issue and lookup respond within 2 s (SC-005); in practice a few
milliseconds on SQLite.

**Constraints**:
- **Unchanged**: every R01 behavior, and every 002 rule. 001's operations and payloads are
  untouched.
- **Append-only**: no UPDATE or DELETE path for policies, versions or movements, in code or in
  the database.
- **One write**: a policy, its version and its movement are saved in one transaction.
- **No dates or limits computed in the browser**: today, validity and the name limit come from
  the API.

**Scale/Scope**:
- Backend: 1 new module (4 production projects, 1 test project), 3 tables, 1 new Quoting
  operation, 3 endpoints, 7 error codes.
- Frontend: 6 new frontend files and 1 changed component.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principle | Gate | Status |
|-----------|------|--------|
| I. Specification First | Spec with measurable criteria and both clarifications answered. Contracts (OpenAPI, error codes, module interface) are written before code | PASS |
| II. Small Incremental Changes | The delivery sequence below has one kind per increment. Generated projects and packages are isolated. Each UI increment is complete, so no feature flag is needed (P-14) | PASS |
| III. Business Rules Proven by Tests | Issue copies the premium (SC-001 over RC-01..RC-11) and has date boundaries: validity day and day after, start date today and yesterday, leap-day term. No new rating rule | PASS |
| IV. Traceable, Immutable Premium Movements | Issue movement with who, when and why. Triggers reject UPDATE and DELETE on all three tables. Status is derived, so no row is ever updated (P-05, P-06) | PASS |
| V. One Error Contract | 7 new codes in [contracts/error-codes.md](contracts/error-codes.md) before code. The catalogue check covers every feature's catalogue (P-10) | PASS |
| VI. Shift Left | The catalogue and OpenAPI checks are extended before the code that needs them. Acceptance coverage is enforced when the spec leaves Draft | PASS |
| VII. Design for Verification | Every increment's tests carry `003:` IDs. Deterministic concurrency test (P-15). Scenario data in `tests/scenarios/r02-*.json` | PASS |
| VIII. Continuous Code Quality Loop | **High** risk tier: premium movements, persistence and triggers, the error contract, concurrency. Quality loop + `verification-reviewer` + human review. Frontend increments are standard tier | PASS |
| IX. Modular Monolith | Policy is its own module with its own tables, context and migrations. It reaches Quoting only through `Quoting.Contracts`. Hosts stay logic-free (P-03, P-09). AR-1..AR-5 apply automatically | PASS |

**Post-design re-check (after Phase 1)**: PASS. Three hazards were found and resolved in
research:
- The 002 pin "exactly one DbContext" and the byte-exact OpenAPI golden file would fail when
  Policy arrives. They change, with the code that causes the change, in the same increment
  (P-11, P-13).
- The R01 contract test asserts exactly 001's operations. It is relaxed to "001's operations
  present" plus "nothing undocumented" before any endpoint lands (P-11).
- Registering the business calendar twice would create two calendars; `TryAdd` prevents it
  (P-12).

## Project Structure

### Documentation (this feature)

```text
especificacion/003-issue-policy/
├── spec.md                     # /speckit-specify + clarifications
├── plan.md                     # This file
├── research.md                 # Phase 0 (P-01..P-15)
├── data-model.md               # Phase 1: tables, triggers, domain, derived status
├── quickstart.md               # Phase 1: how to prove it
├── contracts/
│   ├── openapi.yaml            # Phase 1: getPolicyOptions, getQuoteToIssue, issuePolicy
│   ├── error-codes.md          # Phase 1: 7 server codes, 3 client-only codes
│   └── policy-module.md        # Phase 1: IPolicyModule, IQuotingModule.FindQuoteAsync, registration
├── checklists/
│   └── requirements.md
└── tasks.md                    # Phase 2 (/speckit-tasks)
```

### Source Code (repository root)

```text
Northgate.slnx                                   # + Policy projects
CLAUDE.md                                        # modules: Quoting and Policy; append-only covers policies
scripts/check-error-catalog.ps1                  # every catalogue, every *ErrorCode.cs (P-10)

src/backend/
├── Northgate.Api/                               # host: HTTP only
│   ├── Program.cs                               # + AddPolicyModule, MigratePolicyDatabase
│   ├── Policies/                                # IssuePolicyEndpoint, PolicyOptionsEndpoint, DTOs
│   ├── Quotes/                                  # + QuoteToIssueEndpoint (GET /api/quotes/{reference})
│   └── Errors/ProblemResults.cs                 # + Policy errors with the status per failure kind
└── Modules/
    ├── Quoting/
    │   ├── Northgate.Quoting.Contracts/         # + IQuotingModule.FindQuoteAsync
    │   ├── Northgate.Quoting.Domain/            # + Quote.TryParseReference
    │   ├── Northgate.Quoting.Application/       # + FindQuoteAsync
    │   └── Northgate.Quoting.Infrastructure/    # + IQuoteStore.FindAsync in QuoteStore
    └── Policy/
        ├── Northgate.Policy.Contracts/          # IPolicyModule, records, PolicyErrorCode
        ├── Northgate.Policy.Domain/             # Policy, PolicyVersion, PremiumMovement, IssuableQuote, AgentName
        ├── Northgate.Policy.Application/        # PolicyModule (internal), IPolicyStore
        └── Northgate.Policy.Infrastructure/     # PolicyDbContext, configurations, MoneyCentsConverter,
                                                 # Migrations/ (history __EFMigrationsHistory_Policy),
                                                 # PolicyStore, PolicyModuleRegistration

src/frontend/src/app/
├── app.html, app.routes.ts                      # header name field; route /quotes/find
├── core/agent-name.ts, core/agent-name-field.ts
├── core/api/api-models.ts, error-messages.ts    # + policy types, + new client codes
├── policies/policy-api.ts, issue-policy.ts, issued-policy.ts
└── quotes/quote-lookup.ts, quote-result.*       # + issue action

tests/
├── scenarios/r02-issue-cases.json               # issue boundaries (validity, start date, leap day)
└── backend/
    ├── Modules/Policy/Northgate.Policy.Tests/   # domain rules, use case, store, triggers, concurrency
    ├── Modules/Quoting/Northgate.Quoting.Tests/ # + FindQuoteAsync
    ├── Northgate.Api.Tests/                     # + Policies/ endpoint tests, contract tests for 003
    └── Northgate.ArchitectureTests/             # AR-3 pin: two contexts; diagram subgraph policy
```

**Structure Decision**: Policy mirrors Quoting under `src/backend/Modules/Policy/`, with tests
under `tests/backend/Modules/Policy/`. The host gains one folder per resource. The frontend adds
a `policies/` feature folder next to `quotes/`.

## Delivery sequence (Principle II increments)

Tooling first, then Quoting's small addition, then Policy from the domain outwards, then the
host, then the UI, then guidance. Every increment has one kind, is green and is committed.
[tasks.md](tasks.md) expands this.

1. `docs`: this plan and its artifacts.
2. `build`: the error-catalogue check reads every catalogue and every `*ErrorCode.cs` (P-10).
   `test`: the R01 OpenAPI test checks that 001's operations are present, and that every
   published operation is in some feature contract (P-11).
3. `behavior`: `IQuotingModule.FindQuoteAsync` with reference normalisation. Tests in
   Quoting.Tests cover 003:EC-006 and EC-007.
4. `generated`: the four Policy projects and Policy.Tests, plus `dotnet sln add`. `build`:
   project references (P-01). `deps`: DI abstractions for Application; EF Core Sqlite and
   options binding for Infrastructure.
5. `behavior`: Policy domain. `Policy.Issue` with the name, expiry and start-date rules and
   their order. Version 1 and the issue movement. Tests first: 003:FR-002, FR-003, FR-006,
   FR-008..FR-011, FR-014, FR-018, FR-019, EC-001, EC-004, EC-005, EC-010..EC-012, and SC-001
   over RC-01..RC-11 (`tests/scenarios/r02-issue-cases.json`).
6. `behavior`: Policy persistence. `PolicyDbContext`, configurations, the first migration
   (tables, unique indexes, append-only triggers, own history table) and `PolicyStore`. The AR-3
   production pin changes to two contexts in this increment. Tests: FR-012, FR-013, EC-007 (an
   R01/002 database gains the Policy tables with its quotes intact), EC-009. **High risk.**
7. `behavior`: the `IssuePolicyAsync` use case, `FindQuoteToIssueAsync` and
   `PolicyModuleRegistration`. Tests in Policy.Tests: FR-001, FR-004, FR-005, FR-015, FR-017,
   EC-002, EC-003, EC-008.
8. `behavior`: host for issuing. `ProblemResults` for Policy errors, `GET /api/policy-options`,
   `POST /api/policies`, wiring in `Program.cs`, the 003 contract test, and every refusal
   status (400/409/422) tested with the code that maps it. The `/openapi/v1.json` golden case
   is re-recorded (only it). Tests: US1-AS1..AS4, US2-AS1..AS7, FR-016, SC-006. **High risk.**
   Then, per story: the concurrent race (SC-002, P-15), and later `GET /api/quotes/{reference}`
   with US3 ([tasks.md](tasks.md) T014, T017).
9. `behavior` (frontend): `AgentName` store and header field, policy options, and client checks
   for the name (FR-010, EC-011, US2-AS6).
10. `behavior` (frontend): "Issue policy" on the quote result, and the confirmation showing the
    policy, its version and its issue movement (US1-AS1, AS2, AS5; US2 messages).
11. `behavior` (frontend): the "Find quote" page and route, with status, blocked reason and
    issue (US3, EC-006).
12. `docs`:
    - CLAUDE.md: the modules are now Quoting and Policy; append-only covers policies.
    - README: layout, persistence, tests, and AI notes.
    - As-built C4 diagrams gain the Policy module.

    `test`: the guidance test learns the `policy` subgraph (P-13).
13. `docs`: run the quickstart, then the reviewers (increment, verification, quality loop).
    Spec Status → Implemented, which turns on coverage for 003.

## Complexity Tracking

No constitution violations to justify.
- The project count grows by 4 production projects and 1 test project, because Principle IX
  requires per-module parts.
- Two existing tests change their assertions on purpose, each in the increment that changes
  what it pins:
  - the AR-3 production pin, from one context to two (P-13);
  - the R01 OpenAPI test, from "exactly 001's operations" to "001's operations present and
    nothing undocumented" (P-11).
- The OpenAPI golden response is re-recorded.
