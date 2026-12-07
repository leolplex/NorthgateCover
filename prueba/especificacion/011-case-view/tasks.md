# Tasks: Case view

**Input**: [spec.md](spec.md), [plan.md](plan.md), [research.md](research.md),
[data-model.md](data-model.md), [contracts/](contracts/), [quickstart.md](quickstart.md)

Each task is one green commit of the kind in brackets (constitution II). Tests come first, carry
the `011:` IDs and land in the same `behavior` commit as the code they prove (VII). Frontend
paths are under `src/frontend/src/app/`; backend under `src/backend/`; tests under
`tests/backend/`. Everything user-visible stays behind `caseView` (off) until T024.

## Phase 1: Setup

- [X] T001 (docs) Commit the 011 spec, plan, research, data model, contracts and quickstart in especificacion/011-case-view/
- [X] T002 (behavior) Client codes `CASE_SEARCH_FAILED` and `CASE_LOAD_FAILED` with their catalogue messages in core/api/error-messages.ts; scripts/check-error-catalog.ps1 passes against contracts/error-codes.md

## Phase 2: Foundational (blocks all stories)

- [X] T003 (behavior) `APP_FEATURES` injection token `{ caseView: false }` in core/features.ts, provided at root by the token's factory (so tests and the app share the default); spec core/features.spec.ts proves the default is off (R-7)
- [X] T004 (behavior) `BusinessDateAdapter` (parse and format dd/mm/yyyy and d/m/yyyy, invalid text gives an invalid date) and `MAT_DATE_LOCALE` `en-IE`, as `provideBusinessDateAdapter()` in each component with a date picker (component providers, so component tests get it too), replacing `provideNativeDateAdapter()` in quotes/quote-form.ts; spec core/business-date-adapter.spec.ts with `011:FR-011 011:US4-AS2` (01/03/2027 is 1 March; 31/02/2027 invalid; the start-date window's min and max round-trip) (R-4)
- [X] T005 (refactor) One set of control rules in styles.scss: main `mat-flat-button`, other `mat-stroked-button`, destructive `.danger` stroked button in the error colour, outlined `mat-form-field`; no page uses them yet, so nothing changes on screen (R-5)
- [X] T006 (behavior) `CaseApi.loadCase(reference)` in cases/case-api.ts: the quote with its issue status, then its policy when issued, through the existing `PolicyApi` reads (today comes from the existing `QuoteApi.getOptions()`); spec cases/case-api.spec.ts with HttpTestingController (one read when not issued, two when issued, encoding, 404 passes through)

**Checkpoint**: flag, dates, controls and reads exist; nothing visible has changed.

## Phase 3: User Story 1 - One page per case, with where it stands (P1) 🎯 MVP

**Goal**: `/cases/:reference` shows the steps, the quote, the policy and the activity.

**Independent test**: open the case of a quote in each state (valid, needs review, approved,
declined, expired, issued, endorsed, cancelled) and compare the steps and facts with
data-model.md.

- [X] T007 [US1] (behavior) `caseSteps(caseData)`, `nextAction(steps)` and `caseActivity(caseData)` in cases/case-state.ts, one rule per data-model.md row; spec cases/case-state.spec.ts with `011:FR-002 011:FR-007 011:US1-AS2 011:US1-AS4 011:US1-AS5`, one case per row (not needed, approved, declined, expired before review, blocked by start date, issued, active, cancelled, expired policy) and the activity order
- [X] T008 [P] [US1] (behavior) `CaseProgress` in cases/case-progress.ts: `<ol>` of four steps, state text on each, `aria-current="step"` on the current one, a polite live region announcing changes; spec cases/case-progress.spec.ts with `011:FR-002 011:EC-005`
- [X] T009 [P] [US1] (behavior) `CaseActivity` in cases/case-activity.ts: oldest first, who where recorded, dates via `displayBusinessDate`; spec cases/case-activity.spec.ts with `011:FR-007 011:US1-AS5`
- [X] T010 [US1] (behavior) `CasePage` in cases/case-page.ts at route `cases/:reference`, guarded by a `canMatch` that reads `caseView` (off: the address falls through to New quote; R-7): loads the quote, then the policy when issued; shows business, `CaseProgress`, the quote (reuse quotes/quote-result.ts without its Issue action), the policy summary and its history (reuse policies/policy-timeline.ts), `CaseActivity`; a stopped case says why and offers New quote; not found → the 404 message and New quote, never a blank page (EC-001; the search box there comes with T018, when the search exists); unreadable → `CASE_LOAD_FAILED`; spec cases/case-page.spec.ts with `011:FR-001 011:US1-AS1 011:US1-AS3 011:US1-AS4 011:EC-001`, plus a router test that the route does not match with the flag off and does with it on

**Checkpoint**: every case can be opened by address and read; no actions yet.

## Phase 4: User Story 2 - The next step happens on the case page (P1)

**Goal**: review, issue, endorse and cancel from the case, in context, without typing a reference.

**Independent test**: take one large quote from review to cancellation on `/cases/Q-…` without
typing a reference or policy number (quickstart 2, steps 2–5).

- [X] T011 [US2] (behavior) Review on the case: when Review is current, `CasePage` shows why review is needed (information style, not error), then the quote, then the decision from quotes/review-quote.ts with Approve (main) and Decline… (destructive, opens the reason field); on success the case reloads, and a refusal reloads it and keeps the message; spec in cases/case-page.spec.ts with `011:FR-004 011:US2-AS2 011:FR-006 011:FR-014` (posts the 008 review body unchanged), plus the 008 review tests in quotes/quote-lookup.spec.ts updated for the new order and the Decline… step
- [X] T012 [US2] (behavior) Issue on the case: when Policy is current, `CasePage` offers Issue (reuse policies/issue-policy.ts, now the main button); on success it shows the returned policy at once and reloads into Policy done and Changes current without the side-panel policy box; a reload that fails after an action keeps the case with the message; spec with `011:US2-AS3 011:FR-006 011:FR-014 011:US2-AS6` (posts the 003 issue body unchanged)
- [X] T013 [P] [US2] (behavior) `CaseEndorse` in cases/case-endorse.ts: shows "Now insured for {value}" and "Takes effect between {earliest} and {term end}" (R-8, earliest = latest of today, start date, current version's effective date; `changeDates` in cases/case-state.ts, shared with T014), Material date picker with those as min and max, new insured value, Endorse policy (main), Back (other); posts to the 004 endpoint; refusals per 010; spec cases/case-endorse.spec.ts with `011:FR-005 011:US2-AS4 011:US2-AS6 011:FR-014` (posts the 004 endorsement body unchanged)
- [X] T014 [P] [US2] (behavior) `CaseCancel` in cases/case-cancel.ts: same context and dates, reason field, Cancel policy (destructive); posts to the 005 endpoint; spec cases/case-cancel.spec.ts with `011:FR-005 011:US2-AS4 011:US2-AS6 011:FR-014` (posts the 005 cancellation body unchanged)
- [X] T015 [US2] (behavior) Changes on the case: when Changes is current, `CasePage` offers Endorse and Cancel policy opening T013/T014 in place; after either, the case reloads with the new history entry; a refusal about the policy itself (409, or 422 with no field to fix) closes the form, reloads the case and keeps the message; a cancelled or expired policy offers neither; spec with `011:FR-003 011:US2-AS4 011:US2-AS5 011:FR-006 011:EC-003 011:EC-006`

**Checkpoint**: the whole lifecycle runs on one page by address.

## Phase 5: User Story 3 - Find a case from anywhere (P2)

**Goal**: one search by quote reference, policy number or business name.

**Independent test**: search a reference, a policy number and part of a name; each opens or lists
its case (quickstart 1 and 4).

- [X] T016 [US3] (behavior) Quoting search: `IQuotingModule.SearchQuotesAsync(QuoteSearch)` and `QuoteSearchPage` (items are `CreatedQuote`) in Modules/Quoting/Northgate.Quoting.Contracts/; page and size checks (`SEARCH_PAGE_INVALID`) in Modules/Quoting/Northgate.Quoting.Application/QuotingModule.cs; `IQuoteStore.SearchAsync` in Modules/Quoting/Northgate.Quoting.Infrastructure/Persistence/QuoteStore.cs (text in quote-reference form matches that reference only, ignoring case, and finds nothing if absent (EC-002); other text matches the business name with contains, escaped `LIKE`, newest first, count then `Skip/Take`, no tracking); tests tests/backend/Modules/Quoting/Northgate.Quoting.Tests/Application/SearchQuotesTests.cs with `011:FR-009`
- [X] T017 [US3] (behavior) Policy composition and endpoint: `IPolicyModule.SearchQuotesAsync` and `QuoteSearchItem` in Modules/Policy/Northgate.Policy.Contracts/; PolicyModule.cs asks Quoting for the page, then its store for the policy numbers of those references (`IPolicyStore.FindPolicyNumbersAsync`, one query), and sets `issueStatus` as `FindQuoteToIssueAsync` does; src/backend/Northgate.Api/Quotes/SearchQuotesEndpoint.cs (`searchQuotes`, 200/400/500 as contracts/openapi.yaml) and Program.cs; tests tests/backend/Modules/Policy/Northgate.Policy.Tests/Application/SearchQuotesTests.cs and tests/backend/Northgate.Api.Tests/Quotes/SearchQuotesTests.cs with `011:FR-009 011:FR-010 011:US3-AS2 011:US3-AS4`; contract shape test against the feature contract; re-record the golden OpenAPI case
- [X] T018 [US3] (behavior) `CaseApi.searchQuotes(q, page)` and the header search rule (R-3) in cases/case-search-rule.ts: `Q-…` → `getQuoteToIssue` then `/cases/{ref}`, or "No case matches your search." when no quote has it (EC-002); `P-…` → `getPolicy` then `/cases/{quoteReference}`, or "No case matches your search." when no policy has it; any other text → `/cases?q=`; a `CaseSearchBox` using the rule, also shown on the case page's not-found message (EC-001); spec cases/case-search-rule.spec.ts with `011:US3-AS1 011:EC-002`, and in case-page.spec.ts `011:EC-001`
- [X] T019 [US3] (behavior) `CaseSearch` page in cases/case-search.ts at route `cases` (`?q=`, `?page=`), guarded by the same `canMatch` on `caseView` as T010: one row per case with business, quote reference, policy number if any and where it stands (from `issueStatus` and `reviewDecision`), newest first, Previous/Next; no match → "No case matches your search." with the text kept; `CASE_SEARCH_FAILED`; spec cases/case-search.spec.ts with `011:US3-AS2 011:US3-AS3 011:FR-010`
- [X] T020 [US3] (behavior) `AppHeader` in core/app-header.ts: brand, search field (label "Find a case", placeholder "Quote, policy or business name") using T018, New quote (main), the agent name field; under 600px the search takes a row of its own; rendered only when `caseView` is on, in place of the page links; spec core/app-header.spec.ts with `011:FR-008`

**Checkpoint**: search works by address; the header exists behind the flag.

## Phase 6: User Story 4 - One consistent look that fits a phone (P2)

**Goal**: the pages that stay use one set of controls and fit 390px.

**Independent test**: quickstart 6 on New quote, case and search pages.

- [X] T021 [P] [US4] (behavior) Quote form: the review hint becomes a full-width line inside the form card under the fields (no overflow at any width); Get quote uses the main button; spec quotes/quote-form.spec.ts with `011:US4-AS4 011:FR-011`
- [ ] T022 [P] [US4] (behavior) Case components use only the T005 controls: a spec in cases/controls.spec.ts renders the case page in each state and asserts every button is one of the three kinds and every date field is a Material date picker with the en-IE adapter (`011:FR-011 011:US4-AS1 011:SC-004`)
- [ ] T023 [US4] (test) Phone width, structure: core/app-header.spec.ts asserts the header holds only brand, search, New quote and the name field, with no link list, and that the header, case page and search wrap rather than fix widths (no element styled wider than 390px); `011:FR-012 011:US4-AS3`. `ng test` runs in jsdom, which does no layout, so the 390px measurement itself (SC-003) is quickstart step 6, recorded in T028

## Phase 7: Switch on

- [ ] T024 (behavior) Turn `caseView` on: app.html shows `AppHeader` instead of the six links; quotes/quote-page.ts opens `/cases/{reference}` after pricing; redirects in app.routes.ts per contracts/routes.md (`quotes/find`, `policies/history`, `policies/endorse`, `policies/cancel`, `policies/search`); specs app.spec.ts and quotes/quote-page.spec.ts with `011:US2-AS1 011:FR-006 011:FR-013 011:EC-004`
- [ ] T025 (behavior) Retire the pages the case view replaced, and the flag: delete quotes/quote-lookup.ts, policies/policy-history.ts, policies/endorse-policy.ts, policies/cancel-policy.ts, policies/search-policies.ts and their specs, core/features.ts with features.spec.ts, and the `canMatch` guards; keep the components the case reuses (review-quote, issue-policy, policy-timeline, quote-result) and the redirects. A `behavior` increment, not a `refactor`, because it removes tests and their assertions (constitution II); app.spec.ts proves the redirects still land (`011:FR-013 011:EC-004`)

## Phase 8: Polish

- [ ] T026 (docs) README: a "Case view (feature 011)" section (what a case is, the routes, the quote search, which tests prove it); spec Status Implemented; tasks ticked
- [ ] T027 (test) When feature 010 is on main: add `searchQuotes GET /api/quotes?page=0 → 400` to `ErrorContractSweepTests.Refusals` (plan Notes)
- [ ] T028 Run quickstart.md by hand against the running app, including step 6 at 390 × 844 on every remaining page (SC-003); then the pre-push preflight, `increment-reviewer` and `verification-reviewer` before the PR

## Dependencies

- Setup (T001–T002) → Foundational (T003–T006) → stories.
- US1 (T007–T010) → US2 (T011–T015): the actions live on the case page.
- US3 backend (T016–T017) depends only on Foundational; T018–T020 need T006 and T017.
- US4: T021 any time after T005; T022 after US2; T023 after T020.
- T024 after US1–US4; T025 after T024; Polish last. T027 waits for 010's merge.

## Parallel opportunities

- T008 and T009 (separate components) once T007 is in.
- T013 and T014 (separate forms).
- T016–T017 (backend search) alongside US1–US2 (frontend).
- T021 alongside any story after T005.

## Implementation strategy

MVP is Phases 1–3: any case can be opened and read by address, behind the flag. US2 adds the
actions, then US3 the search and US4 the look; T024 turns it all on in one small commit, and
T025 removes what it replaced. Each commit stays green, and until T024 the app behaves as today.
