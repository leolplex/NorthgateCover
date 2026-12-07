# Research: Traceability of premium movements (NFR1)

## R-01 How the cancellation reason enters the contract

- **Decision**: `reason` is a required field of the cancellation request, checked by the server
  (1–500 characters after trimming, `CANCELLATION_REASON_REQUIRED`).
- **Rationale**: NFR1's "why" is only real if the agent gives it. 008 already uses the same rule
  for a decline (`REVIEW_REASON_REQUIRED`), so agents see one pattern.
- **Alternatives**:
  - An optional reason with the old text as the fallback. Rejected (clarification A): a
    cancellation could still be recorded without a real why.
  - A fixed list of reasons. Rejected: it adds a catalogue to maintain, which NFR1 does not ask for.

## R-02 Saved cancellations

- **Decision**: they keep "Policy cancelled". Nothing is rewritten.
- **Rationale**: rewriting would break FR-003 (movements never change), and the triggers refuse
  it anyway.
- **Alternatives**: a data migration that fills in the reason. Rejected, for the same reason.

## R-03 Proving "no path that changes a movement"

- **Decision**: an architecture test that reflects over `PremiumMovement` (only get-only public
  properties) and over `IPolicyStore` (no member named Update, Remove or Delete), alongside the
  trigger tests.
- **Rationale**: the triggers prove the store refuses changes. The reflection check proves the code
  offers no way to try, and it runs in milliseconds with the existing ArchUnitNET project.
- **Alternatives**: code review only. Rejected, because it is not repeatable.

## R-04 Where the reason is checked

- **Decision**: in the Policy domain (`EndorseRules.CheckReason`), called by the application layer
  with the other field checks.
- **Rationale**: the agent-name rule already lives there (`IssueRules.CheckAgentName`). Checking
  the reason in the same place lets all field errors be listed together (EC-003).
