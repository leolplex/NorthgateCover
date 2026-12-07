# Northgate Cover — working conventions

The constitution is `.specify/memory/constitution.md`; feature specs live in
`especificacion/<NNN-name>/`. These are the code conventions the quality loop
(`code-quality-loop`, `quality-reviewer`) checks every increment against.

## Domain

- **Money** is `decimal` in code and INTEGER cents in storage. `double` and `float` never hold
  an amount. Round only where the rating rules say to, with `MidpointRounding.ToEven`.
- **"Today"** comes only from `BusinessCalendar`, which reads the injected `TimeProvider` in the
  business time zone (Europe/Madrid by default). `DateTime.Now`, `DateTime.UtcNow` and
  `new Date()` in the browser are not used for business dates.
- **Modules** (constitution Principle IX): the backend is a modular monolith. Each module is a
  vertical slice under `src/backend/Modules/<M>/` with `Northgate.<M>.Contracts`, `.Application`,
  `.Domain` and `.Infrastructure`; today the modules are `Quoting` and `Policy`. Policy reads
  quotes only through `IQuotingModule`.
  - Each module owns its tables, mapped only by its own `DbContext` and migrations.
  - Code outside a module, whether the host or another module, uses only the module's
    `*.Contracts`, plus `<M>ModuleRegistration` to register it.
  - The host `Northgate.Api` holds no logic: routing, JSON, Problem Details, OpenAPI and
    configuration only.
  - Module `Domain` projects and `Northgate.BuildingBlocks` (calendar, rating rules, money) are
    pure: no ASP.NET Core, EF Core, hosting or package references.
  - These rules are AR-1..AR-5, enforced by `tests/backend/Northgate.ArchitectureTests`.
- **Quotes, policies, policy versions and premium movements are append-only**: no update or
  delete path in code, and database triggers reject UPDATE (and, for Policy's tables, DELETE).

## Errors

- Every error goes through `ProblemResults` as RFC 9457 Problem Details with
  `errors[{code, field, message}]`.
- Codes and messages come from `especificacion/*/contracts/error-codes.md`; add a code there
  before implementing it.
- The frontend shows the server's `message` for server errors, and `error-messages.ts` only for
  its own client-side checks.

## Tests

- Every test carries the spec IDs it proves (FR-, US#-AS#, EC-, RC-): `[Trait("Spec","FR-005")]`
  in .NET, the IDs in the `describe`/`it` title in Angular. From feature 002 on, IDs are
  qualified with the feature number, `[Trait("Spec","003:FR-004")]`, `describe('003:FR-010 …')`,
  because they collide with 001's; bare IDs mean 001.
- Tests are deterministic: time from `FakeTimeProvider` or fixed options, no sleeps, no random.
- Shared scenario data lives in `tests/scenarios/`.

## Frontend

- Angular 20+ file naming: `quote-form.ts` with class `QuoteForm`; no `.component` or
  `.service` suffix.
- Amounts are shown in the `en-IE` euro format with 2 decimals.
- Form limits (types, ranges, date window) come from `GET /api/quote-options`, never hard-coded.

## Workflow skills

- [small-incremental-changes](../.claude/skills/small-incremental-changes/SKILL.md): one kind per
  commit, within the size thresholds; [split-change](../.claude/skills/split-change/SKILL.md).
- [shift-left](../.claude/skills/shift-left/SKILL.md): `scripts/preflight.ps1 -Stage <stage>`;
  [encode-check](../.claude/skills/encode-check/SKILL.md).
- [design-for-verification](../.claude/skills/design-for-verification/SKILL.md): tests first, from
  the spec IDs; [replay-regression](../.claude/skills/replay-regression/SKILL.md).
- [code-quality-loop](../.claude/skills/code-quality-loop/SKILL.md): find → fix → re-check before
  each commit and push; [tune-quality-loop](../.claude/skills/tune-quality-loop/SKILL.md).
