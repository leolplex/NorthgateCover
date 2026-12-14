# Research: Errors (NFR2)

No open questions came from the spec. These decisions settle how the gaps are closed.

## R-1: How to prove "every request" without one test per refusal

- **Decision**: one sweep test with at least one refusal row per operation, plus a check that
  the rows cover every operation that declares a 4xx response.
- **Rationale**: the format comes from one place (`ProblemResults`), so one refusal per
  operation proves the endpoint uses it. Each feature already tests its own refusal reasons. The
  coverage check turns "every request" into something a new endpoint cannot skip.
- **Alternatives**:
  - One row per catalogued code (about 40 rows). Rejected: some codes (a concurrent change,
    `INTERNAL_ERROR`) need set-up that their own features already do, so this would only
    duplicate those tests.
  - A middleware that rewrites any non-Problem response. Rejected: the API already never builds
    one, and a rewrite would hide a mistake rather than catch it.

## R-2: Where catalogue parsing lives

- **Decision**: move the row parser from `ErrorCatalogTests` (ArchitectureTests) into a small
  internal reader. The architecture tests and the API tests each compile it, by a linked source
  file, with no new project.
- **Rationale**: both tests must read `| \`CODE\` | field | status | when | message | spec |`
  the same way, including "—" for client-only codes. A linked file avoids a test-utilities
  project for about 20 lines.
- **Alternatives**: a new shared test project (too heavy for one function); copying the regex
  (two parsers could drift).

## R-3: Which messages go above the form

- **Decision**: the first message for a field shows on the field. Any further message for that
  field, and any message for a field the page does not show, goes to the list above the form.
  The list keeps the order the server sent (EC-001). Every page passes `toFormErrors` the
  fields it shows on its own controls, so all pages follow one rule.
- **Rationale**: keeps today's one-message-per-field look, and loses nothing (FR-005). A field
  shows one message at a time, as Angular Material's `mat-error` does. Server order is what
  EC-001 states. Before the review, pages built their lists themselves, in three different
  orders.
- **Alternatives**:
  - Join several messages on one field: hard to read, and different from every other page.
  - Show only the first: today's behaviour, which drops messages.
  - Put messages with no field first: rejected in review (2026-12-07), because it contradicts
    EC-001.

## R-4: Escaping and announcing (EC-002, EC-003)

- **Decision**: no change. Messages are shown only through Angular interpolation, which escapes
  HTML. The lists above forms already use `role="alert"`, and `mat-error` is announced by
  Material. Tests pin both on the quote page.
- **Alternatives**: sanitising messages on the server. Rejected: the server sends catalogue
  text, and the client already escapes it.
