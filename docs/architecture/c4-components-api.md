# Components — Quote API (as built, feature 002)

What is inside the Quote API container. It is one deployable built as a modular monolith
(constitution Principle IX): a **host** with no business logic, the **Quoting module** as a
vertical slice, and pure **building blocks**. The host reaches the module only through
`IQuotingModule` in `Northgate.Quoting.Contracts`; the architecture tests (AR-1..AR-5) fail the
build if that changes.

```mermaid
flowchart LR
  webApp["<b>Quote web app</b><br/><i>[Container: Angular 20]</i>"]

  subgraph api["Quote API — one deployable [Container]"]
    direction LR

    subgraph host["Host — Northgate.Api: routing, JSON, Problem Details; no logic"]
      direction TB
      optionsEndpoint["<b>QuoteOptionsEndpoint</b><br/><i>[Minimal API]</i><br/>GET /api/quote-options"]
      createEndpoint["<b>CreateQuoteEndpoint</b><br/><i>[Minimal API]</i><br/>POST /api/quotes"]
      errors["<b>ProblemResults</b><br/><i>[Middleware + helpers]</i><br/>Every error as Problem Details"]
    end

    subgraph quoting["Quoting module"]
      direction TB
      contracts["<b>IQuotingModule</b><br/><i>[Quoting.Contracts]</i><br/>Get options, create a quote;<br/>results and error codes"]
      module["<b>QuotingModule</b><br/><i>[Quoting.Application]</i><br/>Reads the clock once,<br/>validates, creates, saves"]
      validator["<b>QuoteRequestValidator</b><br/><i>[Quoting.Domain]</i><br/>Every field, all errors at once"]
      quote["<b>Quote</b><br/><i>[Quoting.Domain, aggregate]</i><br/>Immutable priced offer"]
      store["<b>QuoteStore</b><br/><i>[Quoting.Infrastructure]</i><br/>Implements IQuoteStore"]
      dbContext["<b>QuotingDbContext</b><br/><i>[Quoting.Infrastructure, EF Core]</i><br/>Owns the Quotes table"]
    end

    subgraph blocks["Building blocks — Northgate.BuildingBlocks, pure"]
      direction TB
      calendar["<b>BusinessCalendar</b><br/>Now and today in Europe/Madrid"]
      calculator["<b>PremiumCalculator</b><br/>Base, loading, minimum"]
      rateTable["<b>RateTable</b><br/>Rate per thousand by type"]
    end
  end

  db[("<b>Quote store</b><br/><i>[Container: SQLite]</i>")]

  webApp -- "Reads limits and rates" --> optionsEndpoint
  webApp -- "Submits a request" --> createEndpoint

  optionsEndpoint -- "GetQuoteOptions" --> contracts
  createEndpoint -- "CreateQuoteAsync" --> contracts
  createEndpoint -- "rejections via" --> errors

  contracts -- "implemented by" --> module
  module -- "validates" --> validator
  module -- "creates" --> quote
  module -- "saves via" --> store
  store --> dbContext
  dbContext -- "INSERT" --> db

  module -- "Now, once" --> calendar
  quote -- "prices with" --> calculator
  calculator --> rateTable

  classDef container fill:#438dd5,stroke:#2e6295,color:#fff
  classDef component fill:#85bbf0,stroke:#5d82a8,color:#000
  class webApp,db container
  class optionsEndpoint,createEndpoint,errors,contracts,module,validator,quote,store,dbContext,calendar,calculator,rateTable component
  style api fill:none,stroke:#666,stroke-dasharray:5 5
  style host fill:none,stroke:#888,stroke-dasharray:3 3
  style quoting fill:#f3f8fd,stroke:#2e6295
  style blocks fill:#f3f8fd,stroke:#2e6295,stroke-dasharray:3 3
```

## Notes

- **The host holds no logic.** Endpoints call `IQuotingModule` and map its result to a DTO or a
  Problem Details response. They reference no domain type and no rule-bearing building block
  (AR-1, AR-4). The host also chooses the clock (`TimeProvider`, fixed in Development through
  `BusinessCalendar:FixedNow`) and calls `AddQuotingModule` to register the module.
- **One clock read.** `QuotingModule` reads `BusinessCalendar.Now` once per request, so
  validation and creation share one business day even across midnight (EC-008).
  `QuoteRequestValidator` and `Quote` use the calendar for the start-date window, the term and
  the validity date (not drawn, to keep the lines apart).
- **All errors through `ProblemResults`.** The module returns rule violations as
  `{code, field, message}`, and the endpoint turns them into a 400. Malformed JSON, unknown
  routes and unexpected exceptions are caught by the middleware registered in
  `ExceptionHandling` and turned into the same format (`REQUEST_MALFORMED`, 404/405,
  `INTERNAL_ERROR`).
- **Persistence belongs to the module.** `QuotingDbContext` is the only context that maps
  `Quotes` (AR-3), and its migrations live in `Quoting.Infrastructure`. `QuoteConfiguration`
  maps the aggregate. `MoneyCentsConverter` stores amounts as INTEGER cents, using `Money` from
  the building blocks. The reference (`Q-000001`) and the breakdown are derived, never stored.
  The migration also creates the `Quotes_NoUpdate` trigger, and the host applies migrations at
  startup through `MigrateQuotingDatabase`.
- **Pure parts.** `Quoting.Domain` and the building blocks reference no ASP.NET Core, EF Core or
  NuGet package (AR-2).
