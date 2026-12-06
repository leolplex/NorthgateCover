---

description: "Task list for R01 Quote implementation"
---

# Tasks: Quote (R01)

**Input**: Design documents from `especificacion/001-quote/`

**Prerequisites**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md),
[data-model.md](data-model.md), [contracts/](contracts/), [quickstart.md](quickstart.md).

Machine prerequisites: .NET SDK 10, Node 22, and gitleaks (`winget install gitleaks`). Windows
PowerShell 5.1 is enough; `pwsh` (PowerShell 7) is used when present.

**Tests**: Required (constitution Principles III and VII). Inside a `behavior` task:
1. Write the tests first.
2. Run them and watch them fail for the right reason.
3. Write the code that makes them pass.

All of this is **one commit**. Constitution v1.4.0 says a commit never contains code that does
not compile. A `test` task adds tests for behavior that already exists.

**Spec IDs in tests**: every test carries, in its name or trait, every spec ID it proves: FR-*,
US*-AS*, EC-* and RC-*. In .NET: `[Trait("Spec","FR-005")] [Trait("Spec","EC-001")]`. In
Angular: `describe('FR-005 EC-001 …')`. T039 enforces this. Each task lists the IDs its tests
must carry.

**Organization**: grouped by user story. **Each task with a kind is exactly one increment**
(`small-incremental-changes`): one kind (in parentheses), green, its own commit, with the kind as
the message prefix. Tasks without a kind (T042, T043, T050) are run-and-report tasks and produce
no commit.

Size follows the skill's Policy as written: about 200 changed hand-written lines, 10 files and 1
subsystem, excluding only lockfiles, `generated` and `format` increments. A task that still
crosses a limit justifies it in its commit message.

Before each commit:
- run `scripts/preflight.ps1 -Stage pre-commit`; from T015 on, the git hook runs it for you
- run a `code-quality-loop` pre-commit pass

## Format: `[ID] [P?] [Story] Description`

- **[P]**: can run in parallel with the **previous task in the list** (different files, no
  dependency between them)
- **[Story]**: the user story the task belongs to (US1, US2)
- Paths are relative to the repository root (`prueba/`)
- Frontend files use Angular 20+ naming: `quote-form.ts` with class `QuoteForm`, no
  `.component` or `.service` suffix

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: scaffold both subsystems, then switch on every shift-left check before any feature
code exists.

- [X] T001 (generated) Create the backend solution and projects at the repository root:
  - `dotnet new sln --format slnx -n Northgate` → `Northgate.slnx`
  - `dotnet new classlib -n Northgate.Domain -o src/backend/Northgate.Domain`
  - `dotnet new web -n Northgate.Api -o src/backend/Northgate.Api`
  - after `dotnet new install xunit.v3.templates`: `dotnet new xunit3 -n Northgate.Domain.Tests -o tests/backend/Northgate.Domain.Tests` and `dotnet new xunit3 -n Northgate.Api.Tests -o tests/backend/Northgate.Api.Tests`
  - `dotnet sln Northgate.slnx add` all four
  - `dotnet add reference`: Api→Domain, Domain.Tests→Domain, Api.Tests→Api

  List every command in the commit message. No hand edits.
- [X] T002 (deps) Add the backend test packages:
  - `Microsoft.Extensions.TimeProvider.Testing` to `tests/backend/Northgate.Domain.Tests/Northgate.Domain.Tests.csproj` and `tests/backend/Northgate.Api.Tests/Northgate.Api.Tests.csproj`
  - `Microsoft.AspNetCore.Mvc.Testing` and `Microsoft.OpenApi.YamlReader` to `tests/backend/Northgate.Api.Tests/Northgate.Api.Tests.csproj`
- [X] T003 [P] (generated) Create the Angular workspace with
  `npx @angular/cli@22 new northgate-agents --directory src/frontend --style=scss --routing --ssr=false --skip-git`,
  naming the command in the commit.
- [X] T004 (deps) Add Angular Material with `npx ng add @angular/material` in `src/frontend/`
  (theme: Azure/Blue; typography: yes). Only the files the schematic changes in
  `src/frontend/`.
- [X] T005 (deps) Add frontend lint and format tooling in `src/frontend/`:
  `npx ng add angular-eslint` (with the config files its schematic generates) and
  `npm install --save-dev prettier`, recorded in `src/frontend/package.json`.
- [X] T006 (build) Add `src/frontend/.prettierrc` (singleQuote, printWidth 100) and
  `src/frontend/.prettierignore` (dist, coverage, node_modules). `npx ng lint` passes.
- [X] T007 (format) Run `npx prettier --write .` in `src/frontend/`, naming the command in the
  commit. Skip this task if it changes nothing.
- [X] T008 (build) Add `.editorconfig` and `Directory.Build.props` at the repository root:
  `Nullable` enable, `TreatWarningsAsErrors` true, `AnalysisLevel` latest-recommended,
  `ImplicitUsings` enable. Confirm with `dotnet build -warnaserror`. If template code needs fixes
  to build, make them in their own `refactor` increment first. Needs T001.
- [X] T009 (format) Run `dotnet format` at the repository root, naming the command in the
  commit. Skip this task if it changes nothing.
- [X] T010 [P] (docs) Create `CLAUDE.md` at the repository root with the conventions the quality
  loop reads:
  - money is `decimal` in code and integer cents in storage, never `double`
  - "today" comes only from `BusinessCalendar`
  - errors go only through `ProblemResults`, with codes and messages from
    `especificacion/*/contracts/error-codes.md`
  - `Northgate.Domain` has no ASP.NET or EF references
  - tests carry FR, AS, EC and RC IDs
  - quotes and premium movements are append-only
  - frontend amounts use the `en-IE` euro format with 2 decimals
  - Angular 20+ file naming (`quote-form.ts`, class `QuoteForm`)
  - the frontend shows the server's message for server errors, and `error-messages.ts` only for
    its own checks

  Link the skills in `.claude/skills/`.
- [X] T011 (build) Frontend dev proxy: add `src/frontend/proxy.conf.json` (`/api` →
  `http://localhost:5080`) and reference it from the `serve` options in
  `src/frontend/angular.json`. Needs T003.
- [X] T012 (build) Backend dev port: set the `http` profile to `http://localhost:5080` in
  `src/backend/Northgate.Api/Properties/launchSettings.json`. Needs T001.
- [X] T013 (build) Add the pre-commit stage of `scripts/preflight.ps1 -Stage pre-commit`.
  - **Compatibility**: compatible with Windows PowerShell 5.1 and PowerShell 7; no `&&`, ternary
    or `??` operators.
  - **Staged files only**, to stay within the 10-second budget (H2):
    - `dotnet format --verify-no-changes --include <staged .cs files>`
    - `npx prettier --check <staged frontend files>`
    - `npx eslint <staged .ts and .html files>`
    - the determinism grep over staged test files (`DateTime.Now`, `DateTime.UtcNow`,
      `new Date()`, `Thread.Sleep`, `setTimeout`, `Math.random`)
    - `gitleaks git --pre-commit --staged --redact` (gitleaks 8.19 or later, version pinned in
      the CI workflow). If gitleaks is missing, the script fails with the install command,
      because the Policy says block.
  - **Whole project** (Policy stage `author`): `dotnet build -warnaserror --no-restore` when .cs
    files are staged, and `npx tsc --noEmit -p tsconfig.app.json` when .ts files are staged.
  - **Timing**: print each check's time and the total, and warn when the total exceeds
    10 seconds. Moving a check to a later stage changes the shift-left Policy, so propose it in
    the PR for the human to approve; never move it silently.

  Exit non-zero on any blocking failure.
- [X] T014 (build) Add the `pre-push` and `ci` stages to `scripts/preflight.ps1`. Each stage also
  runs every earlier stage over all files.
  - **pre-push**: `dotnet test` and `npx ng test --watch=false`
  - **ci**:
    - `dotnet list package --vulnerable --include-transitive` (block on any finding)
    - `npm audit --audit-level=high` (warn)
    - flake detection: test files changed against `origin/main`, rerun 3 times (block if the
      results differ)
- [X] T015 (build) Add the git hooks `.githooks/pre-commit` and `.githooks/pre-push`. They are sh
  scripts, run by Git for Windows' sh, that call `pwsh -NoProfile -File scripts/preflight.ps1
  -Stage <stage>` when `pwsh` exists, and otherwise `powershell.exe -NoProfile -ExecutionPolicy
  Bypass -File …` (H1). Add `scripts/install-hooks.ps1`, which runs
  `git config core.hooksPath .githooks`. Run it once, and confirm a commit triggers the hook.
- [X] T016 (build) Add `.github/workflows/ci.yml`. On pull requests it runs
  `pwsh scripts/preflight.ps1 -Stage ci` with:
  - setup-dotnet 10.x and setup-node 22
  - gitleaks installed at the pinned version
  - `fetch-depth: 0`, for the flake diff

  CI runs the same commands as local.

**Checkpoint**: the empty solution and app build; `scripts/preflight.ps1 -Stage pre-push` is
green locally (on Windows PowerShell 5.1) and in CI; the hooks run on commit and push.

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: rating rules, business calendar, input validation, and the API host with its error
format. Validation comes before any endpoint, so the API never accepts invalid input in any
commit.

**⚠️ CRITICAL**: no user story work can begin until this phase is complete.

- [X] T017 (behavior) Business types and rates. Tests first:
  `tests/backend/Northgate.Domain.Tests/Rating/RateTableTests.cs` checks the four codes, their
  display names and rates (FR-004). Then implement
  `src/backend/Northgate.Domain/Rating/BusinessType.cs` and
  `src/backend/Northgate.Domain/Rating/RateTable.cs`.
- [X] T018 (behavior) Premium calculation. Tests first:
  1. Create the dataset `tests/scenarios/rating-reference-cases.json`: RC-01..RC-11 from spec.md,
     each with `id`, `businessType`, `insuredValue`, the expected `basePremium`,
     `largeValueLoading`, `minimumAdjustment` and `annualPremium` lines (research R-04), and the
     `rule` exercised. Copy it to test output from the Domain.Tests csproj.
  2. Write `tests/backend/Northgate.Domain.Tests/Rating/PremiumCalculatorTests.cs`:
     - a theory over the dataset asserting exact cents per line (traits FR-002, FR-003, the
       case's RC id)
     - facts for EC-004, EC-005 and EC-006 (RC-10 rounds up, RC-11 rounds down)
     - the invariant that the lines sum to the annual premium (FR-003)

  Then implement `src/backend/Northgate.Domain/Rating/PremiumCalculator.cs` and
  `src/backend/Northgate.Domain/Rating/PremiumBreakdown.cs` per data-model.md (Calculation,
  `MidpointRounding.ToEven`).
- [X] T019 [P] (behavior) Business calendar. Tests first:
  `tests/backend/Northgate.Domain.Tests/Calendar/BusinessCalendarTests.cs` with
  `FakeTimeProvider` covers:
  - EC-007 and FR-006: window 2026-12-05 to 2027-02-03
  - EC-008: 23:59 Europe/Madrid on 2026-12-05 is that business day
  - EC-009 and FR-009: validUntil 2027-01-04
  - EC-012: 2028-02-29 → 2029-02-27
  - EC-013: 2027-03-01 → 2028-02-29
  - FR-010 and US1-AS5: 2027-01-15 → 2028-01-14

  Then implement `src/backend/Northgate.Domain/Calendar/BusinessCalendar.cs` (`Now`, `Today`,
  `StartDateWindow`, `TermEnd`, `ValidUntil`) and
  `src/backend/Northgate.Domain/Calendar/BusinessCalendarOptions.cs` (`TimeZone`, default
  `Europe/Madrid`).
- [X] T020 (behavior) Quote input validation. Tests first:
  `tests/backend/Northgate.Domain.Tests/Quotes/QuoteRequestValidatorTests.cs`, one fact per row
  of `contracts/error-codes.md` except `REQUEST_MALFORMED` and `INTERNAL_ERROR`, asserting both
  the code and the exact message:
  - FR-004 and EC-011: type required, unknown type
  - FR-005: EC-001 (10,000.00 / 9,999.99), EC-002 (2,000,000.00 / 2,000,000.01), EC-003
    (150,000.005, 0, negative)
  - FR-006 and EC-007: today, +60, yesterday, +61
  - FR-007 and EC-010: empty, whitespace, 200 and 201 characters, trimming
  - FR-011: one error per field; out-of-range wins over too-precise; every field reported
    together

  Then implement `src/backend/Northgate.Domain/Quotes/QuoteErrorCode.cs` and
  `src/backend/Northgate.Domain/Quotes/QuoteRequestValidator.cs`.
- [X] T021 (behavior) API host. Tests first: write
  `tests/backend/Northgate.Api.Tests/Infrastructure/NorthgateApiFactory.cs`. It is a
  `WebApplicationFactory<Program>` with a `FakeTimeProvider` at 2026-12-05T10:00 Europe/Madrid
  and a shared in-memory SQLite connection. Write
  `tests/backend/Northgate.Api.Tests/Infrastructure/HostTests.cs`: `/openapi/v1.json` returns
  200, and enums serialize as `RETAIL_SHOP` style codes.

  Then compose `src/backend/Northgate.Api/Program.cs`:
  - register `TimeProvider.System` and `BusinessCalendar`, with options from the
    `BusinessCalendar` section
  - in Development only, honor `BusinessCalendar:FixedNow` (research R-07)
  - `AddOpenApi()` and `MapOpenApi()`
  - `ConfigureHttpJsonOptions`: camelCase, with
    `JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseUpper)`
  - `public partial class Program`, for the test factory
- [X] T022 (behavior) Single error format. Tests first:
  `tests/backend/Northgate.Api.Tests/Errors/ErrorFormatTests.cs`, using test-only endpoints mapped
  through `WithWebHostBuilder`:
  - a validation result becomes a 400 `application/problem+json` with `type`, `title`, `status`,
    `detail` and `errors[{code, field, message}]` (FR-011, US2-AS4)
  - an unreadable JSON body becomes `REQUEST_MALFORMED` alone (EC-015)
  - a thrown exception becomes a 500 `INTERNAL_ERROR` with no stack trace or exception text in
    the body

  Then implement `src/backend/Northgate.Api/Errors/ProblemResults.cs` and
  `src/backend/Northgate.Api/Errors/ExceptionHandling.cs`, registered in
  `src/backend/Northgate.Api/Program.cs` (L2):
  - set `RouteHandlerOptions.ThrowOnBadRequest = true`, so a binding failure throws
    `BadHttpRequestException` in every environment
  - `UseExceptionHandler` maps `BadHttpRequestException` to 400 `REQUEST_MALFORMED`, and any
    other exception to 500 `INTERNAL_ERROR`

**Checkpoint**:
- rating, calendar and validation rules are proven (RC-01..RC-11, EC-001..EC-013, EC-015)
- the host serves OpenAPI
- every error already uses the single format

---

## Phase 3: User Story 1 - Price a quote for a business (Priority: P1) 🎯 MVP

**Goal**: an agent submits valid quote data and gets a saved, priced quote: reference, a
breakdown that adds up, the term and the validity date.

**Independent Test**: create quotes for RC-01..RC-11 through the API and the UI. Every annual
premium matches the spec table to the cent (SC-001), and identical inputs give identical premiums
(SC-002).

### Backend for User Story 1

- [X] T023 [US1] (behavior) Quote aggregate. Tests first:
  `tests/backend/Northgate.Domain.Tests/Quotes/QuoteTests.cs`.
  `Quote.Create(businessName, businessType, insuredValue, startDate, BusinessCalendar)` must:
  - trim the name (FR-007)
  - set termEndDate (FR-010, US1-AS5), createdOn and validUntil (FR-009, US1-AS4)
  - build the breakdown from `PremiumCalculator` (FR-002, FR-003)
  - expose no setters (FR-012, EC-014)
  - give `Reference` as `Q-000042` once the `Id` is 42 (FR-008)

  Then implement `src/backend/Northgate.Domain/Quotes/Quote.cs` per data-model.md (Creation,
  Invariants).
- [X] T024 [US1] (deps) Add `Microsoft.EntityFrameworkCore.Sqlite` and
  `Microsoft.EntityFrameworkCore.Design` 10.x to `src/backend/Northgate.Api/Northgate.Api.csproj`.
  Add the `dotnet-ef` local tool in `.config/dotnet-tools.json` (`dotnet new tool-manifest`,
  `dotnet tool install dotnet-ef`).
- [X] T025 [US1] (behavior) Persistence mapping. Tests first:
  `tests/backend/Northgate.Api.Tests/Persistence/QuotePersistenceTests.cs`, using in-memory SQLite
  with `EnsureCreated`. A quote round-trips with every amount exact to the cent and every date
  intact; amounts are stored as INTEGER cents (FR-002, FR-009, FR-010).

  Then implement:
  - `src/backend/Northgate.Api/Persistence/NorthgateDbContext.cs`
  - `src/backend/Northgate.Api/Persistence/QuoteConfiguration.cs`: no `Reference` column; dates
    as `yyyy-MM-dd`; the type as text
  - `src/backend/Northgate.Api/Persistence/MoneyCentsConverter.cs`
  - registration in `Program.cs` with `ConnectionStrings:Northgate` = `Data Source=northgate.db`
- [X] T026 [US1] (generated) Create the initial migration with
  `dotnet ef migrations add InitialQuotes --project src/backend/Northgate.Api --output-dir Persistence/Migrations`,
  naming the command in the commit. No hand edits.
- [X] T027 [US1] (behavior) Immutability. Tests first:
  `tests/backend/Northgate.Api.Tests/Persistence/QuoteImmutabilityTests.cs`. After saving a quote,
  a raw `UPDATE Quotes SET AnnualPremium = 1` fails with "Quotes are immutable", and the stored
  values are unchanged (FR-012, EC-014).

  Then add the `Quotes_NoUpdate` trigger via `migrationBuilder.Sql(...)` in `Up`/`Down` of
  `src/backend/Northgate.Api/Persistence/Migrations/*_InitialQuotes.cs`. Apply migrations at
  startup in `src/backend/Northgate.Api/Program.cs`, and switch `NorthgateApiFactory` from
  `EnsureCreated` to `Migrate`.
- [X] T028 [US1] (behavior) Quote options. Tests first:
  `tests/backend/Northgate.Api.Tests/Quotes/QuoteOptionsTests.cs`. `GET /api/quote-options` on
  2026-12-05 returns:
  - today, startDateMin 2026-12-05 and startDateMax 2027-02-03 (FR-006)
  - the insured value limits (FR-005)
  - the four types with rates (FR-004)

  Then implement `src/backend/Northgate.Api/Quotes/QuoteOptionsEndpoint.cs`, with the DTO in
  `src/backend/Northgate.Api/Quotes/QuoteDtos.cs`. Declare `.Produces<QuoteOptionsDto>(200)` and
  `.WithName("getQuoteOptions")`, so the generated OpenAPI matches the contract.
- [X] T029 [US1] (behavior) Create a quote, validated from the first commit. Tests first:
  `tests/backend/Northgate.Api.Tests/Quotes/CreateQuoteAcceptanceTests.cs`:
  - US1-AS1 and FR-001, FR-008: Corner Books → 201, 420.00, a reference matching `^Q-\d{6,}$`,
    the breakdown
  - US1-AS2: 2,244.00, loading 204.00
  - US1-AS3: 150.00, minimum line 30.00
  - US1-AS4 and FR-009: validUntil 2027-01-04
  - US1-AS5 and FR-010: term 2027-01-15 → 2028-01-14
  - US1-AS6 and SC-002: equal premiums, different references
  - one invalid request → 400 with every violation, nothing saved (FR-011)

  No timing assertions (M2). Then implement
  `src/backend/Northgate.Api/Quotes/CreateQuoteEndpoint.cs`, with the DTOs in
  `src/backend/Northgate.Api/Quotes/QuoteDtos.cs`:
  - nullable request fields → `QuoteRequestValidator` → on errors, a 400 via `ProblemResults`
  - otherwise `Quote.Create` → save → 201
  - declare `.Produces<QuoteDto>(201)`, `.ProducesProblem(400)`, `.ProducesProblem(500)` and
    `.WithName("createQuote")`
- [X] T030 [US1] (test) Reference cases through the API:
  `tests/backend/Northgate.Api.Tests/Quotes/ReferenceCaseApiTests.cs`, a theory over
  `tests/scenarios/rating-reference-cases.json` posting each case and asserting all four
  breakdown lines to the cent (SC-001, FR-002, FR-003, each RC id). Split from T029 to keep both
  within the size limit (L1).
- [X] T031 [US1] (test) Contract test:
  `tests/backend/Northgate.Api.Tests/Contract/OpenApiContractTests.cs`. Load
  `especificacion/001-quote/contracts/openapi.yaml` with the `Microsoft.OpenApi` YAML reader and
  compare it with the app's `/openapi/v1.json`: the same paths, methods, operation ids and
  response status codes, and the same required property names for `Quote`, `PremiumBreakdown`,
  `QuoteOptions` and `Problem`.

### Frontend for User Story 1

- [X] T032 [P] [US1] (behavior) API types and service. Tests first:
  `src/frontend/src/app/quotes/quote-api.spec.ts` with `HttpTestingController`:
  - `getOptions()` calls `GET /api/quote-options` (FR-004, FR-005, FR-006)
  - `createQuote()` posts the body unchanged and returns a typed `Quote` (FR-001)

  Then implement:
  - `src/frontend/src/app/core/api/api-models.ts` (`QuoteOptions`, `CreateQuoteRequest`, `Quote`,
    `PremiumBreakdown`, `Problem`, `ProblemError`, per openapi.yaml)
  - `src/frontend/src/app/quotes/quote-api.ts` (class `QuoteApi`)
  - `provideHttpClient()` in `src/frontend/src/app/app.config.ts`
- [X] T033 [US1] (behavior) Quote form. Tests first:
  `src/frontend/src/app/quotes/quote-form.spec.ts`:
  - the types are listed from the options (FR-004)
  - the date picker's min and max come from the options (FR-006)
  - a valid submit emits the typed request (FR-001)

  Then implement `src/frontend/src/app/quotes/quote-form.ts`, `quote-form.html` and
  `quote-form.scss` (class `QuoteForm`): a typed reactive form with Material input, select and
  date picker.
- [X] T034 [P] [US1] (behavior) Quote result. Tests first:
  `src/frontend/src/app/quotes/quote-result.spec.ts` renders:
  - the reference (FR-008)
  - four breakdown lines in `en-IE` euro format that add up (FR-003, US1-AS1..AS3)
  - the term (FR-010, US1-AS5)
  - "valid until" (FR-009, US1-AS4)

  Then implement `src/frontend/src/app/quotes/quote-result.ts`, `quote-result.html` and
  `quote-result.scss` (class `QuoteResult`).
- [X] T035 [US1] (behavior) Quote page. Tests first: `src/frontend/src/app/quotes/quote-page.spec.ts`:
  - options are loaded on start
  - a submit shows the result
  - a failed submit shows a generic "The quote could not be created" alert (field detail comes
    in US2)

  Then implement `src/frontend/src/app/quotes/quote-page.ts` (class `QuotePage`) and route it as
  the default in `src/frontend/src/app/app.routes.ts`.

**Checkpoint**: quickstart scenarios 1–5 and 8 pass. The API already rejects invalid input
(T020, T029); the UI shows a generic alert until US2.

---

## Phase 4: User Story 2 - Get clear feedback on invalid quote input (Priority: P2)

**Goal**: invalid input saves nothing and shows every problem, each on its own field, with a
stable code in the single error format.

**Independent Test**: submit each invalid form input from the Edge Cases section. No quote is
saved and each problem shows on its field (SC-005). An unreadable request (EC-015) gets its
single form-level error.

- [X] T036 [US2] (test) API validation matrix:
  `tests/backend/Northgate.Api.Tests/Quotes/CreateQuoteValidationTests.cs`:
  - US2-AS1 and EC-001: 9,999.99 → 400 `INSURED_VALUE_OUT_OF_RANGE` on `insuredValue`
  - US2-AS2 and EC-007: 2026-12-04 → `START_DATE_OUT_OF_WINDOW`, with the message naming
    2026-12-05 and 2027-02-03
  - US2-AS3: empty name and 3,000,000.00 → both errors in one response
  - US2-AS4: `application/problem+json`; every code is listed in error-codes.md
  - EC-002, EC-003, EC-010 and EC-011 through the API, each giving its field error (SC-005)
  - EC-015: text in `insuredValue` → `REQUEST_MALFORMED` alone, with `field: null` (M1)
  - FR-011: after every 400, the `Quotes` table is empty
- [X] T037 [P] [US2] (behavior) Error mapping and client-check messages. Tests first:
  `src/frontend/src/app/core/api/problem-details.spec.ts` and
  `src/frontend/src/app/core/api/error-messages.spec.ts`:
  - a Problem body maps to `{ fieldErrors: Record<field, string>, formErrors: string[] }`, using
    each server error's `message` (FR-011, US2-AS4)
  - `field: null` goes to `formErrors` (EC-015)
  - a non-Problem body becomes a generic form error
  - `error-messages.ts` has a message for every client-checkable code

  Then implement `src/frontend/src/app/core/api/problem-details.ts` and
  `src/frontend/src/app/core/api/error-messages.ts`: code → message, used only for client-side
  checks, copied from error-codes.md.
- [X] T038 [US2] (behavior) Field and form errors in the UI. Tests first: extend
  `src/frontend/src/app/quotes/quote-form.spec.ts` and
  `src/frontend/src/app/quotes/quote-page.spec.ts`:
  - client checks show on their fields before submit, with messages from `error-messages.ts`:
    required, range, at most 2 decimals, date window (EC-001, EC-002, EC-003, EC-007, EC-010)
  - server field errors from a 400 show their server message on the matching field (US2-AS1,
    US2-AS2, US2-AS3)
  - form errors show in a `role="alert"` region
  - no result is shown after a 400 (FR-011)

  Then update `src/frontend/src/app/quotes/quote-form.ts` and `quote-form.html`, replacing the
  generic alert in `src/frontend/src/app/quotes/quote-page.ts`.

**Checkpoint**: quickstart scenarios 6 and 7 and the API spot checks pass.

---

## Phase 5: Polish & Cross-Cutting Concerns

- [X] T039 (build) Add `scripts/check-acceptance-coverage.ps1`. It extracts every `FR-*`,
  `US*-AS*`, `EC-*` and `RC-*` id from `especificacion/001-quote/spec.md`, and fails if any id is
  missing from the test names and traits (`tests/backend/**/*.cs`,
  `src/frontend/src/**/*.spec.ts`) and from `tests/scenarios/*.json`. Wire it into
  `scripts/preflight.ps1` at `pre-push`.
- [X] T040 [P] (build) Add `scripts/check-error-catalog.ps1` (L6). It parses the table in
  `especificacion/001-quote/contracts/error-codes.md`, and fails if any code's message differs
  from the message in `src/backend/Northgate.Domain/Quotes/QuoteRequestValidator.cs` or in
  `src/frontend/src/app/core/api/error-messages.ts`. Placeholders such as `{startDateMin}` match
  the corresponding interpolation. Wire it into `scripts/preflight.ps1` at `pre-push`.
- [X] T041 [P] (docs) Write the README sections in `README.md` at the repository root:
  - prerequisites, including gitleaks, and `scripts/install-hooks.ps1`
  - how to run, from quickstart.md
  - the persistence choice and why (research R-05)
  - where the tests live (`tests/backend/`, `tests/scenarios/`, and frontend `*.spec.ts` next to
    the code)
  - R01 scope and cuts (reopening quotes moved to R02)
- [X] T042 Run [quickstart.md](quickstart.md) end to end: the automated verification, all ten
  manual scenarios (including the SC-003 and SC-004 timings), the API spot checks and the
  immutability check. Each gap found is fixed as its own increment.
- [X] T043 Run the pre-push gates and paste their summaries into the PR description:
  - `scripts/preflight.ps1 -Stage pre-push` (or the `preflight` agent), including any pre-commit
    budget warning from T013 for the human to decide on
  - the `increment-reviewer` agent on the branch
  - the `verification-reviewer` agent: every FR, AS, EC and RC id verified
  - the `code-quality-loop` pre-push pass (high risk tier: rating, calendar, persistence)

---

## Phase 6: UI direction C, the quote document (research R-14)

**Goal**: the agreed design, option C on the
[design canvas](https://claude.ai/artifact/MLmrSZ9jcGBz1crMNRY4zf): a form bar across the top
and the result as a quote document whose breakdown shows each line's working. Behavior and the
API's error handling are unchanged; every US1 and US2 test stays green.

**Independent Test**: quickstart scenarios 1–10 still pass, plus scenarios 11 and 12: the page
at 390 px wide, and a keyboard-only quote.

- [X] T044 (deps) Self-hosted fonts: add `@fontsource/ibm-plex-sans` and
  `@fontsource/ibm-plex-mono` to `src/frontend/package.json` (lockfile included). Nothing uses
  them yet.
- [X] T045 (behavior) Theme and app shell. Tests first:
  - `src/frontend/src/app/app.spec.ts`: a `banner` landmark with "Northgate Cover" and the
    section name "Quotes"; the quote page in `main` (US1)
  - `src/frontend/src/app/quotes/quote-page.spec.ts`: the page shows "today" from the options as
    `05 Dec 2026` (FR-006, EC-008)

  Then implement: `src/frontend/src/styles.scss` (Material theme with primary #0B4F8A, IBM Plex
  Sans for text, IBM Plex Mono for references), `src/frontend/src/app/app.html` and `app.scss`
  (dark header), and today's date in `quote-page.ts`.
- [X] T046 (behavior) Rating parameters in the options. Tests first, in
  `tests/backend/Northgate.Api.Tests/Quotes/QuoteOptionsTests.cs`: `GET /api/quote-options`
  returns `rating` with `largeValueThreshold` 500000.00, `largeValueLoadingPercent` 10 and
  `minimumPremium` 150.00, read from `PremiumCalculator` (FR-002, RC-02, RC-03). Then implement
  them in `src/backend/Northgate.Api/Quotes/QuoteDtos.cs` and `QuoteOptionsEndpoint.cs`. The
  contract (`contracts/openapi.yaml`, `QuoteOptions.rating`) changes in the same commit, because
  `OpenApiContractTests` compares the two.
- [X] T047 (behavior) The form bar. Tests first, extending
  `src/frontend/src/app/quotes/quote-form.spec.ts`:
  - the form is a region named "Quote details", with the fields in the order name, type, insured
    value, start date, then "Get quote", which is also the keyboard order (SC-003)
  - every US2 field-error test still passes in the new layout (EC-001, EC-002, EC-003, EC-007,
    EC-010, US2-AS1..AS3)

  Then implement `quote-form.html` and `quote-form.scss`: one wrapping row of Material fields;
  below 600 px wide, one field per line.
- [X] T048 (behavior) The quote document. Tests first, rewriting
  `src/frontend/src/app/quotes/quote-result.spec.ts`:
  - the reference in the monospaced style and the issue date `05 Dec 2026` (FR-008, US1-AS1)
  - business, type with its rate per 1,000 from the options, and the insured value in `en-IE`
    euros (FR-004, FR-005)
  - a table captioned "How the premium is built" whose rows add up to the annual premium
    (FR-003, SC-002):
    - base with "600,000 ÷ 1,000 × 3.40" (US1-AS2, RC-02)
    - loading with "10% of base, value above €500,000.00" only when it is not zero (US1-AS2, RC-02)
    - minimum adjustment with "raised to the €150.00 minimum" only when it is not zero
      (US1-AS3, RC-03)
  - "Valid until 04 Jan 2027 · 30 days" (FR-009, US1-AS4)
  - the term timeline from 15 Jan 2027 to 14 Jan 2028 (FR-010, US1-AS5)

  Then implement `quote-result.ts`, `quote-result.html` and `quote-result.scss`. `QuoteResult`
  gains an `options` input; `quote-page.ts` passes it; `QuoteOptions` in
  `src/frontend/src/app/core/api/api-models.ts` gains `rating`, and the spec fixtures carry it.
  Below 600 px wide, the document's two columns stack.
- [X] T049 [P] (docs) `quickstart.md` and `README.md`: manual scenarios 1–5 read from the quote
  document; new scenario 11 (the page at 390 px wide: nothing cut off, no sideways scrolling
  except inside the table) and scenario 12 (a full quote with the keyboard only, focus always
  visible); README Known limits updated with the production bundle size after the fonts.
- [X] T050 Run quickstart scenarios 1–12 and the pre-push gates, as in T042 and T043:
  preflight, `increment-reviewer`, `verification-reviewer` and a `code-quality-loop` pre-push
  pass (normal risk tier: frontend only, plus T046's options). Report the bundle size against
  the 500 kB warning budget.

**Checkpoint**: the app matches option C on the design canvas at desktop and phone widths, and
every gate is green.

---

## Dependencies & Execution Order

### Phase dependencies

- **Setup (Phase 1)**: two lines that run in parallel.
  - Backend: T001 → T002, T008 → T009, T012.
  - Frontend: T003 → T004 → T005 → T006 → T007, T011.
  - T010 can run at any time.
  - T013 needs both lines. T014 needs T013. T015 needs T014. T016 needs T014.
- **Foundational (Phase 2)**: needs Setup. T017 → T018. T019 runs alongside T017–T018. T020
  needs T017 and T019. T021 needs T019. T022 needs T020 and T021. Phase 2 blocks both stories.
- **US1 (Phase 3)**: needs Foundational.
  - Backend: T023 → T024 → T025 → T026 → T027 → T028 → T029 → T030, T031.
  - Frontend: T032 → T033 → T035, with T034 after T032. It can start in parallel with the
    backend, working from the contract.
- **US2 (Phase 4)**: T036 needs T029. T037 is independent of the backend. T038 needs T033, T035
  and T037.
- **Polish (Phase 5)**: T039 and T040 need US1 and US2. T041 can run at any time. T042 and T043
  come last.
- **UI direction C (Phase 6)**: needs Phase 5. T044 → T045 → T047. T046 can run alongside T044
  and T045. T048 needs T045 and T046. T049 needs T047 and T048. T050 comes last.

### Rules within tasks

- Tests are written and seen failing before the code, inside the same `behavior` commit.
- The backend lands before the frontend, along the contract.
- At no commit does the API accept invalid input: validation (T020) and the error format (T022)
  exist before the first endpoint (T028).

### Parallel opportunities

- Setup: the backend and frontend lines; T010 at any time.
- Foundational: T019 alongside T017–T018.
- US1: the frontend T032–T035 alongside the backend T023–T031.
- US2: T037 alongside T036.
- Polish: T040 alongside T039; T041 alongside both.
- UI direction C: T046 (backend) alongside T044–T045 (frontend).

---

## Parallel Example: User Story 1

```text
# Backend line (sequential, one green commit each):
T023 Quote → T024 EF deps → T025 mapping → T026 migration → T027 trigger → T028 options → T029 create → T030 RC via API → T031 contract

# Frontend line, in parallel, against contracts/openapi.yaml:
Task: "T032 API types and QuoteApi (quote-api.ts + spec)"
Task: "T034 QuoteResult (quote-result.ts + spec)"
then T033 QuoteForm → T035 QuotePage
```

---

## Implementation Strategy

### MVP (User Story 1, with User Story 2 before review)

1. Phase 1 (Setup): scaffolds, then every check on. Hooks and CI are green on an empty solution,
   on Windows PowerShell 5.1 and in CI.
2. Phase 2 (Foundational): rules proven; validation and the error format exist before any
   endpoint.
3. Phase 3 (US1): priced quotes end to end. **Validate** with quickstart scenarios 1–5 and 8.
4. Phase 4 (US2): field-level feedback. **Validate** with scenarios 6–7 and the spot checks.
5. Phase 5 (Polish), then the PR with the gate summaries (T043).
6. Phase 6 (UI direction C): the agreed design, behavior unchanged. **Validate** with quickstart
   scenarios 1–12 (T050).

### Commit discipline

- One task with a kind is one increment and one commit, with the kind as prefix, e.g.
  `behavior: premium calculation for RC-01..RC-11`.
- Tests written first land in the same `behavior` commit as the code that makes them pass. Every
  commit compiles and is green.
- The size limits come from the skill's Policy, unchanged. A task that crosses one justifies it in
  its commit message.

---

## Notes

- Every test name or trait carries all the spec IDs it proves, FR included; T039 enforces this.
- Error wording has one source, error-codes.md; T040 enforces that the backend and frontend copies
  match it.
- "Today" in every test comes from `FakeTimeProvider` or a fixed options object, never from the
  wall clock. No test asserts on elapsed time.
- Out of scope, owned by later specs: reopening and finding quotes (R02), issuing a policy (R02),
  review rules (R07).
