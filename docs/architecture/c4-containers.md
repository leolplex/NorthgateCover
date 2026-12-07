# Containers — Northgate Cover (R01–R07)

The three parts that run: the Angular app in the agent's browser, the API, and its SQLite
database. Inside the API, the host, the Quoting and Policy modules and the building blocks are
libraries of one deployable, not containers (see [c4-components-api.md](c4-components-api.md)).

```mermaid
flowchart LR
  agent["<b>Agent</b><br/><i>[Person]</i><br/>Northgate employee<br/>who prices cover and issues policies"]

  subgraph northgate["Northgate Cover [Software system]"]
    direction LR
    webApp["<b>Quote web app</b><br/><i>[Container: Angular 20, TypeScript]</i><br/>Quote form and document, Find quote,<br/>Review (approve, decline), Issue,<br/>Endorse, Cancel policy,<br/>Policy history, Search policies; remembers the agent's name;<br/>runs in the agent's browser"]
    api["<b>Quote API</b><br/><i>[Container: ASP.NET Core minimal API]</i><br/>Modular monolith: a host without logic,<br/>the Quoting module (prices, saves<br/>and reviews quotes)<br/>and the Policy module (issues, endorses,<br/>cancels and reads policies)"]
    db[("<b>Quote store</b><br/><i>[Container: SQLite, northgate.db]</i><br/>Append-only tables: Quotes,<br/>QuoteReviewRequirements, QuoteReviews (Quoting);<br/>Policies, PolicyVersions, PremiumMovements<br/>(Policy); money as integer cents")]
  end

  agent -- "Fills in the quote form<br/><i>[web browser]</i>" --> webApp
  webApp -- "GET /api/quote-options: today, window, rates<br/>POST /api/quotes: create a quote<br/>GET /api/quotes/{reference}: find a quote<br/>POST /api/quotes/{reference}/review: approve or decline<br/>GET /api/policy-options, POST /api/policies: issue<br/>POST .../{policyNumber}/endorsements, /cancellation<br/>GET /api/policies/{policyNumber}: history<br/>GET /api/policies?q=&status=&page=: search<br/><i>[JSON/HTTP]</i>" --> api
  api -- "Inserts and reads quotes and policies;<br/>migrates at startup<br/><i>[EF Core]</i>" --> db

  classDef person fill:#08427b,stroke:#052e56,color:#fff
  classDef container fill:#438dd5,stroke:#2e6295,color:#fff
  class agent person
  class webApp,api,db container
  style northgate fill:none,stroke:#666,stroke-dasharray:5 5
```

## Notes

- **The browser holds no business rules of its own.** Today, the start-date window, the insured
  value range, the business types and their rates all come from `GET /api/quote-options`, so
  the form never hard-codes a limit (FR-002, FR-005, FR-006). The app re-reads them after each
  quote so a page left open past midnight moves to the new day.
- **Errors in one format.** Every error from the API is RFC 9457 Problem Details with
  `errors[{code, field, message}]`; the app shows the server's `message` on the field it names
  (US2, `contracts/error-codes.md`).
- **Money.** `decimal` in code, INTEGER cents in SQLite (research R-05).
- **Saved quotes never change.** There is no update or delete path, and the `Quotes_NoUpdate`
  trigger rejects any UPDATE (FR-012, EC-014).
- **Policies are append-only too.** Policy's three tables reject UPDATE and DELETE with
  triggers, and a unique index on the quote reference keeps one quote to one policy, also when
  requests race (003 FR-004, FR-012). Policy records its migrations in
  `__EFMigrationsHistory_Policy`.
- **Review of quotes (R07).** A quote at or above `Review:InsuredValueThreshold` (default
  1,000,000.00, a setting read at startup) needs review; the form shows the threshold from
  `GET /api/quote-options`. Find quote offers Approve and Decline for a valid quote that needs
  review, with the header's name as the reviewer; a policy is issued only once it is approved.
  The need and the review live in their own append-only tables, so `Quotes` keeps R01's schema.
- **The agent's name** is typed once in the header, kept in the browser's `localStorage` and
  sent with each issue; its length limit comes from `GET /api/policy-options` (003 FR-010).
- **One deployable, modules inside.** Feature 002 restructured the API into a host, the Quoting
  module and pure building blocks, with no change to the contract or the database. The module
  owns the `Quotes` table and could become its own service later (constitution Principle IX,
  [target-components-monolith.md](target-components-monolith.md)).
- **Running locally.** `ng serve` serves the app and proxies `/api` to the API on
  `http://localhost:5080` (`src/frontend/proxy.conf.json`). No production hosting is defined in
  R01, so there is no deployment diagram yet.
