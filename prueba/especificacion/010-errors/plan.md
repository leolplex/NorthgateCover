# Implementation Plan: Errors (NFR2)

**Branch**: `feat/010-errors` | **Spec**: [spec.md](spec.md) | **Contract**:
[error-format.md](contracts/error-format.md) | **Data model**: [data-model.md](data-model.md) |
**Research**: [research.md](research.md) | **Quickstart**: [quickstart.md](quickstart.md)

## What already meets NFR2 (no change)

- `ProblemResults` (host) is the only way the API returns an error: RFC 9457 Problem Details,
  `application/problem+json`, with `errors[{code, field, message}]`. No endpoint builds its own
  error response.
- `ExceptionHandling` gives unknown paths (404 `NOT_FOUND`), unsupported methods (405
  `METHOD_NOT_ALLOWED`), unreadable bodies (400 `REQUEST_MALFORMED`) and unexpected failures
  (500 `INTERNAL_ERROR`, no internal detail) the same format, proven by 001's `ErrorFormatTests`
  (FR-004).
- The catalogues are `especificacion/*/contracts/error-codes.md`, one per feature.
  `ErrorCatalogTests` and `scripts/check-error-catalog.ps1` keep codes and messages in step
  across the catalogues, the backend and the frontend (FR-002, in part).
- The frontend reads refusals only through `toFormErrors`, and every page shows its messages
  under `role="alert"` or in `mat-error`, through Angular interpolation, which escapes text
  (EC-002, EC-003).

## Backend: proof for every request (FR-001..FR-004, US1)

No production change. One new test class in `tests/backend/Northgate.Api.Tests/Contract/`:

- **`ErrorContractSweepTests`**
  - **Contract part (FR-003)**: for every operation in the generated OpenAPI document and in
    every feature contract, each 4xx and 5xx response is `application/problem+json`, and its
    schema has the Problem shape: `type`, `title`, `status`, `detail`, and `errors` with items
    `code`, `field`, `message`.
  - **Live part (FR-001, FR-002, US1-AS1, US1-AS2)**: a table with at least one refusal for
    each operation that declares a 4xx response. Each row is sent to the API in memory (the
    `NorthgateApiFactory` fixture, fixed clock). For each response, the test checks:
    - the content type and Problem shape;
    - the status declared by the contract;
    - that every `code` is in one of the catalogues, with the catalogue's message and status.
  - **Completeness**: the set of operations the table covers equals the set of operations that
    declare a 4xx response, so a new endpoint without a row fails the test (SC-001).
- **Reused catalogue parsing**: the catalogue-row parsing from `ErrorCatalogTests` moves to a
  small shared reader, so both projects read the table the same way (research R-2).
- **`ErrorFormatTests`** (001) gains `010:FR-004` and `010:US1-AS3` traits on its
  unknown-path, malformed and 500 tests. These already prove the cases; this only adds the IDs.

## Frontend: no message is dropped (FR-005, FR-006, US2)

- **`toFormErrors(error, fallback, shownFields?)`** in `core/api/problem-details.ts`:
  - the first message for a field still goes to `fieldErrors[field]`;
  - **a further message for the same field** now goes to `formErrors`, instead of being dropped;
  - **with `shownFields`**, a message for a field not in the list goes to `formErrors`;
  - `formErrors` keeps the order the server sent (EC-001).
- **Every page** passes the fields it shows on its own controls and uses `formErrors` as its
  list, so all pages follow one rule:
  - the quote page passes `QUOTE_FIELDS`, the form's four fields (US2-AS2);
  - the issue, endorse, cancel and review pages pass their name field, plus `reason` on cancel;
  - history, search and lookup pass none.
  (Changed in review: the draft left the other pages building their own lists, in other
  orders; see research R-3.)
- FR-006 already holds (the fallback client message). It gains `010:` tests on
  `problem-details.spec.ts` and the quote page.

## README (FR-007, US3)

An "Errors (NFR2)" section, next to NFR1's:
- the one format;
- where the catalogues are;
- how pages show errors;
- the tests that prove it: `ErrorContractSweepTests`, `ErrorFormatTests`, `ErrorCatalogTests`,
  `problem-details.spec.ts`.

## Constitution Check

- **I. Spec first**: spec 010 is written; there were no clarifications.
- **II. Small changes**, three increments:
  1. backend tests and the shared catalogue reader (test-only);
  2. `toFormErrors` and the quote page (behaviour);
  3. the README (docs).
- **III / VII. Tests first**: tests come from the `010:` IDs and are written before each change.
  They run on the fixed clock, with no random data.
- **V. One error contract**: no new code, message or status. Pages show the server's catalogue
  message, as 001–009 do (CLAUDE.md: "The frontend shows the server's `message`"). This meets
  "a meaningful message shown next to the action" without a second copy of every message.
- **IX. Modular monolith**: no module boundary moves; the change is in tests, one frontend
  helper and one page.
- No schema change, so the R01 upgrade and schema snapshot tests are unaffected.

**Pass**, before and after design.
