# Implementation Plan: Modular Monolith Restructure

**Branch**: `feat/002-modular-monolith` | **Date**: 2026-12-06 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `especificacion/002-modular-monolith/spec.md`

## Summary

Move R01's backend into the modular monolith of constitution Principle IX without changing
anything an agent, the frontend or the database can observe.

- **Shape**: one **Quoting** module as four projects (Contracts, Domain, Application,
  Infrastructure), one pure **BuildingBlocks** project (calendar, rating, money), and the
  **Northgate.Api** host reduced to HTTP: it calls `IQuotingModule` and maps records to the
  existing DTOs (research M-01..M-04).
- **Data**: `QuotingDbContext` owns `Quotes`; the R01 migration keeps its id and the default
  history table, so R01 databases need nothing (M-05).
- **Enforcement**: `Northgate.ArchitectureTests` checks AR-1..AR-5 with ArchUnitNET and the EF
  model; each rule has a self-test that proves it can fail (M-06, M-07).
- **Safety net first**: golden responses, a schema snapshot and an R01-upgrade test land before
  any code moves (M-08); 002's spec IDs are counted separately from 001's (M-09).

Details and alternatives are in [research.md](research.md).

## Technical Context

**Language/Version**: C# 14 / .NET 10 (SDK 10.0.401), as R01; frontend untouched

**Primary Dependencies**: as R01 (ASP.NET Core minimal APIs, Microsoft.AspNetCore.OpenApi, EF
Core 10 + SQLite); the module class libraries add `Microsoft.Extensions` DI and options
abstractions, which the host already gets from the shared framework (M-01); new test-only
dependency TngTech.ArchUnitNET 0.13.5 (Apache-2.0)

**Storage**: the R01 SQLite file, unchanged schema; `Quotes` owned by Quoting (data-model.md)

**Testing**: xUnit v3 on Microsoft.Testing.Platform, `WebApplicationFactory`, SQLite in-memory,
`FakeTimeProvider` (as R01); ArchUnitNET for type rules; golden-file characterization tests

**Target Platform**: as R01

**Project Type**: web application (Angular SPA + .NET Web API); this feature is backend-only

**Performance Goals**: none new; response times unchanged. Architecture tests run in seconds,
within the pre-push 2-minute budget.

**Constraints**:
- zero observable change: bodies, status codes, headers, OpenAPI shape, error wording, schema
- every commit builds and passes all tests (bisectable, SC-007)
- baseline test assertions untouched; files move with `git mv`
- no frontend file changes

**Scale/Scope**: 22 production files and 17 test files move; 5 new production projects, 3 new
test projects; 0 new endpoints, tables or rules

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principle | Gate | Status |
|-----------|------|--------|
| I. Specification First | Spec with measurable criteria exists; the REST contract is unchanged and the new in-process contract is written first ([contracts/quoting-module.md](contracts/quoting-module.md)) | PASS |
| II. Small Incremental Changes | Delivery sequence below: `refactor` moves cut to ≤ 10 files and one subsystem each; generators, packages and tooling isolated; safety-net `test` increments first | PASS |
| III. Business Rules Proven by Tests | No rule changes; RC-01..RC-11 and every boundary keep their tests, now also pinned by golden responses | PASS |
| IV. Traceable, Immutable Premium Movements | No movements yet; quote immutability (trigger, no update path) is pinned by the schema snapshot and the upgrade test | PASS (N/A for movements) |
| V. One Error Contract | Codes and messages unchanged; module codes move to Contracts so every host shares them; catalogue check follows the files | PASS |
| VI. Shift Left | Coverage check made feature-aware (M-09) and catalogue check path-independent before code moves; architecture rules run with the tests | PASS |
| VII. Design for Verification | Characterization tests before refactoring (M-08); 002 IDs qualified `002:…`; every AR rule has a self-test | PASS |
| VIII. Continuous Code Quality Loop | Persistence and migration moves are **high** risk (data survival): quality loop + `verification-reviewer` + human review. Other moves are standard tier | PASS |
| IX. Modular Monolith | This feature applies it: module slices, table ownership, contract-only access, host without logic, AR-1..AR-5 enforced by tests | PASS |

**Post-design re-check (after Phase 1)**: PASS. The design goes from 2 to 6 production
projects (5 new, `Northgate.Domain` removed) and from 2 to 4 test projects; Principle IX
requires per-module parts, so this is not a violation. Three sequencing hazards were found and resolved in research: 002's IDs would be
falsely covered by 001's tests (M-09), the error catalogue check reads fixed file paths (handled
in increment 2), and a module-specific history table would break R01 databases (M-05).

## Project Structure

### Documentation (this feature)

```text
especificacion/002-modular-monolith/
├── spec.md                      # /speckit-specify
├── plan.md                      # This file
├── research.md                  # Phase 0 (M-01..M-10)
├── data-model.md                # Phase 1: ownership; nothing changes
├── quickstart.md                # Phase 1: how to prove it
├── contracts/
│   ├── quoting-module.md        # Phase 1: IQuotingModule, records, registration
│   └── architecture-rules.md    # Phase 1: AR-1..AR-5, scopes, messages, self-tests
├── checklists/
│   └── requirements.md
└── tasks.md                     # Phase 2 (/speckit-tasks)
```

### Source Code (repository root)

```text
Northgate.slnx                                  # + new projects
CLAUDE.md                                       # Domain bullet → module rules; 002:ID convention
scripts/
├── check-acceptance-coverage.ps1               # feature-qualified IDs for 002+ (M-09)
└── check-error-catalog.ps1                     # finds QuoteErrorCode.cs / ProblemResults.cs by name

src/backend/
├── Northgate.Api/                              # host: HTTP only
│   ├── Program.cs                              # TimeProvider, AddQuotingModule, MigrateQuotingDatabase, JSON, errors
│   ├── Quotes/                                 # endpoints → IQuotingModule; DTOs (names unchanged)
│   ├── Errors/                                 # ProblemResults, ExceptionHandling (unchanged)
│   └── Infrastructure/FixedTimeProvider.cs     # Development clock (unchanged)
├── BuildingBlocks/
│   └── Northgate.BuildingBlocks/               # pure, no packages
│       ├── Calendar/                           # BusinessCalendar, BusinessCalendarOptions, DateWindow
│       ├── Rating/                             # BusinessType, RateTable, PremiumCalculator, PremiumBreakdown
│       └── Money/                              # Money.WithCents, cents conversion
└── Modules/
    └── Quoting/
        ├── Northgate.Quoting.Contracts/        # IQuotingModule, QuoteOptions, CreateQuote, CreateQuoteResult, QuoteError, QuoteErrorCode
        ├── Northgate.Quoting.Domain/           # Quote, QuoteRequestValidator
        ├── Northgate.Quoting.Application/      # QuotingModule (internal) : IQuotingModule; IQuoteStore port
        └── Northgate.Quoting.Infrastructure/   # QuotingDbContext, QuoteConfiguration, MoneyCentsConverter,
                                                # Migrations/ (id 20261205212006_InitialQuotes), QuoteStore,
                                                # QuotingModuleRegistration

tests/
├── scenarios/
│   ├── rating-reference-cases.json             # unchanged
│   ├── r01-golden-responses.json               # new (M-08)
│   └── r01-quotes-schema.sql                   # new (M-08)
└── backend/
    ├── Northgate.Api.Tests/                    # unchanged place; + Characterization/ (golden, schema, upgrade)
    ├── Northgate.BuildingBlocks.Tests/         # from Northgate.Domain.Tests: Rating/, Calendar/
    ├── Modules/Quoting/Northgate.Quoting.Tests/# from Northgate.Domain.Tests: Quotes/
    └── Northgate.ArchitectureTests/            # AR-1..AR-5 + Fixtures/ for self-tests
```

**Structure Decision**: modules under `src/backend/Modules/<Module>/`, each part its own
project, shared pure code under `src/backend/BuildingBlocks/`, hosts at `src/backend/` root
(the MCP host will sit next to `Northgate.Api`). Tests mirror it under `tests/backend/`. The
brief's delivery layout (`src/backend`, `src/frontend`, `tests/`) is kept.

## Delivery sequence (Principle II increments)

Safety net, then tooling, then moves from the leaves inward, then enforcement, then guidance.
Every increment is one kind, green, committed. [tasks.md](tasks.md) expands this.

1. (T001–T003) `docs`: mark 001 Implemented; `build`: acceptance-coverage check counts
   `NNN:ID` for features ≥ 002 (M-09); `docs`: `CLAUDE.md` test convention for qualified IDs
2. (T004) `build`: error-catalogue check locates `QuoteErrorCode.cs` and `ProblemResults.cs` by
   file name under `src/backend`, so moves do not break it
3. (T005–T006) `generated`: `dotnet new classlib` for BuildingBlocks and the four Quoting
   projects, `dotnet sln add`; `build`: project references per research M-01, remove template
   files. Empty projects change no behavior, so they come before the safety net.
4. (T007–T008) `test`: baseline test list with a test that it stays present; golden responses on
   R01 (`r01-golden-responses.json`) — 002:FR-001..FR-004, US1-AS1..AS4
5. (T009–T010) `test`: schema snapshot and R01 upgrade test — 002:FR-005, FR-006,
   US2-AS1..AS4, EC-003
6. (T011–T013) `refactor`: Calendar → BuildingBlocks; `refactor`: Rating → BuildingBlocks;
   `refactor`: `Money` helpers extracted from `QuoteDto.From` and the converter
7. (T014–T016) `refactor`: `QuoteErrorCode` → Quoting.Contracts; `refactor`: `Quote`,
   `QuoteRequestValidator` → Quoting.Domain; `build`: remove the empty `Northgate.Domain`
8. (T017–T018) `deps`: DI abstractions for Quoting.Application; `refactor`: Contracts records
   and `IQuotingModule`, Application `QuotingModule` with `GetQuoteOptions` (logic from
   `QuoteOptionsEndpoint`), endpoint calls it
9. (T019) `refactor`: `CreateQuoteAsync` with the `IQuoteStore` port (logic from
   `CreateQuoteEndpoint`, one clock reading), endpoint calls it — EC-001
10. (T020–T022) `deps`: EF Core Sqlite and options binding for Quoting.Infrastructure;
    `refactor`: persistence → Quoting.Infrastructure (`QuotingDbContext`, migration id kept,
    `QuoteStore`); `refactor`: `QuotingModuleRegistration`, `Program.cs` uses it, test factory
    follows — high risk tier; upgrade test must stay green
11. (T023–T026) `generated` test projects; `refactor`: split `Northgate.Domain.Tests` into
    BuildingBlocks.Tests and Quoting.Tests with `git mv`; `test`: EC-001 clock and EC-002
    development clock
12. (T027–T028) `generated`: architecture test project; `deps`: TngTech.ArchUnitNET 0.13.5
13. (T029–T033) `test`: AR-1, AR-2, AR-4, AR-5 with self-tests — 002:FR-008, FR-009,
    US3-AS1..AS3, AS5; `test`: AR-3 table ownership with self-test — US3-AS4; `test`: layout and
    error catalogue
14. (T034–T041) `docs`: `CLAUDE.md` (module rules replace the `Northgate.Domain` bullet), README
    layout and test locations, as-built diagrams; `test`: guidance — 002:FR-013, US4-AS1,
    US4-AS2; then quickstart run and reviewers — SC-001..SC-007

## Complexity Tracking

No constitution violations; nothing to justify. Project count grows from 2 to 6 production and
from 2 to 4 test projects because Principle IX requires per-module parts.
