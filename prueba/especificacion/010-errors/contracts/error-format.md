# The error format (NFR2)

Every refusal, from every request, is RFC 9457 Problem Details with an `errors` extension. 010
adds no code, message or status; it states the format in one place and proves every request
uses it.

## Response

- Content type: `application/problem+json`
- Status: from the catalogue row of the code

```json
{
  "type": "https://northgate.example/problems/validation",
  "title": "The request has invalid fields.",
  "status": 400,
  "detail": "2 fields are invalid.",
  "errors": [
    { "code": "BUSINESS_NAME_REQUIRED", "field": "businessName", "message": "Enter the business name." },
    { "code": "START_DATE_OUT_OF_WINDOW", "field": "startDate", "message": "The start date must be between 2026-12-07 and 2027-03-07." }
  ]
}
```

| Property | Type | Rule |
|---|---|---|
| `type` | string (URI) | One per kind of refusal, such as `validation` or `quote-not-issuable` |
| `title` | string | Short summary of the kind |
| `status` | integer | Same as the HTTP status |
| `detail` | string or null | For validation, how many fields are invalid |
| `errors` | array, at least 1 | Every violated rule, in the order found |
| `errors[].code` | string | A code from a catalogue below; stable, meant for code to read |
| `errors[].field` | string or null | The request field, or null for the request as a whole |
| `errors[].message` | string | The catalogue message, written for the agent |

## Catalogues

One per feature. A code is defined once, and later features reuse it with the same message.

| Feature | Catalogue |
|---|---|
| 001 Quote, including the host codes `REQUEST_MALFORMED`, `NOT_FOUND`, `METHOD_NOT_ALLOWED`, `INTERNAL_ERROR` | [001-quote](../../001-quote/contracts/error-codes.md) |
| 003 Issue policy | [003-issue-policy](../../003-issue-policy/contracts/error-codes.md) |
| 004 Endorsement | [004-endorsement](../../004-endorsement/contracts/error-codes.md) |
| 005 Cancellation | [005-cancellation](../../005-cancellation/contracts/error-codes.md) |
| 006 History | [006-history](../../006-history/contracts/error-codes.md) |
| 007 Search | [007-search](../../007-search/contracts/error-codes.md) |
| 008 Quote review | [008-quote-review](../../008-quote-review/contracts/error-codes.md) |
| 009 Traceability | [009-traceability](../../009-traceability/contracts/error-codes.md) |

A row whose status is "—" is a client-only code: the app shows it when it cannot read a Problem,
for example when the server cannot be reached.

## How the app shows a refusal

- The first message for a field the page shows appears on that field.
- Every other message appears in the list above the form, in the order the server sent it.
  Assistive technology announces the list. This covers errors with no field, a further message
  for the same field, and a field the page does not show.
- When there is no Problem to read, the page shows its client-only message.
