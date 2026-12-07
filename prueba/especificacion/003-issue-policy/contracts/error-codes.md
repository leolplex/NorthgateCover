# Error Codes: Issue a Policy (R02)

Stable codes returned in the `errors` array of a Problem Details body
([openapi.yaml](openapi.yaml)). This catalogue adds to
[001's](../../001-quote/contracts/error-codes.md). Its general codes (`REQUEST_MALFORMED`,
`NOT_FOUND`, `METHOD_NOT_ALLOWED`, `INTERNAL_ERROR`) apply unchanged. A code is never renamed or
reused (constitution Principle V).

| Code | Field | HTTP | When | Message (default, English) | Spec |
|------|-------|-----:|------|----------------------------|------|
| `QUOTE_REFERENCE_REQUIRED` | quoteReference | 400 | Issue: the reference is missing, empty or only whitespace | Enter the quote reference. | FR-001 |
| `AGENT_NAME_REQUIRED` | agentName | 400 | Issue: the name is missing, empty or only whitespace | Enter your name. | FR-010, EC-011 |
| `AGENT_NAME_TOO_LONG` | agentName | 400 | Issue: more than 100 characters after trimming | Your name must be {agentNameMaxLength} characters or fewer. | FR-010, EC-011 |
| `QUOTE_NOT_FOUND` | quoteReference | 422 | Issue: no quote has the reference, including text not in the form `Q-` + digits. On `GET /api/quotes/{reference}` the status is 404 and the field is null | No quote has this reference. | FR-005, EC-006, US2-AS3, US3-AS4 |
| `QUOTE_ALREADY_ISSUED` | quoteReference | 409 | A policy already exists for the quote | Quote {quoteReference} has already been issued as policy {policyNumber}. | FR-004, US2-AS2, US2-AS4, EC-003 |
| `QUOTE_EXPIRED` | quoteReference | 422 | Today, in the business time zone, is after the quote's validity date | Quote {quoteReference} expired on {validUntil}. Create a new quote. | FR-003, US2-AS1, EC-001 |
| `QUOTE_START_DATE_PASSED` | quoteReference | 422 | The quote's start date is before today | The start date of quote {quoteReference}, {startDate}, has passed. Create a new quote. | FR-018, US2-AS5, EC-004 |
| `POLICY_OPTIONS_UNAVAILABLE` | null | — | Client-only: the policy options (agent name limit) could not be loaded | Issuing is not available right now. Try again later. | FR-010 |
| `QUOTE_LOOKUP_FAILED` | null | — | Client-only: looking up a quote failed without a readable Problem body | The quote could not be loaded. Check your connection and try again. | FR-015 |
| `POLICY_ISSUE_FAILED` | null | — | Client-only: issuing failed without a readable Problem body | The policy could not be issued. Check your connection and try again. | FR-016 |

**Rules for combining errors** (spec EC-012, research P-07, P-09)

- Field errors (`QUOTE_REFERENCE_REQUIRED`, `AGENT_NAME_*`) are all reported together, at most
  one per field. The first failing rule for a field, in the table's order, wins.
- At most one quote error is reported, the first in this order: `QUOTE_NOT_FOUND`,
  `QUOTE_ALREADY_ISSUED`, `QUOTE_EXPIRED`, `QUOTE_START_DATE_PASSED`.
- A quote error is checked whenever a reference is present, and is reported together with any
  agent-name error. The response is then 400.
- A quote error on its own gets the status in the table: 409 for `QUOTE_ALREADY_ISSUED`, 422
  for the others.
- `REQUEST_MALFORMED` is returned alone (001:EC-015).

**Placeholders**, filled by the backend from the quote or policy:
- {quoteReference}: canonical form, e.g. Q-000001.
- {policyNumber}: e.g. P-000001.
- {validUntil}, {startDate}: ISO dates, e.g. 2027-01-04.
- {agentNameMaxLength}: a whole number, e.g. 100. The frontend fills it from
  `GET /api/policy-options`.

**Single source of messages**: as in 001. The frontend shows the server's `message` for server
errors. `error-messages.ts` holds only the codes the frontend checks itself (`AGENT_NAME_*`,
`QUOTE_REFERENCE_REQUIRED`) and the client-only codes. `scripts/check-error-catalog.ps1` reads
every `especificacion/*/contracts/error-codes.md` (research P-10).
