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
- **Frontend**: an Angular 22 form whose limits come from the API.
- **Errors**: RFC 9457 Problem Details with stable codes.

Details and alternatives are in [research.md](research.md).

## Technical Context

**Language/Version**: C# 14 / .NET 10 (LTS) backend; TypeScript / Angular 22 frontend

**Primary Dependencies**: ASP.NET Core minimal APIs, Microsoft.AspNetCore.OpenApi, EF Core 10 +
Microsoft.EntityFrameworkCore.Sqlite; Angular 22 with Angular Material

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
- no hard-coded rates or date windows in the frontend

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

src/frontend/                      # Angular 22 workspace
└── src/app/
    ├── core/api/                  # API models matching openapi.yaml, problem-details mapping
    └── quotes/                    # quote-form, quote-result components, quote-api service (+ *.spec.ts)

tests/
├── scenarios/
│   └── rating-reference-cases.json    # RC-01..RC-11 with IDs and expected cents
└── backend/
    ├── Northgate.Domain.Tests/        # rule, calendar and validator tests (RC-*, EC-*, FR-*)
    └── Northgate.Api.Tests/           # acceptance (US1-AS*, US2-AS*), contract, immutability tests
```

**Structure Decision**: a web application split along the brief's delivery layout:
`src/backend`, `src/frontend` and `tests/`.
- **Backend**: two projects. `Domain` keeps the rating rules pure and reusable by R03, and `Api`
  holds HTTP and persistence.
- **Backend tests**: live in `tests/backend/`, next to the shared `tests/scenarios/` dataset.
- **Frontend tests**: stay next to the code as `*.spec.ts`, which is Angular's convention. The
  README will state both locations (constitution: Technology & Delivery Constraints).

## Delivery sequence (Principle II increments)

Backend first, along the contract, then the frontend. Each line is one increment: one kind,
green and committed. `/speckit-tasks` will expand this into tasks.

1. `generated`: backend solution and projects (`dotnet new`), then the Angular workspace
   (`ng new`), as separate increments
2. `docs` / tooling: `.editorconfig`, `Directory.Build.props`, ESLint and Prettier, `CLAUDE.md`.
   This activates the shift-left checks.
3. `test` → `behavior`: rating rules against `rating-reference-cases.json`
4. `test` → `behavior`: business calendar, term end and validity (EC-007, 008, 009, 012, 013)
5. `test` → `behavior`: quote request validator and error codes
6. `deps` + `generated`: EF Core SQLite, initial migration with the immutability trigger
7. `test` → `behavior`: `POST /api/quotes`, `GET /api/quote-options`, Problem Details; contract
   test against `openapi.yaml`
8. `test` → `behavior`: frontend API service and problem-details mapping
9. `test` → `behavior`: quote form (limits from the API, field errors) and result view
   (breakdown, reference, validity, term)
10. `docs`: README sections for persistence choice, test locations and how to run

## Complexity Tracking

No constitution violations; nothing to justify.
