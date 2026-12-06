# Data Model: Quote (R01)

Design for [spec.md](spec.md); decisions in [research.md](research.md).

## BusinessType (value, not stored as its own table)

| Value | Display name | Rate per 1,000 |
|-------|--------------|---------------:|
| `OFFICE` | Office | 1.20 |
| `RETAIL_SHOP` | Retail shop | 2.10 |
| `RESTAURANT` | Restaurant | 3.40 |
| `WORKSHOP` | Workshop | 4.50 |

The rate table lives in one place in the domain (`RateTable`) and is exposed read-only through
`GET /api/quote-options`. Rates are fixed for R01 (spec Assumptions).

## Quote (aggregate, immutable after creation)

| Field | Type (domain) | Stored as | Rules | Spec |
|-------|---------------|-----------|-------|------|
| `Id` | int | INTEGER PK, autoincrement | identity | — |
| `Reference` | string | not stored; derived as `Q-{Id:D6}` | unique by construction; exists only once the quote is saved and has an `Id` | FR-008 |
| `BusinessName` | string | TEXT NOT NULL | trimmed; 1–200 characters | FR-007, EC-010 |
| `BusinessType` | BusinessType | TEXT NOT NULL (enum name) | one of the 4 values | FR-004, EC-011 |
| `InsuredValue` | decimal | INTEGER cents NOT NULL | 10,000.00–2,000,000.00 inclusive; ≤ 2 decimals | FR-005, EC-001–003 |
| `StartDate` | DateOnly | TEXT `yyyy-MM-dd` NOT NULL | today ≤ start ≤ today + 60 at creation | FR-006, EC-007 |
| `TermEndDate` | DateOnly | TEXT NOT NULL | `StartDate.AddYears(1).AddDays(-1)` | FR-010, EC-012, EC-013 |
| `BasePremium` | decimal | INTEGER cents NOT NULL | breakdown line, see research R-04 | FR-003 |
| `LargeValueLoading` | decimal | INTEGER cents NOT NULL | 0 when insured value ≤ 500,000.00 | FR-003, EC-004 |
| `MinimumAdjustment` | decimal | INTEGER cents NOT NULL | 0 unless the minimum applied | FR-003, EC-005 |
| `AnnualPremium` | decimal | INTEGER cents NOT NULL | Rating Rules, rounded once with ToEven | FR-002, RC-01–11 |
| `CreatedAt` | DateTimeOffset | TEXT ISO-8601 UTC NOT NULL | instant from `TimeProvider` | FR-009 |
| `CreatedOn` | DateOnly | TEXT NOT NULL | business date of `CreatedAt` in the business zone | FR-009, EC-008 |
| `ValidUntil` | DateOnly | TEXT NOT NULL | `CreatedOn.AddDays(30)` | FR-009, EC-009 |

**Creation**: `Quote.Create(businessName, businessType, insuredValue, startDate, BusinessCalendar)`
takes the already validated values. The calendar supplies the current instant, "today",
`TermEndDate` and `ValidUntil`, so the clock is passed in exactly once. `Id`, and with it
`Reference`, are assigned when the quote is saved.

**Invariants** (asserted on construction; the type exposes no setters):

- `BasePremium + LargeValueLoading + MinimumAdjustment = AnnualPremium`
- `AnnualPremium ≥ 150.00`
- `LargeValueLoading > 0` exactly when `InsuredValue > 500,000.00`
- `MinimumAdjustment > 0` exactly when the rounded pre-minimum premium is below 150.00

**Derived, not stored**: `Status(today) = today ≤ ValidUntil ? Valid : Expired`. It is used by
R02, not exposed in R01.

**Immutability (FR-012, EC-014)**: the domain type has no mutators, no API endpoint updates or
deletes quotes, and the database rejects updates:

```sql
CREATE TRIGGER Quotes_NoUpdate BEFORE UPDATE ON Quotes
BEGIN SELECT RAISE(ABORT, 'Quotes are immutable'); END;
```

**Relationships**: none in R01. R02 adds a policy that references at most one quote.

## Lifecycle

```text
(request) --validate--> rejected (400, nothing saved)
          \--valid----> Saved [Valid] --(today > ValidUntil)--> [Expired]   (derived, R02 reads it)
```

A quote is never edited or deleted. A new price means a new quote.

## Calculation (domain `PremiumCalculator`)

```text
exactBase    = InsuredValue / 1000 × rate(BusinessType)
exactLoaded  = InsuredValue > 500,000.00 ? exactBase × 1.10 : exactBase
roundedPre   = round2_even(exactLoaded)
annual       = max(roundedPre, 150.00)
base line    = round2_even(exactBase)
loading line = roundedPre − base line
minimum line = annual − roundedPre
```

The calculation is verified against `tests/scenarios/rating-reference-cases.json` (RC-01 to
RC-11).
