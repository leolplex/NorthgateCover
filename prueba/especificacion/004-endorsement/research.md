# Research: Endorse a policy (R03)

**R-01 Proration.** Decision: amount = (new annual − premium in force) × daysRemaining ÷ daysInTerm,
rounded once, 2 decimals, `MidpointRounding.ToEven`; both day counts inclusive.
Rationale: one rounding keeps the amount exact to the cent and matches spec FR-004.
Alternative: rounding the daily rate first; rejected, it drifts by cents.

**R-02 Concurrency.** Decision: rely on the unique (PolicyId, Number) index; a duplicate becomes
409 `POLICY_CHANGED_CONCURRENTLY` ("reload and try again"). Alternative: row versioning on
Policies; rejected, Policies rejects UPDATE (append-only).

**R-03 Finding the policy.** Decision: parse `P-` + digits to the Id (inverse of `NumberFor`),
trimmed and case-insensitive like quote references. Unknown → 404 `POLICY_NOT_FOUND`.

**R-04 Status.** Decision: `Status` stays Active while no cancellation exists; R04 will add it.
`POLICY_NOT_ACTIVE` is defined now and unreachable until R04.
