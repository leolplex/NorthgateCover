# Feature Specification: Traceability of premium movements (NFR1)

**Feature Branch**: `feat/009-traceability` | **Created**: 2026-12-07 | **Status**: Implemented

**Input**: "NFR1 — Traceability, keep it simple". Tests qualify IDs as `009:FR-001`.

## Clarifications

### Session 2026-12-07

- Q: Should the agent give a reason when cancelling a policy? → A: Yes, the agent must type a
  reason of 1–500 characters (`CANCELLATION_REASON_REQUIRED` otherwise).

## The requirement, and where it stands

**NFR1: every premium movement records who did it, when, and why, and past movements cannot be
altered.**

Features 003–005 built most of it. Each movement (issue, endorsement, cancellation) is saved with
the agent's name, the moment it was recorded, and a reason, and the store refuses to change or
delete a saved movement. Policy history (006) shows all of it. What is missing is:

1. **The "why" of a cancellation.** Today every cancellation is recorded with the same text,
   "Policy cancelled", which says what happened but not why. From now on the agent types the
   reason when cancelling, as a reviewer does when declining a quote (008).
2. **Proof across the whole life of a policy.** Each feature tested its own movement. Nothing yet
   proves NFR1 in one place for every kind of movement.
3. **The README says NFR1 "is not started".** It should say what is done, and how it is proven.

This feature closes those three gaps and adds nothing else.

## User Scenarios & Testing

### User Story 1 - Every movement says who, when and why (Priority: P1)

An auditor opens a policy's history and, for each premium movement, sees who recorded it, when,
and why, with no blanks.

**Acceptance Scenarios**:

1. **Given** P-000001 issued by Ana Garcia, endorsed by Ben Ruiz from 200,000.00 to 300,000.00,
   then cancelled by Ana Garcia, **When** its history is opened, **Then** each of the three
   movements shows a name, a date and time, and a reason. None of them is empty.
2. **Given** the same policy, **When** the history is read, **Then** the reasons are, in order:
   "Issued from quote Q-000001", the endorsement's old and new insured values, and the reason
   the agent typed when cancelling, such as "Business closed".

### User Story 2 - The agent says why a policy is cancelled (Priority: P1)

**Acceptance Scenarios**:

1. **Given** an active policy, **When** the agent cancels it with the reason "Business closed",
   **Then** the cancellation movement records "Business closed" and the history shows it.
2. **Given** an active policy, **When** the agent cancels it with no reason, or only spaces,
   **Then** it is refused with "Enter why the policy is cancelled, in 500 characters or fewer."
   (`CANCELLATION_REASON_REQUIRED`) and nothing is recorded.
3. **Given** the Cancel policy page, **When** the agent fills it in, **Then** it asks for the
   reason with the other fields.

### User Story 3 - A recorded movement can never change (Priority: P1)

**Acceptance Scenarios**:

1. **Given** saved movements, **When** anything tries to change or delete one, directly in the
   store, **Then** it is refused and the movement stays as it was.
2. **Given** the application's own code, **When** it is checked, **Then** there is no way in it to
   change or remove a saved movement: a correction is always a new movement.

### Edge Cases

- **EC-001** A movement recorded at 23:59 and one at 00:01 the next day keep their exact moments
  and their business dates (Europe/Madrid), so "when" is never rounded or shifted.
- **EC-002** A name or reason that is too long or empty is refused before anything is recorded,
  so no movement is ever saved without its who and why. A cancellation reason is trimmed, and
  must be 1–500 characters after trimming.
- **EC-003** When a cancellation has several errors (no date, no name, no reason), they are all
  listed together, as for other requests.

## Requirements

- **FR-001** Every premium movement records the agent's name (who), the moment it was recorded
  (when) and a reason (why). None of them can be empty.
- **FR-002** Cancelling a policy needs a reason typed by the agent (1–500 characters after
  trimming), saved as the cancellation movement's reason. Without one it is refused with
  `CANCELLATION_REASON_REQUIRED`. The Cancel policy page asks for it.
- **FR-003** A saved movement is never changed or deleted. The store refuses it, and the
  application has no path that tries.
- **FR-004** Policy history shows who, when and why for every movement. "When" is the business
  date the movement was recorded (Europe/Madrid), given by the server for every movement, with
  the exact instant kept alongside it.
- **FR-005** The README states how NFR1 is met and which tests prove it.
- **FR-006** Every refusal uses the single error format (NFR2), with codes from the error
  catalogue.

## Success Criteria

- **SC-001** For a policy taken through issue, endorsement and cancellation, 100% of its movements
  show a non-empty who, when and why.
- **SC-002** 100% of attempts to change or delete a saved movement are refused, for every kind of
  movement.
- **SC-003** Each requirement here has at least one test that carries its ID.

## Assumptions

- "Who" is the name the agent typed in the header, not a verified identity (003). Sign-in stays out
  of scope.
- NFR1 covers premium movements only. Quotes and quote reviews are already append-only (001, 008)
  but are not premium movements.
- The issue and endorsement reasons the system writes today ("Issued from quote …", the old and new
  insured values) already say why, and stay as they are.
- Movements already saved keep the reason they were recorded with, including "Policy cancelled".
  Nothing is rewritten.
- The 500-character limit counts UTF-16 code units after trimming, as the other text limits do,
  so a character outside the basic range counts as 2. Line breaks are allowed in a reason.
- The README section (FR-005) is checked by review, not by a test.
- This Angular app is the only client of the API, so making `reason` required breaks no one else.
- The cancellation request gains one field, `reason`. A client that does not send it is refused
  with `CANCELLATION_REASON_REQUIRED`, which is the intended change to 005's contract.
