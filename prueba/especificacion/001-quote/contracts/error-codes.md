# Error Codes: Quote (R01)

Stable codes returned in the `errors` array of a Problem Details body
([openapi.yaml](openapi.yaml)). A code is never renamed or reused. New rules add new codes here
before they are implemented (constitution Principle V).

Every 400 response lists **all** violations at once (FR-011). The frontend shows each message
on the field named by `field`, and shows errors with `field: null` above the form.

| Code | Field | HTTP | When | Message (default, English) | Spec |
|------|-------|-----:|------|----------------------------|------|
| `REQUEST_MALFORMED` | null | 400 | The body is not valid JSON, or a field has the wrong JSON type (e.g. text in `insuredValue`) | The request could not be read. Check the values and try again. | FR-011, EC-015 |
| `BUSINESS_NAME_REQUIRED` | businessName | 400 | Missing, empty, or only whitespace after trimming | Enter the business name. | FR-007, EC-010 |
| `BUSINESS_NAME_TOO_LONG` | businessName | 400 | More than 200 characters after trimming | The business name must be {businessNameMaxLength} characters or fewer. | FR-007, EC-010 |
| `BUSINESS_TYPE_REQUIRED` | businessType | 400 | Missing or empty | Choose a business type. | FR-004 |
| `BUSINESS_TYPE_UNKNOWN` | businessType | 400 | Not one of OFFICE, RETAIL_SHOP, RESTAURANT, WORKSHOP | Choose one of the listed business types. | FR-004, EC-011 |
| `INSURED_VALUE_REQUIRED` | insuredValue | 400 | Missing | Enter the insured value. | FR-005 |
| `INSURED_VALUE_OUT_OF_RANGE` | insuredValue | 400 | Below 10,000.00 or above 2,000,000.00 (including zero and negatives) | The insured value must be between {insuredValueMin} and {insuredValueMax}. | FR-005, EC-001, EC-002, EC-003 |
| `INSURED_VALUE_TOO_PRECISE` | insuredValue | 400 | More than 2 decimals | The insured value can have at most 2 decimals. | FR-005, EC-003 |
| `START_DATE_REQUIRED` | startDate | 400 | Missing, or not a valid `yyyy-MM-dd` date | Enter a valid start date. | FR-006 |
| `START_DATE_OUT_OF_WINDOW` | startDate | 400 | Before today, or after today + 60 days, in the business time zone | The start date must be between {startDateMin} and {startDateMax}. | FR-006, EC-007, EC-008 |
| `NOT_FOUND` | null | 404 | No endpoint at the requested path | The requested address does not exist. | — |
| `METHOD_NOT_ALLOWED` | null | 405 | The path exists but not for this HTTP method | This action is not supported at this address. | — |
| `INTERNAL_ERROR` | null | 500 | Unexpected failure; no internal detail is exposed | Something went wrong. Try again later. | — |
| `QUOTE_OPTIONS_UNAVAILABLE` | null | — | Client-only: the form's options could not be loaded (no server response, or not a Problem body) | The quote form could not be loaded. Try again later. | US1 |
| `QUOTE_REQUEST_FAILED` | null | — | Client-only: creating the quote failed without a readable Problem body (network failure, proxy error page) | The quote could not be created. Check your connection and try again. | FR-011 |

**Rules for combining errors**

- One error per field at most: the first failing rule, in the table's order, wins (e.g. an empty
  name is `BUSINESS_NAME_REQUIRED`, never also `TOO_LONG`).
- Different fields are all reported together (US2-AS3).
- `INSURED_VALUE_OUT_OF_RANGE` takes precedence over `INSURED_VALUE_TOO_PRECISE` when both
  apply.
- `REQUEST_MALFORMED` is returned alone, because the other fields could not be read (EC-015).
- `NOT_FOUND`, `METHOD_NOT_ALLOWED` and `INTERNAL_ERROR` are also returned alone. They are not
  reachable through the form; they keep every error response in the one format.
- Client-only codes (HTTP `—`) never come from the API: the frontend shows them when it gets no
  readable error from the server. They live in `error-messages.ts` and nowhere in the backend.

**Placeholders**: a message names its limits with {placeholders}, filled where the message is
made: the backend from its own limits, the frontend from GET /api/quote-options, so the form
never shows a limit it does not enforce.
- {businessNameMaxLength}: a whole number, e.g. 200.
- {insuredValueMin}, {insuredValueMax}: amounts with thousands separators and 2 decimals,
  e.g. 10,000.00.
- {startDateMin}, {startDateMax}: ISO dates, e.g. 2026-12-05.

**Single source of messages**: this table is the source of every message.
- For server errors, the frontend shows the server's `message`.
- For its own field checks, before submit, the frontend uses `error-messages.ts`, copied from
  this table.
- `scripts/check-error-catalog.ps1` fails pre-push if the backend validator's messages or
  `error-messages.ts` differ from this table, so the wording cannot drift.
