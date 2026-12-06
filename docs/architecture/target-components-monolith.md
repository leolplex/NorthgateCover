# Target components — inside the Northgate host

Each module is a **vertical slice** with its own layers and its own tables. Hosts and other
modules reach a module only through its **Contracts** project; nothing references another
module's Application, Domain or Infrastructure.

**Built** solid (the Quoting module, the REST host and the building blocks, restructured in
feature 002) · **planned** light, dashed border ·
**draft \*** grey, dashed border and arrows.

```mermaid
flowchart TB
  subgraph hosts["Hosts: inbound adapters, no business logic"]
    direction LR
    rest["<b>REST endpoints</b><br/><i>[ASP.NET Core minimal API]</i><br/>JSON ↔ use case; Problem Details"]
    mcp["<b>MCP tools</b><br/><i>[MCP C# SDK, planned]</i><br/>Tool call ↔ use case"]
  end

  subgraph modules[" "]
    direction LR
    subgraph quoting["Quoting module"]
      direction TB
      qContracts["<b>Quoting.Contracts</b><br/>CreateQuote, GetQuoteOptions, GetQuote"]
      qApp["<b>Quoting.Application</b><br/>Use cases, validation"]
      qDomain["<b>Quoting.Domain</b><br/>Quote aggregate"]
      qInfra["<b>Quoting.Infrastructure</b><br/>QuotingDbContext, Quotes table"]
      qContracts --> qApp --> qDomain
      qApp -- "port" --> qInfra
    end
    subgraph policy["Policy module (planned: R02–R06)"]
      direction TB
      pContracts["<b>Policy.Contracts</b><br/>IssuePolicy, EndorsePolicy,<br/>CancelPolicy; events"]
      pApp["<b>Policy.Application</b><br/>Issue, Endorse, Cancel, History, Search"]
      pDomain["<b>Policy.Domain</b><br/>Policy, PremiumMovement, proration"]
      pInfra["<b>Policy.Infrastructure</b><br/>PolicyDbContext; Policies,<br/>Movements, Outbox *"]
      pContracts --> pApp --> pDomain
      pApp -- "port" --> pInfra
    end
  end

  subgraph blocks["Building blocks: shared kernel, pure"]
    direction LR
    calendar["<b>BusinessCalendar</b><br/>Now, today, term"]
    rating["<b>Rating</b><br/>PremiumCalculator, RateTable, Money"]
    relay["<b>Outbox relay *</b><br/>Publishes outbox rows"]
  end

  db[("<b>Northgate database</b><br/><i>[SQLite]</i><br/>Quotes · Policies, Movements, Outbox *")]
  broker[["<b>Message Broker *</b>"]]

  hosts -- "call use cases through *.Contracts" --> modules
  policy -- "reads the quote through Quoting.Contracts" --> quoting
  modules -- "domain uses" --> blocks
  modules -- "each module its own tables;<br/>policy + outbox row in one transaction" --> db
  relay -. "reads outbox" .-> db
  relay -. "publishes" .-> broker

  classDef built fill:#85bbf0,stroke:#5d82a8,color:#000
  classDef planned fill:#e3eefa,stroke:#438dd5,stroke-dasharray:6 4,color:#000
  classDef draft fill:#eeeeee,stroke:#888,stroke-dasharray:6 4,color:#333
  classDef container fill:#438dd5,stroke:#2e6295,color:#fff
  class rest,qContracts,qApp,qDomain,qInfra,calendar,rating built
  class mcp,pContracts,pApp,pDomain,pInfra planned
  class relay,broker draft
  class db container
  style hosts fill:none,stroke:#666,stroke-dasharray:5 5
  style modules fill:none,stroke:none
  style quoting fill:#f3f8fd,stroke:#2e6295
  style policy fill:#f7fafd,stroke:#438dd5,stroke-dasharray:6 4
  style blocks fill:none,stroke:#666,stroke-dasharray:5 5
```

## Notes

- **Two modules, not four.** Issue, endorsement and cancellation all change one Policy and its
  premium movements (a cancelled policy cannot be endorsed; every change is checked against
  the term). They are use cases of one **Policy** module, so each module can keep its rules
  consistent in a single transaction and later become a single service.
- **Module rules.** A module owns its tables (no other module reads them), exposes commands,
  queries and events only through `*.Contracts`, and its Domain references only the building
  blocks. These rules are enforced as AR-1..AR-5 by `tests/backend/Northgate.ArchitectureTests`.
- **Crossing modules.** Policy reads a quote through `Quoting.Contracts` (in-process today, an
  HTTP call after a split). Events that other parts react to (Document Service \*, later
  reporting) go through the outbox \* and the broker \*.
- **Building blocks** hold pure, shared rules with no data of their own: the business calendar
  and the rating rules that both quoting (R01) and endorsement (R03) need.
- **What changed in R01 code (feature 002, built).** The former domain library split into
  `Quoting.Domain` and the building blocks; the endpoint logic moved into
  `Quoting.Application`; persistence moved into `Quoting.Infrastructure`. Behavior, the API
  contract and the database schema stayed the same. `GetQuote` in `Quoting.Contracts` is still
  planned, for R02.
