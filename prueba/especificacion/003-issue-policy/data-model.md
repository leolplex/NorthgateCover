# Data Model: Issue a Policy (R02)

The Policy module owns three new tables in the existing SQLite database, through
`PolicyDbContext` and its own migration history (`__EFMigrationsHistory_Policy`, research P-05).
`Quotes` is unchanged and still owned by Quoting. No query joins the two modules' tables.

Conventions, as in R01:
- Money is INTEGER cents, read back with exactly 2 decimals.
- Business dates are `yyyy-MM-dd` text. Instants are ISO-8601 text in UTC.
- Business types are stored as their codes (`OFFICE`, …).

## Tables

### Policies

One row per issued policy. Append-only: triggers reject UPDATE and DELETE.

| Column | Type | Rule | Spec |
|---|---|---|---|
| `Id` | INTEGER PK, auto | Policy number `P-{Id:000000}`, derived, not stored | FR-007 |
| `QuoteReference` | TEXT, NOT NULL, **UNIQUE** | Canonical quote reference (`Q-000001`), by value: no cross-module foreign key | FR-004, FR-006 |
| `BusinessName` | TEXT(200), NOT NULL | Copied from the quote | FR-006 |
| `BusinessType` | TEXT, NOT NULL | Copied from the quote | FR-006 |
| `StartDate` | TEXT, NOT NULL | Copied; never before the issue date | FR-006, FR-018 |
| `TermEndDate` | TEXT, NOT NULL | Copied (leap-day rule kept, EC-005) | FR-006 |
| `IssuedAt` | TEXT, NOT NULL | The request's single clock reading | FR-009 |
| `IssuedOn` | TEXT, NOT NULL | Business date of `IssuedAt` | FR-002 |

### PolicyVersions

The cover from a date. Version 1 is created at issue; R03 adds more. Append-only.

| Column | Type | Rule | Spec |
|---|---|---|---|
| `Id` | INTEGER PK, auto | | |
| `PolicyId` | INTEGER, NOT NULL, FK → `Policies.Id` | | FR-008 |
| `Number` | INTEGER, NOT NULL | 1 at issue; UNIQUE (`PolicyId`, `Number`) | FR-008 |
| `EffectiveDate` | TEXT, NOT NULL | Version 1: the policy start date | FR-008 |
| `InsuredValue` | INTEGER cents, NOT NULL | Copied from the quote | FR-006 |
| `BasePremium`, `LargeValueLoading`, `MinimumAdjustment`, `AnnualPremium` | INTEGER cents, NOT NULL | Copied breakdown. The lines add up to `AnnualPremium` | FR-006, SC-001 |

### PremiumMovements

Every premium change. Issue adds the first one; R03 and R04 add more. Append-only (NFR1,
Principle IV).

| Column | Type | Rule | Spec |
|---|---|---|---|
| `Id` | INTEGER PK, auto | | |
| `PolicyId` | INTEGER, NOT NULL, FK → `Policies.Id` | | FR-009 |
| `VersionNumber` | INTEGER, NOT NULL | The version the movement creates or applies to (1 at issue) | FR-009 |
| `Type` | TEXT, NOT NULL | `ISSUE` in this feature; `ENDORSEMENT` and `CANCELLATION` later | FR-009 |
| `EffectiveDate` | TEXT, NOT NULL | Issue: the policy start date | FR-009 |
| `Amount` | INTEGER cents, NOT NULL | Issue: the annual premium. Signed, so later refunds are negative | FR-009 |
| `RecordedBy` | TEXT(100), NOT NULL | The agent's trimmed name | FR-010, EC-011 |
| `RecordedAt` | TEXT, NOT NULL | Same instant as `Policies.IssuedAt` | FR-009 |
| `Reason` | TEXT, NOT NULL | `Issued from quote Q-000001` | FR-011 |

## Database rules (first Policy migration)

- `CREATE UNIQUE INDEX IX_Policies_QuoteReference ON Policies(QuoteReference)`: at most one
  policy per quote, also under concurrent requests (research P-04).
- `CREATE UNIQUE INDEX IX_PolicyVersions_PolicyId_Number ON PolicyVersions(PolicyId, Number)`.
- For each of the three tables, `BEFORE UPDATE` and `BEFORE DELETE` triggers that
  `RAISE(ABORT, '<Table> are append-only')` (FR-012).
- A policy, its version 1 and its issue movement are inserted in one transaction (FR-013).

## Domain (Policy.Domain, pure)

```text
IssuableQuote            value copied from Quoting's CreatedQuote by the application layer:
                         reference, business name and type, insured value, start date,
                         term end date, breakdown, validUntil
Policy                   Issue(IssuableQuote, agentName, now, calendar) → Policy | issue errors
  ├── Versions[1]        PolicyVersion(number 1, effective start date, insured value, breakdown)
  ├── Movements[1]       PremiumMovement(ISSUE, start date, annual premium, who, now, reason)
  ├── Number             P-000001 once saved
  ├── Status             derived: ACTIVE (R04/R06 add CANCELLED, EXPIRED)
  └── PremiumInForce     annual premium of the latest version
```

`Policy.Issue` checks, in this order, and returns every field error plus the first quote error:
the agent's name (1–100 after trimming), expiry (`today > validUntil`), then the start date
(`startDate < today`). "Not found" and "already issued" are checked before it, by the use case
(research P-07). The domain also asserts that the version's breakdown adds up and that its
annual premium equals the movement amount.

## Quote status (derived, for the lookup)

| Condition, in order | Status | `blockedBy` |
|---|---|---|
| a policy exists for the reference | `ISSUED` (+ policy number) | `QUOTE_ALREADY_ISSUED` |
| today > `validUntil` | `EXPIRED` | `QUOTE_EXPIRED` |
| `startDate` < today | `VALID` | `QUOTE_START_DATE_PASSED` |
| otherwise | `VALID` | null |

The quote row itself never changes (FR-017, EC-008).
