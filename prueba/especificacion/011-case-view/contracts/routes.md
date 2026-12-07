# Routes: Case view (011)

| Address | Flag off (today) | Flag on |
|---|---|---|
| `/` | New quote; result below the form | New quote; pricing opens `/cases/{reference}` (US2-AS1) |
| `/cases/:reference` | Not matched (`canMatch` on the flag): falls through to New quote | Case page (FR-001); unknown reference: not-found message and the search (EC-001) |
| `/cases?q=` | Not matched: falls through to New quote | Search results (US3-AS2, US3-AS3) |
| `/quotes/find?reference=` | Find quote | Redirects to `/cases/{reference}`, or `/cases` without one |
| `/policies/history?number=` | Policy history | Opens the policy's case, or `/cases` without one |
| `/policies/endorse`, `/policies/cancel` | Endorse, Cancel | Redirect to `/cases` (the action needs a case first) |
| `/policies/search?q=` | Search policies | Redirects to `/cases?q=` |

Redirects keep the old bookmarks working (EC-004, FR-013). A policy-number redirect reads
`GET /api/policies/{number}` for its `quoteReference`.

## Header (flag on)

Brand · search (`Quote, policy or business name`) · New quote · `Working as {name}` with Change.
Under 600px it wraps to two rows; no link list (research R-9).
