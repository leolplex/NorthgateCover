# Error codes: Case view (011)

Reused unchanged: `SEARCH_PAGE_INVALID` (007) for `searchQuotes`, and every code of 001–008 for
the actions the case page runs. Refusals keep the 010 format and display rules.

| Code | Field | Status | When | Message | Spec |
|---|---|---|---|---|---|
| `CASE_SEARCH_FAILED` | null | — | Client-only: the header search got no readable Problem body | The search could not be run. Check your connection and try again. | FR-008, FR-009 |
| `CASE_LOAD_FAILED` | null | — | Client-only: the case page could not read the quote or its policy | The case could not be loaded. Check your connection and try again. | FR-001, EC-001 |
