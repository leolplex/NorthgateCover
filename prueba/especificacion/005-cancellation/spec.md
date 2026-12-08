# Feature Specification: Cancel a policy (R04)

**Feature Branch**: `feat/005-cancellation`

**Created**: 2026-12-07

**Status**: Implemented

**Input**: User description: "R04 — Cancellation from ENUNCIADO.md, minimal"

Kept minimal: one action, one screen, one movement. Tests qualify IDs as `005:FR-001`.

## User Scenarios & Testing

### User Story 1 - Cancel an active policy (Priority: P1)

An agent enters a policy number and an effective date. The policy becomes Cancelled and a
CANCELLATION movement records the refund of the premium in force for the days remaining.

**Independent Test**: Issue P-000001 (Retail shop, 200,000.00, term 2027-01-15 to 2028-01-14,
420.00) and cancel it.

**Acceptance Scenarios** (today 2027-07-15 Europe/Madrid, policy above):

1. Cancel effective 2027-07-15 → status Cancelled, CANCELLATION movement −211.73
   (420.00 × 184 / 365), premium in force 0.00.
2. Cancel effective 2028-01-14 (last day) → movement −1.15 (420.00 × 1 / 365).
3. After an endorsement to 300,000.00 (premium 630.00) on 2027-07-15, cancel effective
   2027-10-01 → movement −630.00 × 106 / 365 = −182.96.
4. The movement records who, when and why ("Policy cancelled").

### User Story 2 - Refusals (Priority: P1)

1. Unknown policy → `POLICY_NOT_FOUND`.
2. Already cancelled → `POLICY_NOT_ACTIVE`.
3. Endorsing a cancelled policy → `POLICY_NOT_ACTIVE` (R03 rule, now reachable).
4. Effective date before today, outside the term, or before the current version's effective
   date → the R03 date codes.
5. Missing date or agent name → `EFFECTIVE_DATE_REQUIRED`, the agent-name codes.

### Edge Cases

- **EC-001** Today and the term use the Europe/Madrid business day.
- **EC-002** A failed cancellation saves nothing; earlier versions and movements never change.

## Requirements

- **FR-001** An agent can cancel an Active policy by number with an effective date and their name.
- **FR-002** The effective date follows the R03 rules: today or later, within the term, not
  before the current version's effective date.
- **FR-003** Refund = −(premium in force × days remaining ÷ days in term), rounded once to
  2 decimals half-to-even, days counted inclusive as in R03.
- **FR-004** Cancelling adds one CANCELLATION movement (type, effective date, amount, who,
  when, why) and the policy's status becomes Cancelled; premium in force becomes 0.00. No new
  version; nothing earlier changes.
- **FR-005** A Cancelled policy cannot be endorsed or cancelled again (`POLICY_NOT_ACTIVE`).
- **FR-006** Refusals use the single error format; the frontend shows the server's message.
- **FR-007** A "Cancel policy" page from the navigation: policy number and effective date;
  shows the cancelled policy with its movements. *Since feature 011 the action lives on the
  policy's case page (reached from the header search or the Cases list), not on a page of its
  own; `/policies/cancel` leads to the Cases list. The rest of this requirement stands.*

## Success Criteria

- **SC-001** US1-AS1..AS3 give the exact amounts to the cent.
- **SC-002** Every refusal returns its code and saves nothing.

## Assumptions

- No cancellation reason is captured beyond "Policy cancelled".
- The policy number is typed; no search (R06).
- Two concurrent changes of one policy: the second is refused (`POLICY_CHANGED_CONCURRENTLY`).
