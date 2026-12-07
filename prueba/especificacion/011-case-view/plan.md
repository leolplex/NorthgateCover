# Implementation Plan: Case view

**Branch**: `feat/ux-ui` | **Date**: 2026-12-07 | **Spec**: [spec.md](spec.md)

## Summary

Each quote gets one case page (`/cases/:reference`) that shows a progress bar (Quote, Review,
Policy, Changes), the quote and its policy, the activity, and the next action in place: review,
issue, endorse, cancel. The page works the case out from two reads that exist (research R-1).
The one backend addition is a quote search, `GET /api/quotes?q=`, in the Policy module so each
row can say whether and as which policy it was issued (R-2). The header search opens a case by
quote reference or policy number, or lists name matches (R-3). All pages move to one set of
Material controls and day/month/year dates (R-4, R-5). The work is built behind a `caseView` flag
and switched on in the last increment (R-7).

## Technical Context

**Language/Version**: C# on .NET 10 (SDK pinned in `global.json`); TypeScript with Angular 22.

**Primary Dependencies**: ASP.NET Core minimal APIs, EF Core (SQLite); Angular Material and CDK.
No new package (R-4).

**Storage**: SQLite, unchanged. Quote search reads Quoting's quote table, and Policy's policy
table by quote reference; no migration.

**Testing**: xunit v3 (Api, module, architecture tests), Vitest via `ng test`, contract tests
against `contracts/openapi.yaml`.

**Target Platform**: browser SPA plus a single .NET web API.

**Project Type**: web application (`src/backend`, `src/frontend`).

**Performance Goals**: quote search as 007: a page within SC-002's one search for 1,000 quotes,
no new index.

**Constraints**: today only from `BusinessCalendar` (the page uses `quote-options.today`);
Principle IX boundaries; 010 error format; 390px with no sideways scroll.

**Scale/Scope**: one new endpoint; about six new frontend components (case page, progress,
activity, case search, header, date adapter), five pages restyled then retired.

## Constitution Check

| Principle | How this plan meets it |
|---|---|
| I Specification first | `spec.md`, contracts (`openapi.yaml`, `error-codes.md`, `routes.md`) before code. |
| II Small increments | Backend search, then frontend pieces one per increment, controls restyle per page, then the flag switch, then removal of the old pages. Behind `caseView` until the switch (R-7). |
| III Business rules by tests | No rule changes (FR-014); existing rule tests stay. The date adapter is tested at the window's boundaries. |
| IV Immutable movements | Read-only search; actions reuse 003–005 endpoints unchanged. |
| V One error contract | `searchQuotes` reuses `SEARCH_PAGE_INVALID`; two client-only codes added to `error-codes.md` first; refusals shown as 010 requires. |
| VI Shift left | Existing checks cover it; `check-error-catalog.ps1` picks up the new client codes. |
| VII Verification | Tests first with `011:` IDs; contract test for `searchQuotes`; a 390px width test per page. |
| VIII Quality loop | Run per increment and at pre-push. |
| IX Modular monolith | Quoting gains `SearchQuotesAsync` on its own table; Policy composes it through `IQuotingModule` with its own policy lookup; host only maps (R-2). |

**Result**: pass. Re-checked after design: pass. No complexity to track.

## Project Structure

### Documentation (this feature)

```text
especificacion/011-case-view/
├── spec.md
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   ├── openapi.yaml       # searchQuotes
│   ├── error-codes.md     # CASE_SEARCH_FAILED, CASE_LOAD_FAILED (client-only)
│   └── routes.md          # case routes, redirects, header
└── checklists/requirements.md
```

### Source Code

```text
src/backend/
├── Modules/Quoting/
│   ├── Northgate.Quoting.Contracts/   IQuotingModule.SearchQuotesAsync, QuoteSearch(+Result)
│   ├── Northgate.Quoting.Application/ QuotingModule, IQuoteStore.SearchAsync
│   └── Northgate.Quoting.Infrastructure/Persistence/QuoteStore.cs
├── Modules/Policy/
│   ├── Northgate.Policy.Contracts/    IPolicyModule.SearchQuotesAsync, QuoteSearchItem
│   ├── Northgate.Policy.Application/  PolicyModule (compose, issue status per row)
│   └── Northgate.Policy.Infrastructure/ policy numbers by quote references
└── Northgate.Api/Quotes/SearchQuotesEndpoint.cs

src/frontend/src/
├── styles.scss                         one set of button and field rules (R-5)
└── app/
    ├── core/features.ts                APP_FEATURES { caseView } (R-7)
    ├── core/business-date-adapter.ts   dd/mm/yyyy (R-4)
    ├── core/app-header.ts              search, New quote, agent name (R-9)
    └── cases/
        ├── case-api.ts                 quote, policy, searchQuotes reads
        ├── case-state.ts               steps and activity from the reads (data-model.md)
        ├── case-page.ts                /cases/:reference
        ├── case-progress.ts            the four steps (R-6)
        ├── case-activity.ts
        ├── case-endorse.ts, case-cancel.ts   forms with current values and allowed dates (R-8)
        └── case-search.ts              /cases?q=

tests/backend/
├── Northgate.Api.Tests/Contract/       searchQuotes contract and refusals
└── module tests for SearchQuotesAsync  (Quoting store, Policy composition)
```

**Structure Decision**: the existing web layout. Case code goes in a new `app/cases/` folder;
review, issue and the quote result are reused inside the case page, restyled, not rewritten.

## Order of work

1. Contracts and catalogue entries (docs).
2. Quoting `SearchQuotesAsync` + store query (behavior, tests first).
3. Policy `SearchQuotesAsync` + endpoint + contract test (behavior).
4. Date adapter, then controls restyle page by page (behavior / refactor, separately).
5. `case-state` rules (behavior, unit tests per data-model row).
6. Case page, progress, activity; then the actions in place (behavior, flag off).
7. Header search and `/cases?q=` (behavior, flag off).
8. Switch: flag on, header, landing after pricing, redirects (behavior).
9. Retire the replaced pages and the flag (behavior: it removes their tests).
10. README section and spec status (docs).

## Notes

- When feature 010 is on main, its sweep (`ErrorContractSweepTests.SC001`) requires a refusal row
  for every operation that can refuse: add `searchQuotes ?page=0 → 400` then.
- The quote result's side panel loses the issued-policy box once the case page shows the policy.
