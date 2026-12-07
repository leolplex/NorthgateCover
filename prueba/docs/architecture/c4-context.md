# System context — Northgate Cover (R01)

Who uses Northgate Cover and what it depends on. In R01 the system stands alone: it calls no
outside service. The only outside input is the clock, read in the business time zone.

```mermaid
flowchart LR
  customer["<b>Customer</b><br/><i>[Person, external]</i><br/>Small business asking for a price"]
  agent["<b>Agent</b><br/><i>[Person]</i><br/>Northgate employee who prices cover"]
  northgate["<b>Northgate Cover</b><br/><i>[Software system]</i><br/>Prices and saves quotes<br/>for commercial cover"]

  customer -- "Asks for a price<br/><i>[phone, email, in person]</i>" --> agent
  agent -- "Creates quotes and<br/>reads the breakdown<br/><i>[web browser]</i>" --> northgate

  classDef person fill:#08427b,stroke:#052e56,color:#fff
  classDef external fill:#686868,stroke:#4d4d4d,color:#fff
  classDef system fill:#1168bd,stroke:#0b4884,color:#fff
  class agent person
  class customer external
  class northgate system
```

## Notes

- **One role.** The spec has a single user role, the agent (spec.md, *Actors*). The customer
  never uses the system; they are shown because the premium breakdown exists so the agent can
  explain the price to them (US1).
- **No outside systems in R01.** No email, payment, identity or rating service. "Today" comes
  from the server clock in the business time zone (Europe/Madrid), never from the browser
  (FR-006, research R-07).
- **Not here yet.** Finding a saved quote by its reference, and turning a quote into a policy,
  are R02.
