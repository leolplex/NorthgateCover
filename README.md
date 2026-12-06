# Northgate Cover — agents' quoting tool

An Angular single-page application on a .NET Web API that lets Northgate's agents price a quote
for a small business (requirement R01). The statement is [ENUNCIADO.md](ENUNCIADO.md); the
specification, written before the code, is in [especificacion/001-quote/](especificacion/001-quote/).

## Prerequisites

- .NET SDK 10.0.x (`dotnet --list-sdks`)
- Node.js 22 and npm
- PowerShell: Windows PowerShell 5.1 is enough; PowerShell 7 (`pwsh`) is used when present and in
  CI.
- gitleaks, **required to commit**: the pre-commit hook runs a secrets scan and blocks without
  it. Install with `winget install gitleaks` and check with `gitleaks version`.
- After cloning, run `./scripts/install-hooks.ps1` once. It points `core.hooksPath` at
  `.githooks/`, which runs `scripts/preflight.ps1` before each commit and push.
- No database install: SQLite is embedded and the API creates `northgate.db` on first run.

## Backend layout

The backend is a modular monolith (constitution Principle IX, feature
[002](especificacion/002-modular-monolith/spec.md)): one deployable built from business modules,
each a vertical slice that could move into its own service.

```text
src/backend/
├── Northgate.Api/                    host: routing, JSON, Problem Details, OpenAPI; no logic
├── BuildingBlocks/
│   └── Northgate.BuildingBlocks/     pure: business calendar, rating rules, money
└── Modules/Quoting/
    ├── Northgate.Quoting.Contracts/       IQuotingModule, its inputs and results, error codes
    ├── Northgate.Quoting.Application/     use cases: clock read once, validate, price, save
    ├── Northgate.Quoting.Domain/          pure: Quote, QuoteRequestValidator
    └── Northgate.Quoting.Infrastructure/  QuotingDbContext, migrations, QuotingModuleRegistration
```

The host and any future module use only `Northgate.Quoting.Contracts`, plus
`AddQuotingModule` to register the module. `Northgate.ArchitectureTests` fails the build when a
module's tables, contract-only access, the host without logic, pure domains or module
independence are broken (rules AR-1..AR-5).

## How to run

The API (http://localhost:5080). "Today" can be pinned in the Development environment, which the
manual scenarios in the quickstart assume:

```powershell
cd src/backend/Northgate.Api
$env:BusinessCalendar__FixedNow = "2026-12-05T10:00:00+01:00"   # optional, Development only
dotnet run
```

The frontend (http://localhost:4200, `/api` proxied to the API), in a second terminal:

```powershell
cd src/frontend
npm ci
npx ng serve
```

Open http://localhost:4200. The full validation guide, with the manual scenarios and API spot
checks, is [quickstart.md](especificacion/001-quote/quickstart.md).

## Tests

| What | Where | Run |
|------|-------|-----|
| Building blocks: rating rules, business calendar, money | `tests/backend/Northgate.BuildingBlocks.Tests/` | `dotnet test --solution Northgate.slnx` |
| Quoting module: validation, quote invariants, clock read once per request | `tests/backend/Modules/Quoting/Northgate.Quoting.Tests/` | (same command) |
| API: acceptance, validation matrix, error format, persistence, immutability, OpenAPI contract, R01 golden responses, schema and upgrade | `tests/backend/Northgate.Api.Tests/` | (same command) |
| Architecture: rules AR-1..AR-5 with self-tests, layout, error catalogue | `tests/backend/Northgate.ArchitectureTests/` | (same command) |
| Rating reference cases RC-01..RC-11, shared by building-block and API tests | `tests/scenarios/rating-reference-cases.json` | (same command) |
| Frontend components and services | `*.spec.ts` next to the code in `src/frontend/src/app/` | `cd src/frontend; npx ng test --watch=false` |

Every test carries the spec IDs it proves (`[Trait("Spec","FR-005")]` in .NET, the IDs in the
`describe`/`it` title in Angular). Everything at once, plus format, lint, build, the acceptance
coverage check and the error catalog check:

```powershell
./scripts/preflight.ps1 -Stage pre-push
```

CI (`.github/workflows/ci.yml`) runs `preflight.ps1 -Stage ci`, which adds the vulnerable-package
check, `npm audit` and a flaky-test rerun.

## Persistence: SQLite through EF Core

Decision R-05 in [research.md](especificacion/001-quote/research.md):

- SQLite is a real relational store, with transactions, constraints and triggers, and reviewers
  install nothing.
- Money is stored as INTEGER cents, which are exact and can be summed and compared in SQL. EF
  Core's SQLite default stores `decimal` as TEXT. In code, money is always `decimal`.
- A `BEFORE UPDATE` trigger on `Quotes` rejects any change, so saved quotes are immutable
  (FR-012) at the storage layer, the same technique the premium movements will need (NFR1).
- The API tests run on in-memory SQLite, the same engine as production.
- Trade-off: one writer at a time, enough for an internal agents' tool. Moving to PostgreSQL
  changes only the EF provider and the migrations.

The Quoting module owns its context and migrations. To add a migration:

```powershell
dotnet ef migrations add <Name> `
  --project src/backend/Modules/Quoting/Northgate.Quoting.Infrastructure `
  --startup-project src/backend/Northgate.Api
```

Rejected: the EF InMemory provider (not relational, cannot test the trigger), SQL Server or
PostgreSQL (installation or Docker for reviewers), JSON files (no transactions or constraints).

## R01 scope and cuts

Built: create a quote from business name, business type, insured value and start date; the
premium by the rating rules with its breakdown (base, large-value loading, minimum adjustment);
the 30-day validity; the 12-month term; field-level and form-level errors in one Problem Details
format (NFR2 for R01). The result is laid out as a quote document whose breakdown shows each
line's working (research R-14).

Cut, and why:

- **Reopening, listing or finding a saved quote** moved to R02, where issuing a policy needs it.
  The reference is shown only at creation.
- **R02–R07 and NFR1** are not started. R01 was taken through specification, tests and
  quality gates completely rather than spreading the time over every requirement.
- **Authentication**, rate changes and currencies other than euros are out of scope.

Known limits:

- The production frontend bundle is about 717 kB, over Angular's 500 kB warning budget. Not
  addressed in R01. The IBM Plex fonts are self-hosted files outside that figure; the browser
  downloads only the weights and character sets a page uses.
- The pre-commit hook's worst case is about 10 seconds, at its budget.

## AI assistance

- **Tool**: Claude Code (VS Code extension, model Claude Opus 5.5) with Spec Kit. Spec Kit
  commands drove the specification (`specify`, `clarify`, `plan`, `tasks`, `analyze`, three
  passes) and the implementation (`implement`).
- **Project skills and agents** in `.claude/`: small incremental changes, shift left, design for
  verification, and the code quality loop, with the `increment-reviewer`, `preflight`,
  `verification-reviewer` and `quality-reviewer` agents.
- **How output was checked**: tests were written first from the spec IDs. The preflight gates
  (format, analyzers as errors, lint, tests, coverage and error-catalog checks, secrets) run on
  every commit and push, and the reviewer agents run before the PR.
- **Corrections to AI output** caught by those gates, for example:
  - package versions chosen for .NET 11 or OpenAPI 3, pinned back to .NET 10-compatible ones;
  - analyzer violations (CA1859, CA1869) and generated migrations failing the style rules;
  - files written with CRLF line endings, rejected by the format check;
  - test projects scaffolded for net8.0 instead of net10.0.
