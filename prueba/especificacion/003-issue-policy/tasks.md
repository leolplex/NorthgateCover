---

description: "Task list for 003 Issue a Policy (R02)"
---

# Tasks: Issue a Policy (R02)

**Input**: Design documents from `especificacion/003-issue-policy/`

**Prerequisites**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md),
[data-model.md](data-model.md), [contracts/](contracts/), [quickstart.md](quickstart.md).

Machine prerequisites: as R01 (.NET SDK 10.0.401, Node 22, gitleaks).

**Tests**: required (constitution Principles III, IV, VII). In every `behavior` task the tests
are written first, seen failing, and land in the same commit as the code that makes them pass.
`test` tasks change only tests.

**Spec IDs in tests**: this feature's IDs are qualified, `[Trait("Spec", "003:FR-004")]` in .NET
and `describe('003:FR-010 …')` in Angular. Each task lists the IDs its tests must carry. The
acceptance-coverage check enforces them once the spec leaves Draft (T026).

**Organization**: grouped by user story. **Each task with a kind is exactly one increment**
(`small-incremental-changes`): one kind (in parentheses), green, its own commit, kind as the
message prefix. Tasks without a kind (T024, T025) are run-and-report and produce no commit.
Size follows the skill's Policy: about 200 changed hand-written lines, 10 files, 1 subsystem.
Generated EF migration files are counted apart, as `generated` content inside the task that
needs them, and say so in the commit message.

Before each commit:
- the pre-commit hook runs `scripts/preflight.ps1 -Stage pre-commit`;
- run `dotnet build Northgate.slnx -warnaserror` and `dotnet test --solution Northgate.slnx --no-build`;
  for frontend tasks also `cd src/frontend; npm.cmd test -- --watch=false`;
- run a `code-quality-loop` pre-commit pass. **High** risk tier: T009, T010, T011, T014.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: can run in parallel with the **previous task in the list** (different files, no
  dependency between them)
- **[Story]**: the user story the task serves (US1..US3)
- Paths are relative to the repository root (`prueba/`)

---

## Phase 1: Setup (checks and empty projects)

**Purpose**: teach the checks about a second feature contract, and create the Policy projects.

- [X] T001 (build) Make `scripts/check-error-catalog.ps1` read **every**
  `especificacion/*/contracts/error-codes.md` and **every** `*ErrorCode.cs` under `src/backend`
  (excluding `bin`/`obj`), instead of one of each (research P-10).
  - A code documented in two catalogues fails.
  - Client-only rows (HTTP `—`) stay exempt from the backend side.
  - The backend parse is unchanged: code consts before `class Messages`, message consts after,
    plus `ProblemResults.cs`.
  - Update the `.DESCRIPTION` block.
  - Until T008 adds `PolicyErrorCode.cs`, the 003 server codes are missing on the backend side.
    While a catalogue's spec `**Status**` is Draft, only "documented but missing in the
    backend" is waived. A code that exists on both sides must still have the same message, so
    wording drift is caught from T008 on.
  - Verify by deleting one message from a copy of the 001 catalogue: the check fails. Restore
    it.
- [X] T002 [P] (test) Relax the R01 OpenAPI test in
  `tests/backend/Northgate.Api.Tests/Contract/OpenApiContractTests.cs` (research P-11):
  - `FR001_paths_methods_operation_ids_and_status_codes_match_the_contract` asserts that 001's
    operations are **present** in the generated document, unchanged, instead of equal to it.
  - Add `Every_published_operation_is_in_a_feature_contract`. It loads every
    `especificacion/*/contracts/openapi.yaml` and asserts that the generated operations are a
    subset of their union. Trait `003:FR-016`.
  - Today both pass. Verify the second one can fail by adding a dummy `MapGet` locally, then
    remove it.
- [X] T003 (generated) Create the Policy projects with `dotnet new classlib`:
  `src/backend/Modules/Policy/Northgate.Policy.{Contracts,Domain,Application,Infrastructure}`.
  Create `tests/backend/Modules/Policy/Northgate.Policy.Tests` with the same template as
  `Northgate.Quoting.Tests`. Add all five with `dotnet sln add Northgate.slnx`. Delete
  `Class1.cs`.
- [X] T004 (build) Wire the references from research P-01:
  - Contracts → BuildingBlocks, Quoting.Contracts.
  - Domain → BuildingBlocks, Contracts (for `PolicyError` and `PolicyErrorCode`, as
    Quoting.Domain does).
  - Application → Domain, Contracts, Quoting.Contracts.
  - Infrastructure → Application.
  - Policy.Tests → Policy.Infrastructure, Quoting.Infrastructure.
  - Northgate.Api → Policy.Contracts, Policy.Infrastructure.

  Copy the csproj settings Quoting's projects have (nullable, analyzers, `InternalsVisibleTo`
  for tests). Copy `xunit.runner.json` and the MTP settings into Policy.Tests from Quoting.Tests.
  Run `dotnet test --project tests/backend/Northgate.ArchitectureTests`: the empty projects
  must be placed by `ArchitectureScope` and pass AR-1..AR-5.
- [X] T005 (deps) Add `Microsoft.Extensions.DependencyInjection.Abstractions` to
  `Northgate.Policy.Application.csproj`, at the version Quoting.Application uses.
- [X] T006 [P] (deps) Add `Microsoft.EntityFrameworkCore.Sqlite`,
  `Microsoft.EntityFrameworkCore.Design` (PrivateAssets all) and
  `Microsoft.Extensions.Options.ConfigurationExtensions` to
  `Northgate.Policy.Infrastructure.csproj`, at Quoting.Infrastructure's versions. Add
  `Microsoft.Extensions.Configuration` and `Microsoft.Extensions.TimeProvider.Testing` to
  Policy.Tests, as in Quoting.Tests.

**Checkpoint**: build and every test green. The new projects are empty.

---

## Phase 2: Foundational (Quoting read, Policy domain and persistence)

**Purpose**: everything the three stories share. The quote read through Quoting's contract, the
issue rules, and the append-only tables. No endpoint yet.

**⚠️ CRITICAL**: no user story work begins until T009 is green.

- [X] T007 (behavior) Add `FindQuoteAsync` to Quoting (contracts/policy-module.md, research P-02):
  - Tests first, in `tests/backend/Modules/Quoting/Northgate.Quoting.Tests/Application/FindQuoteTests.cs`,
    on an in-memory SQLite database built with `AddQuotingModule`:
    - a saved quote is found by `Q-000001`, `" q-000001 "` and `q-000001`, with every value as
      created;
    - `Q-999999`, `ABC`, `Q-` and the empty string or null find nothing;
    - a row inserted with the R01 schema is found.
    - Traits `003:EC-006`, `003:EC-007`, `003:FR-015`.
  - Code:
    - `Quote.TryParseReference(string?, out int id)` in
      `src/backend/Modules/Quoting/Northgate.Quoting.Domain/Quote.cs` (trim, ignore case,
      `Q-` + digits);
    - `IQuoteStore.FindAsync(int id, CancellationToken)` and its `QuoteStore` implementation
      (`AsNoTracking`);
    - `IQuotingModule.FindQuoteAsync` in
      `src/backend/Modules/Quoting/Northgate.Quoting.Contracts/IQuotingModule.cs`;
    - `QuotingModule.FindQuoteAsync`, which reuses `ToCreated`.
- [X] T008 (behavior) Add the Policy contracts and the domain issue rules (research P-06, P-07;
  data-model.md "Domain"):
  - Tests first, in `tests/backend/Modules/Policy/Northgate.Policy.Tests/Domain/`
    (as built: `AgentNameRuleTests.cs`, `QuoteRuleTests.cs` and `PolicyIssueTests.cs`, with the
    `IssueCases.cs` loader), driven by `tests/scenarios/r02-issue-cases.json` (new). Each row gives today, the quote's validUntil
    and startDate, the agent name, and the expected errors or `issued`.
    - Rows:
      - day of validity accepted, day after → `QUOTE_EXPIRED`;
      - start today accepted, start yesterday → `QUOTE_START_DATE_PASSED`;
      - expired and start passed → only `QUOTE_EXPIRED`;
      - name `""`, `"   "`, 100 and 101 characters, `"  Ana  "` (recorded `Ana`);
      - bad name plus expired → both errors;
      - leap-day term 2028-02-29 → 2029-02-27 kept.
    - Also, for each 001 RC-01..RC-11 row of `tests/scenarios/rating-reference-cases.json`,
      the issued version keeps the quote's breakdown and the movement amount equals the annual
      premium.
    - The issue movement has type `Issue`, effective date = start date, recordedAt = now, and
      reason `Issued from quote Q-000001`. Status is `Active`, and the premium in force equals
      version 1's annual premium.
    - Traits `003:FR-002`, `003:FR-003`, `003:FR-006`, `003:FR-008`, `003:FR-009`,
      `003:FR-010`, `003:FR-011`, `003:FR-014`, `003:FR-018`, `003:FR-019`, `003:EC-001`,
      `003:EC-004`, `003:EC-005`, `003:EC-010`, `003:EC-011`, `003:EC-012`, `003:SC-001`.
  - Code:
    - `Northgate.Policy.Contracts`: `PolicyError`, and `PolicyErrorCode` with codes and message
      templates copied from contracts/error-codes.md. The records of contracts/policy-module.md
      without `IPolicyModule`, which arrives in T010.
    - `Northgate.Policy.Domain`:
      - `IssuableQuote`;
      - `IssueRules` with `CheckAgentName` (trim, 1–100) and `AgentNameMaxLength` as
        `static readonly` (see 002 AR-4); as built there is no separate `AgentName` type;
      - `Policy` with `Issue(IssuableQuote, string? agentName, DateTimeOffset now, BusinessCalendar calendar)`
        returning the policy or the errors;
      - `PolicyVersion` and `PremiumMovement`, immutable, with private setters for EF;
      - invariant checks: the breakdown adds up, and the movement amount equals the version's
        annual premium.
    - Messages fill their placeholders (`{quoteReference}`, `{validUntil}`, `{startDate}`,
      `{agentNameMaxLength}`).
  - Run `scripts/check-error-catalog.ps1`: the 003 server codes now match.
- [X] T009 (behavior) Policy persistence (research P-04, P-05; data-model.md "Tables",
  "Database rules"). **High risk.**
  - Tests first, in `tests/backend/Modules/Policy/Northgate.Policy.Tests/Persistence/`:
    - `PolicyStoreTests`: a policy, version 1 and its movement round-trip with every value and
      exact cents. Saving a second policy for the same quote reference throws the
      unique-constraint failure that `PolicyStore` reports as `DuplicateQuote`.
    - `AppendOnlyTests`: plain-SQL `UPDATE` and `DELETE` on `Policies`, `PolicyVersions` and
      `PremiumMovements` each fail with `… are append-only`.
    - `PolicyMigrationTests`:
      - Policy's migration is recorded in `__EFMigrationsHistory_Policy` and not in
        `__EFMigrationsHistory`;
      - a database built as R01 left it (reuse the `UpgradeFromR01Tests` setup) gains the three
        tables with its quotes untouched;
      - a failure while saving (simulated with a movement whose insert the test makes fail)
        leaves no policy and no version.
    - Traits `003:FR-012`, `003:FR-013`, `003:EC-007`, `003:EC-009`, `003:SC-003`.
  - Code, in `src/backend/Modules/Policy/Northgate.Policy.Infrastructure/Persistence/`:
    - `PolicyDbContext` with `MigrationsHistoryTable("__EFMigrationsHistory_Policy")`;
    - configurations for the three tables, with the money and business-type converters
      delegating to `Money` and `RateTable`;
    - `PolicyStore` implementing the `IPolicyStore` port, declared in
      `Northgate.Policy.Application/IPolicyStore.cs`: `AddAsync`, `FindByQuoteReferenceAsync`;
    - migration `InitialPolicies` (generated with `dotnet ef migrations add`, then the
      hand-written trigger and index SQL in `Up`/`Down`).
  - Update `tests/backend/Northgate.ArchitectureTests/ProductionArchitectureTests.cs`
    `AR_3_sees_the_Quoting_context_and_its_Quotes_table` to expect two contexts:
    `QuotingDbContext` → `Quotes`, and `PolicyDbContext` → `Policies`, `PolicyVersions`,
    `PremiumMovements`. Rename it to `AR_3_sees_each_module_context_and_its_tables` (research
    P-13).

**Checkpoint**: domain rules and persistence are green. The architecture tests pass with two
modules.

---

## Phase 3: User Story 1 - Issue a policy from a valid quote (Priority: P1) 🎯 MVP

**Goal**: the agent issues a policy from the quote they just created. They see the policy
number, status, term, premium in force and the issue movement with their name.

**Independent Test**: create a quote, enter a name, issue it. The confirmation shows the quote's
business, term and premium, and one ISSUE movement with who, when and why (quickstart steps
1–2).

- [X] T010 [US1] (behavior) Add the issue use case and registration (research P-07, P-12):
  - Tests first, in
    `tests/backend/Modules/Policy/Northgate.Policy.Tests/Application/IssuePolicyTests.cs`.
    They use a service collection with `AddQuotingModule` + `AddPolicyModule` on one in-memory
    SQLite connection, and a `FakeTimeProvider`.
    - Quote Q-000001 is created on 2026-12-05 and issued on 2026-12-10. The result is
      `P-000001`, Active, with the quote's values, one version and one movement.
    - The quote read back through `FindQuoteAsync` is unchanged.
    - Issued on 2027-01-04 → issued.
    - `MidnightCrossingClock` (copy the Quoting test helper into Policy.Tests): one business day
      is used.
    - `Q-999999` → `QuoteNotFound`, and nothing is saved.
    - Issuing Q-000001 a second time → `AlreadyIssued`, naming `P-000001`, and still one policy.
    - A rule error from `Policy.Issue` (expired) → `NotIssuable`. A bad name → `Invalid`.
    - Traits `003:FR-001`, `003:FR-004`, `003:FR-005`, `003:FR-017`, `003:EC-002`,
      `003:EC-003`, `003:EC-008`, `003:US1-AS1`, `003:US1-AS2`, `003:US1-AS3`, `003:US1-AS4`,
      `003:US2-AS2`, `003:US2-AS3`.
  - Code:
    - `IPolicyModule` with `GetPolicyOptions` and `IssuePolicyAsync`, in Policy.Contracts.
    - `PolicyModule` (internal) in Policy.Application:
      - one clock reading;
      - field checks;
      - `FindQuoteAsync` through `IQuotingModule`;
      - "already issued" via `FindByQuoteReferenceAsync`;
      - `Policy.Issue`;
      - save;
      - map to `IssuedPolicy`, or `Rejected(failure, errors)`.
    - `PolicyApplicationRegistration`.
    - `PolicyModuleRegistration.AddPolicyModule` and `MigratePolicyDatabase` in
      Policy.Infrastructure, with `TryAddSingleton` for the calendar. Change
      `QuotingModuleRegistration` to `TryAddSingleton` for the calendar too. Its tests must
      stay green.
- [X] T011 [US1] (behavior) Add the host endpoints for issuing (contracts/openapi.yaml
  `getPolicyOptions`, `issuePolicy`; research P-09):
  - Tests first, in `tests/backend/Northgate.Api.Tests/Policies/IssuePolicyAcceptanceTests.cs`:
    - POST a quote, then POST `/api/policies` with its reference and `agentName`. The response
      is 201 with the contract's example values (US1-AS1, US1-AS2).
    - The RC-06 quote issues at 2,475.00 with the breakdown 2,250.00 + 225.00 (US1-AS4).
    - `GET /api/policy-options` returns `agentNameMaxLength` 100.
  - Refusal tests, in `tests/backend/Northgate.Api.Tests/Policies/IssuePolicyRefusalTests.cs`.
    Each asserts the status, the codes and messages from contracts/error-codes.md, and that
    the `Policies` and `PremiumMovements` row counts did not change. Move the clock with
    `NorthgateApiFactory.Clock`.
    - Q-000001 on 2027-01-05 → 422 `QUOTE_EXPIRED`, "Quote Q-000001 expired on 2027-01-04.
      Create a new quote." (US2-AS1, EC-001);
    - the start-passed case of US2-AS5 → 422 `QUOTE_START_DATE_PASSED`;
    - `Q-999999` → 422 `QUOTE_NOT_FOUND`, "No quote has this reference." (US2-AS3);
    - issuing Q-000001 twice → the second is 409 `QUOTE_ALREADY_ISSUED`, "Quote Q-000001 has
      already been issued as policy P-000001." (US2-AS2, EC-003);
    - no `agentName` → 400 `AGENT_NAME_REQUIRED`; no `quoteReference` → 400
      `QUOTE_REFERENCE_REQUIRED`;
    - a bad name on an expired quote → 400 with both errors (EC-012);
    - an unreadable body → 400 `REQUEST_MALFORMED` alone.
  - Also add `tests/backend/Northgate.Api.Tests/Contract/IssuePolicyContractTests.cs`.
    Following `OpenApiContractTests`, it checks the operations and shapes of
    `getPolicyOptions` and `issuePolicy` against `especificacion/003-issue-policy/contracts/openapi.yaml`.
  - Traits `003:FR-003`, `003:FR-004`, `003:FR-005`, `003:FR-007`, `003:FR-016`,
    `003:FR-018`, `003:FR-019`, `003:US1-AS1`, `003:US1-AS2`, `003:US1-AS4`, `003:US2-AS1`,
    `003:US2-AS2`, `003:US2-AS3`, `003:US2-AS5`, `003:US2-AS6`, `003:US2-AS7`, `003:EC-001`,
    `003:EC-003`, `003:EC-004`, `003:EC-012`, `003:SC-006`.
  - Expected to cross the 10-file limit (endpoints, DTOs, `ProblemResults`, `Program.cs`, the
    factory and three test files). Say so in the commit message. If it also crosses about 200
    lines, split `GET /api/policy-options` into its own increment first.
  - Code:
    - `src/backend/Northgate.Api/Policies/`: `IssuePolicyEndpoint`, `PolicyOptionsEndpoint`,
      and `PolicyDtos` (`IssuePolicyRequestDto`, `PolicyDto`, versions, movements; amounts with
      2 decimals, `ACTIVE`/`ISSUE` as upper-case codes).
    - `ProblemResults.ForPolicy(IssueFailure, errors)` in
      `src/backend/Northgate.Api/Errors/ProblemResults.cs`. It maps `Invalid` to 400,
      `QuoteNotFound` and `NotIssuable` to 422, and `AlreadyIssued` to 409.
    - `Program.cs`: `AddPolicyModule` after `AddQuotingModule`, and `MigratePolicyDatabase`
      after `MigrateQuotingDatabase`.
    - In `tests/backend/Northgate.Api.Tests/Infrastructure/NorthgateApiFactory.cs`, point
      `PolicyDbContext` at the shared connection, as is done for Quoting.
  - Re-record only the `/openapi/v1.json` case of `tests/scenarios/r01-golden-responses.json`
    (`NORTHGATE_WRITE_GOLDEN=1`). Check that the diff adds only the two operations and their
    schemas.
- [X] T012 [P] [US1] (behavior) Add the agent name in the frontend (research P-08, P-14):
  - Tests first:
    - `src/frontend/src/app/core/agent-name.spec.ts`: the name is saved trimmed, read back
      after reload from `localStorage` key `northgate.agentName`, and can be cleared.
    - `src/frontend/src/app/core/agent-name-field.spec.ts`: shows "Issuing as Ana" and lets the
      agent change it; refuses empty and too-long names with the `error-messages.ts` messages,
      the limit coming from `getPolicyOptions`; shows `POLICY_OPTIONS_UNAVAILABLE` when the
      options fail.
    - Titles carry `003:FR-010`, `003:EC-011`, `003:US2-AS6`.
  - Code:
    - `core/agent-name.ts` (`AgentName`, signals) and `core/agent-name-field.ts`
      (`AgentNameField`) under `src/frontend/src/app/`.
    - `policies/policy-api.ts` (`PolicyApi.getPolicyOptions`, `issuePolicy`).
    - The policy types in `core/api/api-models.ts`.
    - `AGENT_NAME_REQUIRED`, `AGENT_NAME_TOO_LONG` and the three client-only codes in
      `core/api/error-messages.ts`.
    - The field in `app.html`.
- [X] T013 [US1] (behavior) Add issuing from the quote result in the frontend:
  - Tests first:
    - `src/frontend/src/app/policies/issue-policy.spec.ts`: with a name set, clicking
      **Issue policy** posts the reference and name, then shows `IssuedPolicy` (policy number,
      Active, term, premium in force in `en-IE` euros, the ISSUE movement with name, date and
      reason).
      - Without a name, the field asks for it and nothing is posted.
      - A server Problem shows the server's message.
      - A non-Problem failure shows `POLICY_ISSUE_FAILED`.
      - While busy, the button is disabled, so a double click sends one request.
    - Extend `src/frontend/src/app/quotes/quote-result.spec.ts`: the action is shown under a
      created quote.
    - Titles carry `003:US1-AS5`, `003:US1-AS1`, `003:US1-AS2`, `003:US2-AS7`, `003:EC-003`.
  - Code:
    - `policies/issue-policy.ts` (`IssuePolicy`);
    - `policies/issued-policy.ts` (`IssuedPolicy` view);
    - use the action in `quotes/quote-result.html` and `quotes/quote-result.ts`.

**Checkpoint**: US1 works end to end. This is the MVP: an agent can turn a quote into a
policy.

---

## Phase 4: User Story 2 - Refuse quotes that cannot be issued (Priority: P1)

**Goal**: expired, already issued, unknown and past-start quotes, and a missing name, are
refused with their reason. Nothing is saved, and one quote never becomes two policies. The
rules and their API refusals land with the code that enforces them (T008, T010, T011). This
phase adds the concurrent race and the UI for each refusal.

**Independent Test**: try each refusal and check its code, status and message, with no new
rows. Ten concurrent issues give exactly one policy (quickstart steps 3–5).

- [X] T014 [US2] (behavior) Handle the concurrent race (research P-04, P-15). **High risk.**
  - Tests first:
    - In Policy.Tests, `IssuePolicyTests`: when the store reports `DuplicateQuote` (both
      requests passed the "already issued" check), the use case returns `AlreadyIssued` with
      the winner's number.
    - In `tests/backend/Northgate.Api.Tests/Policies/ConcurrentIssueTests.cs`:
      - the factory runs on a temporary SQLite **file** with a connection per request
        (`NorthgateApiFactory.OnFile(path)`, new);
      - ten `POST /api/policies` for one quote are started together with `Task.WhenAll`;
      - assert exactly one 201 and nine 409s naming the same policy number, and one row in
        each of `Policies` and `PremiumMovements`. The file is deleted afterwards.
    - Traits `003:FR-004`, `003:US2-AS4`, `003:SC-002`.
  - Code: in `PolicyModule`, catch `DuplicateQuote` from `PolicyStore.AddAsync`, read the
    winner, and return `AlreadyIssued`.
- [X] T015 [US2] (behavior) Show the refusals in the frontend:
  - Tests first, in `src/frontend/src/app/policies/issue-policy.spec.ts`:
    - a 409 shows the server message with the policy number;
    - a 422 shows "expired" and "start date has passed" messages from the server;
    - a 400 with `agentName` shows the error on the name field and `quoteReference` above the
      action;
    - nothing is shown as issued.
    - Titles carry `003:US2-AS1`, `003:US2-AS2`, `003:US2-AS3`, `003:US2-AS5`, `003:US2-AS7`.
  - Code: map the Problem body with `core/api/problem-details.ts` (`toFormErrors`) in
    `IssuePolicy`.

**Checkpoint**: every R02 rule holds over the API and in the UI. One quote becomes at most one
policy under concurrency.

---

## Phase 5: User Story 3 - Find a quote by its reference (Priority: P2)

**Goal**: the agent enters a reference and sees the quote as priced, with status Valid, Expired
or Issued (policy number), and why it can't be issued if it can't. From a valid quote they can
issue it.

**Independent Test**: look up a valid, an issued, an expired, a past-start and an unknown
reference, and check status, `blockedBy` and the issue action (quickstart steps 3, 5, 6, 7).

- [X] T016 [US3] (behavior) Add `FindQuoteToIssueAsync` to Policy (research P-03; data-model.md
  "Quote status"):
  - Tests first, in
    `tests/backend/Modules/Policy/Northgate.Policy.Tests/Application/FindQuoteToIssueTests.cs`.
    Each row of the data-model table gives its status and `blockedBy`:
    - issued and later than its validity → `Issued` + number;
    - expired → `Expired`;
    - start passed → `Valid` + `QUOTE_START_DATE_PASSED`;
    - valid → `Valid` + null;
    - unknown → null result.
    - The `blockedBy` of each case equals the first error `IssuePolicyAsync` returns for the
      same quote and day. Assert this for every row, so the two can't disagree.
    - Traits `003:FR-015`, `003:US3-AS1`, `003:US3-AS2`, `003:US3-AS3`, `003:US3-AS4`.
  - Code: `IPolicyModule.FindQuoteToIssueAsync` and its implementation, sharing the rule order
    with `IssuePolicyAsync` through one private method.
- [X] T017 [US3] (behavior) Add the host endpoint `GET /api/quotes/{reference}`
  (contracts/openapi.yaml `getQuoteToIssue`):
  - Tests first, in `tests/backend/Northgate.Api.Tests/Quotes/QuoteLookupTests.cs`:
    - 200 with the contract example for Q-000001;
    - `q-000001` and `%20Q-000001%20` find it (EC-006);
    - `Q-999999` and `ABC` → 404 `QUOTE_NOT_FOUND`, field null;
    - after issue, status `ISSUED` with `P-000001`;
    - `GET /api/quotes` (no reference) still returns the R01 405 golden response.
  - Extend `IssuePolicyContractTests` with `getQuoteToIssue`.
  - Traits `003:FR-015`, `003:EC-006`, `003:US3-AS1`, `003:US3-AS3`, `003:US3-AS4`.
  - Code: `src/backend/Northgate.Api/Quotes/QuoteToIssueEndpoint.cs` and its DTO in
    `QuoteDtos.cs`, mapped in `Program.cs`.
  - Re-record only the `/openapi/v1.json` golden case again, and check that the diff is only
    the new operation.
- [X] T018 [US3] (behavior) Add the **Find quote** page in the frontend:
  - Tests first, in `src/frontend/src/app/quotes/quote-lookup.spec.ts`:
    - the page at `/quotes/find` looks up the trimmed reference;
    - it shows the quote (reusing `QuoteResult`) with its status;
    - Valid → the `IssuePolicy` action;
    - Issued → the policy number and no action;
    - Expired or `blockedBy` → the server's message and no action;
    - 404 → "No quote has this reference.";
    - a network failure → `QUOTE_LOOKUP_FAILED`;
    - an empty reference → `QUOTE_REFERENCE_REQUIRED` from `error-messages.ts` with no request.
    - Titles carry `003:US3-AS1`, `003:US3-AS2`, `003:US3-AS3`, `003:US3-AS4`, `003:EC-006`.
  - Code:
    - `quotes/quote-lookup.ts` (`QuoteLookup`);
    - `PolicyApi.getQuoteToIssue`;
    - the route `quotes/find` in `app.routes.ts`, placed before `**`;
    - navigation links "New quote" and "Find quote" in `app.html`.

**Checkpoint**: all three stories work independently and together.

---

## Phase 6: Polish & cross-cutting

- [X] T019 (docs) Update `CLAUDE.md`:
  - "Modules": today the modules are `Quoting` and `Policy`; Policy reads quotes only through
    `IQuotingModule`;
  - "append-only" covers policies, versions and premium movements (triggers reject UPDATE and
    DELETE);
  - the 003 ID example.
- [X] T020 [P] (docs) Update `README.md`:
  - layout (Policy module and tests);
  - persistence (Policy's tables and history table);
  - the test table;
  - the run steps (agent name, Find quote);
  - the AI section entry for R02.
- [X] T021 (docs) Update the as-built diagrams with the c4-architecture skill:
  - `docs/architecture/c4-components-api.md` gains a `policy` subgraph with `IPolicyModule`,
    `PolicyModule`, `PolicyDbContext`, `PolicyStore`;
  - `c4-containers.md` gains the Policy tables;
  - a new `c4-dynamic-issue-policy.md` shows the as-built issue flow (no outbox);
  - mark the planned steps of `target-dynamic-issue-policy.md` that are now built.
- [X] T022 (test) Teach `tests/backend/Northgate.ArchitectureTests/Guidance/GuidanceTests.cs` the
  `policy` subgraph: each component in it must sit in a `Northgate.Policy.*` assembly. Verify by
  mislabelling one component locally. Trait `002:FR-013` (guidance in step with code); this
  feature adds no ID of its own here.
- [X] T023 (docs) Record in `especificacion/003-issue-policy/quickstart.md` any command that
  differed when run. Mark T001–T023 `[X]` in this file.
- [X] T024 Run `quickstart.md` end to end, including the `sqlite3` append-only probe and the
  manual UI steps 1–7. Report each step's result. No commit unless T023 needs a fix.
- [X] T025 Run the reviewers on the branch and fix or justify each finding in its own
  increment:
  - `increment-reviewer` (shape);
  - `verification-reviewer` (every 003 ID has a test);
  - `code-quality-loop` pre-push;
  - `preflight` pre-push.
- [X] T026 (docs) Set `especificacion/003-issue-policy/spec.md` `**Status**: Implemented`,
  which turns on acceptance-coverage enforcement for 003. Mark T024–T026 `[X]`. Pre-push must
  stay 12/12.

---

## Dependencies & Execution Order

```text
T001 ─┐
T002 ─┼─► T003 ► T004 ► T005, T006 ─► T007 ─► T008 ─► T009 ─┬─► US1: T010 ► T011 ► T012 ► T013
      │                                                    │
      │                                                    ├─► US2: T014 ► T015   (after T011)
      │                                                    │
      │                                                    └─► US3: T016 ► T017 ► T018   (after T011, T013)
      └──────────────────────────────────────────────────────────► Polish: T019..T026 (after all stories)
```

- **Setup (T001–T006)**: T001 and T002 are independent. The projects (T003) come before their
  references and packages.
- **Foundational (T007–T009)**: T007 (Quoting) is independent of T008 (Policy domain) in code,
  but stays sequential for review. T009 needs T008's types.
- **US1 (T010–T013)**: the MVP. T012 can run alongside T011 (frontend vs. backend).
- **US2 (T014–T015)**: needs T011's endpoint. T015 needs T013's component.
- **US3 (T016–T018)**: needs T010's use case and T011's host wiring. T018 reuses T013's
  `IssuePolicy`.
- **Polish**: after the stories. T019 and T020 are parallel.

## Parallel opportunities

- T001 ‖ T002: script vs. test project.
- T005 ‖ T006: different csproj files.
- T011 ‖ T012: backend host vs. frontend name field (T012 needs only the contract, and mocks
  HTTP).
- T016 ‖ T015: Policy.Application vs. frontend.
- T019 ‖ T020: CLAUDE.md vs. README.

Example for US1 with two agents: one takes T010 → T011, the other T012. Then both meet at T013.

## Implementation strategy

- **MVP**: Phases 1–3 (T001–T013). An agent can issue a policy from a quote just created, with
  their name recorded. Stop and validate with quickstart steps 1–2.
- **Then US2** (T014–T015) before any demo to users. The refusals are already enforced and
  tested over the API in T010–T011. US2 adds the concurrent race, the last part of "at most
  one policy", and shows each refusal properly in the UI.
- **Then US3** (T016–T018): customers who call back later.
- **Then Polish** (T019–T026): guidance, diagrams, reviewers, and Status → Implemented.

Every task leaves the build and all tests green and is committed on its own (constitution
Principle II). Nothing is pushed until T025's reviewers and preflight pass.
