# Components — Quote API (as built, features 003–008)

What is inside the Quote API container. It is one deployable built as a modular monolith
(constitution Principle IX): a **host** with no business logic, the **Quoting** and **Policy**
modules as vertical slices, and pure **building blocks**. The host reaches each module only
through its contract (`IQuotingModule`, `IPolicyModule`), and Policy reads quotes only through
`IQuotingModule`; the architecture tests (AR-1..AR-5) fail the build if that changes.

```mermaid
flowchart LR
  webApp["<b>Quote web app</b><br/><i>[Container: Angular 20]</i>"]

  subgraph api["Quote API — one deployable [Container]"]
    direction LR

    subgraph host["Host — Northgate.Api: routing, JSON, Problem Details; no logic"]
      direction TB
      optionsEndpoint["<b>QuoteOptionsEndpoint</b><br/><i>[Minimal API]</i><br/>GET /api/quote-options"]
      createEndpoint["<b>CreateQuoteEndpoint</b><br/><i>[Minimal API]</i><br/>POST /api/quotes"]
      lookupEndpoint["<b>QuoteToIssueEndpoint</b><br/><i>[Minimal API]</i><br/>GET /api/quotes/{reference}"]
      reviewEndpoint["<b>ReviewQuoteEndpoint</b><br/><i>[Minimal API]</i><br/>POST /api/quotes/{reference}/review"]
      policyOptionsEndpoint["<b>PolicyOptionsEndpoint</b><br/><i>[Minimal API]</i><br/>GET /api/policy-options"]
      issueEndpoint["<b>IssuePolicyEndpoint</b><br/><i>[Minimal API]</i><br/>POST /api/policies"]
      endorseEndpoint["<b>EndorsePolicyEndpoint</b><br/><i>[Minimal API]</i><br/>POST /api/policies/{policyNumber}/endorsements"]
      cancelEndpoint["<b>CancelPolicyEndpoint</b><br/><i>[Minimal API]</i><br/>POST /api/policies/{policyNumber}/cancellation"]
      getPolicyEndpoint["<b>GetPolicyEndpoint</b><br/><i>[Minimal API]</i><br/>GET /api/policies/{policyNumber}"]
      searchEndpoint["<b>SearchPoliciesEndpoint</b><br/><i>[Minimal API]</i><br/>GET /api/policies?q=&status=&page="]
      errors["<b>ProblemResults</b><br/><i>[Middleware + helpers]</i><br/>Every error as Problem Details"]
    end

    subgraph quoting["Quoting module"]
      direction TB
      contracts["<b>IQuotingModule</b><br/><i>[Quoting.Contracts]</i><br/>Get options, create, find and<br/>review a quote; results and error codes"]
      module["<b>QuotingModule</b><br/><i>[Quoting.Application]</i><br/>Reads the clock once,<br/>validates, creates, reviews, saves"]
      reviewOptions["<b>ReviewOptions</b><br/><i>[Quoting.Application, setting]</i><br/>Review:InsuredValueThreshold,<br/>read and checked at startup"]
      reviewRules["<b>ReviewRules</b><br/><i>[Quoting.Domain]</i><br/>Decision, reviewer, reason;<br/>expired or not needing review"]
      validator["<b>QuoteRequestValidator</b><br/><i>[Quoting.Domain]</i><br/>Every field, all errors at once"]
      quote["<b>Quote</b><br/><i>[Quoting.Domain, aggregate]</i><br/>Immutable priced offer;<br/>ReviewRequirement when at or<br/>above the threshold"]
      quoteReview["<b>QuoteReview</b><br/><i>[Quoting.Domain]</i><br/>Approved or declined, by whom,<br/>when and why; once per quote"]
      store["<b>QuoteStore</b><br/><i>[Quoting.Infrastructure]</i><br/>Implements IQuoteStore;<br/>second review → DuplicateReviewException"]
      dbContext["<b>QuotingDbContext</b><br/><i>[Quoting.Infrastructure, EF Core]</i><br/>Owns Quotes, QuoteReviewRequirements,<br/>QuoteReviews"]
    end

    subgraph policy["Policy module"]
      direction TB
      policyContracts["<b>IPolicyModule</b><br/><i>[Policy.Contracts]</i><br/>Options, look up a quote to issue,<br/>issue, endorse, cancel, read a policy;<br/>results and error codes"]
      policyModule["<b>PolicyModule</b><br/><i>[Policy.Application]</i><br/>Reads the clock once, checks the quote<br/>and the name, issues, saves"]
      issueRules["<b>IssueRules</b><br/><i>[Policy.Domain]</i><br/>Agent name, expiry, start date,<br/>review needed or declined"]
      endorseRules["<b>EndorseRules</b><br/><i>[Policy.Domain]</i><br/>Active, date in term and not before<br/>the current version; prorated amount"]
      policyAggregate["<b>Policy</b><br/><i>[Policy.Domain, aggregate]</i><br/>Versions and premium movements:<br/>issue, endorsement, cancellation"]
      policyStore["<b>PolicyStore</b><br/><i>[Policy.Infrastructure]</i><br/>Implements IPolicyStore;<br/>duplicate quote → DuplicateQuoteException;<br/>lost race → ConcurrentChangeException"]
      policyDbContext["<b>PolicyDbContext</b><br/><i>[Policy.Infrastructure, EF Core]</i><br/>Owns Policies, PolicyVersions,<br/>PremiumMovements"]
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
  webApp -- "Finds a quote, issues a policy" --> lookupEndpoint
  webApp -- "Reads the name limit" --> policyOptionsEndpoint
  webApp -- "Issues" --> issueEndpoint
  lookupEndpoint -- "FindQuoteToIssueAsync" --> policyContracts
  policyOptionsEndpoint -- "GetPolicyOptions" --> policyContracts
  issueEndpoint -- "IssuePolicyAsync" --> policyContracts
  issueEndpoint -- "refusals via" --> errors
  webApp -- "Endorses, cancels, opens a policy" --> endorseEndpoint
  webApp --> cancelEndpoint
  webApp --> getPolicyEndpoint
  endorseEndpoint -- "EndorsePolicyAsync" --> policyContracts
  cancelEndpoint -- "CancelPolicyAsync" --> policyContracts
  getPolicyEndpoint -- "GetPolicyAsync" --> policyContracts
  webApp -- "Searches policies" --> searchEndpoint
  searchEndpoint -- "SearchPoliciesAsync" --> policyContracts
  webApp -- "Approves or declines a quote" --> reviewEndpoint
  reviewEndpoint -- "ReviewQuoteAsync" --> contracts
  reviewEndpoint -- "refusals via" --> errors

  contracts -- "implemented by" --> module
  module -- "validates" --> validator
  module -- "creates" --> quote
  module -- "threshold from" --> reviewOptions
  module -- "checks reviews with" --> reviewRules
  module -- "records" --> quoteReview
  module -- "saves via" --> store
  store --> dbContext
  dbContext -- "INSERT" --> db

  policyContracts -- "implemented by" --> policyModule
  policyModule -- "FindQuoteAsync" --> contracts
  policyModule -- "checks with" --> issueRules
  policyModule -- "checks changes with" --> endorseRules
  policyModule -- "issues" --> policyAggregate
  policyModule -- "saves via" --> policyStore
  policyStore --> policyDbContext
  policyDbContext -- "INSERT, SELECT" --> db
  policyModule -- "Now, once" --> calendar

  module -- "Now, once" --> calendar
  quote -- "prices with" --> calculator
  calculator --> rateTable

  classDef container fill:#438dd5,stroke:#2e6295,color:#fff
  classDef component fill:#85bbf0,stroke:#5d82a8,color:#000
  class webApp,db container
  class optionsEndpoint,createEndpoint,lookupEndpoint,reviewEndpoint,reviewOptions,reviewRules,quoteReview,policyOptionsEndpoint,issueEndpoint,endorseEndpoint,cancelEndpoint,getPolicyEndpoint,searchEndpoint,errors,contracts,module,validator,quote,store,dbContext,calendar,calculator,rateTable component
  class policyContracts,policyModule,issueRules,endorseRules,policyAggregate,policyStore,policyDbContext component
  style api fill:none,stroke:#666,stroke-dasharray:5 5
  style host fill:none,stroke:#888,stroke-dasharray:3 3
  style quoting fill:#f3f8fd,stroke:#2e6295
  style policy fill:#f3f8fd,stroke:#2e6295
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
- **Policy reads quotes through Quoting's contract.** `PolicyModule` asks `IQuotingModule` for a
  quote and never maps the `Quotes` table (AR-3, AR-5). One shared quote check (not found,
  already issued, then `IssueRules`) answers both the issue and the lookup, so the lookup's
  `blockedBy` is exactly the error an issue would get.
- **Policy's persistence.** `PolicyDbContext` maps only Policy's three tables, with its own
  history table `__EFMigrationsHistory_Policy`. Its migration adds `BEFORE UPDATE` and
  `BEFORE DELETE` triggers on all three, and a unique index on `Policies.QuoteReference`. When two
  requests race, the second save fails on that index; `PolicyStore` raises
  `DuplicateQuoteException` and `PolicyModule` answers `QUOTE_ALREADY_ISSUED` with the winner's
  number. The policy number (`P-000001`) and the status are derived, never stored.
- **Changing a policy (004, 005).** Endorse and cancel share one path in `PolicyModule`: check
  the fields, find the policy (tracked), apply `EndorseRules`, append a version and/or a movement,
  save. Two changes racing for the same version number, or a second cancellation, fail on a
  unique index; `PolicyStore` raises `ConcurrentChangeException` and the module answers
  `POLICY_CHANGED_CONCURRENTLY`. A cancelled policy's status is derived from its Cancellation
  movement.
- **Reading a policy (006).** `GetPolicyAsync` loads the policy with its versions and movements
  without tracking and changes nothing; an unknown number is `POLICY_NOT_FOUND` (404).
- **Searching (007).** `SearchPoliciesAsync` checks page, page size and status, reads today
  once and asks `PolicyStore.SearchAsync` for one page: a policy number matches its id, other text
  `LIKE '%text%'` on the business name, and the status filter works on stored data (a
  Cancellation movement; else the term end date against today). Status everywhere is
  `Policy.StatusOn(today)`: Cancelled, else Expired after the term end, else Active.
- **Review of quotes (008).** `QuotingModule` creates a quote with the threshold from
  `ReviewOptions` (`Review:InsuredValueThreshold`, default 1,000,000.00, validated at startup);
  a quote at or above it gets a `ReviewRequirement`, saved in `QuoteReviewRequirements` so the
  `Quotes` table stays R01's. `ReviewQuoteAsync` checks the fields with `ReviewRules`, then
  the quote (not found, expired, not needing review, already reviewed), and saves one
  `QuoteReview`; a unique index on `QuoteReviews.QuoteId` makes a concurrent second review
  `QUOTE_ALREADY_REVIEWED`. Both tables reject UPDATE and DELETE. `CreatedQuote.Review` carries
  the need and the decision; Policy maps it to a review state and `IssueRules` refuses
  `QUOTE_REVIEW_REQUIRED` or `QUOTE_REVIEW_DECLINED`, so the lookup's `blockedBy` shows it too.
- **Pure parts.** `Quoting.Domain`, `Policy.Domain` and the building blocks reference no ASP.NET Core, EF Core or
  NuGet package (AR-2).
