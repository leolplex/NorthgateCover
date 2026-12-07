# Implementation Plan: Search policies (R06)

**Branch**: `feat/007-search` | **Spec**: [spec.md](spec.md)

**API**: `GET /api/policies?q=&status=&page=1&pageSize=20` (contract:
[openapi.yaml](contracts/openapi.yaml), errors: [error-codes.md](contracts/error-codes.md)).
Returns `{items, page, pageSize, totalItems, totalPages}`; each item is a policy summary
(number, business name, status, start and term end dates, premium in force).

**Policy module** (IX):

- `IPolicyModule.SearchPoliciesAsync(PolicySearch)` validates page (≥ 1), page size (1–100) and
  status (`ACTIVE`, `CANCELLED`, `EXPIRED`), reads today once from `BusinessCalendar`, and asks
  `IPolicyStore.SearchAsync(text, status, today, page, size)` (no tracking).
- Store query on Policy's own tables: text that parses as a policy number (`Policy.TryParseNumber`)
  matches `Id`; other text matches `BusinessName` with `LIKE '%text%'` (escaped; SQLite `LIKE`
  ignores ASCII case). Status filters on stored data: Cancelled = has a CANCELLATION movement;
  Expired = none and `TermEndDate < today`; Active = the rest. Count, then `ORDER BY Id DESC`,
  `Skip/Take`, with versions and movements for the page only.
- Status becomes `Policy.StatusOn(today)`: Cancelled, else Expired after the term end, else
  Active; premium in force is 0.00 unless Active. `GetPolicyAsync` (006) and the change results
  use it too, so `PolicyStatus` gains `EXPIRED` (FR-005). An endorsement or cancellation
  cannot reach an expired policy (dates must be in term), so their behaviour is unchanged.

**Frontend**: a "Search policies" page (`policies/search`, nav link) with text, status select and
Previous/Next; each row links to `policies/history?number=P-000001`, which the history page now
opens on load. Client-only `POLICY_SEARCH_FAILED`.

**Constitution Check**: spec first; small increments; tests from IDs; read-only, append-only
untouched (IV); one error contract (two new codes, added to error-codes.md first); today only
from `BusinessCalendar`; all in the Policy module, host only maps (IX). **Pass.** No storage
change: 1,000 policies are scanned well within SC-002, so no new index. No research needed.
