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
| 3 | [API components](c4-components-api.md) | Endpoints, error handling, persistence, and the pure domain |
| — | [Create a quote](c4-dynamic-create-quote.md) | One `POST /api/quotes`, step by step |

There is no deployment diagram: R01 defines no production hosting yet.

Update a diagram in the same change that moves the thing it draws. The diagrams are generated
with the `c4-architecture` skill (`.claude/skills/c4-architecture/`).
