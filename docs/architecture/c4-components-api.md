# Components — Quote API (R01)

What is inside the Quote API container. The boundary that matters is `Northgate.Domain`: it holds
every business rule and has no ASP.NET Core or EF Core reference, so it can be tested without
a web host or a database.

```mermaid
flowchart LR
  webApp["<b>Quote web app</b><br/><i>[Container: Angular 20]</i>"]

  subgraph api["Quote API — Northgate.Api [Container]"]
    direction LR
    optionsEndpoint["<b>QuoteOptionsEndpoint</b><br/><i>[Minimal API]</i><br/>GET /api/quote-options"]
    createEndpoint["<b>CreateQuoteEndpoint</b><br/><i>[Minimal API]</i><br/>POST /api/quotes"]
    errors["<b>ProblemResults</b><br/><i>[Middleware + helpers]</i><br/>Every error as Problem Details"]
    dbContext["<b>NorthgateDbContext</b><br/><i>[EF Core]</i><br/>Maps Quote; money as cents"]

    subgraph domain["Northgate.Domain — pure library, no web or EF references"]
      direction LR
      validator["<b>QuoteRequestValidator</b><br/>Checks every field,<br/>all errors at once"]
      quote["<b>Quote</b><br/><i>[aggregate]</i><br/>Immutable priced offer"]
      calendar["<b>BusinessCalendar</b><br/>Now and today<br/>in Europe/Madrid"]
      rating["<b>PremiumCalculator<br/>+ RateTable</b><br/>Base, loading, minimum"]
    end
  end

  db[("<b>Quote store</b><br/><i>[Container: SQLite]</i>")]

  webApp -- "Reads limits and rates" --> optionsEndpoint
  webApp -- "Submits a request" --> createEndpoint

  optionsEndpoint -- "today, window" --> calendar
  optionsEndpoint -- "rates" --> rating
  createEndpoint -- "validates" --> validator
  createEndpoint -- "creates" --> quote
  createEndpoint -- "errors via" --> errors
  createEndpoint -- "saves via" --> dbContext

  validator -- "date window" --> calendar
  quote -- "term, validity" --> calendar
  quote -- "prices with" --> rating
  dbContext -- "INSERT" --> db

  classDef container fill:#438dd5,stroke:#2e6295,color:#fff
  classDef component fill:#85bbf0,stroke:#5d82a8,color:#000
  class webApp,db container
  class optionsEndpoint,createEndpoint,errors,dbContext,validator,quote,rating,calendar component
  style api fill:none,stroke:#666,stroke-dasharray:5 5
  style domain fill:#f3f8fd,stroke:#2e6295,stroke-dasharray:3 3
```

## Notes

- **Endpoints are thin.** They read the clock, call the domain, and map the result to a DTO or a
  Problem Details response. No rule lives in an endpoint.
- **One clock.** `BusinessCalendar` is the only source of "now" and "today". It wraps the
  injected `TimeProvider` (fixed in tests and, optionally, in Development through
  `BusinessCalendar:FixedNow`) and converts to the business time zone.
- **All errors through `ProblemResults`.** Validation errors come from the endpoint; malformed
  JSON, unknown routes and unexpected exceptions are caught by the middleware registered in
  `ExceptionHandling` and turned into the same format (`REQUEST_MALFORMED`, 404/405,
  `INTERNAL_ERROR`).
- **Persistence.** `QuoteConfiguration` maps the aggregate; `MoneyCentsConverter` stores amounts
  as INTEGER cents; the reference (`Q-000001`) and the breakdown are derived, never stored. The
  migration that creates the table also creates the `Quotes_NoUpdate` trigger, and the API
  applies migrations at startup.
