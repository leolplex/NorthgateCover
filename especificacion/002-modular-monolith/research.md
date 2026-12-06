# Research: Modular Monolith Restructure

Phase 0 decisions for [plan.md](plan.md). Each entry: decision, rationale, alternatives considered.
R01 decisions (`especificacion/001-quote/research.md`, R-01..R-14) still hold unless an entry
here replaces one; M-02 replaces R01's R-02 (domain logic placement).

## M-01 Project layout

- **Decision**: one .NET project per module part, grouped by folder, plus one building-blocks
  project; the host keeps its name.

  | Project | Holds | References |
  |---|---|---|
  | `Northgate.BuildingBlocks` | business calendar, rating rules (`BusinessType`, `RateTable`, `PremiumCalculator`, `PremiumBreakdown`), money helpers | none |
  | `Northgate.Quoting.Contracts` | `IQuotingModule`, commands, results, `QuoteErrorCode` | BuildingBlocks |
  | `Northgate.Quoting.Domain` | `Quote`, `QuoteRequestValidator` | BuildingBlocks, Quoting.Contracts |
  | `Northgate.Quoting.Application` | `QuotingModule` facade (implements `IQuotingModule`), `IQuoteStore` port | Domain, Contracts |
  | `Northgate.Quoting.Infrastructure` | `QuotingDbContext`, configuration, converter, migrations, `QuoteStore`, `QuotingModuleRegistration` | Application |
  | `Northgate.Api` (host) | endpoints, DTOs, `ProblemResults`, exception handling, composition | Quoting.Contracts, Quoting.Infrastructure (registration only) |

  Packages: BuildingBlocks, Quoting.Contracts and Quoting.Domain have none. Quoting.Application
  has `Microsoft.Extensions.DependencyInjection.Abstractions` (registration only).
  Quoting.Infrastructure has EF Core Sqlite and `Microsoft.Extensions.Options.ConfigurationExtensions`.
  Class libraries don't get the shared framework the host has, so each package arrives in
  its own `deps` increment (tasks T017, T020).

- **Rationale**: project references make most boundaries compile-time facts: `Quoting.Domain` and
  `BuildingBlocks` have no ASP.NET Core or EF Core package, so framework use there does not
  compile (AR-2). A module moves to its own service by moving its folder. The host keeps the
  name `Northgate.Api`, so the published API description, `launchSettings.json`, the dev proxy
  and the README run commands do not change (spec Assumptions).
- **Alternatives**: one project per module with folders for the layers (fewer projects, but
  nothing stops domain code using EF Core except a test; layer leaks compile); horizontal
  `Application`/`Domain`/`Infrastructure` projects shared by all modules (rejected in the
  architecture session: shared tables and contexts make a later split a rewrite).

## M-02 Module facade in Contracts

- **Decision**: `Quoting.Contracts` declares one facade interface, `IQuotingModule`, with
  `GetQuoteOptions()` and `CreateQuoteAsync(CreateQuote, CancellationToken)`. Inputs and results
  are immutable records in Contracts. `Quoting.Application` implements it in an `internal`
  class; the host depends on the interface only.
- **Rationale**: one interface per module is the smallest surface that can later be implemented
  by an HTTP client when the module moves out, with no change to callers. Records in Contracts
  are the module's published language. No mediator library is needed for two operations.
- **Alternatives**: one interface per use case (more types, no benefit at two operations); a
  mediator (MediatR now needs a commercial licence; adds indirection); the host calling
  Application classes directly (breaks AR-1, and the host would need to know internals).

## M-03 Where each piece of R01 code goes

- **Decision**:

  | R01 location | Goes to | Change |
  |---|---|---|
  | `Northgate.Domain/Calendar/*` | `BuildingBlocks/Calendar/` | namespace only |
  | `Northgate.Domain/Rating/*` | `BuildingBlocks/Rating/` | namespace only |
  | `Northgate.Domain/Quotes/QuoteErrorCode.cs` (`QuoteError`, `QuoteErrorCode`) | `Quoting.Contracts` | namespace only |
  | `Northgate.Domain/Quotes/Quote.cs`, `QuoteRequestValidator.cs` | `Quoting.Domain` | namespace only |
  | `Northgate.Api/Quotes/CreateQuoteEndpoint.cs` body (read clock once, validate, create, save) | `Quoting.Application` `QuotingModule.CreateQuoteAsync` | moved; endpoint becomes a call + mapping |
  | `Northgate.Api/Quotes/QuoteOptionsEndpoint.cs` body (today, window, limits, rates) | `Quoting.Application` `QuotingModule.GetQuoteOptions` | moved |
  | `QuoteDto.From` amount normalisation (`+ 0.00m`) | `BuildingBlocks` `Money.WithCents` used by Application | moved; host DTO mapping is a field copy |
  | `Northgate.Api/Persistence/*` incl. migrations | `Quoting.Infrastructure/Persistence/` | `NorthgateDbContext` → `QuotingDbContext` |
  | `Northgate.Api/Quotes/QuoteDtos.cs`, `Errors/*`, `Infrastructure/FixedTimeProvider.cs`, `Program.cs` | stay in the host | DTOs map from Contracts records |

- **Rationale**: every business rule ends in the module or the building blocks (SC-005); what
  stays in the host is HTTP shape (DTO names and JSON), the Problem Details envelope, and clock
  configuration (FR-011). The DTO records keep their names and properties, so the generated
  OpenAPI schemas keep their names and shapes (FR-003).
- **Alternatives**: serialise Contracts records directly from the endpoints (removes the mapping,
  but renames OpenAPI component schemas and ties the module's published language to the HTTP
  contract).

## M-04 Error codes and messages

- **Decision**: `QuoteError` and `QuoteErrorCode` (codes and message templates) move to
  `Quoting.Contracts`; `Quoting.Domain` references Contracts to raise them. The host's own codes
  (`REQUEST_MALFORMED`, `NOT_FOUND`, `METHOD_NOT_ALLOWED`, `INTERNAL_ERROR`) stay in
  `ProblemResults`. `CreateQuote` returns either the created quote or the full error list; the
  host turns the list into the 400 Problem Details exactly as today.
- **Rationale**: error codes are part of a module's published language (constitution Principle
  V); a caller (REST today, MCP later) needs them without referencing the domain.
  `check-error-catalog.ps1` keeps reading the same two kinds of file, at their new paths (FR-012).
- **Alternatives**: codes in Domain, mirrored in Contracts (two lists to keep in step); codes in
  the host (the MCP host would duplicate them).

## M-05 Persistence and existing databases

- **Decision**:
  - `QuotingDbContext` in `Quoting.Infrastructure` owns `Quotes`; migrations live in the same
    assembly (`MigrationsAssembly` = Quoting.Infrastructure).
  - The existing migration keeps its id: `[Migration("20261205212006_InitialQuotes")]`. Only its
    namespace, the `[DbContext]` type and the snapshot class name change.
  - Quoting keeps the default history table `__EFMigrationsHistory`. Every later module sets its
    own (`__EFMigrationsHistory_Policy`, …).
  - One database file and connection string `Northgate`; each module registers its own context
    on it.
- **Rationale**: EF Core identifies an applied migration by `MigrationId` in the history table,
  not by context type or namespace, so an R01 database sees nothing pending and nothing is
  re-applied (FR-005, EC-003). Moving Quoting to a module-specific history table would make an
  R01 database look unmigrated and re-run `CREATE TABLE Quotes`, which fails. Per-module history
  tables for new modules keep each module's migrations independent and movable.
- **Alternatives**: one shared context for all modules (breaks AR-3 and the split path); a
  one-off data migration to a renamed history table (a schema change this feature excludes).

## M-06 Architecture checks

- **Decision**: a new test project `Northgate.ArchitectureTests` using **TngTech.ArchUnitNET
  0.13.5** (core package only, Apache-2.0) for type-level dependency rules, and EF Core model
  metadata for table ownership:
  - **AR-1 contract-only access**: types outside `Northgate.Quoting.*` depend on no type in
    `Quoting.Application`, `Quoting.Domain` or `Quoting.Infrastructure`, except
    `QuotingModuleRegistration`.
  - **AR-2 pure domain**: types in `Northgate.BuildingBlocks` and `Northgate.*.Domain` depend on
    no type in `Microsoft.AspNetCore`, `Microsoft.EntityFrameworkCore`, `ModelContextProtocol`,
    `Microsoft.Extensions.Hosting`, `System.Data`, `System.Net.Http` or `System.Text.Json`.
  - **AR-3 table ownership**: build the model of every `DbContext` in production; each table
    name appears in exactly one context, each mapped entity type belongs to that context's
    module, and every context lives in a module's Infrastructure.
  - **AR-4 host without logic**: host types depend on no type in `Northgate.*.Domain` or
    `Northgate.*.Application`, and on no building block except the value types Contracts expose
    (`BusinessType`, `PremiumBreakdown`): an allow-list, so a new or renamed building block is
    forbidden until listed. Building blocks, domains and applications declare no public `const`,
    because C# copies a `const` into its callers and leaves no dependency to check (verification
    review, 2026-12-06).
  - **AR-5 module independence**: a module's Domain and Application depend on no other module's
    types except its Contracts (one module today; the rule is written for N).
  - Every rule is a function of a **scope** (which types are "host", "domain", "module X"). The
    production test applies the real scope; a **self-test** per rule applies it to fixture types
    in the test project that break it on purpose and asserts the rule reports them, with the
    rule name in the message (FR-009).
- **Rationale**: ArchUnitNET reads method bodies, not only signatures, so a forbidden call inside
  a method is caught. Its core API returns violations as data, which the self-tests need; the
  xUnit v3 adapter is not needed and would add `System.Net.Http` 4.3.4. Table ownership is an EF
  model fact, not a type dependency, so it is checked from the model.
- **Alternatives**: NetArchTest.eNhancedEdition 1.4.5 (signature-level gaps for method bodies in
  our use, less expressive exceptions); reflection on `GetReferencedAssemblies()` only (assembly
  granularity cannot allow the single registration type); review only (the constitution
  requires automated enforcement).

## M-07 When the architecture checks run

- **Decision**: the checks are tests in the solution, so they run in every `dotnet test`
  (pre-push and CI stages). The compile-time part of the rules (M-01 project references) runs in
  every build, including pre-commit's `dotnet build -warnaserror` when .NET files are staged.
- **Rationale**: meets FR-008: what the compiler can check runs on every build, and what needs
  type analysis runs with the tests, within the pre-push
  2-minute budget (they take seconds). Adding test runs to pre-commit would break its 10-second
  budget (constitution Principle VI).
- **Alternatives**: an MSBuild target running the rules on every build (slows every build and
  duplicates the test run).

## M-08 Proving no behaviour change

- **Decision**: before any code moves, add characterization tests on the R01 code:
  - **golden responses**: the full JSON bodies and status codes of `GET /api/quote-options`, the
    11 reference cases, the US2 validation matrix and the malformed/404/405/500 cases, at the
    fixed test clock, stored in `tests/scenarios/r01-golden-responses.json` and compared
    verbatim;
  - **schema snapshot**: the `sqlite_master` SQL of a freshly migrated database, stored in
    `tests/scenarios/r01-quotes-schema.sql` and compared verbatim;
  - **upgrade from R01**: a database built from that snapshot, with the R01 history row and three
    quotes, served by the host: values unchanged, next reference Q-000004, update still blocked.
  These land as `test` increments and pass on R01; every later `refactor` increment must keep
  them green.
- **Rationale**: the existing 156 tests check fields and rules; golden bodies and a schema
  snapshot catch differences nobody wrote an assertion for (SC-002, SC-003). Text fixtures stay
  reviewable and deterministic (fixed clock, no binary database in git).
- **Alternatives**: rely on the existing tests (miss whole-body differences such as property
  order or a dropped header); commit an R01 `.db` file (binary, opaque in review).

## M-09 Spec IDs across features

- **Decision**: tests for this feature cite its IDs qualified with the feature number:
  `[Trait("Spec", "002:FR-008")]`; test names follow no ID scheme. `check-acceptance-coverage.ps1`
  learns the rule: for `especificacion/NNN-*/spec.md` with NNN ≥ 002, an ID counts only when
  written `NNN:ID`; 001 keeps bare IDs. `CLAUDE.md`'s test convention states it. This is a
  `build` increment (the check) plus a `docs` increment (the convention), before any 002 test.
- **Rationale**: the check currently collects IDs from every spec and searches all tests for the
  bare text. 002 reuses `FR-001`, `US1-AS1`, `EC-001`…, which 001's tests already contain, so
  002 coverage would pass with no 002 test at all. Qualified IDs make coverage per feature
  without renaming 001's 150+ tagged tests.
- **Alternatives**: renumber 002's IDs (`FR-101`…; fragile, collides again by R11); re-tag every
  001 test (`001:FR-001`, a large diff with no behaviour value); leave it (false coverage).

## M-10 Tests layout

- **Decision**:
  - `tests/backend/Northgate.BuildingBlocks.Tests/`: R01's Rating and Calendar tests and the
    shared `ReferenceCases` loader;
  - `tests/backend/Modules/Quoting/Northgate.Quoting.Tests/`: R01's Quote and validator tests;
  - `tests/backend/Northgate.Api.Tests/`: unchanged place, host and end-to-end tests
    (acceptance, errors, persistence, contract) plus the M-08 characterization tests;
  - `tests/backend/Northgate.ArchitectureTests/`: AR-1..AR-5 and their self-tests.
  Architecture rules apply to production assemblies only; test projects may reference any
  module part (EC-005).
- **Rationale**: tests follow the code they test, so a module's tests move with it. Test files
  move with `git mv` and change only `using`/namespace lines (FR-004), which keeps history and
  makes the "assertions unchanged" review mechanical.
- **Alternatives**: keep `Northgate.Domain.Tests` (its name would describe a project that no
  longer exists, SC-006).
