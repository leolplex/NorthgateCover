# Issue a policy with a transactional outbox — draft \*

How the outbox \*, the broker \* and the Document Service \* would work together on R02 (issue a
policy from a valid quote). The steps up to the commit are **built** (feature 003, except the
outbox row), as drawn in [c4-dynamic-issue-policy.md](c4-dynamic-issue-policy.md); the outbox
row and everything after the commit are **draft \***.

```mermaid
sequenceDiagram
  autonumber
  participant host as Host<br/>(REST or MCP)
  participant app as Policy.Application
  participant quoting as Quoting.Contracts
  participant domain as Policy.Domain
  participant db as Northgate database
  participant relay as Outbox relay *
  participant broker as Message Broker *
  participant docs as Document Service *

  host->>app: IssuePolicy(quote reference, who, why)
  app->>quoting: GetQuote(reference)
  quoting-->>app: quote, or not found
  app->>domain: Policy.Issue(quote, today)
  domain-->>app: policy + issue movement, or a rule error
  Note over app,domain: expired quote, already issued quote:<br/>error code back to the host, nothing saved

  rect rgb(227, 238, 250)
    Note over app,db: one database transaction
    app->>db: INSERT policy, issue movement
    app->>db: INSERT outbox row: PolicyIssued *
  end
  app-->>host: policy number, premium in force

  rect rgb(238, 238, 238)
    Note over relay,docs: draft *: after the commit, asynchronous
    relay->>db: read unpublished outbox rows
    relay->>broker: publish PolicyIssued
    relay->>db: mark the row published
    broker->>docs: deliver PolicyIssued
    Note left of docs: renders the<br/>policy schedule
  end
```

## Notes

- **What 003 built.** Steps 1–7: the host calls `Policy.Application`, which reads the quote
  through `Quoting.Contracts`, applies the rules in `Policy.Domain`, and inserts the policy, its
  version and its issue movement in one transaction. Feature 003 adds two things this draft
  leaves out: the agent's name as "who" (no "why" is entered; it is "Issued from quote …"), and
  a unique index that turns a concurrent second issue into "already issued". Step 8, the
  outbox row, is not built.

- **Why an outbox.** Writing the policy and publishing the event as two separate steps can lose
  the event (crash after the commit) or announce a policy that was never saved (rollback after
  the publish). Writing the event as a row in the same transaction makes both happen or
  neither.
- **At least once.** The relay can publish a row twice if it stops between publishing and
  marking; consumers such as the Document Service \* must ignore an event id they have already
  handled.
- **Not decided yet.** Broker product, event schema and versioning, and where documents are
  stored. These belong to the spec that turns the drafts into planned work.
