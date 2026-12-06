# Contract: Architecture rules

The rules of spec FR-008, as the architecture tests check them (research M-06). Each rule has a
stable name that appears in every failure message, so a failing check says which boundary was
crossed.

## Scope

| Name | Types |
|---|---|
| host | `Northgate.Api.*` |
| building blocks | `Northgate.BuildingBlocks.*` |
| module *M* | `Northgate.M.*` (today *M* = `Quoting`) |
| *M* contracts / application / domain / infrastructure | `Northgate.M.Contracts.*` / `.Application.*` / `.Domain.*` / `.Infrastructure.*` |
| registration entry point of *M* | `Northgate.M.Infrastructure.MModuleRegistration` |
| frameworks | `Microsoft.AspNetCore.*`, `Microsoft.EntityFrameworkCore.*`, `Microsoft.Extensions.Hosting.*`, `ModelContextProtocol.*`, and the BCL's `System.Data.*`, `System.Net.Http.*`, `System.Text.Json.*` |
| contract value types | the building-block types the contracts expose: `BusinessType`, `PremiumBreakdown` |

Rules apply to production assemblies only: one per project under `src/backend`, found on disk,
so a new module is in scope as soon as its projects exist. A project the rules cannot place
fails a test. Test projects may use any type (spec EC-005).

## Rules

| Rule | Passes when | Failure message starts with |
|---|---|---|
| **AR-1 contract-only access** | no type outside module *M* depends on *M*'s application, domain or infrastructure, except *M*'s registration entry point | `AR-1 contract-only access:` |
| **AR-2 pure domain** | no type in building blocks or any *M* domain depends on a framework type | `AR-2 pure domain:` |
| **AR-3 table ownership** | every table name is mapped by exactly one module's `DbContext`, every entity a context maps belongs to that context's module, and no `DbContext` lives outside a module's infrastructure | `AR-3 table ownership:` |
| **AR-4 host without logic** | no host type depends on any domain or application type, or on any building block other than the contract value types; contracts, registration entry points and framework types are allowed. Building blocks and module domains and applications expose no public `const` (a `const` is copied into callers, out of the rules' sight). Inline business rules in the host are left to review (spec SC-005) | `AR-4 host without logic:` |
| **AR-5 module independence** | no type in *M* depends on another module *N*'s types except *N*'s contracts | `AR-5 module independence:` |

Each message continues with the offending type and the type it depends on (or the table and its
contexts, a misplaced context, or a public `const`), one per line. The tests look each rule up by
this name in one table that pairs names with checks.

## Self-tests (spec FR-009)

Each rule has a test that applies it to fixture types written to break it and asserts the rule
reports exactly those fixtures with the message prefix above. A rule whose self-test passes
against a correct fixture set, but fails to flag a broken one, is itself a failing test.

| Rule | Deliberate violation in the fixture set | Spec scenario |
|---|---|---|
| AR-1 | "host" fixtures that use a Quoting domain, application or persistence type (one only as a generic argument), and a Policy fixture that uses a Quoting domain type | US3-AS2 |
| AR-2 | "domain" and "building block" fixtures that use EF Core, ASP.NET Core, ADO.NET, `HttpClient` and System.Text.Json | US3-AS3 |
| AR-3 | two fixture contexts that both map a table named `Quotes`, one also mapping the other module's entity, and a host fixture context | US3-AS4 |
| AR-4 | "host" fixtures that call `PremiumCalculator`, a use case, a domain type, a calendar limit and an unexposed building block, and a building block with a public `const` | US3-AS5 |
| AR-5 | a fixture module whose domain uses a Quoting domain type | (FR-008 AR-5) |
