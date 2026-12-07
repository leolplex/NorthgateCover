# Research: Issue a Policy (R02)

Phase 0 decisions for [plan.md](plan.md). Each entry gives the decision, why it was chosen, and
the alternatives considered. Decisions from R01 (`001-quote/research.md`, R-01..R-14) and the
restructure (`002-modular-monolith/research.md`, M-01..M-10) still hold unless an entry here
replaces one. Bare IDs (FR-004) are this spec's; `001:` and `002:` IDs are earlier features'.

## P-01 A Policy module, built like Quoting

- **Decision**: a second module, **Policy**, with the same four projects as Quoting:

  | Project | Holds | References |
  |---|---|---|
  | `Northgate.Policy.Contracts` | `IPolicyModule`, commands, results, `PolicyErrorCode` | BuildingBlocks, Quoting.Contracts (`QuoteToIssue` carries `CreatedQuote`) |
  | `Northgate.Policy.Domain` | `Policy`, `PolicyVersion`, `PremiumMovement`, issue rules | BuildingBlocks, Contracts |
  | `Northgate.Policy.Application` | `PolicyModule` (implements `IPolicyModule`), `IPolicyStore` port | Domain, Contracts, **Quoting.Contracts** |
  | `Northgate.Policy.Infrastructure` | `PolicyDbContext`, configurations, migrations, `PolicyStore`, `PolicyModuleRegistration` | Application |

  Tests: `tests/backend/Modules/Policy/Northgate.Policy.Tests`, like Quoting's.
- **Rationale**: the module map in constitution Principle IX puts R02–R06 in Policy. The
  architecture tests (002 AR-1..AR-5) find the new projects under `src/backend` on their own
  and apply every rule to them (002 M-03 hardening).
- **Alternatives**: issuing inside Quoting. Rejected: Principle IX assigns policies to their own
  module, and R03–R06 would grow Quoting into the whole product.

## P-02 Policy reads quotes only through Quoting's contract

- **Decision**: `IQuotingModule` gains one read operation,
  `FindQuoteAsync(string? reference, CancellationToken)`. It returns the saved quote as the
  existing `CreatedQuote` record, or null. Quoting normalises the reference: it trims spaces and
  ignores letter case. Text that is not in the form `Q-` followed by digits returns null
  (EC-006). `Policy.Application` calls it. Policy copies the values it needs into its own tables
  at issue (FR-006).
- **Rationale**:
  - AR-1 and AR-5 allow exactly this dependency: one module using another's contract.
  - Quotes never change (001:FR-012), so the copy can't go stale, and Policy never reads the
    `Quotes` table (AR-3).
  - Normalising the reference in Quoting keeps the reference format in the module that owns it.
- **Alternatives**:
  - Policy reads `Quotes` directly: breaks AR-3 and Principle IX.
  - Policy keeps only the quote reference and reads the quote again whenever it needs the data:
    every later policy read would depend on Quoting, and FR-006 asks for a copy.

## P-03 Quote lookup is answered by Policy

- **Decision**: `GET /api/quotes/{reference}` calls `IPolicyModule.FindQuoteToIssueAsync`.
  Policy asks Quoting for the quote (P-02), looks up whether a policy exists for it in its own
  tables, and returns the quote with its issue status. The status is `VALID`, `EXPIRED` or
  `ISSUED` with the policy number. It also returns `blockedBy`: the error an issue attempt would
  get now, or null (FR-015, US3).
- **Rationale**:
  - "Issued" is Policy knowledge. "Can this be issued now" is exactly the rule set
    `IssuePolicyAsync` applies, so one module answers both and they can't disagree.
  - The host makes one call and translates it to HTTP; it holds no logic (AR-4).
- **Alternatives**:
  - The host calls Quoting for the quote and Policy for the policy, then derives the status:
    business logic in the host.
  - Quoting records "issued" when it receives a `PolicyIssued` event: needs the outbox and a
    broker that are not built (out of scope). Until a message arrives the two modules would
    disagree, and Quoting would need a mutable table next to its append-only `Quotes`.

## P-04 At most one policy per quote

- **Decision**:
  - `Policies.QuoteReference` has a **unique index**. Before inserting, the use case checks
    whether a policy exists, so the common case gets `QUOTE_ALREADY_ISSUED` with no write.
  - When two requests both pass that check, the database refuses the second insert. The use
    case catches that unique-constraint failure, reads the policy that won, and returns the same
    `QUOTE_ALREADY_ISSUED` (FR-004, US2-AS4, EC-003, SC-002).
- **Rationale**:
  - Only the database can arbitrate concurrent requests. SQLite runs one write at a time, so
    exactly one insert commits.
  - The check before inserting keeps the usual retry or double click free of an exception.
- **Alternatives**:
  - Check then insert, with no unique index: two concurrent requests both pass the check (a race).
  - An application lock: does not hold across processes and adds state.
  - An idempotency key from the browser: also solves retries, but needs a key store and does not
    replace the uniqueness rule.

## P-05 Persistence: Policy's own tables, context and migration history

- **Decision**:
  - The same SQLite file as R01 (001 research R-05). The connection string `Northgate` is
    shared.
  - `PolicyDbContext` owns three tables: `Policies`, `PolicyVersions` and `PremiumMovements`
    ([data-model.md](data-model.md)).
  - Its migrations are recorded in their own history table, `__EFMigrationsHistory_Policy`.
    Quoting keeps the default table for R01 compatibility (002 M-05).
  - The first migration creates `BEFORE UPDATE` and `BEFORE DELETE` triggers on all three tables
    that raise an error (FR-012, Principle IV). There is no `Status` column: status is derived
    (P-06), so no row ever needs updating.
  - Amounts are INTEGER cents. Policy has its own value converter that calls the building
    block's `Money.ToCents` and `Money.FromCents`, so the conversion rule is not duplicated.
  - Policy, version and movement are saved in one `SaveChanges`, which is one transaction
    (FR-013, EC-009).
- **Rationale**:
  - Principle IX: each module owns its tables, context and migrations.
  - A separate history table keeps each module's migration list to itself, so moving Policy to
    its own database later is a copy, not a split.
  - The triggers make "append-only" true even for writes that bypass the application.
- **Alternatives**:
  - Share `__EFMigrationsHistory`: works, because migration ids are unique, but mixes the
    modules' histories.
  - A `Status` column updated by R04: would need an UPDATE path on `Policies`, which breaks
    append-only.
  - Reuse Quoting's converter: would make Policy depend on Quoting.Infrastructure, which breaks
    AR-5.

## P-06 Policy number and status

- **Decision**:
  - The policy number is `P-` followed by the row id padded to 6 digits (`P-000001`). It is
    derived from the id and never stored, the same rule as the quote reference (001 research
    R-06).
  - Status is derived, never stored. In this feature it is always `ACTIVE` (FR-014, EC-010).
    R04 will add `CANCELLED` (a cancellation movement exists) and R06 will add `EXPIRED` (today
    is after the term end).
  - The premium in force is the annual premium of the latest version.
- **Rationale**: derived values can't drift from the facts they come from, and the tables stay
  append-only.
- **Alternatives**: a random or year-based number (`2026-000001`). That adds a counter per year
  and nothing in the spec needs it.

## P-07 The issue rules and their order

- **Decision**: `IssuePolicyAsync` reads the business clock once, then checks in the order of
  EC-012:

  1. **Field checks**:
     - Is the quote reference present? If not, `QUOTE_REFERENCE_REQUIRED`.
     - Is the agent name 1 to 100 characters after trimming? If not, `AGENT_NAME_REQUIRED` or
       `AGENT_NAME_TOO_LONG`.
  2. **Quote checks**, run whenever a reference is present, even if the name failed (EC-012).
     The first one that fails wins:
     - `QUOTE_NOT_FOUND`;
     - `QUOTE_ALREADY_ISSUED`;
     - `QUOTE_EXPIRED` (today is after `validUntil`);
     - `QUOTE_START_DATE_PASSED` (the start date is before today).
  3. If nothing failed, `Policy.Issue` builds the policy, version 1 and the issue movement in the
     domain. The movement's type is `ISSUE`. Its effective date is the start date and its amount
     is the annual premium. It is recorded by the trimmed name, at the clock reading, with the
     reason `Issued from quote <reference>`.

  The domain checks expiry, start date and name. The use case checks "not found" and "already
  issued", because they need stores.
- **Rationale**:
  - One clock reading means a request that crosses midnight is judged on one day (EC-002, as
    002:EC-001).
  - The rules are pure functions of the copied quote, the name and "today", so they are tested
    without a database.
- **Alternatives**:
  - Stop at the first failure of any kind: hides a bad name behind a quote error, against EC-012.
  - Check the start date before expiry: an old quote would get the less helpful message.

## P-08 Agent name: sent in the request body, remembered by the browser

- **Decision**:
  - `POST /api/policies` carries `agentName` next to `quoteReference`.
  - The frontend keeps the name in `localStorage` (key `northgate.agentName`) and shows it in the
    header, where the agent can change it.
  - The limit (100) comes from `GET /api/policy-options`, so the browser never hard-codes it
    (CLAUDE.md "Form limits").
  - The server trims and checks the name and records it as `RecordedBy` (FR-010, EC-011).
- **Rationale**:
  - A body field is explicit, appears in the contract, and will be the same for R03 and R04.
  - `localStorage` gives "enter once, remembered by this browser" with no server state.
- **Alternatives**:
  - An `X-Agent-Name` header: invisible in the payload, and easy to forget in tests and in the
    contract.
  - A server-side agent profile: needs identity, which is out of scope.
  - Adding the limit to `GET /api/quote-options`: Quoting would then know about agents, which
    belong to Policy.

## P-09 HTTP status per outcome

- **Decision**: the contract result says which kind of failure happened. The host maps the kind
  to a status and never looks at error codes.

  | Outcome | Status | Errors in the body |
  |---|---|---|
  | Policy issued | 201 | none |
  | Any field error (`QUOTE_REFERENCE_REQUIRED`, `AGENT_NAME_*`) | 400 | the field errors, plus the quote error if one was found (EC-012) |
  | Unreadable body | 400 | `REQUEST_MALFORMED` alone (001:EC-015) |
  | `QUOTE_NOT_FOUND`, `QUOTE_EXPIRED`, `QUOTE_START_DATE_PASSED` alone | 422 | that one error |
  | `QUOTE_ALREADY_ISSUED` alone | 409 | that one error, naming the policy number |
  | `GET /api/quotes/{reference}` with no such quote | 404 | `QUOTE_NOT_FOUND`, field null |

- **Rationale**:
  - 400 keeps R01's meaning, "fix the fields".
  - 409 tells a retrying client that the work already happened.
  - 422 means the request was understood, but the quote's state forbids it.
  - The frontend reads only codes and messages (Principle V), so the status choice never changes
    what the agent sees.
- **Alternatives**: 400 for everything (loses the retry signal), or 404 for an unknown reference
  in a POST body (404 means the URL was not found, not the referenced quote).

## P-10 Error codes per module, one catalogue check

- **Decision**:
  - `Policy.Contracts` has `PolicyError(Code, Field, Message)` and `PolicyErrorCode`, with codes
    and message templates copied from [contracts/error-codes.md](contracts/error-codes.md).
  - `ProblemResults` gets an overload for Policy errors with the status from P-09.
  - `scripts/check-error-catalog.ps1` reads every `especificacion/*/contracts/error-codes.md` and
    every `*ErrorCode.cs` under `src/backend`, instead of one of each. This lands as a `build`
    increment before any Policy code exists.
- **Rationale**:
  - Each module owns its codes, as Quoting does (002 M-04).
  - The check must cover the new catalogue from its first code.
- **Alternatives**:
  - One shared error record in BuildingBlocks: the host could then use it, so AR-4's
    allow-list would have to grow for no gain.
  - Adding R02 rows to 001's catalogue: mixes features, and the 001 spec is Implemented.

## P-11 Contract and golden-file tests as the API grows

- **Decision**:
  - [contracts/openapi.yaml](contracts/openapi.yaml) describes only the new operations:
    `getPolicyOptions`, `getQuoteToIssue` and `issuePolicy`. Shared schemas are repeated in it
    (the OpenAPI reader used by the tests does not follow references to other files).
  - The R01 contract test changes from "the API has exactly 001's operations" to:
    - "001's operations are present, with their shapes"; and
    - "every operation the API publishes is in some feature's contract".

    This is a `test` increment, before the endpoints.
  - A 003 contract test checks the new operations and shapes, in the increment that adds each
    endpoint.
  - The R01 golden file pins `/openapi/v1.json` byte for byte (002 M-08), so it is re-recorded
    (`NORTHGATE_WRITE_GOLDEN=1`) in each increment that adds an endpoint. The diff shows only
    the new operation. Every other golden response must stay unchanged.
- **Rationale**: an intended contract change shows up as a reviewed diff, not a silent pass.
- **Alternatives**:
  - Copy 001's operations into a single growing contract file: the 001 spec would no longer
    describe what was delivered.
  - Drop the OpenAPI golden case: loses the byte-level check that 002 relies on.

## P-12 Registration and startup

- **Decision**:
  - `PolicyModuleRegistration.AddPolicyModule(configuration)` registers `IPolicyModule`, the
    issue rules and `PolicyDbContext` on connection string `Northgate`.
  - The host calls it after `AddQuotingModule`. Policy needs `IQuotingModule`, and fails at
    startup if it is missing.
  - Both registrations add the `BusinessCalendar` with `TryAddSingleton`, so each module works
    alone in its tests and they share one calendar in the host.
  - `app.Services.MigratePolicyDatabase()` runs after Quoting's migration.
- **Rationale**:
  - Same pattern as 002 M-04.
  - `TryAdd` avoids two calendars without a shared registration project, which would need DI
    and so could not be a building block.
- **Alternatives**: the host registers the calendar. That would move configuration the modules
  own into the host, against 002's decision.

## P-13 Architecture tests that change

- **Decision**:
  - The production AR-3 test that pins "exactly one context, `QuotingDbContext` → `Quotes`"
    changes in the same increment that adds `PolicyDbContext`. It then expects two contexts:
    `QuotingDbContext` → `Quotes`, and `PolicyDbContext` → `Policies`, `PolicyVersions`,
    `PremiumMovements`.
  - AR-5 now has real production pairs. `Policy.Application` → `Quoting.Contracts` must pass,
    and nothing else may cross the module boundary.
  - The as-built component diagram gains a `policy` subgraph. The guidance test that places
    each component in its assembly learns the new subgraph. That test was added in 002 T041.
- **Rationale**: the pins exist to make this change visible. Changing them with the code that
  causes it keeps every commit green.

## P-14 Frontend

- **Decision**:

  | File | Role |
  |---|---|
  | `core/agent-name.ts` | `AgentName` signal store over `localStorage` |
  | `core/agent-name-field.ts` | header field: shows "Issuing as …", edit and save; limit from policy options |
  | `policies/policy-api.ts` | `getPolicyOptions`, `getQuoteToIssue`, `issuePolicy` |
  | `policies/issue-policy.ts` | "Issue policy" button, server errors, confirmation |
  | `policies/issued-policy.ts` | confirmation: policy number, status, term, premium in force, issue movement |
  | `quotes/quote-lookup.ts` | route `/quotes/find`: reference field, quote with status, issue |

  The quote result (R01) gains the issue action (US1-AS5).
  - Client-side checks (empty name, empty reference) use `error-messages.ts`.
  - Server errors show the server's message.
  - The new client-only codes are `POLICY_OPTIONS_UNAVAILABLE`, `QUOTE_LOOKUP_FAILED` and
    `POLICY_ISSUE_FAILED`.
- **Rationale**: follows R01's structure and naming (CLAUDE.md "Frontend"). Each UI increment is
  complete in itself, so no feature flag is needed (Principle II). The endpoints are not
  reachable by agents until the UI that calls them lands.
- **Alternatives**: a separate policy page with its own route for the confirmation. It would
  need `GET /api/policies/{number}`, which is R05.

## P-15 Concurrency test without flakiness

- **Decision**:
  - SC-002 is tested with a temporary SQLite **file** that each request opens on its own
    connection, so the database arbitrates as in production.
  - Ten issue requests for one quote are started together.
  - The test asserts the outcome: exactly one 201 and nine 409s naming the same policy number,
    with one policy and one movement in the database. It does not assert the interleaving.
- **Rationale**: the test factory's shared in-memory connection runs everything on one
  connection, so it can't show a real race. The asserted outcome is the same for every
  interleaving, so the test is deterministic (Principle VII).
- **Alternatives**: a fake store that simulates the race. That tests the fake, not the unique
  index.
