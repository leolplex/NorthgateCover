# Error codes: Search policies (R06)

The 003 Policy schema's `status` gains `EXPIRED` (FR-005).

| Code | Field | Status | When | Message | Spec |
|---|---|---|---|---|---|
| `SEARCH_PAGE_INVALID` | `page` or `pageSize` | 400 | page < 1, or page size outside 1–100 | The page must be 1 or more and the page size from 1 to 100. | EC-002 |
| `SEARCH_STATUS_INVALID` | `status` | 400 | status other than ACTIVE, CANCELLED, EXPIRED | The status must be ACTIVE, CANCELLED or EXPIRED. | FR-006 |
| `POLICY_SEARCH_FAILED` | null | — | Client-only: no readable Problem body | The search could not be run. Check your connection and try again. | FR-006 |
