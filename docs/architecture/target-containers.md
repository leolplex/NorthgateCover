# Target containers — Northgate Cover

A **modular monolith**: one deployable that holds every module, with two ways in (REST for the
web app, MCP for the AI Assistant) and no business logic in either. Events leave through a
transactional outbox, so a module can later move to its own service without changing how the
others hear about it.

**Built** solid · **planned** light, dashed border · **draft \*** grey, dashed border and arrows.

```mermaid
flowchart LR
  agent["<b>Agent</b><br/><i>[Person]</i>"]
  ai["<b>AI Assistant *</b><br/><i>[External system, draft]</i><br/>MCP client"]

  subgraph northgate["Northgate Cover [Software system]"]
    direction LR
    webApp["<b>Quote web app</b><br/><i>[Container: Angular 20]</i><br/>Forms and documents<br/>for agents"]
    monolith["<b>Northgate host</b><br/><i>[Container: ASP.NET Core]</i><br/>REST API + MCP server (planned)<br/>over the Quoting and<br/>Policy (planned) modules"]
    db[("<b>Northgate database</b><br/><i>[Container: SQLite]</i><br/>Tables per module;<br/>outbox table *")]
    broker[["<b>Message Broker *</b><br/><i>[Container, draft]</i><br/>Integration events"]]
    docService["<b>Document Service *</b><br/><i>[Container, draft]</i><br/>Quote and policy<br/>documents"]
  end

  agent -- "Uses<br/><i>[web browser]</i>" --> webApp
  agent -. "Asks" .-> ai
  ai -. "Calls tools<br/><i>[MCP, Streamable HTTP]</i>" .-> monolith
  webApp -- "Calls<br/><i>[JSON/HTTP]</i>" --> monolith
  monolith -- "Reads and writes;<br/>outbox row in the<br/>same transaction *<br/><i>[EF Core]</i>" --> db
  monolith -. "Outbox relay publishes<br/>integration events" .-> broker
  broker -. "Delivers PolicyIssued,<br/>PolicyEndorsed, ..." .-> docService

  classDef person fill:#08427b,stroke:#052e56,color:#fff
  classDef container fill:#438dd5,stroke:#2e6295,color:#fff
  classDef draft fill:#eeeeee,stroke:#888,stroke-dasharray:6 4,color:#333
  class agent person
  class webApp,monolith,db container
  class ai,broker,docService draft
  style northgate fill:none,stroke:#666,stroke-dasharray:5 5
```

## Notes

- **One deployable, two entry points.** The REST endpoints and the MCP tools both call the
  modules' application layer in the same process. Whether the MCP server runs inside the same
  host or as a second host over the same modules is decided in its own spec.
- **No logic in the hosts.** Hosts translate HTTP or MCP to an application call and back,
  including the error format (Problem Details over REST; the same `code` and `message` over
  MCP).
- **Transactional outbox \*.** A module writes its change and the event describing it in one
  database transaction; a relay publishes outbox rows to the broker afterwards. No event is
  lost and none is sent for a change that rolled back.
- **Document Service \*.** Listens for events and renders documents (quote, policy schedule,
  endorsement). It never writes to module tables.
- **Path to microservices.** A module moves out with its tables and its outbox; the host then
  calls it over HTTP instead of in-process, and its events keep flowing through the broker.
  See [target-components-monolith.md](target-components-monolith.md).
