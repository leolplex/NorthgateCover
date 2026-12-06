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
| frameworks | `Microsoft.AspNetCore.*`, `Microsoft.EntityFrameworkCore.*`, `Microsoft.Extensions.Hosting.*`, `ModelContextProtocol.*` |

Rules apply to production assemblies only. Test projects may use any type (spec EC-005).

## Rules

| Rule | Passes when | Failure message starts with |
|---|---|---|
| **AR-1 contract-only access** | no type outside module *M* depends on *M*'s application, domain or infrastructure, except *M*'s registration entry point | `AR-1 contract-only access:` |
| **AR-2 pure domain** | no type in building blocks or any *M* domain depends on a framework type | `AR-2 pure domain:` |
| **AR-3 table ownership** | every table name is mapped by exactly one module's `DbContext`, and every entity a context maps belongs to that context's module | `AR-3 table ownership:` |
| **AR-4 host without logic** | no host type depends on any domain or application type, or on a rule-bearing building block (`PremiumCalculator`, `RateTable`, `BusinessCalendar`); contracts, the value types they expose (`BusinessType`, `PremiumBreakdown`), registration entry points and framework types are allowed | `AR-4 host without logic:` |
| **AR-5 module independence** | no type in *M* depends on another module *N*'s types except *N*'s contracts | `AR-5 module independence:` |

Each message continues with the offending type and the type it depends on (or the table and its
contexts), one per line.

## Self-tests (spec FR-009)

Each rule has a test that applies it to fixture types written to break it and asserts the rule
reports exactly those fixtures with the message prefix above. A rule whose self-test passes
against a correct fixture set, but fails to flag a broken one, is itself a failing test.

| Rule | Deliberate violation in the fixture set | Spec scenario |
|---|---|---|
| AR-1 | a "host" fixture that calls a Quoting domain type | US3-AS2 |
| AR-2 | a "domain" fixture that uses an EF Core type | US3-AS3 |
| AR-3 | two fixture contexts that both map a table named `Quotes` | US3-AS4 |
| AR-4 | a "host" fixture that calls `PremiumCalculator` | US3-AS5 |
| AR-5 | a fixture module whose domain uses a Quoting domain type | (FR-008 AR-5) |
