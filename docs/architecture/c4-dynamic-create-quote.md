# Create a quote — request flow (R01)

One `POST /api/quotes`, from the agent's submit to the saved quote. The clock is read once, at
the start, so validation and creation share one business day even across midnight (EC-008).

```mermaid
sequenceDiagram
  autonumber
  participant web as Quote web app<br/>(Angular)
  participant ep as CreateQuoteEndpoint
  participant cal as BusinessCalendar
  participant val as QuoteRequestValidator
  participant quote as Quote
  participant calc as PremiumCalculator
  participant ef as NorthgateDbContext
  participant db as SQLite

  web->>ep: POST /api/quotes (JSON)
  ep->>cal: Now
  cal-->>ep: one instant for the whole request
  ep->>val: Validate(request, now)
  val->>cal: start-date window for that day
  val-->>ep: every problem, or the valid values

  alt any field is invalid
    ep-->>web: 400 Problem Details, one {code, field, message} per problem
  else all fields are valid
    ep->>quote: Create(values, calendar, now)
    quote->>calc: Calculate(type, insured value)
    calc-->>quote: base, loading, minimum adjustment, annual
    quote->>cal: term end, valid-until
    quote-->>ep: priced quote (invariants checked)
    ep->>ef: Add + SaveChanges
    ef->>db: INSERT INTO Quotes (amounts in cents)
    db-->>ef: new id
    ep-->>web: 201 Created: reference Q-000001, breakdown, dates
    Note right of web: shows the quote document,<br/>re-reads /api/quote-options
  end
```

## Steps

The numbers match the arrows in the diagram.

- **1.** The agent submits the form. `QuoteForm` has already run its own client-side checks from
  the limits in `/api/quote-options`; the server checks everything again.
- **2–3.** `CreateQuoteEndpoint` reads `BusinessCalendar.Now` **once** for the whole request.
- **4–6.** `QuoteRequestValidator` checks every field against that instant (the start-date
  window is the one for that business day) and returns **all** problems at once (US2).
- **7. Invalid:** the endpoint returns `400` through `ProblemResults`, with one
  `{code, field, message}` per problem, and nothing is saved. The app shows each message on
  its field.
- **8–12. Valid:** `Quote.Create` builds the quote from the validated values and the same
  instant. `PremiumCalculator` works out the base premium from `RateTable`, the large-value
  loading and the minimum-premium adjustment (FR-003, RC-01..RC-11). `BusinessCalendar` gives
  the term end (day before the anniversary, EC-012) and the valid-until date (created on +
  30 days, FR-009). The aggregate checks its invariants: the lines add up, the premium is at
  least the minimum, the start date is in the window.
- **13–15.** EF Core INSERTs one row, amounts in cents. Quotes are append-only: the
  `Quotes_NoUpdate` trigger rejects any UPDATE (FR-012).
- **16.** The API answers `201 Created` with the reference (`Q-000001`, from the new row's id),
  the breakdown and the dates. The app shows the quote document, then re-reads
  `/api/quote-options` so "today" stays current.
