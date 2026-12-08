# Feature Specification: Endorse a policy (R03)

**Feature Branch**: `feat/004-endorsement`

**Created**: 2026-12-06

**Status**: Implemented

**Input**: User description: "let's make R03 — Endorsement from ENUNCIADO.md, minimal"

Kept minimal on purpose: one change (the insured value), one screen, one movement. IDs here
are bare; tests qualify them as `004:FR-001`. Cross-feature IDs are written `003:FR-009`.

## User Scenarios & Testing

### User Story 1 - Change the insured value of an active policy (Priority: P1)

An agent enters a policy number, a new insured value and an effective date. The system
rates the new value, records a new policy version and one premium movement for the
additional or return premium of the rest of the term, and shows the result.

**Independent Test**: Issue P-000001 (Retail shop, 200,000.00, term 2027-01-15 to
2028-01-14, 420.00), endorse it, check the version, the movement and the premium in force.

**Acceptance Scenarios** (today 2027-07-15 Europe/Madrid, policy above):

1. **Given** the policy, **When** the agent endorses to 300,000.00 effective 2027-07-15,
   **Then** version 2 has 300,000.00 and annual premium 630.00, the premium in force is
   630.00, and an ENDORSEMENT movement of +105.86 is recorded (210.00 × 184 / 365).
2. **Given** the policy, **When** the agent endorses to 100,000.00 effective 2027-07-15,
   **Then** the annual premium is 210.00 and the movement is −105.86 (a return premium).
3. **Given** the policy, **When** the effective date is 2028-01-14 (last day of the term),
   **Then** the movement is +0.58 for an increase to 300,000.00 (210.00 × 1 / 365).
4. **Given** an endorsement, **Then** its movement records who (the agent's name), when and
   why ("Insured value changed from 200,000.00 to 300,000.00"), as 003 does for issue.

### User Story 2 - Refuse an endorsement that breaks a rule (Priority: P1)

**Acceptance Scenarios**:

1. Unknown policy number → `POLICY_NOT_FOUND`, nothing saved.
2. Effective date before today or after the term end → `ENDORSEMENT_DATE_OUT_OF_TERM`.
3. Effective date before the current version's effective date → `ENDORSEMENT_DATE_BEFORE_CURRENT_VERSION`.
4. Insured value outside 10,000.00–2,000,000.00 or with more than 2 decimals → the R01
   insured-value codes and messages.
5. Insured value equal to the current one → `ENDORSEMENT_NO_CHANGE`.
6. Policy not Active → `POLICY_NOT_ACTIVE` (ready for R04 cancellation).
7. Missing or invalid agent name → the 003 agent-name codes.

### Edge Cases

- **EC-001** Today and the term use the Europe/Madrid business day.
- **EC-002** A second endorsement prorates from the premium in force (the latest version),
  not from the issue premium.
- **EC-003** The minimum premium (150.00) and the large-value loading apply to the new value
  exactly as in R01.
- **EC-004** A failed endorsement saves nothing; earlier versions and movements never change.

## Requirements

### Functional Requirements

- **FR-001** An agent can endorse an Active policy by policy number with a new insured value,
  an effective date and their name.
- **FR-002** The effective date is today or later, within the term (start to term end
  inclusive), and not before the current version's effective date.
- **FR-003** The new annual premium is calculated with the R01 rating rules for the policy's
  business type.
- **FR-004** Movement amount = (new annual premium − premium in force) × days remaining ÷ days
  in term, rounded once to 2 decimals half-to-even. Days remaining = effective date to term
  end inclusive; days in term = start to term end inclusive (365 or 366).
- **FR-005** The endorsement adds version N+1 (effective date, insured value, breakdown) and
  one ENDORSEMENT movement with type, effective date, amount, who, when and why. The premium
  in force becomes the new annual premium. Nothing earlier is changed (append-only).
- **FR-006** Refusals use the single Problem Details format with the codes in User Story 2;
  the frontend shows the server's message.
- **FR-007** The frontend has an "Endorse policy" page reached from the navigation: policy
  number, new insured value, effective date; it shows the new version, the movement and the
  premium in force. *Since feature 011 the action lives on the policy's case page (reached from
  the header search or the Cases list), not on a page of its own; `/policies/endorse` leads to
  the Cases list. The rest of this requirement stands.*

### Key Entities

- **Policy version**: number, effective date, insured value, premium breakdown (from 003).
- **Premium movement**: type ISSUE or ENDORSEMENT, effective date, signed amount, who, when, why.

## Success Criteria

- **SC-001** Acceptance scenarios US1-AS1..AS3 give the exact amounts to the cent.
- **SC-002** Every refusal in User Story 2 returns its code and saves nothing.
- **SC-003** An agent can endorse a policy from the page in under 1 minute.

## Assumptions

- Only the insured value changes; business type, name and term do not.
- The policy number is typed; there is no policy search or history yet (R05, R06).
- A same-day second endorsement is allowed if its effective date is not before the current one.
- Concurrent endorsements of one policy: the second is refused or re-rated from the new
  version; no lost update (one version number per policy).
