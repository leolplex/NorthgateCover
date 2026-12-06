# Contract: Quoting module (in-process)

The only way code outside the Quoting module uses it (constitution Principle IX, AR-1). Declared
in `Northgate.Quoting.Contracts`. When the module moves to its own service, this interface gets an
HTTP-client implementation and its callers do not change.

The **REST contract does not change**: `especificacion/001-quote/contracts/openapi.yaml` and
`especificacion/001-quote/contracts/error-codes.md` remain the source of truth for HTTP. This
file describes the in-process contract the host calls to serve them.

## `IQuotingModule`

| Operation | Input | Output | Serves |
|---|---|---|---|
| `GetQuoteOptions()` | none | `QuoteOptions` | `GET /api/quote-options` |
| `CreateQuoteAsync(CreateQuote, CancellationToken)` | `CreateQuote` | `CreateQuoteResult` | `POST /api/quotes` |

Both read the business clock **once** per call (R01 FR-006, EC-008; this spec EC-001).

## Records

All immutable. Amounts are `decimal` with exactly 2 decimals; dates are `DateOnly`.

**`QuoteOptions`**: `Today`, `StartDateMin`, `StartDateMax`, `InsuredValueMin`,
`InsuredValueMax`, `BusinessNameMaxLength`, `BusinessTypes` (list of `BusinessTypeOption`:
`Code` as `BusinessType`, `Name`, `RatePerThousand`), `Rating` (`RatingParameters`:
`LargeValueThreshold`, `LargeValueLoadingPercent`, `MinimumPremium`).

**`CreateQuote`**: `BusinessName?`, `BusinessType?` (code text), `InsuredValue?`, `StartDate?`
(`yyyy-MM-dd` text). Every field may be missing; missing and malformed values are reported as
coded errors, not exceptions (R01 research R-10).

**`CreateQuoteResult`**: exactly one of
- `Quote` (`CreatedQuote`: `Reference`, `BusinessName`, `BusinessType`, `InsuredValue`,
  `StartDate`, `TermEndDate`, `Breakdown` (`BasePremium`, `LargeValueLoading`,
  `MinimumAdjustment`, `AnnualPremium`), `CreatedOn`, `ValidUntil`), or
- `Errors`: every violated rule, at most one per field, in `error-codes.md` order; each a
  `QuoteError(Code, Field, Message)`.

## Error codes

`QuoteErrorCode` holds the nine quote codes and message templates of `error-codes.md`, unchanged.
Host-level codes (`REQUEST_MALFORMED`, `NOT_FOUND`, `METHOD_NOT_ALLOWED`, `INTERNAL_ERROR`) are
not part of this contract; they belong to the host.

## Registration

`QuotingModuleRegistration` (in `Northgate.Quoting.Infrastructure`) is the single type a host may
use besides Contracts:

| Method | Does |
|---|---|
| `AddQuotingModule(IServiceCollection, IConfiguration)` | registers `IQuotingModule`, the business calendar (section `BusinessCalendar`), the validator and `QuotingDbContext` on connection string `Northgate` |
| `MigrateQuotingDatabase(IServiceProvider)` | applies Quoting's migrations at startup |

The host registers `TimeProvider` (system clock, or the Development fixed clock) before calling
`AddQuotingModule`.
