# Issue a policy — request flow (as built, features 003 and 008)

One `POST /api/policies`, from the agent's click on **Issue policy** to the saved policy. The
host only maps HTTP to the Policy module's contract. The module reads the clock once, asks
Quoting for the quote through its contract, checks the quote and the agent's name, and saves
the policy, its version 1 and its issue movement in one transaction. There is no outbox yet:
nothing is published (compare [target-dynamic-issue-policy.md](target-dynamic-issue-policy.md)).

```mermaid
sequenceDiagram
  autonumber
  participant web as Quote web app<br/>(Angular)
  participant ep as IssuePolicyEndpoint
  participant mod as PolicyModule
  participant cal as BusinessCalendar
  participant quoting as IQuotingModule
  participant store as PolicyStore
  participant rules as IssueRules
  participant policy as Policy
  participant db as SQLite

  web->>ep: POST /api/policies {quoteReference, agentName}
  ep->>mod: IssuePolicyAsync<br/>(IPolicyModule)
  mod->>cal: Now
  cal-->>mod: one instant, one business day
  mod->>rules: CheckAgentName
  mod->>quoting: FindQuoteAsync(reference)
  quoting-->>mod: the quote with its review, or none
  mod->>store: FindPolicyNumberAsync(reference)
  store-->>mod: a policy number, or none
  mod->>rules: CheckQuote(quote, today)<br/>expiry, start date, then review

  alt a field or the quote is refused
    mod-->>ep: Rejected: kind + {code, field, message}
    ep-->>web: 400, 409 or 422 Problem Details
  else every check passes
    mod->>policy: Issue(quote, agent name, now, calendar)
    policy-->>mod: policy, version 1, issue movement
    mod->>store: AddAsync(policy)
    store->>db: INSERT Policies, PolicyVersions,<br/>PremiumMovements (one transaction)
    alt another request saved this quote first
      db-->>store: UNIQUE constraint failed: Policies.QuoteReference
      store-->>mod: DuplicateQuoteException
      mod->>store: FindPolicyNumberAsync(reference)
      mod-->>ep: Rejected: AlreadyIssued, the winner's number
      ep-->>web: 409 Problem Details
    else saved
      db-->>store: new id (the policy number)
      mod-->>ep: Issued: the policy
      ep-->>web: 201 Policy
    end
  end
```

## Notes

- **Status from the kind, not the code.** The module returns the failure kind (`Invalid`,
  `QuoteNotFound`, `AlreadyIssued`, `NotIssuable`); `ProblemResults.ForPolicy` maps it to 400,
  422, 409 or 422 without reading the error codes (research P-09).
- **Errors combined.** Every field error is reported, at most one per field, together with the
  first quote error; a quote error alone gets its own status (error-codes.md, EC-012).
- **One quote, one policy.** The "already issued" check and the unique index together: the
  check answers the common case, the index the race (FR-004, SC-002).
- **Review before issue (008).** `CheckQuote` runs after expiry and the start date: a quote
  that needs review and has none is `QUOTE_REVIEW_REQUIRED`, a declined one
  `QUOTE_REVIEW_DECLINED` (both 422, nothing saved). The review state comes from Quoting's
  `CreatedQuote.Review`; Policy never reads the review tables.
- **Looking a quote up** (`GET /api/quotes/{reference}`) runs the same quote check without the
  name, through `FindQuoteToIssueAsync`, and returns the quote with its status and `blockedBy`.
