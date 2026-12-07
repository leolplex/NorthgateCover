# Data Model: Endorse a policy (R03)

No new tables. Existing 003 entities, appended to:

- **PolicyVersion** (new row): Number = latest + 1, EffectiveDate = endorsement date,
  InsuredValue = new value, breakdown from `PremiumCalculator.Calculate(policy.BusinessType, value)`.
- **PremiumMovement** (new row): Type `ENDORSEMENT`, VersionNumber = new version,
  EffectiveDate, Amount (signed; negative = return premium), RecordedBy (agent name),
  RecordedAt (request clock), Reason `Insured value changed from {old} to {new}`.
- **Policy**: unchanged row. PremiumInForce = latest version's annual premium (derived).

Validation (in order, first error wins after field errors):
1. Fields: agentName (003 rules), insuredValue (R01 rules), effectiveDate required.
2. Policy exists → `POLICY_NOT_FOUND`; Active → `POLICY_NOT_ACTIVE`.
3. today ≤ effectiveDate ≤ termEnd and effectiveDate ≥ start → else `ENDORSEMENT_DATE_OUT_OF_TERM`.
4. effectiveDate ≥ latest version's effective date → else `ENDORSEMENT_DATE_BEFORE_CURRENT_VERSION`.
5. newValue ≠ current value → else `ENDORSEMENT_NO_CHANGE`.

Invariant: the endorsement movement amount equals the R-01 proration of the two versions.
