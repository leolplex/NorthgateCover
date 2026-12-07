# Data Model: Cancel a policy (R04)

- **PremiumMovement** (new row): Type `CANCELLATION`, VersionNumber = current version,
  EffectiveDate, Amount = refund (negative), RecordedBy, RecordedAt, Reason `Policy cancelled`.
- **Policy.Status**: `CANCELLED` when a CANCELLATION movement exists, else `ACTIVE`.
- **Policy.PremiumInForce**: 0.00 when Cancelled, else the latest version's annual premium.

Validation order: fields (effectiveDate, agentName) → policy exists → Active (`POLICY_NOT_ACTIVE`)
→ R03 date rules.
