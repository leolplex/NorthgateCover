---

description: "Task list for feature 010, Errors (NFR2)"
---

# Tasks: Errors (NFR2)

**Input**: Design documents from `especificacion/010-errors/`

**Prerequisites**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md),
[data-model.md](data-model.md), [contracts/error-format.md](contracts/error-format.md),
[quickstart.md](quickstart.md)

**Tests**: Required. Constitution III/VII and CLAUDE.md say tests come first, from the spec IDs.
Every test carries qualified IDs: `[Trait("Spec","010:FR-001")]` in .NET, `describe('010:FR-005 …')`
in Angular. Tests are deterministic: `NorthgateApiFactory` with its fixed clock, no sleeps, no
random data.

**Organization**: Tasks are grouped by user story. Paths are relative to `prueba/`.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependency on an unfinished task)
- **[Story]**: The user story the task belongs to (US1, US2, US3)

## Increments (constitution II, plan "Constitution Check")

| # | Kind | Tasks | Commit message (kind first, constitution II) |
|---|---|---|---|
| 1a | refactor (test code) | T003–T005 | `refactor: share the error catalogue reader (010 T003–T005)` |
| 1b | docs (contracts) | T006 | `docs: Problem schema on every 004–009 error response (010 T006)` |
| 1c | test | T007–T011 | `test: error contract sweep for every request (010 T007–T011)` |
| 2 | behavior | T012–T017 | `behavior: show every refusal message (010 T012–T017)` |
| 3 | docs | T018–T020 | `docs: README section for NFR2 (010 T018–T020)`; the README test lands with the README it verifies, and the message says so |

Run `code-quality-loop` before each commit and `scripts/preflight.ps1 -Stage pre-commit` on each.

---

## Phase 1: Setup

**Purpose**: Confirm the baseline is green before anything moves.

- [ ] T001 Run `scripts/preflight.ps1 -Stage pre-commit` from `prueba/` on `feat/010-errors` and record that it passes; if it fails, stop and fix the baseline in a separate commit first.
- [ ] T002 [P] Run `dotnet test --project tests/backend/Northgate.ArchitectureTests --filter-class "*ErrorCatalogTests"` and `dotnet test --project tests/backend/Northgate.Api.Tests --filter-class "*ErrorFormatTests"` and note both pass; they are the refactor safety net for T003–T005 and T010.

---

## Phase 2: Foundational

**Purpose**: None. No task blocks all three stories: US1 is test and contract work, US2 is
frontend only, US3 is the README. US1's shared reader (T003–T005) blocks only US1.

---

## Phase 3: User Story 1 - Every refusal has the same shape (Priority: P1) 🎯 MVP

**Goal**: One sweep test proves that every operation declaring a 4xx response refuses in the one
Problem format, with catalogued codes and messages, and that every contract declares it (FR-001..
FR-004, SC-001). No production change.

**Independent Test**: `dotnet test --project tests/backend/Northgate.Api.Tests --filter-trait "Spec=010:FR-001"`
and `... "Spec=010:FR-003"` pass; adding a new endpoint with a 4xx response and no sweep row makes
`ErrorContractSweepTests` fail.

### Shared catalogue reader (increment 1a, refactor: behaviour of `ErrorCatalogTests` unchanged)

- [ ] T003 [US1] Create `tests/backend/Shared/ErrorCatalogue.cs`: `namespace Northgate.Tests.Shared;` `internal static partial class ErrorCatalogue` with `internal sealed record Row(string Code, string Http, string Message)` and `internal static IReadOnlyList<Row> Read(string path)`. Move the regex `^\|\s*(?<rest>`[A-Z_]+`.*)$` and the cell split from `ServerCodesInCatalogue` in `tests/backend/Northgate.ArchitectureTests/ErrorCatalogTests.cs`: cells `[0]` code (trim `` ` ``), `[2]` HTTP status (`—` means client-only), `[4]` message. Add `internal static bool IsServerCode(this Row row) => row.Http != "—";`. Pure: no xunit or ASP.NET references (research R-2).
- [ ] T004 [US1] Link the file into both test projects with `<Compile Include="..\Shared\ErrorCatalogue.cs" Link="Shared\ErrorCatalogue.cs" />` in `tests/backend/Northgate.ArchitectureTests/Northgate.ArchitectureTests.csproj` and `tests/backend/Northgate.Api.Tests/Northgate.Api.Tests.csproj` (depends on T003).
- [ ] T005 [US1] In `tests/backend/Northgate.ArchitectureTests/ErrorCatalogTests.cs`, make `ServerCodesInCatalogue` call `ErrorCatalogue.Read(path).Where(r => r.IsServerCode()).ToDictionary(r => r.Code, r => r.Message)` and delete the `CatalogueRow` regex; keep `UpperCaseCode`. Run the T002 command: same tests, same result (depends on T004).

### Contracts declare the Problem schema (increment 1b, FR-003)

- [ ] T006 [P] [US1] In each of `especificacion/004-endorsement/contracts/openapi.yaml`, `especificacion/005-cancellation/contracts/openapi.yaml`, `especificacion/006-history/contracts/openapi.yaml`, `especificacion/007-search/contracts/openapi.yaml`, `especificacion/008-quote-review/contracts/openapi.yaml` and `especificacion/009-traceability/contracts/openapi.yaml`, every 4xx/5xx response today reads `content: {application/problem+json: {}}`, with no schema. Give each `schema: {$ref: "#/components/schemas/Problem"}`, and add a `Problem` + `ProblemError` schema to that file's `components.schemas` (copy from `especificacion/003-issue-policy/contracts/openapi.yaml`) where it is missing. Change no status, path or operation, so `OpenApiContractTests.Every_published_operation_is_in_a_feature_contract` still passes.

### Tests for User Story 1 (increment 1c)

- [ ] T007 [US1] Create `tests/backend/Northgate.Api.Tests/Contract/ErrorContractSweepTests.cs`, class `ErrorContractSweepTests(NorthgateApiFactory factory) : IClassFixture<NorthgateApiFactory>`. Load the generated document from `/openapi/v1.json` and every `especificacion/*/contracts/openapi.yaml` the way `OpenApiContractTests` does (`Load`, `FeatureContractPaths`; copy or make those helpers `internal static` in `tests/backend/Northgate.Api.Tests/Contract/OpenApiContractTests.cs`). Add test **`FR003_every_error_response_is_declared_as_a_Problem`** with traits `010:FR-003`, `010:FR-001`, `010:US1-AS2`: for every operation in every document, each response whose status starts with 4 or 5 has exactly the content type `application/problem+json`, and its schema (after `$ref`) has the properties `type`, `title`, `status`, `detail`, `errors`, and `errors.items` has `code`, `field`, `message`. The failure message names the document, the `operationId` and the status (depends on T006).
- [ ] T008 [US1] In the same file, add a sweep table `public static TheoryData<string, string, string, string?, int> Refusals` (operationId, method, path, JSON body or null, expected status) with at least these rows, no database set-up needed:

  | operationId | Request | Status |
  |---|---|---|
  | `createQuote` | `POST /api/quotes` `{}` | 400 |
  | `getQuoteToIssue` | `GET /api/quotes/Q-999999` | 404 |
  | `reviewQuote` | `POST /api/quotes/Q-999999/review` `{}` | 400 |
  | `reviewQuote` | `POST /api/quotes/Q-999999/review` with a valid decision, agent name and reason (see `tests/backend/Northgate.Api.Tests/Quotes/ReviewQuoteTests.cs`) | 404 |
  | `issuePolicy` | `POST /api/policies` `{}` | 400 |
  | `getPolicy` | `GET /api/policies/P-999999` | 404 |
  | `searchPolicies` | `GET /api/policies?page=0` | 400 |
  | `endorsePolicy` | `POST /api/policies/P-999999/endorsements` `{}` | 400 |
  | `cancelPolicy` | `POST /api/policies/P-999999/cancellation` `{}` | 400 |

  Add theory **`FR001_FR002_every_refusal_is_a_catalogued_Problem`** with traits `010:FR-001`, `010:FR-002`, `010:US1-AS1`, `010:US1-AS2`, `010:EC-001`: send the row with `factory.CreateClient()`; assert the status; content type `application/problem+json`; `status` equals the HTTP status; `type` and `title` are non-empty strings; `errors` has at least one item; each item has a string `code`, a string-or-null `field` and a string `message`. Then, for each error, look the code up in `ErrorCatalogue.Read` over every `especificacion/*/contracts/error-codes.md` (server rows only): the code is in a catalogue, every catalogue row for that code has the same message (merge repeated codes this way, never with `ToDictionary`), and the response message equals it. The **status** is checked against the contract, not the catalogue: it equals the row's expected status, and the generated document declares it for that `operationId`. (A code's status can depend on the request: `QUOTE_NOT_FOUND` is 422 on issue but 404 on `GET /api/quotes/{reference}` and on review; see `especificacion/003-issue-policy/contracts/error-codes.md`.) (Depends on T005, T007.)
- [ ] T009 [US1] In the same file, add **`SC001_the_sweep_covers_every_operation_that_declares_a_4xx`** with traits `010:FR-001`, `010:FR-003`: the distinct operationIds in `Refusals` equal the set of generated operations with any 4xx response (today the eight above; `getQuoteOptions` and `getPolicyOptions` declare none), and every row's expected status is one its operation declares, so a row cannot count for an operation its request never reaches. A new endpoint that declares a 4xx response without a row fails the test. On failure, list the missing and the extra operationIds (depends on T008).
- [ ] T010 [P] [US1] In `tests/backend/Northgate.Api.Tests/Errors/ErrorFormatTests.cs`, add `[Trait("Spec", "010:FR-004")]` and `[Trait("Spec", "010:US1-AS3")]` to `EC015_an_unreadable_body_is_REQUEST_MALFORMED_alone`, `US2AS4_an_unknown_path_or_method_is_problem_details_too` and `US2AS4_an_unexpected_exception_is_a_generic_500_without_internal_detail`. Traits only, no assertion change.

### Verify User Story 1

- [ ] T011 [US1] Run `dotnet test --project tests/backend/Northgate.Api.Tests --filter-trait "Spec=010:FR-001"` and `--filter-trait "Spec=010:FR-003"`. Any failure is a real NFR2 gap: fix the contract (docs) or the endpoint's `.Produces<ProblemBody>` (behaviour, its own commit), never the assertion. Then run `scripts/check-error-catalog.ps1` (depends on T007–T010).

**Checkpoint**: US1 complete. Every request's refusals are proven in one place.

---

## Phase 4: User Story 2 - The agent sees every reason a request was refused (Priority: P1)

**Goal**: `toFormErrors` never drops a message; the quote page shows messages for fields its
form lacks above the form (FR-005, FR-006, EC-001..EC-003, SC-002).

**Independent Test**: `cd src/frontend; npm test -- --watch=false` passes, including the `010:`
specs in `problem-details.spec.ts` and `quote-page.spec.ts`.

### Tests for User Story 2 (write first, see them fail)

- [ ] T012 [P] [US2] In `src/frontend/src/app/core/api/problem-details.spec.ts`, add `describe('010:FR-005 toFormErrors keeps every message', …)` with:
  - `it('010:US2-AS3 a second message for the same field goes to formErrors')`: errors `[{A, 'businessName', 'm1'}, {B, 'businessName', 'm2'}]` → `fieldErrors = {businessName: 'm1'}`, `formErrors = ['m2']`;
  - `it('010:US2-AS2 with shownFields, a field the page does not show goes to formErrors')`: `toFormErrors(err, 'QUOTE_REQUEST_FAILED', ['businessName'])` with errors on `businessName` and `agentName` → `fieldErrors = {businessName}`, `formErrors = [agentName's message]`;
  - `it('010:US2-AS2 without shownFields, every field goes to fieldErrors as today')`;
  - `it('010:EC-001 formErrors keeps the order the server sent')`: errors `[{field: 'x', m1}, {field: null, m2}, {field: 'x', m3}, {field: null, m4}]` → `formErrors = ['m2', 'm3', 'm4']` (server order, EC-001);
  - `it('010:FR-005 every message of the Problem is in fieldErrors or formErrors')`: for a 5-error Problem mixing all cases, the count of `Object.values(fieldErrors)` plus `formErrors.length` is 5.
- [ ] T013 [P] [US2] In the same file, add `describe('010:FR-006 no readable Problem', …)` with `it('010:US2-AS4 …')` cases: status 0 `ProgressEvent`, a 502 HTML body, and a body `{errors: []}` each give `formErrors = [clientErrorMessage(fallback)]` and empty `fieldErrors`, for fallbacks `'QUOTE_REQUEST_FAILED'` and `'POLICY_ISSUE_FAILED'`.
- [ ] T014 [P] [US2] In `src/frontend/src/app/quotes/quote-page.spec.ts`, add `describe('010:FR-005 the quote page shows every message', …)`, flushing `POST /api/quotes` with `HttpTestingController`:
  - `it('010:US2-AS1 a field the form shows gets its message on the field')`: a `startDate` error appears in that field's `mat-error`, not in `[role="alert"]`;
  - `it('010:US2-AS2 a field the form does not show appears above the form')`: an error with field `agentName` appears in `[role="alert"]`;
  - `it('010:US2-AS3 a second message for a field appears above the form')`;
  - `it('010:EC-002 a message is shown as text')`: message `<b>x</b>` shows literally in `textContent` and no `b` element is created;
  - `it('010:EC-003 the list above the form is role="alert"')`;
  - `it('010:US2-AS4 an unreachable server shows the client message')`: `req.error(new ProgressEvent('error'))` shows `clientErrorMessage('QUOTE_REQUEST_FAILED')` and no status number.

### Implementation for User Story 2

- [ ] T015 [US2] In `src/frontend/src/app/core/api/problem-details.ts`, change `toFormErrors(error, fallback = 'QUOTE_REQUEST_FAILED', shownFields?: readonly string[])`: put the first message for a shown field in `fieldErrors` (a `Map`, so a field named like an Object key still counts) and every other message (field `null`, a field already shown, or a field not in `shownFields` when it is given) in `formErrors`, in server order (EC-001). Keep the non-Problem branch unchanged. Update the JSDoc to cite 010 FR-005 and the "nothing dropped" invariant (data-model.md) (depends on T012, T013).
- [ ] T016 [US2] In `src/frontend/src/app/quotes/quote-form.ts`, export `export const QUOTE_FIELDS: readonly QuoteField[] = ['businessName', 'businessType', 'insuredValue', 'startDate'];` (the `formControlName`s in `quote-form.html`). In `src/frontend/src/app/quotes/quote-page.ts`, line 126, call `toFormErrors(error, 'QUOTE_REQUEST_FAILED', QUOTE_FIELDS)` (depends on T015).
- [ ] T017 [US2] Run `cd src/frontend; npm test -- --watch=false`. The specs of `issue-policy`, `endorse-policy`, `cancel-policy`, `policy-history`, `search-policies`, `quote-lookup` and `review-quote` must still pass unchanged (plan: they only gain the duplicate-field behaviour). If one fails because it asserted that a second message is dropped, update that assertion to the 010 rule and add the `010:FR-005` ID to its title (depends on T014–T016).

**Checkpoint**: US1 and US2 complete; every message of every refusal reaches the agent.

---

## Phase 5: User Story 3 - The README explains NFR2 (Priority: P2)

**Goal**: A reviewer learns from the README how NFR2 is met and which tests prove it (FR-007).

**Independent Test**: `ErrorsReadmeTests.FR007_the_README_explains_NFR2` passes: the README has an NFR2
paragraph covering the four points of US3-AS1.

- [ ] T018 [US3] Create `tests/backend/Northgate.ArchitectureTests/Guidance/ErrorsReadmeTests.cs` (next to 009's `TraceabilityReadmeTests`, whose NFR1 section now ends where NFR2's starts) with `[Fact]` **`FR007_the_README_explains_NFR2`**, traits `010:FR-007` and `010:US3-AS1`: read `README.md` through `RepoFiles.Path` and assert it contains `NFR2`, `application/problem+json`, `error-codes.md`, `ErrorContractSweepTests`, `ErrorFormatTests`, `ErrorCatalogTests` and `problem-details.spec.ts`. Run it and see it fail before T019.
- [ ] T019 [US3] In `README.md`, under "Scope and cuts", after the NFR1 paragraph (line 172 onwards), add "NFR2 (feature 010): errors." with bullets, in the README's short style:
  - the one format: RFC 9457 Problem Details, `application/problem+json`, `errors[{code, field, message}]`, also for unknown addresses, unsupported actions, unreadable requests and unexpected failures;
  - the catalogues: `especificacion/*/contracts/error-codes.md`, summarised in `especificacion/010-errors/contracts/error-format.md`, kept in step by `scripts/check-error-catalog.ps1`;
  - how pages show errors: the first message for a field on that field, every other message in the list above the form, and the page's own message when the server cannot be reached;
  - proof: `ErrorContractSweepTests`, `ErrorFormatTests`, `ErrorCatalogTests`, `problem-details.spec.ts`.
- [ ] T020 [US3] Run `dotnet test --project tests/backend/Northgate.ArchitectureTests --filter-trait "Spec=010:FR-007"` and see it pass (depends on T018, T019).

**Checkpoint**: All three stories complete.

---

## Phase 6: Polish & Cross-Cutting Concerns

- [ ] T021 Check that every spec ID has a test carrying it (SC-003): FR-001..FR-006 and US1-AS1..AS3, US2-AS1..AS4, EC-001..EC-003 in the tests above; FR-007 and US3-AS1 are proven by T018. Fix any gap with a test in the matching file.
- [ ] T022 Set `**Status**: Implemented` in `especificacion/010-errors/spec.md` line 3, so `scripts/check-acceptance-coverage.ps1` and `scripts/check-error-catalog.ps1` enforce 010.
- [ ] T023 Run `scripts/preflight.ps1 -Stage pre-push` and the manual steps in `especificacion/010-errors/quickstart.md`. Run `code-quality-loop` at pre-push and put its summary (resolved, disputed and residual findings) in the PR description. Run the `verification-reviewer` agent and close any unverified ID. Run the `increment-reviewer` agent on `main..feat/010-errors` and split or justify any commit it flags. Run the `preflight` agent and open the PR only when it reports the branch clear.

---

## Dependencies & Execution Order

### Phase dependencies

- **Setup (Phase 1)**: none.
- **Foundational (Phase 2)**: empty.
- **US1 (Phase 3)**, **US2 (Phase 4)**, **US3 (Phase 5)**: each can start after Setup. They touch
  disjoint files (backend tests and contracts / frontend / README).
- **Polish (Phase 6)**: after all three. T022 last but one, so the coverage checks run on the
  finished feature.

### Within US1

T003 → T004 → T005 (refactor commit) · T006 (contract commit, parallel with T003–T005) ·
T007 → T008 → T009, with T010 in parallel · T011 last.

### Within US2

T012, T013, T014 in parallel (tests first, failing) → T015 → T016 → T017.

### Story dependencies

- **US1**: independent.
- **US2**: independent; it does not need the backend sweep.
- **US3**: names the tests from US1 and US2, so write it last to avoid naming a class that does
  not exist yet.

---

## Parallel Example: User Story 1

```text
Task: "T003–T005 shared ErrorCatalogue reader in tests/backend/Shared/ErrorCatalogue.cs"
Task: "T006 Problem schema in especificacion/004..009/contracts/openapi.yaml"
Task: "T010 010 traits in tests/backend/Northgate.Api.Tests/Errors/ErrorFormatTests.cs"
```

## Parallel Example: User Story 2

```text
Task: "T012 010:FR-005 specs in src/frontend/src/app/core/api/problem-details.spec.ts"
Task: "T014 010:FR-005 specs in src/frontend/src/app/quotes/quote-page.spec.ts"
```

(T012 and T013 edit the same file: run them as one task if done in parallel with others.)

---

## Implementation Strategy

### MVP first (User Story 1)

1. Phase 1 (Setup).
2. US1: increments 1a, 1b, 1c. Stop and check that the sweep passes and catches a missing row.

### Incremental delivery

1. US1 → commit 1a, 1b, 1c: NFR2's API half is proven.
2. US2 → commit 2: no message is lost on any page.
3. US3 → commit 3: the README explains it.
4. Polish → status Implemented, pre-push.

---

## Notes

- No new error code, message or status (spec Assumptions). If a task seems to need one, stop:
  add it to the catalogue first (CLAUDE.md "Errors"), in its own commit.
- No production backend change is planned. If T011 finds an endpoint whose error response is
  not declared, that fix is a separate behaviour commit.
- `010:` qualifies every new ID; bare IDs mean 001.

---

## Phase 7: Review fixes (T023 findings, 2026-12-07)

The four T023 reviews ran (preflight clear; verification 3 weak IDs; quality 1 medium and 6 low; increment split first). These fixes follow them.

- [ ] T024 [US2] Server order everywhere (verification, quality F3; the user chose the spec's EC-001 over the R-3 draft): `toFormErrors` keeps server order, and every page passes the fields it shows on its own controls and uses `formErrors` as its list (`issue-policy`, `endorse-policy`, `cancel-policy`, `review-quote` pass their name field, plus `reason` on cancel; `policy-history`, `search-policies` and `quote-lookup` pass `[]`). Page test `010:FR-005 010:EC-001` in `issue-policy.spec.ts`.
- [ ] T025 [US1] Quality F1: `ErrorContractSweepTests.SC001_the_sweep_covers_every_operation_that_can_refuse` compares the sweep with every operation except `CannotRefuse` (`getQuoteOptions`, `getPolicyOptions`), which must declare no 4xx. Quality F2: the sweep no longer claims `010:EC-001`.
- [ ] T026 [US2] Quality F4: `quote-form.spec.ts` checks that `QUOTE_FIELDS` equals the form's controls and the rendered `formControlName`s.
- [ ] T027 [US3] Quality F5: `ErrorsReadmeTests` requires the three proving tests as a subset, in any order.
- [ ] T028 [US1] Quality F6: `ErrorCatalogue.Row` drops the unused `Field`.
- Accepted as residual risk, for the PR description:
  - The published Problem schema does not require `errors` (with `minItems: 1`) or `field`. The sweep enforces both on real responses.
  - FR-002's two-way check is `scripts/check-error-catalog.ps1`, which carries no ID.
  - The quote page tests stub `QuoteApi` rather than the HTTP layer.
- Out of this branch: the `.claude/` move went to its own PR (`chore/claude-at-root`). Quality F7 (a doc path, the Spec Kit manifest) is handled there.
