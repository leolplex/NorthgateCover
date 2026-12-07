# Feature Specification: Review of quotes (R07)

**Feature Branch**: `feat/008-quote-review` | **Created**: 2026-12-07 | **Status**: Implemented

**Input**: "R07 — Review of quotes, keep it simple". Tests qualify IDs as `008:FR-001`.

## The rule

**A quote needs review when its insured value is 1,000,000.00 or more.** Why: the premium is a
flat rate per thousand, so large values carry the largest single loss the book can take, while the
rate table was set for small businesses. One person checking those few quotes caps that exposure
without slowing the common case (most quotes are well under it).

The threshold is a setting, `Review:InsuredValueThreshold` (default 1000000.00), read when the
application starts. To change the rule, change the setting (configuration file or environment
variable) and restart; no code change. The rule is evaluated when a quote is created and saved
with it, so a change applies to quotes created afterwards; existing quotes keep their decision.

## User Scenarios & Testing

### User Story 1 - See that a quote needs review, and why (Priority: P1)

**Acceptance Scenarios**:

1. **Given** the threshold 1,000,000.00, **When** an agent prices a quote for 1,200,000.00,
   **Then** the quote says "Needs review: the insured value 1,200,000.00 is 1,000,000.00 or
   more." and the New quote form shows the rule before submitting.
2. **Given** a quote for 999,999.99, **When** it is priced, **Then** it does not need review.

### User Story 2 - Review, then issue (Priority: P1)

**Acceptance Scenarios**:

1. **Given** a valid quote that needs review and has none, **When** an agent tries to issue it,
   **Then** it is refused with "Quote Q-000001 needs review before a policy can be issued."
   (`QUOTE_REVIEW_REQUIRED`).
2. **Given** that quote, **When** a reviewer approves it with their name, **Then** Find quote shows
   "Approved by Ana Garcia on 05 Dec 2026" and the policy can be issued.
3. **Given** that quote, **When** a reviewer declines it with their name and a reason, **Then** it
   shows "Declined by Ana Garcia: <reason>" and issuing is refused with `QUOTE_REVIEW_DECLINED`.
4. **Given** a quote that is already reviewed, or does not need review, **When** someone reviews
   it, **Then** it is refused (`QUOTE_ALREADY_REVIEWED`, `QUOTE_REVIEW_NOT_NEEDED`).

### Edge Cases

- **EC-001** Two reviews at the same time: the first is kept, the second gets
  `QUOTE_ALREADY_REVIEWED`.
- **EC-002** An expired quote cannot be reviewed (`QUOTE_EXPIRED`), as it cannot be issued.
- **EC-003** A decline needs a reason (1–500 characters, `REVIEW_REASON_REQUIRED`); the
  reviewer's name follows the agent-name rules (003).

## Requirements

- **FR-001** A quote needs review when its insured value is at or above the configured threshold,
  decided and saved when the quote is created.
- **FR-002** The quote, the New quote form and Find quote show whether a quote needs review and
  why; the form shows the current threshold.
- **FR-003** A reviewer can approve, or decline with a reason, a valid quote that needs review,
  once. The review records who, when and why and never changes.
- **FR-004** A quote that needs review cannot be issued until approved; a declined quote cannot be
  issued.
- **FR-005** Every refusal uses the single error format with the codes above.
- **FR-006** The threshold is changed by configuration only, as described in "The rule".

## Success Criteria

- **SC-001** Every acceptance scenario gives exactly the stated outcome and message.
- **SC-002** Changing the threshold and restarting changes which new quotes need review, with no
  code change (shown by a test that sets another threshold).

## Assumptions

- Anyone can review (no roles or authentication, as for agents today); the reviewer's name is
  typed and trusted. A reviewer may be the agent who priced the quote.
- No review queue or list; a reviewer finds the quote by its reference.
