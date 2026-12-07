# Quickstart: Search policies (R06)

1. Issue P-000001 "Corner Books" (004's quickstart) and P-000002 "Bella Pasta", then cancel
   P-000002 (005).
2. `GET /api/policies?q=corner` → 200, only P-000001; `?q=p-000002` → only P-000002;
   `?status=CANCELLED` → only P-000002.
3. `GET /api/policies?q=nothing` → 200 with no items; the page says "No policies match your search."
4. `GET /api/policies?pageSize=101` → 400 `SEARCH_PAGE_INVALID`; `?status=OPEN` → 400
   `SEARCH_STATUS_INVALID`.
5. The "Search policies" page lists matches 20 per page, newest first; opening one shows its
   history (006).
6. `scripts/preflight.ps1 -Stage pre-push` passes.
