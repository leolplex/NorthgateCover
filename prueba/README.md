# Northgate Cover — agents' quoting tool

An Angular single-page application on a .NET Web API that lets Northgate's agents price a quote
for a small business (requirement R01), issue a policy from it (R02), change its insured
value (R03), cancel it (R04), read its history back (R05), search policies (R06) and review
large quotes before issue (R07). The statement is
[ENUNCIADO.md](ENUNCIADO.md); the specifications, written before the code, are in
[especificacion/](especificacion/): [001-quote](especificacion/001-quote/),
[002-modular-monolith](especificacion/002-modular-monolith/) and
[003-issue-policy](especificacion/003-issue-policy/).

## Prerequisites

- .NET SDK 10.0.x (`dotnet --list-sdks`)
- Node.js 22 and npm
- PowerShell: Windows PowerShell 5.1 is enough; PowerShell 7 (`pwsh`) is used when present and in
  CI.
- gitleaks, **required to commit**: the pre-commit hook runs a secrets scan and blocks without
  it. Install with `winget install gitleaks` and check with `gitleaks version`.
- After cloning, run `./scripts/install-hooks.ps1` once. It points `core.hooksPath` at
  `.githooks/` at the git root (one level above `prueba/`), which runs `scripts/preflight.ps1`
  before each commit and push.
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
└── Modules/
    ├── Quoting/
    │   ├── Northgate.Quoting.Contracts/       IQuotingModule, its inputs and results, error codes
    │   ├── Northgate.Quoting.Application/     use cases: clock read once, validate, price, save
    │   ├── Northgate.Quoting.Domain/          pure: Quote, QuoteRequestValidator
    │   └── Northgate.Quoting.Infrastructure/  QuotingDbContext, migrations, QuotingModuleRegistration
    └── Policy/
        ├── Northgate.Policy.Contracts/        IPolicyModule: issue, look up a quote, options
        ├── Northgate.Policy.Application/      use cases; reads quotes through IQuotingModule
        ├── Northgate.Policy.Domain/           pure: Policy, PolicyVersion, PremiumMovement, IssueRules
        └── Northgate.Policy.Infrastructure/   PolicyDbContext, PolicyStore, migrations, registration
```

The host and other modules use only a module's `*.Contracts`, plus `Add<Module>Module` to
register it; Policy reads quotes only through `IQuotingModule`. `Northgate.ArchitectureTests` fails the build when a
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

Open http://localhost:4200. Enter your name in the header once ("Issuing as …"); the browser
remembers it and records it on each policy you issue. Create a quote, then **Issue policy** on
the result, or open **Find quote** to look a quote up by its reference, see whether it is Valid,
Expired or Issued, and issue it from there. **Endorse policy** changes a policy's insured value
from an effective date; **Cancel policy** cancels it. The validation guides, with the manual scenarios and
API spot checks, are 001's [quickstart.md](especificacion/001-quote/quickstart.md) and 003's
[quickstart.md](especificacion/003-issue-policy/quickstart.md).

## Tests

| What | Where | Run |
|------|-------|-----|
| Building blocks: rating rules, business calendar, money | `tests/backend/Northgate.BuildingBlocks.Tests/` | `dotnet test --solution Northgate.slnx` |
| Quoting module: validation, quote invariants, clock read once per request | `tests/backend/Modules/Quoting/Northgate.Quoting.Tests/` | (same command) |
| Policy module: issue rules, the policy aggregate, the issue and lookup use cases, store, append-only triggers, migrations | `tests/backend/Modules/Policy/Northgate.Policy.Tests/` | (same command) |
| API: acceptance, validation matrix, error format, persistence, immutability, OpenAPI contract, R01 golden responses, schema and upgrade, issuing and refusals, ten concurrent issues, quote lookup | `tests/backend/Northgate.Api.Tests/` | (same command) |
| Architecture: rules AR-1..AR-5 with self-tests, layout, error catalogue | `tests/backend/Northgate.ArchitectureTests/` | (same command) |
| Rating reference cases RC-01..RC-11, shared by building-block and API tests | `tests/scenarios/rating-reference-cases.json` | (same command) |
| Issue cases IC-01..IC-14 (expiry, start date, agent name) | `tests/scenarios/r02-issue-cases.json` | (same command) |
| Frontend components and services | `*.spec.ts` next to the code in `src/frontend/src/app/` | `cd src/frontend; npx ng test --watch=false` |

Every test carries the spec IDs it proves (`[Trait("Spec","FR-005")]` in .NET, the IDs in the
`describe`/`it` title in Angular; from 002 on qualified, `003:FR-004`). Everything at once, plus format, lint, build, the acceptance
coverage check and the error catalog check:

```powershell
./scripts/preflight.ps1 -Stage pre-push
```

CI (`../.github/workflows/ci.yml`, at the git root) runs `preflight.ps1 -Stage ci`, which adds the vulnerable-package
check, `npm audit` and a flaky-test rerun.

## Persistence: SQLite through EF Core

Decision R-05 in [research.md](especificacion/001-quote/research.md):

- SQLite is a real relational store, with transactions, constraints and triggers, and reviewers
  install nothing.
- Money is stored as INTEGER cents, which are exact and can be summed and compared in SQL. EF
  Core's SQLite default stores `decimal` as TEXT. In code, money is always `decimal`.
- A `BEFORE UPDATE` trigger on `Quotes` rejects any change, so saved quotes are immutable
  (FR-012) at the storage layer, the same technique the premium movements use (NFR1).
- The API tests run on in-memory SQLite, the same engine as production.
- Trade-off: one writer at a time, enough for an internal agents' tool. Moving to PostgreSQL
  changes only the EF provider and the migrations.

Policy (003 research P-04, P-05) owns three tables in the same file: `Policies`,
`PolicyVersions` and `PremiumMovements`, with amounts in cents and instants in UTC.
`BEFORE UPDATE` and `BEFORE DELETE` triggers make all three append-only, and a unique index on
`Policies.QuoteReference` makes one quote at most one policy, even under concurrent requests.
Its migrations are recorded in their own history table, `__EFMigrationsHistory_Policy`.

Each module owns its context and migrations. To add a migration:

```powershell
dotnet ef migrations add <Name> `
  --project src/backend/Modules/<Quoting|Policy>/Northgate.<Quoting|Policy>.Infrastructure `
  --startup-project src/backend/Northgate.Api `
  --context <QuotingDbContext|PolicyDbContext>
```

Rejected: the EF InMemory provider (not relational, cannot test the trigger), SQL Server or
PostgreSQL (installation or Docker for reviewers), JSON files (no transactions or constraints).

## Scope and cuts

Built: create a quote from business name, business type, insured value and start date; the
premium by the rating rules with its breakdown (base, large-value loading, minimum adjustment);
the 30-day validity; the 12-month term; field-level and form-level errors in one Problem Details
format (NFR2 for R01). The result is laid out as a quote document whose breakdown shows each
line's working (research R-14).

R02 (feature 003): issue a policy from a valid quote, from the quote result or after finding
the quote by its reference. The policy takes the quote's cover, term and premium; version 1 and
an Issue premium movement record who issued it, when and why. Expired, already issued, unknown
and past-start quotes, and a missing agent name, are refused with their reason; one quote
becomes at most one policy, also under concurrency.

R03 (feature 004, kept minimal): endorse an active policy by its number with a new insured value
and an effective date from today to the term end. The new premium is rated with the R01 rules;
version N+1 and an Endorsement movement record the difference prorated over the days left
(negative is a return premium), with who, when and why. Refusals: unknown policy, date out of
term or before the current version, no change, invalid fields.

R04 (feature 005, kept minimal): cancel an active policy by its number from an effective date
within the term, saying why (a reason of 1–500 characters, from NFR1). A Cancellation movement
refunds the premium in force for the days left and records that reason. The policy becomes
Cancelled, with premium in force 0.00, and can be neither endorsed nor cancelled again (once
only, also under concurrency).

R05 (feature 006, kept minimal): open a policy by its number on the Policy history page to see
its status, premium in force, every version and every premium movement. Read-only.

R06 (feature 007, kept minimal): search policies by number (exact) or part of the business name,
filter by status (Active, Cancelled, or Expired once the term end date has passed), 20 a page,
newest first; each result opens its history.

R07 (feature 008, kept minimal): review of quotes.

- **The rule.** A quote needs review when its insured value is 1,000,000.00 or more. The quote
  says so and why, and the New quote form shows the threshold before submitting.
- **Why.** The premium is a flat rate per thousand, so the largest values carry the largest
  single loss the book can take, while the rate table was set for small businesses. One person
  checking those few quotes caps that exposure without slowing the common case.
- **The review.** On Find quote, a reviewer (the name in the header) approves the quote, or
  declines it with a reason. That happens once, and is recorded with who, when and why. A policy
  is issued only after an approval; a declined quote cannot be issued.
- **How to change the rule.** Set `Review:InsuredValueThreshold` in `appsettings.json`, or the
  environment variable `Review__InsuredValueThreshold`, then restart the API. No code change is
  needed. The value must be positive with at most 2 decimals, or the API refuses to start. The
  rule is evaluated when a quote is created and saved with it, so a new threshold applies to new
  quotes; existing quotes keep their decision.

NFR1 (feature 009): traceability of premium movements.

- **Who, when, why.** Every premium movement (issue, endorsement, cancellation) records the
  agent's name, the moment in UTC with its Madrid business date (`recordedOn`, given by the
  server), and a reason. None can be empty. The reasons are "Issued from quote Q-…", "Insured
  value changed from … to …", and for a cancellation the reason the agent types (`CANCELLATION_REASON_REQUIRED` without one). Policy history shows "Recorded by
  <name> on <date>" and the reason for every movement.
- **Never altered.** `BEFORE UPDATE` and `BEFORE DELETE` triggers on `PremiumMovements` refuse
  any change, and the code has no update or delete path: a correction is always a new movement.
- **Proof.** `TraceabilityTests` takes one policy through issue, endorsement and cancellation. It
  checks who, when and why for each movement, the exact instants either side of midnight, and
  that UPDATE and DELETE are refused for each type. `PremiumMovementImmutabilityTests` checks
  that the code offers no setter or update method, and scans the Policy module for EF calls or
  SQL that would change or remove rows. Cancellations saved before 009 keep their
  original reason, "Policy cancelled".

Cut, and why:

- **Searching quotes**: only policies are searched (R06).
- **Review queue**: a reviewer finds a quote by its reference; there is no list of quotes
  waiting for review, and no reviewer role (R07).
- **Agent identity**: the agent's name is typed once and trusted, not verified.
- **Authentication**, rate changes and currencies other than euros are out of scope.

Known limits:

- The production frontend bundle is about 775 kB, over Angular's 500 kB warning budget. Not
  addressed yet. The IBM Plex fonts are self-hosted files outside that figure; the browser
  downloads only the weights and character sets a page uses.
- A raw `INSERT OR REPLACE` on Policy's tables gets past the append-only triggers; the
  application never issues one.

## AI assistance

- **Tool**: Claude Code (VS Code extension, model Claude Opus 5.5) with Spec Kit. Spec Kit
  commands drove the specification (`specify`, `clarify`, `plan`, `tasks`, `analyze`) and the
  implementation (`implement`) of each feature: R01 (001), the modular monolith (002), R02
  (003), R03 (004), R04 (005), R05 (006), R06 (007) and R07 (008).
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
- **R02 corrections**, caught by tests or the reviewer agents: a reference case copied with the
  wrong business type and value; an expiry test that would also pass on a UTC clock (moved to
  00:30 Madrid); a refusal row count that left out the versions table; a concurrent duplicate
  answered with 500 instead of 409 (proved with ten parallel requests on a SQLite file).
