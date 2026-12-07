# Architecture — Northgate Cover

C4 model diagrams in Mermaid; GitHub renders them in place. Each level zooms into one box of
the level above. They describe R01 (`especificacion/001-quote/`) as built.

They are drawn as Mermaid `flowchart` (levels 1–3) and `sequenceDiagram` (the request flow),
styled with the C4 colours and labels. Mermaid's own `C4Context`/`C4Container` syntax is not
used: its layout is experimental and draws labels on top of boxes and each other.

| Level | Diagram | Shows |
|---|---|---|
| 1 | [System context](c4-context.md) | The agent, the customer, and Northgate Cover |
| 2 | [Containers](c4-containers.md) | Angular app → Quote API → SQLite |
| 3 | [API components](c4-components-api.md) | Endpoints, error handling, the Quoting and Policy modules, persistence, and the pure domains |
| — | [Create a quote](c4-dynamic-create-quote.md) | One `POST /api/quotes`, step by step |
| — | [Issue a policy](c4-dynamic-issue-policy.md) | One `POST /api/policies`, step by step, including the concurrent race |

There is no deployment diagram: R01 defines no production hosting yet.

## Target: modular monolith

Where the system is heading: a modular monolith with two modules, **Quoting** and **Policy**
(issue, endorsement, cancellation), each a vertical slice that can later become its own
service. **Built** is solid, **planned** is light with a dashed border, and **draft \*** is grey
with dashed borders and arrows: a direction only, with no spec or code yet.

| Level | Diagram | Shows |
|---|---|---|
| 1 | [Target context](target-context.md) | The agent, the AI Assistant \* through MCP, and Northgate Cover |
| 2 | [Target containers](target-containers.md) | Web app, one host (REST + MCP), database, Message Broker \*, Document Service \* |
| 3 | [Inside the host](target-components-monolith.md) | Hosts → Quoting and Policy modules → building blocks; outbox relay \* |
| — | [Issue a policy](target-dynamic-issue-policy.md) | R02 with a transactional outbox \* feeding the Document Service \* |

Update a diagram in the same change that moves the thing it draws. The diagrams are generated
with the `c4-architecture` skill (`.claude/skills/c4-architecture/`, at the git root).
