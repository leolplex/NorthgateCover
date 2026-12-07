# Data Model: Modular Monolith Restructure

No entity, field, rule or table changes in this feature. This file records **who owns what**
after the restructure and the facts that must stay identical.

## Ownership

| Item | Owner | Where |
|---|---|---|
| `Quote` aggregate and invariants | Quoting module, domain | `Northgate.Quoting.Domain` |
| Quote validation rules (`QuoteRequestValidator`) | Quoting module, domain | `Northgate.Quoting.Domain` |
| Error codes and messages (`QuoteErrorCode`, `QuoteError`) | Quoting module, contracts | `Northgate.Quoting.Contracts` |
| `Quotes` table, its migration and update-blocking trigger | Quoting module, infrastructure | `Northgate.Quoting.Infrastructure` |
| Business calendar (now, today, start-date window, term end, valid-until) | building blocks | `Northgate.BuildingBlocks` |
| Rating rules (`BusinessType`, `RateTable`, `PremiumCalculator`, `PremiumBreakdown`) | building blocks | `Northgate.BuildingBlocks` |
| Money helpers (2-decimal form, cents conversion) | building blocks | `Northgate.BuildingBlocks` |
| HTTP shapes (`*Dto`), Problem Details envelope, host error codes | host | `Northgate.Api` |

## Quote (unchanged)

Fields, types, invariants and validation are exactly those of
`especificacion/001-quote/data-model.md`. The reference (`Q-000001`) and the breakdown remain
derived, never stored.

## Database (unchanged)

One SQLite file, connection string `Northgate`.

| Table | Owner | Notes |
|---|---|---|
| `Quotes` | Quoting | columns, types and `Quotes_NoUpdate` trigger as R01; amounts INTEGER cents |
| `__EFMigrationsHistory` | Quoting | keeps row `20261205212006_InitialQuotes`; later modules use `__EFMigrationsHistory_<Module>` (research M-05) |

The exact schema SQL is pinned in `tests/scenarios/r01-quotes-schema.sql` before any code moves
(research M-08). A database created by R01 must compare equal to it after the restructure.

## Ownership rules (constitution Principle IX)

- A table is mapped by exactly one module's context (AR-3).
- A module's history table is its own; Quoting's is the default one for compatibility.
- No query joins tables of two modules; another module reads quotes only through
  `IQuotingModule` (none does in this feature).

## State transitions

None. A quote is created once and never changes (R01 FR-012).
