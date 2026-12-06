# Create a quote — request flow (as built, feature 002)

One `POST /api/quotes`, from the agent's submit to the saved quote. The host only maps HTTP to
the Quoting module's contract. The module reads the clock once, at the start, so validation and
creation share one business day even across midnight (EC-008).

```mermaid
sequenceDiagram
  autonumber
  participant web as Quote web app<br/>(Angular)
  participant ep as CreateQuoteEndpoint
  participant mod as QuotingModule
  participant cal as BusinessCalendar
  participant val as QuoteRequestValidator
  participant quote as Quote
  participant calc as PremiumCalculator
  participant ef as QuotingDbContext
  participant db as SQLite

  web->>ep: POST /api/quotes (JSON)
  ep->>mod: CreateQuoteAsync<br/>(IQuotingModule)
  mod->>cal: Now
  cal-->>mod: one instant for the whole request
  mod->>val: Validate(request, now)
  val->>cal: start-date window for that day
  val-->>mod: every problem, or the valid values

  alt any field is invalid
    mod-->>ep: Rejected: {code, field, message} per problem
    ep-->>web: 400 Problem Details
  else all fields are valid
    mod->>quote: Create(values, calendar, now)
    quote->>calc: Calculate(type, insured value)
    calc-->>quote: base, loading, minimum adjustment, annual
    quote->>cal: term end, valid-until
    quote-->>mod: priced quote (invariants checked)
    mod->>ef: Add + SaveChanges (through QuoteStore)
    ef->>db: INSERT INTO Quotes (amounts in cents)
    db-->>ef: new id
    mod-->>ep: Created: reference, breakdown, dates
    ep-->>web: 201 Created<br/>Q-000001, breakdown, dates
    Note right of web: shows the quote document,<br/>re-reads /api/quote-options
  end
```

## Steps

The numbers match the arrows in the diagram.

- **1.** The agent submits the form. `QuoteForm` has already run its own client-side checks from
  the limits in `/api/quote-options`; the server checks everything again.
- **2.** `CreateQuoteEndpoint` maps the JSON to a `CreateQuote` and calls `IQuotingModule`, the
  module's only entry point for the host. It holds no rule itself (AR-4).
- **3–4.** `QuotingModule` reads `BusinessCalendar.Now` **once** for the whole request.
- **5–7.** `QuoteRequestValidator` checks every field against that instant (the start-date
  window is the one for that business day) and returns **all** problems at once (US2).
- **8–9. Invalid:** the module returns a rejection with one `{code, field, message}` per
  problem. The endpoint answers `400` through `ProblemResults`, and nothing is saved. The app
  shows each message on its field.
- **10–14. Valid:** `Quote.Create` builds the quote from the validated values and the same
  instant. `PremiumCalculator` works out the base premium from `RateTable`, the large-value
  loading and the minimum-premium adjustment (FR-003, RC-01..RC-11). `BusinessCalendar` gives
  the term end (day before the anniversary, EC-012) and the valid-until date (created on +
  30 days, FR-009). The aggregate checks its invariants: the lines add up, the premium is at
  least the minimum, the start date is in the window.
- **15–17.** `QuoteStore`, the module's persistence adapter, adds the quote to
  `QuotingDbContext`, and EF Core INSERTs one row with amounts in cents. Quotes are
  append-only: the `Quotes_NoUpdate` trigger rejects any UPDATE (FR-012).
- **18–19.** The module returns the created quote, and the endpoint answers `201 Created` with
  the reference (`Q-000001`, from the new row's id), the breakdown and the dates. The app shows
  the quote document, then re-reads `/api/quote-options` so "today" stays current.
