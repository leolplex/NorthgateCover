# Feature Specification: Modular Monolith Restructure

**Feature Branch**: `feat/002-modular-monolith`

**Created**: 2026-12-06

**Status**: Implemented

**Input**: User description: "002-modular-monolith: restructure the R01 backend into the modular monolith of constitution Principle IX, with no behavior change. Move the R01 quote code (Northgate.Api, Northgate.Domain) into a Quoting module as a vertical slice (Quoting.Contracts, Quoting.Application, Quoting.Domain, Quoting.Infrastructure) plus pure building blocks (business calendar, rating rules, money); the REST API becomes a host with no business logic that calls Quoting.Application through Quoting.Contracts. Add architecture tests that fail the build when a module's tables, contract-only access, host-without-logic or pure-domain rules are broken. Every R01 test keeps its assertions and passes, the OpenAPI contract and error codes are unchanged, and the database schema and existing data keep working. Update CLAUDE.md where it names Northgate.Domain. Out of scope: Policy module, MCP server, outbox, broker, document service, any frontend change."

## Context

R01 (`especificacion/001-quote/`) delivered quoting as two backend parts: a web API that also
holds the request flow and persistence, and a domain library that holds every rule. Constitution
v1.5.0, Principle IX, now requires a **modular monolith**: one deployable made of business
modules that can each be moved into their own service later. The target is drawn in
`docs/architecture/target-components-monolith.md`.

This feature is a **restructure only**. It moves the R01 code into the first module, **Quoting**,
and the shared rules into **building blocks**, makes the web API a host with no business logic,
and adds automated checks that keep the boundaries from eroding. Agents see no difference: every
request, response, error and saved quote is the same as before.

It is the foundation for R02–R06 (issue, endorsement, cancellation, history, search), which will
be built as a second module, **Policy**, without touching Quoting's internals.

**Glossary**

- **Module**: a self-contained business capability with four parts: its **contracts** (the only
  part other code may use: operations, their inputs and results, error codes), its
  **application** (use cases), its **domain** (business rules) and its **infrastructure**
  (persistence of its own data).
- **Building block**: shared, pure rules that more than one module needs and that own no data:
  the business calendar, the rating rules and money handling.
- **Host**: an entry point that turns a protocol (today, HTTP for the web app) into calls on a
  module's contracts and back. It holds no business rule.
- **Architecture rule**: a boundary rule of Principle IX checked automatically: by the build where
  the compiler can enforce it, and by the backend test run otherwise.
- **Baseline**: the R01 state at the start of this feature: 156 backend tests passing, the
  OpenAPI contract in `especificacion/001-quote/contracts/openapi.yaml`, the error catalogue in
  `especificacion/001-quote/contracts/error-codes.md`, and the `Quotes` table schema in
  `especificacion/001-quote/data-model.md`.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Agents quote exactly as before (Priority: P1)

An agent opens the web app, reads today's date and the form limits, and creates quotes, valid and
invalid, exactly as in R01. Nothing they see or receive changes: the same premiums, dates,
references, breakdowns and error messages.

**Why this priority**: a restructure that changes behavior is a regression. Unchanged behavior is
the condition for every other story.

**Independent Test**: run the full R01 test suite (acceptance, validation matrix, reference
cases, midnight, error format, persistence, immutability, OpenAPI contract) against the
restructured system with every assertion unchanged, and run the web app's tests with no frontend
file changed.

**Acceptance Scenarios**:

1. **US1-AS1** — **Given** the baseline test suite, **When** it runs against the restructured
   system, **Then** all baseline tests pass, and no test's assertions, inputs, expected values or
   spec tags differ from the baseline (only references to moved code may change).
2. **US1-AS2** — **Given** today is 2026-12-05, **When** an agent quotes each reference case
   001:RC-01..001:RC-11, **Then** each response is field-for-field identical to the R01 response.
3. **US1-AS3** — **Given** a request that breaks several rules at once, a malformed body, an
   unknown route, and an unexpected server failure, **When** each is sent, **Then** the status
   code, error `code`, `field` and `message` of every error are identical to R01.
4. **US1-AS4** — **Given** the R01 OpenAPI contract, **When** the restructured system's published
   API description is compared with it, **Then** they declare the same paths, operations,
   request and response schemas and status codes.

---

### User Story 2 - Quotes saved before the restructure keep working (Priority: P1)

An installation that already holds quotes created by R01 is upgraded to the restructured system.
It starts without any manual step, its saved quotes are still there with the same values, new
quotes continue the same reference sequence, and saved quotes still cannot be changed.

**Why this priority**: losing or altering a saved quote breaks traceability (constitution
Principle IV); the upgrade must be invisible.

**Independent Test**: create quotes with the baseline system, upgrade to the restructured system
on the same data, and read and create quotes.

**Acceptance Scenarios**:

1. **US2-AS1** — **Given** a database holding quotes Q-000001..Q-000003 created by R01, **When**
   the restructured system starts on it, **Then** it starts without error and without any
   manual step, and the three quotes keep every stored value unchanged.
2. **US2-AS2** — **Given** that same database, **When** an agent creates a new quote, **Then** it
   receives reference Q-000004.
3. **US2-AS3** — **Given** an empty location, **When** the restructured system starts, **Then**
   it creates a database whose `Quotes` table has the same columns, types and update-blocking
   trigger as the baseline.
4. **US2-AS4** — **Given** any saved quote, **When** anything tries to update it, **Then** the
   update is rejected exactly as in R01.

---

### User Story 3 - Boundaries are enforced, not just agreed (Priority: P2)

A developer (human or AI) who adds or changes code that breaks a module boundary gets a failing
build or test run that names the broken rule, before review. A developer looking for quote
behavior finds it in one module.

**Why this priority**: boundaries that are only conventions erode under fast, AI-assisted change;
the Policy module (R02) will be built against these checks.

**Independent Test**: for each architecture rule, introduce a deliberate violation and confirm the
checks fail with a message naming the rule; remove it and confirm they pass.

**Acceptance Scenarios**:

1. **US3-AS1** — **Given** the restructured system, **When** the architecture checks run, **Then**
   every rule in FR-008 passes.
2. **US3-AS2** — **Given** host code that uses a type from a module's domain, application or
   infrastructure (outside the single registration entry point), **When** the architecture
   checks run, **Then** they fail and name the contract-only access rule.
3. **US3-AS3** — **Given** domain or building-block code that uses a web, persistence or protocol
   framework, **When** the architecture checks run, **Then** they fail and name the pure-domain
   rule.
4. **US3-AS4** — **Given** a module that maps a table belonging to another module, or a table
   mapped by two modules, **When** the architecture checks run, **Then** they fail and name the
   table ownership rule.
5. **US3-AS5** — **Given** host code that uses a business rule (validation, pricing, date
   calculation) by depending on a module's domain or application or on a building block other
   than the value types the contracts expose, **When** the architecture checks run, **Then**
   they fail and name the host-without-logic rule. A rule written out inline in the host, with
   no such dependency, is caught by review (SC-005), not by these checks.

---

### User Story 4 - The project's guidance matches the code (Priority: P3)

A developer or agent reading the project's conventions, README and architecture diagrams finds
the module layout as built, with no reference to the parts that no longer exist.

**Why this priority**: agents read the guidance before writing code (constitution Principle VI);
stale guidance produces code in the wrong place.

**Independent Test**: search the conventions, README, checks and diagrams for the removed parts'
names and compare the described layout with the code.

**Acceptance Scenarios**:

1. **US4-AS1** — **Given** the restructure is complete, **When** the conventions file, README,
   tooling scripts and CI are searched, **Then** none names a removed project, and each
   describes the module layout.
2. **US4-AS2** — **Given** the as-built architecture diagrams, **When** they are compared with the
   code, **Then** every component they show exists where they place it.

---

### Edge Cases

- **EC-001** — A request crosses business midnight between validation and creation: validation and
  creation still use one reading of the clock, and the quote is dated the same business day as
  its start-date window (as 001:EC-008).
- **EC-002** — The development fixed-clock setting is configured: "today" still comes from it,
  in Development only.
- **EC-003** — A database whose migration history was written by R01: the restructured system
  recognises the existing schema as current and applies nothing to it.
- **EC-004** — The error catalogue check runs: it still finds every error code in code and in
  the catalogue, at their new locations.
- **EC-005** — A test needs a module's internals (domain tests, or a host test that sets up the
  module's database): test projects are outside the architecture rules, which apply to
  production code only. Each module's own tests live next to it; other test projects reach
  internals only to build fixtures. R01 tests that FR-004 keeps unchanged may still read rows
  through the module's persistence context (for example, to count saved quotes); new tests
  assert through the module's contracts or the HTTP API.
- **EC-006** — A building block is needed by only one module today (for example, money handling):
  it stays a building block when the target architecture names it as shared, so R03 can reuse
  it without a move.

## Requirements *(mandatory)*

### Functional Requirements

**Behavior preserved**

- **FR-001**: The system MUST accept the same requests and return the same responses as the
  baseline for both R01 operations (get quote options, create a quote): status codes, bodies,
  field names and values, and headers that R01 sets.
- **FR-002**: Every error MUST keep its baseline status code, `code`, `field` and `message`,
  including malformed requests, unknown routes and unexpected failures (001:FR-011, NFR2).
- **FR-003**: The published API description MUST declare the same paths, operations, schemas
  and status codes as `especificacion/001-quote/contracts/openapi.yaml`.
- **FR-004**: Every baseline test MUST pass with its assertions, inputs, expected values and spec
  tags unchanged; only references to moved code (names, locations, project references) may
  change. The number of backend tests MUST NOT go below 156.

**Data preserved**

- **FR-005**: A database created by R01 MUST work with the restructured system without manual
  steps: existing quotes keep every value, the reference sequence continues, and no schema
  change is applied to it.
- **FR-006**: A new database MUST have the same `Quotes` table (columns, types, constraints) and
  the same update-blocking trigger as the baseline.

**Module structure**

- **FR-007**: The quote capability MUST live in one **Quoting** module with four parts:
  - **contracts**: the get-quote-options and create-quote operations, their inputs and results,
    and the quote error codes;
  - **application**: the use cases, including reading the clock once per request, validation
    and creation;
  - **domain**: the quote and its invariants, and the quote validation rules;
  - **infrastructure**: persistence of quotes, owning the `Quotes` table and its migrations.
- **FR-008**: These architecture rules MUST be checked automatically: whatever the compiler can
  enforce (which parts may reference which) on every build, and the rest on every backend test
  run (pre-push and CI). A violation MUST fail the build or the test run with a message that
  names the rule:
  - **AR-1 contract-only access**: code outside a module uses only the module's contracts,
    except one registration entry point per module that the host calls at startup;
  - **AR-2 pure domain**: a module's domain and the building blocks use no web, persistence or
    protocol framework;
  - **AR-3 table ownership**: every database table is mapped by exactly one module;
  - **AR-4 host without logic**: the host references no module domain or application type and
    no building block other than the value types the contracts expose, and the rule-bearing
    parts expose no compile-time constant the host could copy out of the checks' sight;
    business rules written inline in the host are left to review (SC-005);
  - **AR-5 module independence**: a module's domain and application reference no other module
    except through its contracts.
- **FR-009**: Each architecture rule MUST be proven able to fail: for each rule, a check run
  against a deliberate violation fails (US3-AS2..US3-AS5).
- **FR-010**: The business calendar, the rating rules (rate table, premium calculation, business
  types) and money handling MUST be building blocks: pure, owning no data, usable by any
  module.
- **FR-011**: The host MUST keep only protocol concerns: routing, reading and writing JSON,
  turning results and errors into responses in the one error format, startup, applying
  migrations, and clock configuration.

**Tooling and guidance**

- **FR-012**: The deterministic checks (preflight stages, error catalogue check, acceptance
  coverage check, CI) MUST run against the new layout and pass; the acceptance coverage check
  also counts this feature's qualified IDs (`002:FR-008`).
- **FR-013**: The conventions file (`CLAUDE.md`), README and as-built architecture diagrams MUST
  describe the module layout, and MUST NOT name `Northgate.Domain` or any other removed part.

### Constraints

- Delivered as `refactor` increments (constitution Principle II): each one builds, passes every
  test, and changes no observable behavior or test assertion. Architecture checks may land as
  `test` increments; guidance updates as `docs` increments.
- No frontend file changes.

### Out of Scope

- The Policy module and R02–R07 behavior.
- The MCP server host, the AI Assistant, the transactional outbox, the message broker and the
  document service (drafts in `docs/architecture/`).
- Integration events: Quoting has no consumer yet, so it publishes none.
- Any change to the API contract, error catalogue, rating rules or database schema.

### Key Entities

- **Quote**: unchanged from R01 (`especificacion/001-quote/data-model.md`); now owned by the
  Quoting module.
- **Quoting module**: the quote capability, reachable only through its contracts.
- **Building blocks**: business calendar, rating rules, money handling; shared, pure, no data.
- **Host (REST API)**: protocol adapter over module contracts; no business rules.
- **Architecture rule (AR-1..AR-5)**: an automatically checked boundary rule with a stable name
  used in failure messages.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 100% of the 156 baseline backend tests pass with unchanged assertions, and 100% of
  the web app's tests pass with no frontend file changed.
- **SC-002**: For all 11 reference cases and every scenario in the R01 validation matrix,
  responses are identical to the baseline: 0 differences.
- **SC-003**: A database populated by R01 is served by the restructured system with 0 manual
  steps and 0 changed quote values.
- **SC-004**: 5 of 5 architecture rules are checked on every backend test run, and each has a
  demonstrated failing case.
- **SC-005**: 100% of quote business rules (validation, pricing, dates, invariants) live in the
  Quoting module or the building blocks: the host depends on no domain, application or rule-bearing type (AR-4), and
  the verification review finds no rule written inline in the host (0 findings).
- **SC-006**: 0 references to removed parts remain in the conventions, README, tooling, CI and
  as-built diagrams.
- **SC-007**: Every intermediate commit of the feature builds and passes all tests (bisectable
  history).

## Assumptions

- The business time zone (`BusinessCalendar:TimeZone`) stays in the host's `appsettings.json`:
  it is configuration the host supplies and the module reads, as FR-011 allows for the clock
  (decided in review).
- The architecture checks find the production projects under `src/backend` themselves: a new
  module is checked as soon as its projects exist, and adding one does not fail the checks
  until someone registers it (decided in review). A project they cannot place does fail.
- One database file stays shared by all modules; ownership is by table, not by file. SQLite has
  no schemas, so table names stay as they are (`Quotes`), keeping the schema unchanged.
- The host keeps its current name and HTTP address, so the published API description and the
  frontend's development proxy do not change.
- The Problem Details format (status, `errors[{code, field, message}]`) is a host concern; the
  error codes and messages it carries are defined by the module's contracts and the catalogue.
- Tests may be regrouped by module (for example, quote domain tests next to the Quoting module)
  as long as FR-004 holds.
- The development fixed clock remains host configuration, not a business rule.
- R01's spec (`especificacion/001-quote/spec.md`) is marked Implemented as a prerequisite, so
  the acceptance coverage check keeps enforcing 001 while this feature is in progress.
- Architecture checks run as part of the existing backend test run, so they run at the same
  stages as other backend tests (pre-push and CI).
