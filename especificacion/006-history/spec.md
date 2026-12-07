# Feature Specification: Policy history (R05)

**Feature Branch**: `feat/006-history` | **Created**: 2026-12-07 | **Status**: Implemented

**Input**: "R05 — History from ENUNCIADO.md, keep it simple". Tests qualify IDs as `006:FR-001`.

## User Scenarios & Testing

### User Story 1 - Open a policy and see its history (Priority: P1)

An agent enters a policy number and sees its versions, its premium movements (type, date,
amount) and the premium currently in force.

**Acceptance Scenarios**:

1. **Given** P-000001 issued (200,000.00, 420.00), endorsed to 300,000.00 and then cancelled,
   **When** the agent opens it, **Then** they see versions 1 and 2 (effective date, insured value,
   annual premium), movements ISSUE +420.00, ENDORSEMENT and CANCELLATION with their dates and
   amounts in the order recorded, status Cancelled and premium in force 0.00.
2. **Given** no policy P-999999, **When** the agent opens it, **Then** they see
   "No policy has this number." (`POLICY_NOT_FOUND`).

### Edge Cases

- **EC-001** The number is trimmed and case is ignored, as for endorsements.

## Requirements

- **FR-001** An agent can open a policy by number and see its versions, movements (type,
  effective date, amount, who, why) and premium in force.
- **FR-002** An unknown number gives `POLICY_NOT_FOUND` in the single error format.
- **FR-003** Opening a policy changes nothing.
- **FR-004** A "Policy history" page from the navigation shows it as a summary (status, with the
  cancellation date when cancelled; premium in force; current insured value; term; net premium
  charged, the sum of the movements) and a timeline of the movements, oldest first, each with its
  version's insured value and annual premium (before → after for an endorsement), who, why and
  the signed amount.

## Success Criteria

- **SC-001** US1-AS1 shows every version and movement with the exact amounts.

## Assumptions

- No search or list (R06); the number is typed. Movements are shown oldest first.
