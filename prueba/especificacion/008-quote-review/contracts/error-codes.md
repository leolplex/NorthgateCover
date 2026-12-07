# Error codes: Review of quotes (R07)

Reused: `QUOTE_NOT_FOUND` (404) and `QUOTE_EXPIRED` (422, field `quoteReference`) from 003;
`AGENT_NAME_REQUIRED`, `AGENT_NAME_TOO_LONG` (003) with field `reviewerName`.

| Code | Field | Status | When | Message | Spec |
|---|---|---|---|---|---|
| `REVIEW_DECISION_INVALID` | `decision` | 400 | decision not APPROVE or DECLINE | Choose approve or decline. | FR-003 |
| `REVIEW_REASON_REQUIRED` | `reason` | 400 | a decline with no reason, or over 500 characters | Enter why the quote is declined, in 500 characters or fewer. | EC-003 |
| `QUOTE_REVIEW_NOT_NEEDED` | `quoteReference` | 422 | the quote does not need review | Quote {quoteReference} does not need review. | US2-AS4 |
| `QUOTE_ALREADY_REVIEWED` | `quoteReference` | 409 | the quote has a review | Quote {quoteReference} has already been reviewed. | US2-AS4, EC-001 |
| `QUOTE_REVIEW_REQUIRED` | `quoteReference` | 422 | issuing a quote that needs review and has none | Quote {quoteReference} needs review before a policy can be issued. | US2-AS1 |
| `QUOTE_REVIEW_DECLINED` | `quoteReference` | 422 | issuing a declined quote | Quote {quoteReference} was declined in review and cannot be issued. | US2-AS3 |
| `QUOTE_REVIEW_FAILED` | null | — | Client-only: no readable Problem body | The review could not be saved. Check your connection and try again. | FR-005 |
