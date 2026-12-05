---

description: "Task list for R01 Quote implementation"
---

# Tasks: Quote (R01)

**Input**: Design documents from `especificacion/001-quote/`

**Prerequisites**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md),
[data-model.md](data-model.md), [contracts/](contracts/), [quickstart.md](quickstart.md)

**Tests**: Required. Constitution Principles III and VII require tests written **first**, seen
failing, and named with the spec ID they prove (e.g. `[Trait("Spec","US1-AS2")]` in .NET, or
`describe('US1-AS2 …')` in Angular).

**Organization**: tasks are grouped by user story. Each task is one **increment**
(`small-incremental-changes`): one kind, green, its own commit. The kind is noted in
parentheses. Before each commit, run the `shift-left` pre-commit checks and a `code-quality-loop`
pre-commit pass.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: can run in parallel (different files, no dependency on an incomplete task)
- **[Story]**: the user story the task belongs to (US1, US2)
- Paths are relative to the repository root (`prueba/`)

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: scaffold both subsystems, and switch on the shift-left tooling before any feature
code exists.

- [ ] T001 (generated) Create the backend solution and projects:
  - `dotnet new sln --format slnx -n Northgate` → `Northgate.slnx`
  - `dotnet new classlib -n Northgate.Domain -o src/backend/Northgate.Domain`
  - `dotnet new web -n Northgate.Api -o src/backend/Northgate.Api`
  - after `dotnet new install xunit.v3.templates`: `dotnet new xunit3 -n Northgate.Domain.Tests -o tests/backend/Northgate.Domain.Tests` and `dotnet new xunit3 -n Northgate.Api.Tests -o tests/backend/Northgate.Api.Tests`
  - `dotnet sln add` all four, plus references Api→Domain, Domain.Tests→Domain, Api.Tests→Api

  Name the commands in the commit message. No hand edits.
- [ ] T002 (generated) Create the Angular workspace with
  `npx @angular/cli@22 new northgate-agents --directory src/frontend --style=scss --routing --ssr=false --skip-git`,
  naming the command in the commit.
- [ ] T003 (deps) Add Angular Material with `npx ng add @angular/material` in `src/frontend/`
  (theme: Azure/Blue; typography: yes).
- [ ] T004 [P] (docs/tooling) Add `.editorconfig` and `Directory.Build.props` at the repository
  root: `Nullable` enabled, `TreatWarningsAsErrors` true, `AnalysisLevel` latest-recommended,
  `ImplicitUsings` enabled. Run `dotnet format` and `dotnet build -warnaserror` to confirm green.
- [ ] T005 [P] (deps + docs/tooling) Add frontend lint and format:
  - `npx ng add angular-eslint` in `src/frontend/`
  - `src/frontend/.prettierrc` (singleQuote, printWidth 100) and `src/frontend/.prettierignore`

  Confirm green with `npx ng lint` and `npx prettier --check .`.
- [ ] T006 [P] (docs) Create `CLAUDE.md` at the repository root with the conventions the quality
  loop reads:
  - money is `decimal` / integer cents, never double
  - "today" comes only from `BusinessCalendar` / `TimeProvider`
  - errors go only through the Problem Details factory, with codes from
    `especificacion/*/contracts/error-codes.md`
  - the domain has no ASP.NET or EF references
  - tests carry spec IDs
  - quotes and premium movements are append-only
  - frontend amounts are formatted with the `en-IE` euro format, 2 decimals

  Link the patterns' skills.
- [ ] T007 [P] (docs/tooling) Add `src/frontend/proxy.conf.json` (`/api` →
  `http://localhost:5080`), wire it into `serve` in `src/frontend/angular.json`, and set the API
  port to 5080 in `src/backend/Northgate.Api/Properties/launchSettings.json`.
- [ ] T008 (docs/tooling) Add `scripts/preflight.ps1`. It runs the shift-left Policy commands for
  a stage parameter (`pre-commit`, `pre-push`, `ci`):
  - `dotnet format --verify-no-changes`
  - `dotnet build -warnaserror`
  - `dotnet test`
  - `npx prettier --check .`
  - `npx ng lint`
  - `npx ng test --watch=false`
  - the determinism grep (`DateTime.Now`, `DateTime.UtcNow`, `new Date()`, `Thread.Sleep`,
    `setTimeout`, `Math.random` in test files)

  It exits non-zero on any blocking failure.
- [ ] T009 (docs/tooling) Add `.github/workflows/ci.yml` running `scripts/preflight.ps1 -Stage ci`
  on pull requests (setup-dotnet 10.x, setup-node 22), so CI runs the same commands as local.

**Checkpoint**: an empty solution and app build; `scripts/preflight.ps1 -Stage pre-push` is
green.

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: the rating rules, the business calendar and the API host shared by both stories.

**⚠️ CRITICAL**: no user story work can begin until this phase is complete.

### Tests first

- [ ] T010 [P] (test) Create `tests/scenarios/rating-reference-cases.json`: RC-01..RC-11 from
  spec.md, each with `id`, `businessType`, `insuredValue`, and the expected `basePremium`,
  `largeValueLoading`, `minimumAdjustment` and `annualPremium` lines (research R-04: lines sum to
  the annual premium), plus the `rule` exercised. Copy it to test output from
  `tests/backend/Northgate.Domain.Tests/Northgate.Domain.Tests.csproj`.
- [ ] T011 [P] (test) Write `tests/backend/Northgate.Domain.Tests/Rating/PremiumCalculatorTests.cs`:
  - a data-driven theory over `rating-reference-cases.json`, asserting exact cents for every line,
    with each case's RC id as its trait
  - facts for EC-004 (500,000.00 vs 500,000.01), EC-005 (minimum and exactly-at-minimum) and
    EC-006 (half-to-even both directions, RC-10 and RC-11)
  - the invariant base + loading + minimum = annual

  Watch it fail to compile or fail.
- [ ] T012 [P] (test) Write `tests/backend/Northgate.Domain.Tests/Calendar/BusinessCalendarTests.cs`
  using `FakeTimeProvider`:
  - EC-007: window from 2026-12-05 to 2027-02-03
  - EC-008: 23:59 Europe/Madrid on 2026-12-05 is that business day, while UTC is already the 6th
  - EC-009: validUntil 2027-01-04
  - EC-012: 2028-02-29 → 2029-02-27
  - EC-013: 2027-03-01 → 2028-02-29
  - US1-AS5: 2027-01-15 → 2028-01-14

  Add the `Microsoft.Extensions.TimeProvider.Testing` package to the test project. Watch it fail.

### Implementation

- [ ] T013 (behavior) Implement `BusinessType` and `RateTable` (codes, display names, rates per
  1,000) in `src/backend/Northgate.Domain/Rating/BusinessType.cs` and
  `src/backend/Northgate.Domain/Rating/RateTable.cs`.
- [ ] T014 (behavior) Implement `PremiumCalculator` and `PremiumBreakdown` in
  `src/backend/Northgate.Domain/Rating/PremiumCalculator.cs` and
  `src/backend/Northgate.Domain/Rating/PremiumBreakdown.cs`, exactly as in data-model.md
  (Calculation; `MidpointRounding.ToEven`). Done when T011 is green.
- [ ] T015 (behavior) Implement `BusinessCalendar` and its options in
  `src/backend/Northgate.Domain/Calendar/BusinessCalendar.cs` and
  `src/backend/Northgate.Domain/Calendar/BusinessCalendarOptions.cs`:
  - `Today` from `TimeProvider` converted to `TimeZone`, which defaults to `Europe/Madrid`
  - `StartDateWindow`, `TermEnd(start)` and `ValidUntil(createdOn)`

  Done when T012 is green.
- [ ] T016 (behavior) Compose the API host in `src/backend/Northgate.Api/Program.cs`:
  - register `TimeProvider.System`
  - bind `BusinessCalendarOptions` from the `BusinessCalendar` section; in Development only,
    honor `BusinessCalendar:FixedNow` with a fixed `TimeProvider` (research R-07)
  - `AddProblemDetails()`, `AddOpenApi()`, `MapOpenApi()`
  - set JSON options so camelCase and enums serialize as their string codes
- [ ] T017 (test) Create the shared test host
  `tests/backend/Northgate.Api.Tests/Infrastructure/NorthgateApiFactory.cs`: a
  `WebApplicationFactory<Program>` that replaces `TimeProvider` with a `FakeTimeProvider` set to
  2026-12-05T10:00 Europe/Madrid and uses a shared in-memory SQLite connection. Add the
  `Microsoft.AspNetCore.Mvc.Testing` and `Microsoft.Extensions.TimeProvider.Testing` packages.

**Checkpoint**: rating and calendar rules are proven (RC-01..RC-11, EC-004..EC-009, EC-012,
EC-013) and the API host starts.

---

## Phase 3: User Story 1 - Price a quote for a business (Priority: P1) 🎯 MVP

**Goal**: an agent submits valid quote data and gets a saved, priced quote: reference, breakdown
that adds up, term and validity date.

**Independent Test**: create quotes for RC-01..RC-11 through the API and the UI; every annual
premium matches the spec table to the cent (SC-001), and identical inputs always give identical
premiums (SC-002).

### Tests for User Story 1 (write first, watch fail) ⚠️

- [ ] T018 [P] [US1] (test) Write `tests/backend/Northgate.Domain.Tests/Quotes/QuoteTests.cs`.
  `Quote.Create` with a fixed calendar sets:
  - the trimmed name
  - termEndDate (US1-AS5)
  - createdOn and validUntil (US1-AS4)
  - breakdown lines from `PremiumCalculator`

  The type exposes no setters (EC-014, FR-012).
- [ ] T019 [P] [US1] (test) Write
  `tests/backend/Northgate.Api.Tests/Quotes/CreateQuoteAcceptanceTests.cs` against
  `NorthgateApiFactory`:
  - US1-AS1: Corner Books → 201, 420.00, a reference matching `^Q-\d{6,}$`, the breakdown
  - US1-AS2: Restaurant 600,000.00 → 2,244.00, loading 204.00
  - US1-AS3: Office 100,000.00 → 150.00, minimum line 30.00
  - US1-AS4: validUntil 2027-01-04
  - US1-AS5: term 2027-01-15 → 2028-01-14
  - US1-AS6: two identical requests give equal premiums and different references
  - a theory over `rating-reference-cases.json` asserting the annual premium for every RC
    (SC-001)
- [ ] T020 [P] [US1] (test) Write
  `tests/backend/Northgate.Api.Tests/Quotes/QuoteOptionsTests.cs`: `GET /api/quote-options` on
  2026-12-05 returns today, startDateMin 2026-12-05, startDateMax 2027-02-03, the insured value
  limits, and the four business types with their rates (FR-004..FR-006).
- [ ] T021 [P] [US1] (test) Write
  `tests/backend/Northgate.Api.Tests/Contract/OpenApiContractTests.cs`. It loads
  `especificacion/001-quote/contracts/openapi.yaml` with the `Microsoft.OpenApi` YAML reader and
  the app's generated `/openapi/v1.json`, then asserts the same paths, methods and response
  status codes, and the same required property names for `Quote`, `PremiumBreakdown`,
  `QuoteOptions` and `Problem`.
- [ ] T022 [P] [US1] (test) Write
  `tests/backend/Northgate.Api.Tests/Persistence/QuoteImmutabilityTests.cs`: after creating a
  quote, a raw `UPDATE Quotes SET AnnualPremium = 1` fails with "Quotes are immutable", and the
  stored values are unchanged (FR-012, EC-014).

### Backend implementation for User Story 1

- [ ] T023 [US1] (behavior) Implement the immutable `Quote` aggregate in
  `src/backend/Northgate.Domain/Quotes/Quote.cs`:
  - a factory `Quote.Create(name, type, insuredValue, startDate, BusinessCalendar, TimeProvider)`
  - the invariants from data-model.md
  - `Reference` derived as `Q-{Id:D6}`

  Done when T018 is green.
- [ ] T024 [US1] (deps) Add `Microsoft.EntityFrameworkCore.Sqlite` and
  `Microsoft.EntityFrameworkCore.Design` 10.x to
  `src/backend/Northgate.Api/Northgate.Api.csproj`, and the `dotnet-ef` local tool
  (`dotnet new tool-manifest`, `dotnet tool install dotnet-ef`).
- [ ] T025 [US1] (behavior) Implement the EF Core mapping in
  `src/backend/Northgate.Api/Persistence/NorthgateDbContext.cs`,
  `src/backend/Northgate.Api/Persistence/QuoteConfiguration.cs` and
  `src/backend/Northgate.Api/Persistence/MoneyCentsConverter.cs`:
  - money as INTEGER cents, DateOnly as `yyyy-MM-dd` text, the business type as text
  - no `Reference` column
  - register the context with a `ConnectionStrings:Northgate` connection string
    (`Data Source=northgate.db`)
- [ ] T026 [US1] (generated) Create the initial migration with
  `dotnet ef migrations add InitialQuotes --project src/backend/Northgate.Api`, into
  `src/backend/Northgate.Api/Persistence/Migrations/`. No hand edits.
- [ ] T027 [US1] (behavior) Add the `Quotes_NoUpdate` trigger to the migration's `Up`/`Down` via
  `migrationBuilder.Sql(...)` in
  `src/backend/Northgate.Api/Persistence/Migrations/*_InitialQuotes.cs`, and apply migrations at
  startup in `src/backend/Northgate.Api/Program.cs`. Done when T022 is green.
- [ ] T028 [US1] (behavior) Implement `GET /api/quote-options` in
  `src/backend/Northgate.Api/Quotes/QuoteOptionsEndpoint.cs`, with DTOs in
  `src/backend/Northgate.Api/Quotes/QuoteDtos.cs` matching `QuoteOptions` in openapi.yaml. Done
  when T020 is green.
- [ ] T029 [US1] (behavior) Implement `POST /api/quotes` for valid input in
  `src/backend/Northgate.Api/Quotes/CreateQuoteEndpoint.cs`: map `CreateQuoteRequest` →
  `Quote.Create` → save → 201 with the `Quote` DTO. Add the DTOs to
  `src/backend/Northgate.Api/Quotes/QuoteDtos.cs`. Done when T019 and T021 are green.

### Frontend implementation for User Story 1

- [ ] T030 [P] [US1] (test) Write `src/frontend/src/app/quotes/quote-api.service.spec.ts` with
  `HttpTestingController`:
  - `getOptions()` calls `GET /api/quote-options`
  - `createQuote()` posts the request body unchanged and returns the typed `Quote`
- [ ] T031 [P] [US1] (test) Write `src/frontend/src/app/quotes/quote-form.component.spec.ts`
  (US1):
  - the business types are listed from the options
  - the date picker's min and max come from `startDateMin` and `startDateMax`
  - submitting a valid form calls `createQuote` with the typed values
- [ ] T032 [P] [US1] (test) Write `src/frontend/src/app/quotes/quote-result.component.spec.ts`
  (US1-AS1..AS5): it renders the reference, the four breakdown lines in `en-IE` euro format
  (e.g. `€2,244.00`), the term start and end, and "valid until".
- [ ] T033 [P] [US1] (behavior) Define the API types matching openapi.yaml (`QuoteOptions`,
  `CreateQuoteRequest`, `Quote`, `PremiumBreakdown`, `Problem`, `ProblemError`) in
  `src/frontend/src/app/core/api/api-models.ts`.
- [ ] T034 [US1] (behavior) Implement `QuoteApiService` (`getOptions`, `createQuote`) in
  `src/frontend/src/app/quotes/quote-api.service.ts`, and provide `HttpClient` in
  `src/frontend/src/app/app.config.ts`. Done when T030 is green.
- [ ] T035 [US1] (behavior) Implement `QuoteFormComponent` in
  `src/frontend/src/app/quotes/quote-form.component.ts`, `.html` and `.scss`:
  - a typed reactive form with Material inputs, a select list and a date picker
  - limits from the options
  - emits the request on submit

  Done when T031 is green.
- [ ] T036 [US1] (behavior) Implement `QuoteResultComponent` in
  `src/frontend/src/app/quotes/quote-result.component.ts`, `.html` and `.scss`. Done when T032 is
  green.
- [ ] T037 [US1] (behavior) Implement `QuotePageComponent` in
  `src/frontend/src/app/quotes/quote-page.component.ts`: load the options, submit through the
  service, and show the result. Route it as the default route in
  `src/frontend/src/app/app.routes.ts`.

**Checkpoint**: quickstart scenarios 1–5 and 8 pass against the running app. Invalid input is
not yet handled; US2 must land in the same PR, so nothing ships without validation.

---

## Phase 4: User Story 2 - Get clear feedback on invalid quote input (Priority: P2)

**Goal**: invalid input saves nothing and shows every problem, each on its own field, with a
stable code in the single error format.

**Independent Test**: submit each invalid input from the Edge Cases section. No quote is saved,
and each problem shows on its field with its code (SC-005).

### Tests for User Story 2 (write first, watch fail) ⚠️

- [ ] T038 [P] [US2] (test) Write
  `tests/backend/Northgate.Domain.Tests/Quotes/QuoteRequestValidatorTests.cs`. There is one fact
  per row of `contracts/error-codes.md` (except `REQUEST_MALFORMED` and `INTERNAL_ERROR`),
  covering:
  - EC-001: 10,000.00 is accepted, 9,999.99 is rejected
  - EC-002: 2,000,000.00 is accepted, 2,000,000.01 is rejected
  - EC-003: 150,000.005, 0 and negative values are rejected
  - EC-007: today, today + 60, yesterday and today + 61
  - EC-010: empty, whitespace-only, 200 and 201 characters, trimming
  - EC-011: an unknown type
  - the combination rules: one error per field, out-of-range wins over too-precise, all fields
    reported
- [ ] T039 [P] [US2] (test) Write
  `tests/backend/Northgate.Api.Tests/Quotes/CreateQuoteValidationTests.cs`:
  - US2-AS1: 9,999.99 → 400 `INSURED_VALUE_OUT_OF_RANGE` on `insuredValue`
  - US2-AS2: 2026-12-04 → `START_DATE_OUT_OF_WINDOW`, with the message naming 2026-12-05 and
    2027-02-03
  - US2-AS3: an empty name and 3,000,000.00 → both errors in one response
  - US2-AS4: content type `application/problem+json`, with `type`, `title`, `status` and an
    `errors` array whose codes come only from error-codes.md
  - malformed JSON and text in `insuredValue` → `REQUEST_MALFORMED` alone
  - after every 400, the `Quotes` table is still empty
  - a forced exception → 500 `INTERNAL_ERROR` with no stack trace in the body
- [ ] T040 [P] [US2] (test) Write `src/frontend/src/app/core/api/problem-details.spec.ts`:
  - a Problem body maps to `{ fieldErrors: Record<field, message>, formErrors: string[] }`
  - errors with `field: null` go to `formErrors`
  - a non-Problem error body becomes a generic form error
- [ ] T041 [P] [US2] (test) Extend `src/frontend/src/app/quotes/quote-form.component.spec.ts` with
  US2 cases:
  - client-side required, range and date-window errors show on their fields before submit
  - server field errors from a 400 show on the matching fields
  - form-level errors show above the form
  - no result is shown after a 400

### Backend implementation for User Story 2

- [ ] T042 [US2] (behavior) Implement the codes and the validator:
  - `QuoteErrorCode` constants matching error-codes.md, in
    `src/backend/Northgate.Domain/Quotes/QuoteErrorCode.cs`
  - `QuoteRequestValidator`, returning every violation as `(code, field, message)` with the
    combination rules, in `src/backend/Northgate.Domain/Quotes/QuoteRequestValidator.cs`

  Done when T038 is green.
- [ ] T043 [US2] (behavior) Implement the single error format in
  `src/backend/Northgate.Api/Errors/ProblemResults.cs` and
  `src/backend/Northgate.Api/Errors/ExceptionHandling.cs`:
  - a Problem Details factory building `type`, `title`, `status`, `detail` and `errors[]`
  - JSON binding and read failures → 400 `REQUEST_MALFORMED`
  - unhandled exceptions → 500 `INTERNAL_ERROR` with no internal detail

  Register both in `src/backend/Northgate.Api/Program.cs`.
- [ ] T044 [US2] (behavior) Run `QuoteRequestValidator` before `Quote.Create` in
  `src/backend/Northgate.Api/Quotes/CreateQuoteEndpoint.cs`, returning 400 through
  `ProblemResults` and saving nothing. Done when T039 is green.

### Frontend implementation for User Story 2

- [ ] T045 [P] [US2] (behavior) Implement the problem-details mapping in
  `src/frontend/src/app/core/api/problem-details.ts`. Done when T040 is green.
- [ ] T046 [US2] (behavior) Add field and form errors to `QuoteFormComponent` in
  `src/frontend/src/app/quotes/quote-form.component.ts` and `.html`:
  - client-side validators mirroring error-codes.md messages (required, range, at most
    2 decimals, date window from the options)
  - server field errors set on the controls; form errors in an alert region with
    `role="alert"`

  Handle the 400 in `src/frontend/src/app/quotes/quote-page.component.ts`. Done when T041 is
  green.

**Checkpoint**: quickstart scenarios 6 and 7 and the API spot checks pass. US1 and US2 work
together.

---

## Phase 5: Polish & Cross-Cutting Concerns

- [ ] T047 [P] (docs/tooling) Add `scripts/check-acceptance-coverage.ps1`. It extracts every
  `FR-*`, `US*-AS*`, `EC-*` and `RC-*` id from `especificacion/001-quote/spec.md` and fails if
  any id is missing from the test names, traits and `tests/scenarios/*.json`. Wire it into
  `scripts/preflight.ps1` at `pre-push` (shift-left acceptance coverage check).
- [ ] T048 [P] (docs) Write the README sections in `README.md` at the repository root:
  - how to run (from quickstart.md)
  - the persistence choice and why (research R-05)
  - where tests live (`tests/backend/`, `tests/scenarios/`, and frontend `*.spec.ts` next to
    the code)
  - R01 scope and what was cut (reopening quotes moved to R02)
- [ ] T049 Run [quickstart.md](quickstart.md) end to end: the automated verification, all eight
  manual scenarios, the API spot checks and the immutability check. Fix any gap as its own
  increment.
- [ ] T050 Run the pre-push gates and put their summaries in the PR description:
  - `scripts/preflight.ps1 -Stage pre-push` (or the `preflight` agent)
  - the `increment-reviewer` agent on the branch
  - the `verification-reviewer` agent on the branch: every FR, AS, EC and RC id verified
  - the `code-quality-loop` pre-push pass (high risk tier: rating, calendar, persistence)

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: no dependencies. T001 comes before T004 and T008; T002 before T003, T005
  and T007; T008 before T009.
- **Foundational (Phase 2)**: depends on Setup. It blocks both user stories.
- **US1 (Phase 3)**: depends on Foundational.
- **US2 (Phase 4)**: depends on Foundational. It reuses US1's endpoint (T029) and form (T035),
  so in practice it runs after US1. **US1 and US2 ship together in one PR**, so the app never
  reaches review without validation (Principle II: nothing incomplete is user-visible).
- **Polish (Phase 5)**: depends on US1 and US2.

### Within each phase

- Tests (T011, T012, T018–T022, T030–T032, T038–T041) are written and seen **failing** before the
  task that makes them pass (Principle VII).
- Backend lands before frontend, along the contract (`small-incremental-changes` decomposition
  convention).
- Domain → persistence → endpoints; API types → service → components → page.

### Parallel Opportunities

- Setup: T004, T005, T006 and T007 after their scaffolds.
- Foundational: the tests T010, T011 and T012 together; then T013–T014 alongside T015.
- US1: the backend tests T018–T022 together; the frontend tests T030–T032 together, with T033
  alongside them. Frontend work (T030–T033) can start once T021's contract is agreed, in parallel
  with backend T023–T029.
- US2: the tests T038–T041 together; T045 alongside T042–T044.

---

## Parallel Example: User Story 1

```text
# Backend tests together (all fail first):
Task: "T018 Quote domain tests in tests/backend/Northgate.Domain.Tests/Quotes/QuoteTests.cs"
Task: "T019 Acceptance tests in tests/backend/Northgate.Api.Tests/Quotes/CreateQuoteAcceptanceTests.cs"
Task: "T020 Options tests in tests/backend/Northgate.Api.Tests/Quotes/QuoteOptionsTests.cs"
Task: "T021 Contract tests in tests/backend/Northgate.Api.Tests/Contract/OpenApiContractTests.cs"
Task: "T022 Immutability tests in tests/backend/Northgate.Api.Tests/Persistence/QuoteImmutabilityTests.cs"

# Frontend, against the contract, while the backend is built:
Task: "T030 quote-api.service.spec.ts"
Task: "T031 quote-form.component.spec.ts"
Task: "T032 quote-result.component.spec.ts"
Task: "T033 api-models.ts"
```

---

## Implementation Strategy

### MVP (User Story 1, then User Story 2 before review)

1. Phase 1 (Setup): scaffolds and shift-left tooling, so the checks are green on an empty
   solution.
2. Phase 2 (Foundational): rating and calendar rules proven against RC and EC.
3. Phase 3 (US1): priced quotes end to end. **Validate** with quickstart scenarios 1–5 and 8.
4. Phase 4 (US2): validation and errors. **Validate** with scenarios 6–7 and the spot checks.
5. Phase 5 (Polish), then open the PR with the gate summaries (T050).

### Commit discipline

- One task is one increment and one commit, with its kind as prefix:
  `test: RC-01..RC-11 rating reference cases`.
- A test task commits its failing tests as `test` only if the suite stays green. Otherwise mark
  the tests skipped with the implementing task id, and un-skip them in that task (the
  `replay-regression` convention).
- Each increment stays within the thresholds: about 200 hand-written lines, 10 files,
  1 subsystem.

---

## Notes

- [P] tasks touch different files and have no dependency on an incomplete task.
- Every test name or trait carries its spec ID; T047 enforces this.
- "Today" in every test comes from `FakeTimeProvider` or a fixed options object, never the wall
  clock.
- Out of scope here, and owned by later specs: reopening and finding quotes (R02), issuing a
  policy (R02), review rules (R07).
