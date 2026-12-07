# Target system context — Northgate Cover

Where the system is heading. **Built** is R01 today; **planned** is specified work to come;
**draft \*** is a direction only, with no specification or implementation yet.

```mermaid
flowchart LR
  customer["<b>Customer</b><br/><i>[Person, external]</i><br/>Small business asking<br/>for cover"]
  agent["<b>Agent</b><br/><i>[Person]</i><br/>Northgate employee who<br/>quotes and manages policies"]
  ai["<b>AI Assistant *</b><br/><i>[Software system, external, draft]</i><br/>Chat assistant the agent<br/>asks in plain language"]
  northgate["<b>Northgate Cover</b><br/><i>[Software system]</i><br/>Quotes, issues, endorses and<br/>cancels small-business policies"]

  customer -- "Asks for a price or a change<br/><i>[phone, email, in person]</i>" --> agent
  agent -- "Quotes and manages policies<br/><i>[web browser]</i>" --> northgate
  agent -. "Asks in plain language" .-> ai
  ai -. "Calls tools<br/><i>[MCP]</i>" .-> northgate

  classDef person fill:#08427b,stroke:#052e56,color:#fff
  classDef external fill:#686868,stroke:#4d4d4d,color:#fff
  classDef system fill:#1168bd,stroke:#0b4884,color:#fff
  classDef draft fill:#eeeeee,stroke:#888,stroke-dasharray:6 4,color:#333
  class agent person
  class customer external
  class northgate system
  class ai draft
```

## Notes

- **The AI Assistant is outside the system.** It is any MCP client (for example Claude) that the
  agent uses. Northgate Cover exposes tools to it through its MCP server and holds no AI logic
  of its own.
- **Same rules on both paths.** A quote made through the assistant goes through exactly the same
  application code, rules and error codes as one made in the web app.
- **The rest of Northgate Cover** (issue, endorsement, cancellation, history, search, review)
  follows `ENUNCIADO.md` R02–R07; see [target-containers.md](target-containers.md).
