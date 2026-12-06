---

description: "Task list for the 002 modular monolith restructure"
---

# Tasks: Modular Monolith Restructure

**Input**: Design documents from `especificacion/002-modular-monolith/`

**Prerequisites**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md),
[data-model.md](data-model.md), [contracts/](contracts/), [quickstart.md](quickstart.md).

Machine prerequisites: as R01 (.NET SDK 10.0.401, Node 22, gitleaks).

**Tests**: required (constitution Principles III, VII, IX). This feature changes no behavior, so
it has no `behavior` tasks:
- `test` tasks pin today's behavior (they pass on the R01 code when written) or add the
  architecture checks;
- `refactor` tasks move code; the whole suite passes before and after, and no baseline test's
  assertions, inputs, expected values or `[Trait("Spec", …)]` change (spec FR-004). Moving a test
  file with `git mv` and fixing its `using`/`namespace` lines is allowed.

**Spec IDs in tests** (research M-09): tests for this feature carry 002's IDs qualified with the
feature number, `[Trait("Spec", "002:FR-008")]`. Bare IDs (`FR-008`) still mean 001. Each task
lists the IDs its tests must carry. T002 teaches the coverage check this rule.

**Organization**: grouped by user story. **Each task with a kind is exactly one increment**
(`small-incremental-changes`): one kind (in parentheses), green, its own commit, kind as the
message prefix. Tasks without a kind (T040, T041) are run-and-report and produce no commit.

Size follows the skill's Policy: about 200 changed hand-written lines, 10 files, 1 subsystem.
`git mv` renames with only namespace/using edits are counted by their changed lines. A task that
still crosses a limit justifies it in its commit message (T011, T012, T024 are expected to cross
the file count because of `using` updates).

Before each commit:
- the pre-commit hook runs `scripts/preflight.ps1 -Stage pre-commit`;
- run `dotnet test --solution Northgate.slnx` (every task: the suite must stay green);
- run a `code-quality-loop` pre-commit pass. T020–T022 are **high** risk tier (data survival).

## Format: `[ID] [P?] [Story] Description`

- **[P]**: can run in parallel with the **previous task in the list** (different files, no
  dependency between them)
- **[Story]**: the user story the task serves (US1..US4)
- Paths are relative to the repository root (`prueba/`)

---

## Phase 1: Setup (tooling that must change before any code moves)

**Purpose**: make the checks feature-aware and path-independent, and create the empty projects.

- [ ] T001 (docs) Set `especificacion/001-quote/spec.md` to `**Status**: Implemented` (R01 is
  built and merged), so T002's rule keeps enforcing it.
- [ ] T002 (build) Make `scripts/check-acceptance-coverage.ps1` feature-aware (research M-09):
  - for a spec at `especificacion/NNN-*/spec.md` with NNN ≥ 002, an ID counts only when the
    evidence contains `NNN:ID` (for example `002:FR-008`); 001 keeps today's bare and compact
    matching;
  - an ID written in a spec with another feature's prefix (`001:EC-008`) is a cross-reference,
    not one of that spec's IDs, and is skipped;
  - a spec whose header says `**Status**: Draft` is reported as `in progress, not enforced`
    and does not fail the check, so pushes stay green while 002 is built; any other status is
    enforced;
  - update the script's `.DESCRIPTION`.

  Verify: the script passes; it prints 001 as enforced with all IDs covered and 002 as in
  progress.
- [ ] T003 [P] (docs) In `CLAUDE.md` → *Tests*, state the qualified form: from feature 002 on,
  tests carry `NNN:ID` (`[Trait("Spec","002:FR-008")]`, `describe('002:FR-008 …')`); bare IDs
  mean 001.
- [ ] T004 [P] (build) Make `scripts/check-error-catalog.ps1` locate `QuoteErrorCode.cs` and
  `ProblemResults.cs` by file name under `src/backend` (exactly one match each, otherwise fail
  naming the file), instead of fixed paths. Verify: the script passes unchanged on R01.
- [ ] T005 (generated) Create the empty projects and add them to `Northgate.slnx`:
  - `dotnet new classlib -n Northgate.BuildingBlocks -o src/backend/BuildingBlocks/Northgate.BuildingBlocks`
  - `dotnet new classlib -n Northgate.Quoting.Contracts -o src/backend/Modules/Quoting/Northgate.Quoting.Contracts`
  - the same for `Northgate.Quoting.Domain`, `Northgate.Quoting.Application`,
    `Northgate.Quoting.Infrastructure` under `src/backend/Modules/Quoting/`
  - `dotnet sln Northgate.slnx add` all five

  List every command in the commit message. No hand edits.
- [ ] T006 (build) Wire the projects per research M-01 and delete the template `Class1.cs`
  files:
  - `dotnet add reference`: Contracts→BuildingBlocks; Domain→BuildingBlocks, Contracts;
    Application→Domain, Contracts; Infrastructure→Application;
    `src/backend/Northgate.Domain`→BuildingBlocks, Quoting.Contracts, Quoting.Domain (temporary,
    so moved types stay reachable until T016); `Northgate.Api`→Quoting.Contracts,
    Quoting.Infrastructure
  - drop the template `<TargetFramework>`/`<Nullable>`/`<ImplicitUsings>` lines only if they
    duplicate `Directory.Build.props` (keep `net10.0`)
  - BuildingBlocks, Contracts and Domain have **no** package references

  Verify: `dotnet build Northgate.slnx -warnaserror` and all tests green.

**Checkpoint**: checks ready; seven-project solution builds; nothing has moved.

---

## Phase 2: Foundational

None beyond Phase 1. The safety nets are the P1 stories' own tests (Phases 3 and 4), and they
must be complete before Phase 5 moves any code.

---

## Phase 3: User Story 1 - Agents quote exactly as before (Priority: P1) 🎯 MVP

**Goal**: pin every observable response of R01 so any change during the restructure fails a
test.

**Independent Test**: T007–T008 pass on the R01 code as it is today.

- [ ] T007 [US1] (test) Record the baseline test list: run
  `dotnet test --solution Northgate.slnx --list-tests` and save every test's fully qualified
  name, without the namespace prefix (`Class.Method`), to `tests/scenarios/r01-baseline-tests.json`
  as `{ "spec": ["002:FR-004", "002:US1-AS1"], "count": 156, "tests": [...] }`. In the same
  increment add `tests/backend/Northgate.Api.Tests/Characterization/BaselineTestsPresentTests.cs`:
  it reads every `tests/backend/**/bin/<current configuration>/net10.0/Northgate.*Tests.dll`
  with `System.Reflection.Metadata` (no package, no assembly loading), collects `Class.Method`
  for each `[Fact]`/`[Theory]` method, and asserts every name in the JSON is present and the
  total is at least `count`; a missing DLL fails naming it. Run it through
  `dotnet test --solution`, which builds every test project first. It guards every move from
  T011 on. IDs: 002:FR-004, 002:US1-AS1, 002:SC-001.
- [ ] T008 [US1] (test) Golden responses in
  `tests/backend/Northgate.Api.Tests/Characterization/GoldenResponseTests.cs` with data in
  `tests/scenarios/r01-golden-responses.json`. Each case: request, expected status,
  content type and **verbatim** body; a fresh `NorthgateApiFactory` per case so references
  start at Q-000001. Cases:
  - `GET /api/quote-options`
  - `POST /api/quotes` for RC-01..RC-11 (start date 2027-01-15)
  - every scenario of `CreateQuoteValidationTests` and the multi-error US2-AS3 request of 001
  - malformed JSON body, text where a number is expected, `GET /api/nope` (404),
    `DELETE /api/quotes` (405)
  - an unexpected exception (500), on a test host with `AddNorthgateErrorHandling` the way
    `Errors/ErrorFormatTests.cs` builds it
  - `GET /openapi/v1.json`

  The file is written once on R01 by running the test with `NORTHGATE_WRITE_GOLDEN=1` (the
  test then fails, telling you to unset it); in normal runs it only compares. IDs: 002:FR-001,
  002:FR-002, 002:FR-003, 002:US1-AS2, 002:US1-AS3, 002:US1-AS4.

**Checkpoint**: any change to a response body, status or the OpenAPI document fails T008.

---

## Phase 4: User Story 2 - Quotes saved before the restructure keep working (Priority: P1)

**Goal**: pin the schema and prove an R01 database survives.

**Independent Test**: T009–T010 pass on the R01 code as it is today.

- [ ] T009 [US2] (test) Schema snapshot in
  `tests/backend/Northgate.Api.Tests/Characterization/SchemaSnapshotTests.cs` with
  `tests/scenarios/r01-quotes-schema.sql`: after the host migrates a fresh in-memory database,
  `SELECT type, name, tbl_name, sql FROM sqlite_master WHERE name NOT LIKE 'sqlite_%' ORDER BY name`
  equals the file verbatim (the `Quotes` table, `Quotes_NoUpdate` trigger,
  `__EFMigrationsHistory`). Written once with `NORTHGATE_WRITE_GOLDEN=1` as T008. IDs:
  002:FR-006, 002:US2-AS3.
- [ ] T010 [US2] (test) Upgrade from R01 in
  `tests/backend/Northgate.Api.Tests/Characterization/UpgradeFromR01Tests.cs`:
  - build an in-memory database from `r01-quotes-schema.sql`, insert the history row
    (`20261205212006_InitialQuotes`, `10.0.15`) and three quotes with the RC-01..RC-03 values
    from `r01-golden-responses.json`
  - start the host on that connection (add a constructor to
    `tests/backend/Northgate.Api.Tests/Infrastructure/NorthgateApiFactory.cs` that takes an open
    `SqliteConnection`; the default constructor is unchanged)
  - assert: the host starts; `SELECT * FROM Quotes` is unchanged; `__EFMigrationsHistory` still
    has exactly one row; a new valid quote gets `Q-000004`; an `UPDATE Quotes …` fails with
    `Quotes are immutable`

  Read and compare with plain SQL, so the test does not depend on the context's name. IDs:
  002:FR-005, 002:US2-AS1, 002:US2-AS2, 002:US2-AS4, 002:EC-003.

**Checkpoint**: safety net complete. Push the branch here: pre-push must be green before any
move.

---

## Phase 5: User Story 3 - Boundaries are enforced, not just agreed (Priority: P2)

**Goal**: move R01 into the Quoting module and building blocks, then enforce AR-1..AR-5.

**Independent Test**: the architecture tests (T029–T033) pass, and each self-test shows its
rule flagging a deliberate violation.

### Moves, leaves first

- [ ] T011 [US3] (refactor) Calendar → building blocks: `git mv`
  `src/backend/Northgate.Domain/Calendar/*.cs` to
  `src/backend/BuildingBlocks/Northgate.BuildingBlocks/Calendar/`; namespace
  `Northgate.BuildingBlocks.Calendar`; fix `using` lines in `Northgate.Domain`, `Northgate.Api`
  and the test projects.
- [ ] T012 [US3] (refactor) Rating → building blocks: `git mv`
  `src/backend/Northgate.Domain/Rating/*.cs` to `.../Northgate.BuildingBlocks/Rating/`;
  namespace `Northgate.BuildingBlocks.Rating`; fix `using` lines.
- [ ] T013 [US3] (refactor) Money helpers in
  `src/backend/BuildingBlocks/Northgate.BuildingBlocks/Money/Money.cs`: `WithCents(decimal)`
  (the `+ 0.00m` idiom), `ToCents(decimal)` and `FromCents(long)` (from
  `MoneyCentsConverter`). Use them in `MoneyCentsConverter`, `QuoteDto.From` and
  `QuoteRequestValidator`.
- [ ] T014 [US3] (refactor) Error codes → contracts: `git mv`
  `src/backend/Northgate.Domain/Quotes/QuoteErrorCode.cs` to
  `src/backend/Modules/Quoting/Northgate.Quoting.Contracts/QuoteErrorCode.cs`; namespace
  `Northgate.Quoting.Contracts`; fix `using` lines. Run `scripts/check-error-catalog.ps1`:
  it passes (T004).
- [ ] T015 [US3] (refactor) Quote and validator → Quoting domain: `git mv` `Quote.cs` and
  `QuoteRequestValidator.cs` to `src/backend/Modules/Quoting/Northgate.Quoting.Domain/`;
  namespace `Northgate.Quoting.Domain`; fix `using` lines.
- [ ] T016 [US3] (build) Remove the empty `src/backend/Northgate.Domain` project:
  `dotnet sln remove`, delete the folder; point
  `tests/backend/Northgate.Domain.Tests/Northgate.Domain.Tests.csproj` at BuildingBlocks,
  Quoting.Contracts and Quoting.Domain instead; give `Northgate.Api` direct references to
  BuildingBlocks and Quoting.Domain, which it still uses until T021; T022 removes them.

### Host becomes a caller of the module

- [ ] T017 [US3] (deps) Add `Microsoft.Extensions.DependencyInjection.Abstractions` to
  `src/backend/Modules/Quoting/Northgate.Quoting.Application/Northgate.Quoting.Application.csproj`
  for `AddQuotingApplication(IServiceCollection)` (research M-01). Use the Microsoft.Extensions
  version that EF Core 10.0.15 depends on (its package dependency list), so adding EF Core in
  T020 does not raise it.
- [ ] T018 [US3] (refactor) Contracts and the options use case:
  - `Northgate.Quoting.Contracts`: `IQuotingModule`, `QuoteOptions`, `BusinessTypeOption`,
    `RatingParameters`, `CreateQuote`, `CreateQuoteResult`, `CreatedQuote`,
    `PremiumBreakdownLines` per [contracts/quoting-module.md](contracts/quoting-module.md)
  - `Northgate.Quoting.Application`: `internal sealed class QuotingModule : IQuotingModule` with
    `GetQuoteOptions()` holding the logic of `QuoteOptionsEndpoint.Handle`;
    `public static class QuotingApplicationRegistration.AddQuotingApplication(IServiceCollection)`
    (used by Infrastructure from T022; until then by `Program.cs`)
  - `CreateQuoteAsync` throws `NotSupportedException` for now and is not yet called
  - `QuoteOptionsEndpoint` calls `IQuotingModule.GetQuoteOptions()` and maps to
    `QuoteOptionsDto` field by field

  From here until T022, `Program.cs` calls `AddQuotingApplication` directly, which AR-1 would
  reject. That is safe only because the AR tests land after T022 (T030); do not move them
  earlier.
- [ ] T019 [US3] (refactor) The create use case:
  - `Northgate.Quoting.Application/IQuoteStore.cs`: `Task AddAsync(Quote, CancellationToken)`
  - `QuotingModule.CreateQuoteAsync`: one `calendar.Now` reading, validate, `Quote.Create`,
    store, map to `CreatedQuote` (logic of `CreateQuoteEndpoint.Handle`; spec EC-001)
  - `src/backend/Northgate.Api/Persistence/QuoteStore.cs` implements `IQuoteStore` with
    `NorthgateDbContext` (moves in T021)
  - `CreateQuoteEndpoint` calls `CreateQuoteAsync` and maps the result to `QuoteDto` or
    `ProblemResults.Validation`

### Persistence moves into the module (high risk)

- [ ] T020 [US3] (deps) Add `Microsoft.EntityFrameworkCore.Sqlite` 10.0.15 to
  `src/backend/Modules/Quoting/Northgate.Quoting.Infrastructure/Northgate.Quoting.Infrastructure.csproj`,
  and `Microsoft.Extensions.Options.ConfigurationExtensions` (same Microsoft.Extensions version
  as T017; it brings Configuration.Abstractions and Binder) for
  `AddQuotingModule(IServiceCollection, IConfiguration)`.
- [ ] T021 [US3] (refactor) Persistence → `Northgate.Quoting.Infrastructure/Persistence/`
  (research M-05):
  - `git mv` `Persistence/*` including `Migrations/` and `QuoteStore.cs`
  - rename `NorthgateDbContext` → `QuotingDbContext` (file, class, `[DbContext]` attributes,
    `NorthgateDbContextModelSnapshot` → `QuotingDbContextModelSnapshot`); keep
    `[Migration("20261205212006_InitialQuotes")]`, the migration body and the trigger SQL
    byte-for-byte
  - `UseSqlite(..., b => b.MigrationsAssembly(...Quoting.Infrastructure))`; default history table
  - update `tests/backend/Northgate.Api.Tests/Infrastructure/NorthgateApiFactory.cs` to the new
    context name (no assertion changes)

  Verify: T009 and T010 green; `dotnet ef migrations list --project
  src/backend/Modules/Quoting/Northgate.Quoting.Infrastructure --startup-project
  src/backend/Northgate.Api` shows only `20261205212006_InitialQuotes`.
- [ ] T022 [US3] (refactor) Registration entry point:
  `src/backend/Modules/Quoting/Northgate.Quoting.Infrastructure/QuotingModuleRegistration.cs` with
  `AddQuotingModule(IServiceCollection, IConfiguration)` (calendar from section
  `BusinessCalendar`, validator, `QuotingDbContext` on `Northgate`, `IQuoteStore`,
  `AddQuotingApplication`) and `MigrateQuotingDatabase(IServiceProvider)`. `Program.cs` keeps
  only `TimeProvider` (system or Development fixed clock), `AddQuotingModule`, JSON options,
  error handling, OpenAPI, `MigrateQuotingDatabase`, endpoint mapping. Remove the direct
  `Northgate.Api` references to BuildingBlocks and Quoting.Domain added in T016 (the host reaches
  `BusinessType` through Contracts).

### Tests follow the code

- [ ] T023 [P] [US3] (generated) `dotnet new xunit3 -n Northgate.BuildingBlocks.Tests -o
  tests/backend/Northgate.BuildingBlocks.Tests`, `dotnet new xunit3 -n Northgate.Quoting.Tests
  -o tests/backend/Modules/Quoting/Northgate.Quoting.Tests`, `dotnet sln add` both; list the
  commands.
- [ ] T024 [US3] (refactor) Split `Northgate.Domain.Tests` (research M-10):
  - `git mv` `Rating/` and `Calendar/` to `tests/backend/Northgate.BuildingBlocks.Tests/`,
    `Quotes/` to `tests/backend/Modules/Quoting/Northgate.Quoting.Tests/`
  - copy the `xunit.runner.json`, scenario-link and `Using Include="Xunit"` items and the
    `Microsoft.Extensions.TimeProvider.Testing` reference (same version) into both csproj files;
    delete the template test files
  - in `tests/backend/Northgate.Api.Tests/Northgate.Api.Tests.csproj`, point the linked
    `ReferenceCases.cs` at its new path
  - `dotnet sln remove` and delete `tests/backend/Northgate.Domain.Tests`

  Verify: same test count as before the task; every moved file differs only in `namespace`/
  `using` lines (`git diff -M --stat`).
- [ ] T025 [P] [US3] (test) Clock read once, at the module boundary:
  `tests/backend/Modules/Quoting/Northgate.Quoting.Tests/Application/CreateQuoteClockTests.cs`.
  Build `IQuotingModule` through `AddQuotingModule` on an in-memory SQLite connection with a
  `TimeProvider` whose first reading is 2026-12-05T23:59:59.999 Europe/Madrid and every later
  reading is past midnight; a quote starting 2026-12-05 is created and dated 2026-12-05. ID:
  002:EC-001.
- [ ] T026 [P] [US3] (test) Development fixed clock still applies:
  `tests/backend/Northgate.Api.Tests/Characterization/DevelopmentClockTests.cs`. Host in
  `Development` with `BusinessCalendar:FixedNow` set: `GET /api/quote-options` returns that
  day as `today`; in `Testing` the setting is ignored. ID: 002:EC-002.

### Architecture checks

- [ ] T027 [US3] (generated) `dotnet new xunit3 -n Northgate.ArchitectureTests -o
  tests/backend/Northgate.ArchitectureTests`, `dotnet sln add`, `dotnet add reference` to
  `Northgate.Api` and every project under `src/backend/BuildingBlocks` and
  `src/backend/Modules`; list the commands.
- [ ] T028 [US3] (deps) Add `TngTech.ArchUnitNET` 0.13.5 (core only; research M-06) to
  `tests/backend/Northgate.ArchitectureTests/Northgate.ArchitectureTests.csproj`.
- [ ] T029 [US3] (test) Rule scopes and AR-1, AR-2 with self-tests, per
  [contracts/architecture-rules.md](contracts/architecture-rules.md):
  - `Rules/ArchitectureScope.cs` (production assemblies only; test assemblies never in scope),
    `Rules/ArchitectureRules.cs` (each rule a function of a scope returning violations with the
    `AR-n …:` message prefix)
  - `ProductionArchitectureTests.cs`: AR-1, AR-2 pass on the real scope
  - `Fixtures/` violating types + `SelfTests/Ar1SelfTests.cs`, `SelfTests/Ar2SelfTests.cs`:
    each rule reports exactly its fixtures, with the prefix

  IDs: 002:FR-008, 002:FR-009, 002:US3-AS1, 002:US3-AS2, 002:US3-AS3, 002:EC-005.
- [ ] T030 [US3] (test) AR-4 and AR-5 with self-tests (fixtures: a "host" type calling
  `PremiumCalculator.Calculate`; a fixture module whose domain uses `Quote`). IDs: 002:FR-008,
  002:FR-009, 002:FR-011, 002:US3-AS5.
- [ ] T031 [US3] (test) AR-3 table ownership from the EF model: every `DbContext` in module
  Infrastructure assemblies is built with in-memory SQLite options; table names are unique
  across contexts and every mapped entity's namespace is the context's module. Self-test: two
  fixture contexts both mapping a table `Quotes` are reported. IDs: 002:FR-008, 002:FR-009,
  002:US3-AS4.
- [ ] T032 [P] [US3] (test) Layout: `LayoutTests.cs` asserts each type is in its assembly per
  [data-model.md](data-model.md) (`Quote`, `QuoteRequestValidator` → Quoting.Domain;
  `QuoteErrorCode`, `IQuotingModule` → Quoting.Contracts; `QuotingDbContext` →
  Quoting.Infrastructure; `BusinessCalendar`, `PremiumCalculator`, `RateTable`, `Money` →
  BuildingBlocks) and that BuildingBlocks, Quoting.Contracts and Quoting.Domain reference no
  NuGet package. IDs: 002:FR-007, 002:FR-010, 002:EC-006.
- [ ] T033 [P] [US3] (test) Error catalogue in-process: `ErrorCatalogTests.cs` parses
  `especificacion/001-quote/contracts/error-codes.md` and asserts its server codes and messages
  equal the `QuoteErrorCode` constants (reflection) plus the `ProblemResults` host codes. IDs:
  002:FR-012, 002:EC-004.

**Checkpoint**: R01 lives in the module; AR-1..AR-5 enforced; pre-push green.

---

## Phase 6: User Story 4 - The project's guidance matches the code (Priority: P3)

**Goal**: conventions, README and as-built diagrams describe the module layout.

**Independent Test**: T037 passes.

- [ ] T034 [US4] (docs) `CLAUDE.md` → *Domain*: replace the `Northgate.Domain` bullet with the
  module rules (Principle IX: module slices, table ownership, `*.Contracts` only, hosts without
  logic, pure Domain and building blocks; AR-1..AR-5 enforced by
  `tests/backend/Northgate.ArchitectureTests`).
- [ ] T035 [P] [US4] (docs) `README.md`: backend layout, test locations table (BuildingBlocks,
  Quoting, Api, Architecture tests), and the `dotnet ef` command with `--project`/
  `--startup-project`.
- [ ] T036 [P] [US4] (docs) As-built diagrams in `docs/architecture/`: `c4-components-api.md`
  (Quoting module boundary, `IQuotingModule`, `QuotingDbContext`, building blocks),
  `c4-dynamic-create-quote.md` (participants `QuotingModule`, `QuotingDbContext`),
  `c4-containers.md` notes; in `target-components-monolith.md` mark the Quoting parts built.
  Render each with the scratch Mermaid CLI and check no overlaps.
- [ ] T037 [US4] (test) `tests/backend/Northgate.ArchitectureTests/Guidance/GuidanceTests.cs`:
  - no `Northgate.Domain` in `CLAUDE.md`, `README.md`, `scripts/*.ps1`,
    `.github/workflows/*.yml`, `docs/architecture/c4-*.md` (002:FR-013, 002:US4-AS1)
  - every `<b>Name</b>` in the as-built `docs/architecture/c4-components-api.md` and every
    participant in `c4-dynamic-create-quote.md` that looks like a C# type name exists in the
    production assemblies (002:US4-AS2)

**Checkpoint**: guidance matches the code; SC-006 holds.

---

## Phase 7: Polish & Cross-Cutting Concerns

- [ ] T038 [P] (docs) `especificacion/002-modular-monolith/quickstart.md`: correct any command
  that changed during implementation.
- [ ] T039 (docs) Set `especificacion/002-modular-monolith/spec.md` to
  `**Status**: Implemented` and mark T001–T041 complete in this file. From this commit the
  coverage check enforces 002.
- [ ] T040 Run `scripts/check-acceptance-coverage.ps1` (002 enforced, every 002 ID covered) and
  [quickstart.md](quickstart.md) steps 1–7, and report. Also: confirm
  `BaselineTestsPresentTests` (T007) passed (FR-004, SC-001), `git diff --stat main --
  src/frontend` is empty and `npm test` passes in `src/frontend` (SC-001).
- [ ] T041 Run the `increment-reviewer` and `preflight` agents on the branch, and the
  `verification-reviewer` on spec 002; fix or justify findings before the PR. The
  `verification-reviewer` also checks every `src/backend/Northgate.Api` file for inline
  business rules (arithmetic on amounts, date-window logic, validation) and reports each one
  against 002:SC-005. Record the pre-push `code-quality-loop` summary for the PR description.

---

## Dependencies & Execution Order

### Phase dependencies

- **Setup (Phase 1)**: T001 → T002 → T003; T004 alongside; T005 → T006.
- **US1 (Phase 3)** and **US2 (Phase 4)**: need T002 and T006. T007, T008, T009 are
  independent; T010 needs T009 (it loads the schema file). **All of T007–T010 must be done
  before T011.**
- **US3 (Phase 5)**: strictly ordered moves T011 → T012 → T013 → T014 → T015 → T016 → T017 →
  T018 → T019 → T020 → T021 → T022 → T024 (T023 can run any time after T006; T024 needs it). T025 and
  T026 need T022. T027 → T028 → T029 → T030 → T031 need T024. T032 and T033 need T028.
- **US4 (Phase 6)**: needs Phase 5. T034, T035, T036 in any order; T037 needs all three.
- **Polish (Phase 7)**: T038 after Phase 6; T039 after it; T040, T041 last.

### Rules within tasks

- Every commit passes the full suite, including T007–T010 (spec SC-007).
- No baseline test's assertions change; moved tests change only `namespace`/`using` lines.
- The migration id, body and trigger SQL are never edited (T021).

### Parallel opportunities

- Setup: T003 alongside T002; T004 alongside T001–T003.
- Safety net: T007, T008, T009 in parallel.
- US3: T023 at any time after T006; T025 alongside T026; T032 and T033 alongside T029–T031.
- US4: T035 and T036 alongside T034.

---

## Parallel Example: User Story 1 and 2 safety net

```text
T007 [US1] baseline test list    tests/scenarios/r01-baseline-tests.json + Characterization/BaselineTestsPresentTests.cs
T008 [US1] golden responses      tests/backend/Northgate.Api.Tests/Characterization/GoldenResponseTests.cs
T009 [US2] schema snapshot       tests/backend/Northgate.Api.Tests/Characterization/SchemaSnapshotTests.cs
then T010 [US2] upgrade from R01 (needs T009's schema file)
```

---

## Implementation Strategy

### MVP (US1 + US2 safety net, then US3)

In a restructure the first value is the safety net: Phases 1, 3 and 4 alone already protect R01
against any future regression. Stop after T010, push, and confirm pre-push is green on R01
code. Then Phase 5 moves the code under that net; each move is independently revertible. US4
closes the feature.

### Commit discipline

- One task, one commit, kind prefix; IDs in the test traits as `002:…`.
- A failing T007 means a baseline test was lost: restore it. A failing T008, T009 or T010
  during a move means behavior changed: revert the move and cut
  it smaller; never update a golden file during Phase 5.
- Golden files are written only in T008 and T009, on R01 code.

## Notes

- T004 must land before T014, or the error catalogue check breaks on the move.
- 002's spec stays `**Status**: Draft` until T039, so the coverage check reports it as in
  progress and pre-push stays green; T040 confirms it is enforced and covered afterwards.
- If a moved file needs more than `namespace`/`using` edits to compile, stop: that is a design
  change, recorded in [research.md](research.md) first.
