# Implementation Plan: Traceability of premium movements (NFR1)

**Branch**: `feat/009-traceability` | **Spec**: [spec.md](spec.md) | **Contracts**:
[openapi.yaml](contracts/openapi.yaml), [error-codes.md](contracts/error-codes.md) |
**Research**: [research.md](research.md) | **Quickstart**: [quickstart.md](quickstart.md)

## What already meets NFR1 (no change)

- `PremiumMovement` (Policy domain) holds `RecordedBy`, `RecordedAt` and `Reason`, all required,
  with private setters. `Policy` adds movements and never edits or removes them.
- `PremiumMovements` has `_NoUpdate` and `_NoDelete` triggers (migration `InitialPolicies`), proven
  by `AppendOnlyTests`.
- Policy history (006) returns and shows `recordedBy`, `recordedAt` and `reason` for every movement.

## Policy module: the cancellation reason (FR-002)

- **Contracts**: `CancelPolicy` gains `Reason`. `PolicyErrorCode` gains
  `CANCELLATION_REASON_REQUIRED` (field `reason`, 400) with its message.
- **Domain**: `Policy.Cancel(effectiveDate, agentName, reason, now, calendar)` records `reason` as
  the movement's reason instead of "Policy cancelled". A rule in `EndorseRules` (next to the other
  change rules) trims the reason and checks it is 1–500 characters (`ReasonMaxLength = 500`, a
  static property, as AR-4 forbids public consts).
- **Application**: `CancelPolicyAsync` adds the reason error to the field errors before
  `ChangeAsync`, so date, name and reason errors are listed together (EC-003). The order after
  that is unchanged: not found, then the change rules, then the save.
- **Storage**: no schema change; `PremiumMovements.Reason` is already a required TEXT column.
  Saved movements keep "Policy cancelled".

## API (host maps only)

`CancelPolicyRequestDto` gains `reason`. The endpoint passes it on; refusals go through
`ProblemResults` as today. The golden OpenAPI is re-recorded (one added property). 005's contract
shape test accepts the property 009 adds, as 001's did for 008 (`added`).

## Frontend

The Cancel policy page gains a required "Reason" textarea (`name="reason"`), sent with the
request. The server's message shows on the field. `api-models` `CancelPolicyRequest` gains
`reason`. History already shows each movement's reason.

## Proof of NFR1 (FR-001, FR-003, FR-004, SC-001..SC-003)

- **API test** `TraceabilityTests`: P-000001 issued by Ana Garcia, endorsed by Ben Ruiz, cancelled
  by Ana Garcia with "Business closed". The history has three movements, each with a non-empty
  `recordedBy`, `recordedAt` and `reason`, with the expected values and in order (US1, SC-001).
  It also checks that UPDATE and DELETE are refused for each movement type, and that the rows are
  unchanged afterwards (US3-AS1, SC-002). EC-001 checks a 23:59/00:01 pair keeps its exact
  instants.
- **Architecture test**: `PremiumMovement` has no public setter and no public method other than
  its getters, and `IPolicyStore` has no update or delete method for movements (US3-AS2).
- **README**: an NFR1 section on how it is met and which tests prove it. The "NFR1 is not
  started" line goes (FR-005).

## Constitution Check

- Spec first, with the clarification recorded.
- Tests come from the `009:` IDs.
- The new code goes into the error catalogue before it is implemented.
- Movements stay append-only (IV).
- "Today" comes only from `BusinessCalendar`.
- Policy owns the change; no module boundary moves (IX).
- No new table, so the R01 upgrade and schema tests are unaffected.

**Pass.** The research covers only the contract change and the shape of the architecture check.
