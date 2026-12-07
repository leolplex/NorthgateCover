# Northgate Cover — agents' quoting tool

An Angular app on a .NET Web API for Northgate's agents. They can:

- price a quote for a small business (R01);
- issue a policy from it (R02);
- change its insured value (R03) or cancel it (R04);
- read its history (R05) and search policies (R06);
- review large quotes before issue (R07).

Every premium movement records who, when and why (NFR1).

The brief is [ENUNCIADO.md](ENUNCIADO.md). The specifications, written before the code, are in
[especificacion/](especificacion/), one folder per feature (001–009). Each has a spec, a plan,
tasks and a `quickstart.md` with manual checks.

## Prerequisites

- .NET SDK 10 (`dotnet --list-sdks`)
- Node.js 22 and npm
- PowerShell (Windows PowerShell 5.1 or PowerShell 7)
- gitleaks, to commit (`winget install gitleaks`)
- After cloning, run `./scripts/install-hooks.ps1` from `prueba/` once. It turns on the checks that run before
  each commit and push.

No database to install: SQLite is embedded, and the API creates `northgate.db` on first run.

## Project layout

```text
src/backend/
├── Northgate.Api/                 host: routing, JSON, errors, OpenAPI; no business logic
├── BuildingBlocks/                business calendar, rating rules, money
└── Modules/
    ├── Quoting/                   quotes and their review
    └── Policy/                    policies, versions, premium movements
src/frontend/                      Angular app
tests/backend/                     .NET tests, one project per module plus API and architecture
tests/scenarios/                   shared test data (rating cases, issue cases, golden responses)
especificacion/                    specs, plans, tasks, API contracts
```

The backend is a modular monolith. Each module has its own tables, and other code can reach it
only through its `*.Contracts` project. Architecture tests enforce this.

## How to run (backend and frontend together)

From a clean checkout, with the prerequisites installed:

1. Get the code and install the git hooks:

   ```powershell
   git clone https://github.com/leolplex/NorthgateCover.git
   cd NorthgateCover/prueba
   ./scripts/install-hooks.ps1
   ```

   Every path below is relative to `prueba/`, the project root. The git hooks (`.githooks/`)
   and CI (`.github/`) sit one level up, at the git root.

2. Start the API in a first terminal. It restores, builds, creates `northgate.db` and serves
   http://localhost:5080. Leave it running.

   ```powershell
   cd src/backend/Northgate.Api
   dotnet run
   ```

3. Start the frontend in a second terminal. It serves http://localhost:4200 and forwards
   `/api` calls to the API on port 5080.

   ```powershell
   cd src/frontend
   npm ci
   npm start
   ```

4. Open http://localhost:4200 and enter your name in the header. From there you can create a
   quote and issue it, or use Find quote, Endorse policy, Cancel policy, Policy history and
   Search policies.

5. To stop, press Ctrl+C in each terminal. To start again with no data, delete
   `src/backend/Northgate.Api/northgate.db`.

To pin "today" for the manual checks in the quickstarts, set this before `dotnet run` (it works
in Development only):

```powershell
$env:BusinessCalendar__FixedNow = "2026-12-05T10:00:00+01:00"
```

## Tests

Run these from `prueba/`, where `global.json` opts `dotnet test` into Microsoft.Testing.Platform
(from the git root, `--solution` fails with `MSB1001: Unknown switch`). Stop the API first: a running API locks the DLLs the tests
rebuild.

**Backend** (xUnit), all at once:

```powershell
dotnet test --solution Northgate.slnx
```

Or one project at a time:

| Project | What it tests |
|---------|---------------|
| `tests/backend/Northgate.BuildingBlocks.Tests` | rating rules, business calendar, money |
| `tests/backend/Modules/Quoting/Northgate.Quoting.Tests` | quote validation and rules |
| `tests/backend/Modules/Policy/Northgate.Policy.Tests` | policy rules, store, append-only triggers |
| `tests/backend/Northgate.ArchitectureTests` | module boundaries, README and diagram checks |

```powershell
dotnet test --project tests/backend/Modules/Policy/Northgate.Policy.Tests
```

**Integration** (`tests/backend/Northgate.Api.Tests`): these start the real API in memory, on
SQLite, and call it over HTTP. They cover each endpoint end to end, the error format, the OpenAPI
contract, recorded golden responses and concurrent requests. Nothing has to be running first.

```powershell
dotnet test --project tests/backend/Northgate.Api.Tests
```

**Frontend** (Vitest; the `*.spec.ts` files sit next to each component in `src/frontend/src/app/`):

```powershell
cd src/frontend
npm test -- --watch=false
```

**Everything**, with format, lint, build, spec coverage, error catalogue and secrets checks.
This is what the git hooks and CI run:

```powershell
./scripts/preflight.ps1 -Stage pre-push
```

Each test names the spec IDs it proves, for example `[Trait("Spec","003:FR-004")]`. The preflight
fails if any spec ID has no test. CI (`../.github/workflows/ci.yml`, at the git root) also runs the vulnerable-package
and `npm audit` checks.

## Persistence

SQLite through EF Core.

- **Why:** it's a real relational store, with transactions and triggers, and reviewers install
  nothing. The tests run on the same engine.
- **Money:** stored as integer cents and held as `decimal` in code.
- **Append-only:** database triggers refuse any change to saved quotes, policies, versions and
  premium movements.
- **Migrations:** each module has its own `DbContext` and migrations.
- **Trade-off:** SQLite allows one writer at a time, which is enough for an internal tool. Moving
  to PostgreSQL changes only the EF provider and the migrations.

## Scope and cuts

Built, kept minimal from R03 on:

- **R01**: a quote from business name, type, insured value and start date. The premium comes
  with its breakdown, and the quote is valid for 30 days.
- **R02**: issue a policy from a valid quote, once only. Expired, issued or unknown quotes are
  refused with their reason.
- **R03**: change an active policy's insured value from an effective date. The premium
  difference is prorated over the days left.
- **R04**: cancel an active policy, with a reason. The unused premium is refunded.
- **R05**: a policy's history: every version and premium movement.
- **R06**: search policies by number or business name, filtered by status.
- **R07**: quotes of 1,000,000.00 or more need a reviewer to approve them before issue. Set the
  threshold with `Review:InsuredValueThreshold`.

NFR1 (feature 009): traceability of premium movements.

- Every movement records the agent's name, the moment in UTC with its Madrid business date
  (`recordedOn`), and a reason. A cancellation without a reason is refused with
  `CANCELLATION_REASON_REQUIRED`.
- `BEFORE UPDATE` and `BEFORE DELETE` triggers refuse any change, so a correction is always a
  new movement.
- Proof: `TraceabilityTests` takes one policy through its whole life, and
  `PremiumMovementImmutabilityTests` checks that the code has no update or delete path.

NFR2 (feature 010): errors.

- **One format:** every refusal is RFC 9457 Problem Details (`application/problem+json`) with
  `errors[{code, field, message}]`. Unknown addresses, unsupported methods, unreadable requests
  and unexpected failures use it too, and a 500 reveals nothing internal.
- **Catalogues:** each code and its message is defined in a feature's
  `contracts/error-codes.md`. They're indexed in
  [especificacion/010-errors/contracts/error-format.md](especificacion/010-errors/contracts/error-format.md),
  and `scripts/check-error-catalog.ps1` keeps them in step with the backend and the frontend.
- **In the app:** the first message for a field shows on that field, and every other message
  shows in the list above the form, so none is dropped. When the server can't be reached, the
  page shows its own message instead.
- **Proof:** `ErrorContractSweepTests` sends a refusal to every request and checks the format,
  the status and the catalogue. `ErrorFormatTests` covers the host-level errors,
  `ErrorCatalogTests` the catalogues, and `problem-details.spec.ts` the frontend rule.

Cut, and why:

- **Login and roles**: the agent types their name and it is trusted.
- **Searching quotes and a review queue**: you find a quote by its reference.
- **Rate changes and currencies other than euros**: out of scope.
- **Known limits**: the frontend bundle is over Angular's 500 kB warning budget. A raw
  `INSERT OR REPLACE` would get past the triggers, but the app never issues one.

## AI assistance

- **Tool:** Claude Code (VS Code, Claude Opus 5.5) with Spec Kit. Every feature went through
  specify, clarify, plan, tasks and implement.
- **Guardrails:** the project skills and reviewer agents in `.claude/`, plus the preflight
  checks on every commit and push. Tests were written first, from the spec IDs.
- **Corrections to its output:**
  - package versions for the wrong .NET version;
  - analyzer and line-ending failures;
  - a reference case with the wrong business type;
  - an expiry test that would also pass on a UTC clock;
  - a concurrent duplicate issue answered with 500 instead of 409;
  - a missing test for a spec requirement, caught by the coverage check.
