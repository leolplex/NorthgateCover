# Implementation Plan: Quote (R01)

**Branch**: `feat/001-quote` | **Date**: 2026-12-05 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `especificacion/001-quote/spec.md`

## Summary

Agents create a quote from a business name, business type, insured value and start date. The
system validates every field, prices the quote with the rating rules (exact `decimal` arithmetic,
rounded once with banker's rounding), saves it, and returns a reference, a breakdown that adds
up, the term and the date it is valid until.

- **Backend**: a .NET 10 minimal API over a pure domain library, persisting to SQLite with an
  immutability trigger. "Today" comes from an injected `TimeProvider` and the Europe/Madrid
  business calendar.
- **Frontend**: an Angular 22 form whose limits come from the API. The result is laid out as a
  quote document whose breakdown shows each line's working (research R-14).
- **Errors**: RFC 9457 Problem Details with stable codes.

Details and alternatives are in [research.md](research.md).

## Technical Context

**Language/Version**: C# 14 / .NET 10 (LTS) backend; TypeScript / Angular 22 frontend

**Primary Dependencies**: ASP.NET Core minimal APIs, Microsoft.AspNetCore.OpenApi, EF Core 10 +
Microsoft.EntityFrameworkCore.Sqlite; Angular 22 with Angular Material; `@fontsource/ibm-plex-sans`
and `@fontsource/ibm-plex-mono` (self-hosted fonts, R-14)

**Storage**: SQLite file via EF Core (money as INTEGER cents, update-blocking trigger), see
research R-05

**Testing**: xUnit v3, `WebApplicationFactory`, SQLite in-memory, `FakeTimeProvider`
(backend); Angular unit test runner (Vitest) (frontend); shared dataset
`tests/scenarios/rating-reference-cases.json`

**Target Platform**: any OS with .NET 10 and Node 22 (developed on Windows 11); modern evergreen
browsers

**Project Type**: web application (Angular SPA + .NET Web API)

**Performance Goals**: priced result within 2 s of submit (SC-004); quote form completed in
under 1 min (SC-003). Trivial load: a handful of agents.

**Constraints**:
- exact decimal money, never floating point
- every "today" read through the business clock
- one error format
- saved quotes immutable
- no hard-coded rates, rating parameters or date windows in the frontend
- UI at WCAG AA contrast (4.5:1 text), touch targets ≥ 44 px, usable at 390 px wide (R-14)

**Scale/Scope**: 2 endpoints, 1 table, 1 screen (form + result); single agent role, no auth

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principle | Gate | Status |
|-----------|------|--------|
| I. Specification First | Spec with measurable acceptance criteria and assumptions exists; contract written before code ([contracts/](contracts/)) | PASS |
| II. Small Incremental Changes | Work is ordered as single-kind increments within the thresholds (see Delivery sequence); backend lands before frontend, along the contract | PASS |
| III. Business Rules Proven by Tests | RC-01..RC-11 and every EC boundary are covered by rule tests asserting exact cents; `decimal` only | PASS |
| IV. Traceable, Immutable Premium Movements | No premium movements in R01 (they start at R02). Quotes are immutable now (trigger + no update path), the same technique R02+ will reuse | PASS (N/A for movements) |
| V. One Error Contract | Problem Details + stable codes ([error-codes.md](contracts/error-codes.md)); every violation reported at once | PASS |
| VI. Shift Left | R01 activates the backend and frontend checks: format, build `-warnaserror`, lint, tests, contract comparison, determinism grep, acceptance coverage (research R-13) | PASS |
| VII. Design for Verification | Every test carries a spec ID; shared scenario dataset; tests written before code; `FakeTimeProvider` for all dates | PASS |
| VIII. Continuous Code Quality Loop | Rating, calendar and persistence are the **high** risk tier: quality loop + `verification-reviewer` + human review. UI is standard tier | PASS |

**Post-design re-check (after Phase 1)**: PASS, with no violations. The design adds two read-only
endpoints, one table and two backend projects; none needs justification. Complexity Tracking
is empty.

## Project Structure

### Documentation (this feature)

```text
especificacion/001-quote/
├── spec.md              # /speckit-specify + /speckit-clarify
├── plan.md              # This file
├── research.md          # Phase 0
├── data-model.md        # Phase 1
├── quickstart.md        # Phase 1
├── contracts/
│   ├── openapi.yaml     # Phase 1: frontend–backend contract (source of truth)
│   └── error-codes.md   # Phase 1: stable error codes
├── checklists/
│   └── requirements.md
└── tasks.md             # Phase 2 (/speckit-tasks)
```

### Source Code (repository root)

```text
Northgate.slnx
Directory.Build.props              # nullable, warnings as errors, analyzers (shift-left)
.editorconfig
CLAUDE.md                          # conventions the quality loop reads
.config/dotnet-tools.json          # dotnet-ef local tool
../.githooks/                      # at the git root: pre-commit, pre-push → scripts/preflight.ps1
../.github/workflows/ci.yml        # at the git root: runs scripts/preflight.ps1 -Stage ci
scripts/
├── preflight.ps1                  # shift-left Policy commands per stage (PowerShell 5.1+ compatible)
├── install-hooks.ps1              # git config core.hooksPath .githooks
├── check-acceptance-coverage.ps1  # every spec ID has a test
└── check-error-catalog.ps1        # error-codes.md == backend messages == frontend messages

src/backend/
├── Northgate.Domain/              # pure: no ASP.NET / EF references
│   ├── Rating/                    # BusinessType, RateTable, PremiumCalculator, PremiumBreakdown
│   ├── Calendar/                  # BusinessCalendar (TimeProvider + business zone), Term
│   └── Quotes/                    # Quote (immutable), QuoteRequestValidator, QuoteError codes
└── Northgate.Api/
    ├── Program.cs                 # composition, Problem Details, OpenAPI, TimeProvider
    ├── Quotes/                    # endpoints: POST /api/quotes, GET /api/quote-options, DTOs
    ├── Errors/                    # Problem Details factory, exception handler
    └── Persistence/               # NorthgateDbContext, cents converter, migrations (+ trigger)

src/frontend/                      # Angular 22 workspace; Angular 20+ file naming (no .component/.service suffix)
└── src/app/
    ├── core/api/                  # api-models.ts, problem-details.ts, error-messages.ts (+ *.spec.ts)
    ├── quotes/                    # quote-api.ts, quote-form.* (form bar), quote-result.* (quote document), quote-page.* (+ *.spec.ts)
    └── app.html, app.scss         # app shell: dark header (R-14)
src/frontend/src/styles.scss       # Material theme: IBM Plex, primary #0B4F8A (R-14)

tests/
├── scenarios/
│   └── rating-reference-cases.json    # RC-01..RC-11 with IDs and expected cents
└── backend/
    ├── Northgate.Domain.Tests/        # Rating/, Calendar/, Quotes/: rule, calendar, validator tests
    └── Northgate.Api.Tests/
        ├── Infrastructure/            # NorthgateApiFactory, host tests
        ├── Errors/                    # single error format tests
        ├── Persistence/               # round-trip and immutability tests
        ├── Quotes/                    # acceptance (US1-AS*, US2-AS*), options, reference cases
        └── Contract/                  # generated OpenAPI vs contracts/openapi.yaml
```

**Structure Decision**: a web application split along the brief's delivery layout:
`src/backend`, `src/frontend` and `tests/`.
- **Backend**: two projects. `Domain` keeps the rating rules pure and reusable by R03, and `Api`
  holds HTTP and persistence.
- **Backend tests**: live in `tests/backend/`, next to the shared `tests/scenarios/` dataset.
- **Frontend tests**: stay next to the code as `*.spec.ts`, which is Angular's convention. The
  README will state both locations (constitution: Technology & Delivery Constraints).

## Delivery sequence (Principle II increments)

Backend first, along the contract, then the frontend. Each item is one or more increments: one
kind each, green, and committed. Tests written first land in the same `behavior` commit as the
code they drive (constitution v1.4.0). [tasks.md](tasks.md) expands this.

1. `generated` and `deps`: the backend solution and projects (`dotnet new`), the Angular
   workspace (`ng new`), Material, ESLint and Prettier, and the test packages, as separate
   increments
2. `build`: `.editorconfig`, `Directory.Build.props`, Prettier config, dev proxy and port,
   `scripts/preflight.ps1`, git hooks and CI. `docs`: `CLAUDE.md`. This activates the
   shift-left checks.
3. `behavior` (tests first, same commit): rating rules against `rating-reference-cases.json`
4. `behavior`: business calendar, term end and validity (EC-007, 008, 009, 012, 013)
5. `behavior`: quote request validator and error codes, before any endpoint exists, so the API
   never accepts invalid input
6. `behavior`: API host and the Problem Details error format
7. `behavior`: the `Quote` aggregate; `deps`: EF Core SQLite; `generated`: the initial
   migration; `behavior`: the immutability trigger
8. `behavior`: `GET /api/quote-options` and `POST /api/quotes`, validated from the first
   commit; `test`: contract test against `openapi.yaml`
9. `behavior`: frontend API service, form, result and page (US1)
10. `test` + `behavior`: US2 validation matrix, then frontend field and form errors with a
    single message map
11. `build`: acceptance-coverage and error-catalog checks; `docs`: README sections for the
    persistence choice, test locations and how to run
12. UI direction C, the quote document (research R-14): `deps`: self-hosted fonts; `behavior`:
    theme and app shell; `behavior`: rating parameters in `GET /api/quote-options` (contract and
    endpoint together); `behavior`: the form bar; `behavior`: the quote document; `docs`:
    quickstart visual and narrow-screen scenarios

## Complexity Tracking

No constitution violations; nothing to justify.
