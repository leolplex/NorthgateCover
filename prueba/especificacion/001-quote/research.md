# Research: Quote (R01)

Phase 0 decisions for [plan.md](plan.md). Each entry: decision, rationale, alternatives considered.

## R-01 Backend runtime and API style

- **Decision**: .NET 10 (LTS) ASP.NET Core Web API using minimal API endpoints grouped per
  feature (`/api/quotes`, `/api/quote-options`), with built-in OpenAPI document generation
  (`Microsoft.AspNetCore.OpenApi`) and built-in Problem Details support.
- **Rationale**: the brief requires .NET. 10 is the current LTS and is installed locally
  (SDK 10.0.401). Minimal APIs keep each endpoint small. Built-in OpenAPI output lets a contract
  test compare the running API with [contracts/openapi.yaml](contracts/openapi.yaml)
  (Principle VI, API contract check).
- **Alternatives**: MVC controllers (more ceremony, no benefit at this size); .NET 9 (STS,
  shorter support).

## R-02 Domain logic placement

- **Decision**: a separate class library `Northgate.Domain` holds the rating rules, the business
  calendar, quote validation and the `Quote` entity. It has no dependency on ASP.NET Core or EF
  Core.
- **Rationale**: the rating rules are reused unchanged by R03 (endorsements). Pure functions are
  testable against the reference cases without a host (Principles III, VII). This also keeps
  high-risk code (rating, the quality-loop risk tier) in one small, reviewable place.
- **Alternatives**: everything in the API project (faster to start, but mixes rules with HTTP
  concerns and makes reuse harder); a full clean-architecture split into four or more projects
  (ceremony with no payoff at this scope).

## R-03 Money representation and rounding

- **Decision**: C# `decimal` everywhere in the domain. Calculation is exact through base,
  loading and minimum. The annual premium is rounded once with
  `Math.Round(value, 2, MidpointRounding.ToEven)` (banker's rounding, per Clarifications).
  JSON carries amounts as numbers with 2 decimals. Incoming JSON numbers are parsed to `decimal`
  from their text, so `150000.005` is seen exactly and rejected.
- **Rationale**: `decimal` is exact for base-10 amounts (constitution Principle III forbids
  binary floating point). `ToEven` is the documented clarified rule. RC-11 (150.045 → 150.04)
  proves the midpoint mode.
- **Alternatives**: `double` (forbidden); amounts as JSON strings (safer for very large values,
  but every amount here is ≤ 2,000,000.00 with 2 decimals, which JavaScript numbers display
  exactly, and strings complicate the frontend).

## R-04 Premium breakdown display

- **Decision**: the breakdown shown to agents is derived so that its lines always add up to the
  annual premium:
  - `basePremium = round(exactBase)`
  - `largeValueLoading = round(exactAfterLoading) − basePremium` (0.00 when no loading)
  - `minimumAdjustment = annualPremium − round(exactAfterLoading)` (0.00 when not applied)
  - `annualPremium = max(round(exactAfterLoading), 150.00)`

  All rounding uses `ToEven` to 2 decimals.
- **Rationale**: rounding each line separately can make the lines differ from the total by one
  cent (e.g. exact base 1,000.005 → 1,000.00 and loading 100.0005 → 100.00, but total
  1,100.0055 → 1,100.01). Agents must be able to explain a price that adds up (FR-003, SC-002).
  The annual premium is still rounded only once (FR-002). For every reference case the derived
  lines equal the rounded values in the spec's table (e.g. RC-06: 2,250.00 + 225.00 = 2,475.00).
- **Alternatives**: show exact unrounded intermediates (confusing for agents); round each line
  independently (can fail to add up).

## R-05 Persistence

- **Decision**: SQLite through EF Core 10, one database file. Money is stored as INTEGER cents
  through a value converter; dates are stored as ISO `yyyy-MM-dd` text. A `BEFORE UPDATE`
  trigger on `Quotes` aborts any update.
- **Rationale**: the brief asks for a justified persistence choice.
  - SQLite is a real relational store, with transactions, constraints and triggers, and needs
    zero installation for reviewers: the API creates the file on first run.
  - Integer cents are exact, sortable and summable in SQL. This matters later for premium
    movements (R03–R05) and search (R06). EF Core's SQLite default stores `decimal` as TEXT,
    which cannot be summed or compared in SQL.
  - The update trigger enforces FR-012 (saved quotes never change) at the persistence layer, the
    same technique Principle IV will need for premium movements.
  - Integration tests use SQLite in-memory connections, the same engine as production.
- **Alternatives**: EF Core InMemory provider (not relational, cannot test the trigger or
  constraints); SQL Server or PostgreSQL (better concurrency, but needs installation or Docker for
  reviewers, which is out of proportion for a single-agent-role tool); JSON files (no
  transactions or constraints).
- **Trade-off accepted**: SQLite allows one writer at a time, which is enough for an agents'
  internal tool. Moving to PostgreSQL later changes only the EF provider and migrations.

## R-06 Quote reference

- **Decision**: the reference is derived from the database identity: `Q-` followed by the id
  zero-padded to 6 digits (`Q-000001`). It is not a stored column.
- **Rationale**: it is unique by construction, human-readable, and avoids an
  insert-then-update, which the immutability trigger would block (FR-008, FR-012).
- **Alternatives**: random codes (harder to read aloud, need a collision check); GUIDs (not
  human-readable).

## R-07 Business clock and calendar

- **Decision**: all "now" reads go through .NET `TimeProvider`. A `BusinessCalendar` turns the
  instant into the business date in the configured zone (`BusinessCalendar:TimeZone`, default
  `Europe/Madrid`, IANA id, resolved by `TimeZoneInfo.FindSystemTimeZoneById`). Tests use
  `FakeTimeProvider` (`Microsoft.Extensions.TimeProvider.Testing`). In the Development
  environment only, `BusinessCalendar:FixedNow` can pin the clock for manual checks
  ([quickstart.md](quickstart.md)).
- **Rationale**: every rule in R01 (start-date window, validity, EC-008 midnight) depends on
  "today" (Principle VII determinism). IANA ids resolve on Windows (ICU), Linux and macOS with
  .NET 10.
- **Alternatives**: `DateTime.Now` (non-deterministic, and banned by the shift-left determinism
  check); the client's clock (rejected in Clarifications).

## R-08 Term end and validity dates

- **Decision**: `termEnd = startDate.AddYears(1).AddDays(-1)` and
  `validUntil = createdOn.AddDays(30)`, both using `DateOnly`.
- **Rationale**: `DateOnly.AddYears(1)` maps 29 February to 28 February of the next year, which
  gives exactly the clarified rule (start 2028-02-29 → anniversary 2029-02-28 → end 2029-02-27,
  EC-012). For other dates it gives the same calendar date (EC-013).
- **Alternatives**: adding 365 days (wrong across leap years).

## R-09 Error format and codes

- **Decision**: every 4xx error is an RFC 9457 Problem Details body with
  `type`, `title`, `status` and `detail`, plus an `errors` array of `{ code, field, message }`.
  Field validation failures on quote creation return **400**, with every violation in one
  response (FR-011). Codes are stable SCREAMING_SNAKE_CASE strings listed in
  [contracts/error-codes.md](contracts/error-codes.md). Unhandled errors return 500 with a
  generic body and no stack trace or internal detail.
- **Rationale**: this is constitution Principle V and NFR2. One array shape serves both field
  and non-field errors (`field: null`), so the frontend has one mapping.
- **Alternatives**: ASP.NET's default `ValidationProblemDetails` dictionary (keyed by field,
  carries no codes); 422 for rule violations (all R01 errors are input validation, so 400 is
  simpler; 422 stays available for state conflicts in R02 and later, such as an expired quote).

## R-10 Validation approach

- **Decision**: a hand-written `QuoteRequestValidator` in the domain returns every violation
  with its code. The API binds the request into a DTO with nullable fields, so a missing field
  becomes a coded error instead of a binder failure. Malformed JSON returns
  `REQUEST_MALFORMED`.
- **Rationale**: codes and messages must be stable, and every violation must be reported at
  once. Attribute validation produces neither codes nor date-window checks against the business
  clock.
- **Alternatives**: FluentValidation (adds a dependency for 6 rules); data annotations (no
  codes, no clock).

## R-11 Frontend stack

- **Decision**: Angular 22 (current stable), standalone components, signals, typed reactive
  forms and `HttpClient`, with Angular Material for form fields, the date picker and the select
  list. The dev server proxies `/api` to the backend (`proxy.conf.json`), so no CORS
  configuration is needed. The form's limits (business types, insured value range, start-date
  window) come from `GET /api/quote-options`, so the browser never computes "today" itself.
- **Rationale**: the brief requires Angular. Material gives an accessible date picker and form
  fields. Reading options from the API keeps the rate table and date window in one place, the
  backend, and avoids client-clock drift (Clarifications Q3).
- **Alternatives**: hand-written form controls (accessibility work for no gain); hard-coding
  the business types in the frontend (two sources of truth).

## R-12 Testing stack

- **Decision**:
  - Backend: xUnit v3 with built-in asserts.
    - `Northgate.Domain.Tests`: rule tests, driven by the shared dataset
      `tests/scenarios/rating-reference-cases.json` (RC-01 to RC-11).
    - `Northgate.Api.Tests`: acceptance tests with `WebApplicationFactory`, SQLite in-memory and
      `FakeTimeProvider`, plus contract tests that compare the generated OpenAPI with
      `contracts/openapi.yaml`.
  - Frontend: Angular's default unit test runner (Vitest), with `*.spec.ts` files next to the
    code.
  - Every test carries its spec ID in its name or trait (`[Trait("Spec","US1-AS2")]`).
- **Rationale**: Principle VII traceability, plus the shared dataset that the
  design-for-verification skill calls for. FluentAssertions was avoided because of its
  commercial licence from v8.
- **Alternatives**: NUnit or MSTest (no advantage); Karma and Jasmine (no longer Angular's
  default); a browser end-to-end tool (deferred: API acceptance tests plus component tests cover
  R01's flows at lower cost).

## R-13 Repository tooling activated with this feature

- **Decision**: R01 is the first code, so it activates the shift-left checks for both
  subsystems:
  - `.editorconfig`
  - `Directory.Build.props` (`Nullable` enabled, `TreatWarningsAsErrors`, .NET analyzers)
  - Angular ESLint and Prettier config
  - a root `CLAUDE.md` with the conventions the quality loop reads

  Each lands as its own `deps`, `generated`, `build` or `docs` increment. The `build` kind was
  added to the constitution in v1.4.0 for exactly this kind of configuration.
  Checks are wired into git hooks (`.githooks/`, `core.hooksPath`) as well as CI, so
  `pre-commit` and `pre-push` run without anyone remembering to.
- **Rationale**: constitution Principles VI and VIII. The checks and the review loop need these
  artifacts to exist before code is reviewed against them.
- **Alternatives**: adding the tooling after the feature (review would rediscover mechanical
  issues, which is the anti-pattern Shift Left removes).

## R-14 UI direction: the quote as a document

Three directions were drawn on a design canvas
([Northgate Cover — quote page UI options](https://claude.ai/artifact/MLmrSZ9jcGBz1crMNRY4zf)),
each with real R01 data and only R01 features. Option C was chosen (2026-12-06).

- **Decision**: a compact form bar across the top and the result laid out as a quote document
  below it.
  - **App shell**: a dark header with the product name and the section ("Quotes"). The page
    shows "today" from `GET /api/quote-options`, never from the browser clock.
  - **Form bar**: the four fields and "Get quote" in one row that wraps, keeping the Material
    fields, select and date picker (R-11) and the field errors under each field (US2).
  - **Quote document**: the reference in a monospaced face and the issue date (`createdOn`); the
    business, its type with the rate per 1,000, and the insured value; a breakdown table with a
    caption, where each line shows its working ("600,000 ÷ 1,000 × 3.40", "10% of base, value
    above €500,000.00", "raised to the €150.00 minimum"), lines that do not apply showing €0.00
    without working; the annual premium large; a "valid until" notice with its 30 days; and a
    term timeline from the start date to the term end. The loading says "of base" because it is
    10% of the whole base premium, not of the part of the value above the threshold (RC-02).
    "÷ 1,000" is the unit of the rate (per 1,000), not a rating parameter.
  - **Look**: IBM Plex Sans and IBM Plex Mono, self-hosted through `@fontsource` packages so the
    app makes no third-party font request; one accent (#0B4F8A) set as the Material theme's
    primary; text at 4.5:1 contrast or better; touch targets at least 44 px.
  - **Narrow screens**: the form bar wraps into a column and the document's two columns stack.
- **Rationale**:
  - The breakdown with its working lets an agent explain any price line by line, which is the
    point of FR-003 and SC-002, and RC-02's loading and RC-03's minimum read as sentences.
  - The quote stays on one screen with the form, so a second quote is one edit away (SC-003).
  - The working needs the rating parameters (10% loading, €500,000.00 threshold, €150.00
    minimum). They come from `GET /api/quote-options` with the rates, so the frontend still
    hard-codes no rating value (plan constraint, CLAUDE.md).
- **Alternatives**:
  - A, split workspace (form left, result panel right): close to today's page and quick, but
    the result panel shows totals without the working, so it does less for FR-003.
  - B, guided steps (four steps, price last): the clearest error state, but four steps slow down
    an agent who quotes many businesses a day (SC-003), and R01's form has only four fields.
- **Open for R02**: the document looks up the rate in today's options. Once a saved quote can be
  reopened (R02), a later rate change would show working that no longer matches the stored
  premium; R02 decides whether the quote stores the rate it was priced at.
