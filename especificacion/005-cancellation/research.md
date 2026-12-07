# Research: Cancel a policy (R04)

- **R-01 Refund**: −(premium in force × days remaining ÷ days in term), one rounding, half-to-even;
  reuses R03's proration with new premium 0. Rationale: one formula for both movements.
- **R-02 Status**: derived from the movements: a CANCELLATION movement means Cancelled; premium in
  force is then 0.00. Alternative (a status column) rejected: Policies rejects UPDATE.
- **R-03 Once only**: filtered unique index (PolicyId) where Type = 'CANCELLATION'; a duplicate
  becomes 409 `POLICY_CHANGED_CONCURRENTLY`. An endorsement racing a cancellation is not blocked
  (accepted; documented).
- **R-04 Movement version**: the CANCELLATION movement points at the current version number.
